using System.Collections.Generic;
using UnityEngine;

public enum MeleeAttackState { Waiting, OutOfRange, Approaching, Windup, Active, Recovery, Returning }

// Timed combat state owns the actual member root; visuals observe these same phases.
public sealed class MeleeAttackController : MonoBehaviour {
 public MeleeAttackState State {get;private set;}
 public float Phase01 {get;private set;}
 public string StateLabel => State==MeleeAttackState.Windup?"공격 준비":State==MeleeAttackState.Active?"타격":State==MeleeAttackState.Recovery?"회수 중":State==MeleeAttackState.Returning?"복귀 중":State==MeleeAttackState.Approaching?"접근 중":State==MeleeAttackState.OutOfRange?"사거리 밖":"대기";
 SquadMemberController owner; AimController aim; Vector3 home; Vector3 homeScale; Collider2D target; float timer; Vector2 facing; Vector2 impact;
 bool hammerContact;float homeWait,approachTime;
 public const float MaximumAdvance=14f;
 public Vector3 HomePosition => home;
 readonly HashSet<int> hitMinions=new HashSet<int>(); readonly HashSet<int> hitBosses=new HashSet<int>();
 static readonly Vector2 Advance=new Vector2(1f,.378f).normalized;
 public void Initialize(SquadMemberController member) {owner=member;aim=GetComponent<AimController>();home=transform.position;homeScale=transform.localScale;State=MeleeAttackState.Waiting;}
 public static Vector3 ApproachPosition(Vector3 home,float distance) => home+(Vector3)(Advance*Mathf.Clamp(distance,0,MaximumAdvance));
 public static bool Contains(WeaponConfig w,Vector2 origin,Vector2 direction,Collider2D col) {
  if(col==null||!col.enabled||!col.gameObject.activeInHierarchy)return false;
  Vector2 point=col.ClosestPoint(origin), offset=point-origin; float forward=Vector2.Dot(offset,direction);
  float scale=BattlefieldPerspective.ScaleAt(origin);
  if(w.attackMode==AttackMode.Spear)return forward>=0 && forward<=w.meleeReach*scale && Mathf.Abs(direction.x*offset.y-direction.y*offset.x)<=w.meleeWidth*.5f*scale;
  return offset.magnitude<=w.meleeReach*scale && (offset.sqrMagnitude<.0001f||Vector2.Angle(direction,offset)<=50f);
 }
 bool Valid(Collider2D col) {
  if(col==null||!col.enabled||!col.gameObject.activeInHierarchy)return false;
  var minion=col.GetComponentInParent<MinionController>();if(minion!=null)return minion.IsAlive;
  var part=col.GetComponent<BossPartController>(); var boss=col.GetComponentInParent<BossController>();
  return part!=null&&part.IsActive&&boss!=null&&boss.IsAlive;
 }
 bool Destination(Collider2D col,out Vector3 destination,out Vector2 direction) {
  destination=home;direction=Advance;if(!Valid(col))return false;
  Vector2 point=col.ClosestPoint(home),delta=point-(Vector2)home;
  // Keep feet on the battlefield: never chase behind the squad or climb to aerial parts.
  if(delta.x<-.05f)return false;
  direction=delta.sqrMagnitude>.0001f?delta.normalized:Advance;
  float distance=delta.magnitude;
  float travel=Mathf.Max(Mathf.Min(.65f,Mathf.Max(0,distance-.15f)),distance-owner.config.weapon.meleeReach*.65f*BattlefieldPerspective.ScaleAt(point));
  destination=home+(Vector3)(direction*Mathf.Min(MaximumAdvance,travel));
  destination.y=Mathf.Clamp(destination.y,home.y-.8f,home.y+2.5f);
  return Contains(owner.config.weapon,destination,direction,col);
 }
 bool Reachable(Collider2D col) {return Destination(col,out _,out _);}
 Collider2D SelectTarget() {
  if(aim!=null&&aim.HasExplicitMeleeTarget) {
   if(aim.ExplicitMeleeCollider!=null)return aim.ExplicitMeleeCollider;
   return null;
  }
  Collider2D best=null;float distance=float.MaxValue;
  foreach(var m in FindObjectsOfType<MinionController>()) {
   var c=m.GetComponent<Collider2D>();if(!Reachable(c))continue;float d=Vector2.Distance(home,c.ClosestPoint(home));if(d<distance){best=c;distance=d;}
  }
  if(best!=null)return best;
  foreach(var p in FindObjectsOfType<BossPartController>()) {
   var c=p.GetComponent<Collider2D>();if(!Reachable(c))continue;float d=Vector2.Distance(home,c.ClosestPoint(home));if(d<distance){best=c;distance=d;}
  }
  return best;
 }
 public void CancelAndReturn() {target=null;timer=0;State=MeleeAttackState.Returning;hitMinions.Clear();hitBosses.Clear();}
 void OnDisable(){if(owner!=null){transform.position=home;transform.localScale=homeScale;}State=MeleeAttackState.Waiting;}
 public void Tick(float dt,bool blocked) {
  if(owner==null||owner.config==null||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
  try { TickCombat(dt,blocked); }
  finally {
   transform.localScale=homeScale*(BattlefieldPerspective.ScaleAt(transform.position)/BattlefieldPerspective.ScaleAt(home));
   var body=GetComponent<SpriteRenderer>();if(body!=null)body.sortingOrder=BattlefieldPerspective.OrderAt(transform.position)+1;
  }
 }
 void TickCombat(float dt,bool blocked) {
  var w=owner.config.weapon;
  if(blocked)CancelAndReturn();
  if(State==MeleeAttackState.Returning) {
   transform.position=Vector3.MoveTowards(transform.position,home,10f*BattlefieldPerspective.SpeedAt(transform.position)/BattlefieldPerspective.SpeedAt(home)*dt);
   if((transform.position-home).sqrMagnitude<.00001f){transform.position=home;State=MeleeAttackState.Waiting;homeWait=.2f;}
   return;
  }
  if(blocked)return;
  if(State==MeleeAttackState.Waiting&&homeWait>0){homeWait=Mathf.Max(0,homeWait-dt);return;}
  if(State==MeleeAttackState.Waiting||State==MeleeAttackState.OutOfRange) {
   target=SelectTarget();if(!Reachable(target)){State=aim!=null&&aim.HasExplicitMeleeTarget?MeleeAttackState.OutOfRange:MeleeAttackState.Waiting;return;}
   State=MeleeAttackState.Approaching;approachTime=0;
  }
  if(State==MeleeAttackState.Approaching) {
   approachTime+=dt;
   if(approachTime>3f||!Destination(target,out var destination,out var direction)){CancelAndReturn();return;}
   facing=direction;transform.position=Vector3.MoveTowards(transform.position,destination,9f*BattlefieldPerspective.SpeedAt(transform.position)/BattlefieldPerspective.SpeedAt(home)*dt);
   if((transform.position-destination).sqrMagnitude>.0001f)return;
   if(!Contains(w,transform.position,facing,target)){CancelAndReturn();return;}
   impact=target.ClosestPoint(transform.position);timer=0;hammerContact=false;hitMinions.Clear();hitBosses.Clear();State=MeleeAttackState.Windup;
  }
  timer+=dt*(BattleTactics.Instance!=null?BattleTactics.Instance.AttackSpeedMultiplier:1f);
  if(State==MeleeAttackState.Windup){Phase01=Mathf.Clamp01(timer/w.meleeWindup);if(timer<w.meleeWindup)return;timer=0;State=MeleeAttackState.Active;}
  if(State==MeleeAttackState.Active){Strike(w);Phase01=Mathf.Clamp01(timer/w.meleeActive);if(timer<w.meleeActive)return;timer=0;State=MeleeAttackState.Recovery;}
  if(State==MeleeAttackState.Recovery){Phase01=Mathf.Clamp01(timer/w.meleeRecovery);if(timer>=w.meleeRecovery)CancelAndReturn();}
 }
 void Strike(WeaponConfig w) {
  if(w.attackMode==AttackMode.Hammer && !hammerContact) {
   if(!Valid(target)||!Contains(w,transform.position,facing,target))return;
   hammerContact=true;impact=target.ClosestPoint(transform.position);
  }
  // An explicit target never silently redirects to another boss part or minion.
  if(aim!=null&&aim.HasExplicitMeleeTarget) {Hit(target,w);if(w.attackMode!=AttackMode.Hammer)return;}
  else {Hit(target,w);if(w.attackMode==AttackMode.Spear)return;}
  foreach(var col in Physics2D.OverlapCircleAll(transform.position,(w.meleeReach+w.meleeRadius)*BattlefieldPerspective.ScaleAt(transform.position))) {
   if(w.attackMode==AttackMode.Hammer){if(Vector2.Distance(impact,col.ClosestPoint(impact))>w.meleeRadius*BattlefieldPerspective.ScaleAt(transform.position))continue;}
   else if(!Contains(w,transform.position,facing,col))continue;
   // Other boss parts cannot multiply one swing; explicit boss chooses its own part.
   if(aim!=null&&aim.HasExplicitMeleeTarget&&col.GetComponent<BossPartController>()!=null&&col!=target)continue;
   Hit(col,w);
  }
 }
 void Hit(Collider2D col,WeaponConfig w) {
  if(!Valid(col))return;
  bool splash=w.attackMode==AttackMode.Hammer&&col!=target;
  if(!splash&&!Contains(w,transform.position,facing,col))return;
  float damage=w.damage; if(damage<=0||float.IsNaN(damage)||float.IsInfinity(damage))return;
  var part=col.GetComponent<BossPartController>();var minion=col.GetComponentInParent<MinionController>();
  string partId=part!=null?part.PartId:null;
  if(BattleTactics.Instance!=null)damage*=BattleTactics.Instance.DamageMultiplier(owner.Id,partId);
  if(owner.IsEchoMarkActive)damage*=1.2f;
  if(owner.config.special==SpecialType.WeakpointBonus && partId=="CORE")damage*=owner.config.specialVal;
  if(owner.config.special==SpecialType.WeakpointMark && !string.IsNullOrEmpty(partId))damage*=owner.config.specialVal;
  Vector2 point=col.ClosestPoint(transform.position);float applied=0;
  if(part!=null){var boss=col.GetComponentInParent<BossController>();if(!hitBosses.Add(boss.GetInstanceID()))return;applied=boss.TakeDamage(part.PartId,damage,point);}
  else if(minion!=null){if(!hitMinions.Add(minion.GetInstanceID()))return;damage*=BattleTactics.Instance!=null?BattleTactics.Instance.MinionDamageMultiplier(minion):1f;minion.TakeDamage(damage);applied=damage;}
  if(applied<=0)return;
  GameEvents.RaiseCombatHit(point);GameEvents.RaiseConfirmedCombatHit(owner.Id);
  if(part!=null)GameEvents.RaiseConfirmedPartHit(owner.Id,part.PartId);
  TutorialDirector.NotifyMeleeHit(owner.Id);
 }
}
