using System;
using System.Collections.Generic;
using UnityEngine;

// One Game-scene instance: no campaign save or source config is mutated.
public sealed class CombatAbilities : MonoBehaviour {
 public static CombatAbilities Instance {get;private set;}
 readonly Dictionary<int,PersonalSkillState> states=new Dictionary<int,PersonalSkillState>();
 readonly Dictionary<string,float> rallyTime=new Dictionary<string,float>(),rallyPower=new Dictionary<string,float>();
 readonly Dictionary<string,float> exposeTime=new Dictionary<string,float>(),exposePower=new Dictionary<string,float>();
 readonly List<SquadMemberController> members=new List<SquadMemberController>();
 readonly List<SkillCastCue> casts=new List<SkillCastCue>();
 public SkillCastCue CastFor(int slot)=>casts.Find(c=>c.Owner!=null&&c.Owner.SlotIndex==slot&&!c.Cancelled&&c.Age<c.Duration);
 public bool IsCasting(int slot)=>CastFor(slot)!=null;
 float elapsed,guardTime,guardPower;bool ended;
 public RogueRunState Rogue {get;private set;}
 public string LastAction {get;private set;}="대원을 고른 뒤 액티브 / 필살기를 사용하세요";
 public bool Playing=>isActiveAndEnabled&&!ended&&CampaignRuntime.Active&&GameManager.Instance!=null&&GameManager.Instance.State==GameManager.GameState.Playing;
 public bool CanAct=>Playing&&Time.timeScale>0;
 public SquadMemberController Member(int slot){if(members.Count==0)Refresh();return members.Find(m=>m!=null&&m.SlotIndex==slot);}
 public PersonalSkillState State(int slot){if(slot<0||slot>4)return null;if(!states.TryGetValue(slot,out var s)){s=new PersonalSkillState();states.Add(slot,s);}return s;}
 void Awake(){if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}Instance=this;int seed=17;string id=CampaignRuntime.Instance?.Run?.runId??"training";foreach(char c in id)seed=unchecked(seed*31+c);Rogue=new RogueRunState(seed);}
 void OnEnable(){GameEvents.OnConfirmedCombatHit+=Hit;GameEvents.OnGameEnded+=End;}
 void Start(){Refresh();}
 void Refresh(){members.Clear();members.AddRange(FindObjectsOfType<SquadMemberController>());}
 void OnDisable(){GameEvents.OnConfirmedCombatHit-=Hit;GameEvents.OnGameEnded-=End;ClearEffects();states.Clear();}
 void OnDestroy(){if(Instance==this)Instance=null;}
 void End(bool won){ended=true;ClearEffects();}
 void ClearEffects(){foreach(var c in casts)if(!c.Impacted)c.Cancelled=true;casts.Clear();rallyTime.Clear();rallyPower.Clear();exposeTime.Clear();exposePower.Clear();guardTime=guardPower=0;}
 void Update(){if(Playing)Tick(Time.deltaTime);}
 public void Tick(float dt){if(!Playing||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;elapsed+=dt;Rogue.Advance(elapsed);guardTime=Mathf.Max(0,guardTime-dt);if(guardTime<=0)guardPower=0;TickTimers(rallyTime,dt);TickTimers(exposeTime,dt);foreach(var member in members)if(member!=null&&member.IsAlive)State(member.SlotIndex)?.Tick(dt,Rogue.CooldownRate,Rogue.ChargeRate);foreach(var c in casts.ToArray()){if(!Playing)break;if(c.Owner==null||!c.Owner.IsAlive){c.Cancelled=true;casts.Remove(c);continue;}c.Age+=dt;if(!c.Impacted&&c.Age>=c.Windup){c.Impacted=true;ApplyCast(c);}if(c.Age>=c.Duration)casts.Remove(c);}}
 static void TickTimers(Dictionary<string,float> timers,float dt){foreach(string key in new List<string>(timers.Keys))timers[key]=Mathf.Max(0,timers[key]-dt);}
 void Hit(string id){if(!CanAct)return;var m=members.Find(v=>v!=null&&v.IsAlive&&v.Id==id);if(m!=null)State(m.SlotIndex)?.Hit(Rogue.ChargeRate);}
 public bool Ready(int slot,bool ultimate){var m=Member(slot);var s=State(slot);if(!CanAct||m==null||!m.IsAlive||s==null||IsCasting(slot)||CampaignRoster.IndexOf(m.Id)<0)return false;return ultimate?s.Charge>=100:s.Cooldown<=0;}
 public bool Activate(int slot,bool ultimate){
  if(!Ready(slot,ultimate))return false;var member=Member(slot);var skill=CombatAbilityRules.Get(CampaignRoster.IndexOf(member.Id),ultimate);
  float power=skill.Power*(1+.1f*(Mathf.Clamp(CampaignRuntime.AbilityRankFor(member.Id),1,3)-1))*Rogue.SkillPower;
  // Validate targets before spending charge or cooldown. Healing never revives fallen allies.
  BossPartController part=TargetPart(member);var minions=FindObjectsOfType<MinionController>();Array.Sort(minions,(a,b)=>(a.transform.position-member.transform.position).sqrMagnitude.CompareTo((b.transform.position-member.transform.position).sqrMagnitude));
  var living=Array.FindAll(minions,m=>m.IsAlive);
  if((skill.Effect==PersonalEffect.Strike||skill.Effect==PersonalEffect.Sweep)&&part==null&&living.Length==0){LastAction="공격할 대상이 없습니다";return false;}
  if(skill.Effect==PersonalEffect.Heal&&!members.Exists(m=>m!=null&&m.IsAlive&&m.Hp<m.MaxHp)){LastAction="회복이 필요한 생존 아군이 없습니다";return false;}
  if(skill.Effect==PersonalEffect.Expose&&part==null){LastAction="표식을 적용할 보스 부위가 없습니다";return false;}
  if(!State(slot).Use(ultimate,skill.Cooldown))return false;
  var cue=new SkillCastCue{Owner=member,Index=CampaignRoster.IndexOf(member.Id),Ultimate=ultimate,Power=power,Skill=skill,Part=part,Minions=living};
  if(skill.Effect==PersonalEffect.Heal||skill.Effect==PersonalEffect.Guard){foreach(var ally in members)if(ally!=null&&ally.IsAlive)cue.Targets.Add(ally.transform.position+Vector3.up*.6f);}
  else if(skill.Effect==PersonalEffect.Rally)cue.Targets.Add(member.transform.position+Vector3.up*.6f);
  else if(skill.Effect==PersonalEffect.Sweep&&living.Length>0){foreach(var target in living)cue.Targets.Add(target.transform.position);}
  else if(part!=null)cue.Targets.Add(part.transform.position);else if(living.Length>0)cue.Targets.Add(living[0].transform.position);
  casts.Add(cue);SkillPresentation.Instance?.Begin(cue);LastAction="시전 · "+skill.Name;
  return true;
 }
 void ApplyCast(SkillCastCue cue){
  var member=cue.Owner;var skill=cue.Skill;float power=cue.Power;
  var part=cue.Part!=null&&cue.Part.IsActive&&cue.Part.GetComponentInParent<BossController>().IsAlive?cue.Part:null;
  var living=Array.FindAll(cue.Minions,m=>m!=null&&m.IsAlive);cue.Targets.Clear();
  if((skill.Effect==PersonalEffect.Strike||skill.Effect==PersonalEffect.Expose||(skill.Effect==PersonalEffect.Sweep&&living.Length==0))&&part!=null)cue.Targets.Add(part.transform.position);
  else if(skill.Effect==PersonalEffect.Sweep){foreach(var m in living)cue.Targets.Add(m.transform.position);}
  else if(skill.Effect==PersonalEffect.Strike&&living.Length>0)cue.Targets.Add(living[0].transform.position);
  else if(skill.Effect==PersonalEffect.Heal||skill.Effect==PersonalEffect.Guard){foreach(var ally in members)if(ally!=null&&ally.IsAlive)cue.Targets.Add(ally.transform.position+Vector3.up*.6f);}
  else if(skill.Effect==PersonalEffect.Rally)cue.Targets.Add(member.transform.position+Vector3.up*.6f);
  if(cue.Targets.Count==0){cue.Cancelled=true;LastAction="대상을 잃어 시전이 취소되었습니다";return;}
  switch(skill.Effect){
   case PersonalEffect.Strike:
    if(part!=null)HitPart(part,CombatAbilityRules.WeaponDps(member.config.weapon)*power);else if(living.Length>0)HitMinion(living[0],CombatAbilityRules.WeaponDps(member.config.weapon)*power);break;
   case PersonalEffect.Sweep:
    if(living.Length>0){foreach(var target in living)HitMinion(target,CombatAbilityRules.WeaponDps(member.config.weapon)*power);}else HitPart(part,CombatAbilityRules.WeaponDps(member.config.weapon)*power*.6f);break;
   case PersonalEffect.Heal:foreach(var ally in members)if(ally!=null&&ally.IsAlive){ally.Heal(ally.MaxHp*power);VFXSystem.Instance?.ShowHit(ally.transform.position,CampaignWidgets.Cyan);}break;
   case PersonalEffect.Guard:guardTime=Mathf.Max(guardTime,skill.Duration);guardPower=Mathf.Max(guardTime>0?guardPower:0,Mathf.Min(.75f,power));break;
   case PersonalEffect.Rally:ApplyBuff(rallyTime,rallyPower,member.Id,skill.Duration,power);break;
   case PersonalEffect.Expose:if(part!=null)ApplyBuff(exposeTime,exposePower,part.PartId,skill.Duration,power);break;
  }
  SkillPresentation.Instance?.Impact(cue);
  LastAction=CampaignRoster.Names[CampaignRoster.IndexOf(member.Id)]+" · "+skill.Name;
 }
 BossPartController TargetPart(SquadMemberController member){var boss=FindObjectOfType<BossController>();if(boss==null||!boss.IsAlive)return null;string desired=member.GetComponent<AimController>()?.TargetPartId;BossPartController fallback=null;foreach(var p in boss.GetComponentsInChildren<BossPartController>()){if(!p.IsActive||!p.isActiveAndEnabled)continue;if(p.PartId==desired)return p;if(fallback==null||fallback.IsDestroyed&&!p.IsDestroyed)fallback=p;}return fallback;}
 static void ApplyBuff(Dictionary<string,float> timers,Dictionary<string,float> powers,string key,float duration,float power){bool running=timers.TryGetValue(key,out var remaining)&&remaining>0;timers[key]=running?Mathf.Max(remaining,duration):duration;powers[key]=running?Mathf.Max(powers[key],power):power;}
 void HitPart(BossPartController part,float damage){var boss=part!=null?part.GetComponentInParent<BossController>():null;if(boss!=null&&boss.IsAlive){boss.TakeDamage(part.PartId,damage*Exposed(part.PartId),part.transform.position);VFXSystem.Instance?.ShowExplosion(part.transform.position);}}
 static void HitMinion(MinionController target,float damage){if(target==null||!target.IsAlive)return;target.TakeDamage(damage);VFXSystem.Instance?.ShowExplosion(target.transform.position);}
 float Exposed(string part)=>!string.IsNullOrEmpty(part)&&exposeTime.TryGetValue(part,out var t)&&t>0?1+exposePower[part]:1;
 public float PartBonus(string part)=>Playing?Exposed(part):1;
 public float Damage(string id,string part){if(!Playing)return 1;var m=members.Find(v=>v!=null&&v.Id==id);if(m==null)return 1;float rally=rallyTime.TryGetValue(id,out var t)&&t>0?1+rallyPower[id]:1;return Rogue.Damage(m.IsMelee)*rally*Exposed(part);}
 public float AttackRate=>Playing?Rogue.AttackRate:1;
 public float Incoming=>Playing?Rogue.Incoming*(guardTime>0?1-Mathf.Clamp(guardPower,0,.75f):1):1;
 public bool Choose(int id){if(!Playing||!Rogue.Select(id))return false;if(id==6)foreach(var m in members)if(m!=null&&m.IsAlive)m.Heal(m.MaxHp*.25f);LastAction="작전 강화 · "+RogueRunState.Cards[id].Name;return true;}
}
