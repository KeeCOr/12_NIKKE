using UnityEngine;
using UnityEngine.UI;

public sealed class CombatAbilityHUD : MonoBehaviour {
 Button[] slots=new Button[5];Button active,ultimate,supply,info;Text activeText,ultimateText,notice,selectedName;Image[] charges=new Image[5];Text[] chargeLabels=new Text[5];
 GameObject modal;bool ownsPause;float previousScale;int selected;
 public bool OwnsPause=>ownsPause;
 void Start(){
  BattleHudCompactLayout.Ensure();
  CampaignWidgets.Canvas(gameObject,160);CampaignWidgets.EnsureEvents();
  var box=CampaignWidgets.Box(transform,"PersonalSkills",920,606,340,70,CampaignWidgets.Panel);box.raycastTarget=false;
  box.rectTransform.anchorMin=box.rectTransform.anchorMax=new Vector2(1,0);box.rectTransform.pivot=new Vector2(1,0);box.rectTransform.anchoredPosition=new Vector2(-12,44);
  selectedName=CampaignWidgets.Text(box.transform,"SelectedMember","",8,1,324,19,13,CampaignWidgets.Cyan);
  for(int i=0;i<5;i++){int slot=i;slots[i]=CampaignWidgets.Button(transform,"PersonalSlot_"+i,"",0,0,1,1,()=>{selected=slot;InputManager.Instance?.SelectMember(CombatAbilities.Instance?.Member(slot));});TacticalHudLayout.DockSelection(slots[i],i);charges[i]=TacticalHudLayout.AddCharge(i,out chargeLabels[i]);}
  active=CampaignWidgets.Button(box.transform,"PersonalActive","",6,23,160,42,()=>CombatAbilities.Instance?.Activate(selected,false));
  ultimate=CampaignWidgets.Button(box.transform,"PersonalUltimate","",174,23,160,42,()=>CombatAbilities.Instance?.Activate(selected,true),true,true);
  activeText=active.GetComponentInChildren<Text>();ultimateText=ultimate.GetComponentInChildren<Text>();activeText.fontSize=ultimateText.fontSize=13;
  supply=CampaignWidgets.Button(transform,"RogueSupply","",252,608,160,30,OpenSupply,true,true);supply.GetComponentInChildren<Text>().fontSize=14;
  info=CampaignWidgets.Button(transform,"PersonalInfo","설명",420,608,70,30,OpenInfo);
  foreach(var b in new[]{supply,info}){var r=b.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=Vector2.zero;r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(b==supply?252:420,74);}
  info.GetComponentInChildren<Text>().fontSize=14;
  notice=CampaignWidgets.Text(transform,"PersonalNotice","",920,584,340,18,12,CampaignWidgets.Gold);
  notice.rectTransform.anchorMin=notice.rectTransform.anchorMax=new Vector2(1,0);notice.rectTransform.pivot=new Vector2(1,0);notice.rectTransform.anchoredPosition=new Vector2(-12,118);
 }
 void Update(){var c=CombatAbilities.Instance;if(c==null||active==null||!CampaignRuntime.Active)return;
  if(CampaignRuntime.Instance.PreparingBattle&&c.Playing&&modal==null)OpenSupply(true);if(!c.Playing&&modal!=null)CloseSupply();
  for(int i=0;i<5;i++)if(c.Member(i)!=null&&c.Member(i).IsSelected)selected=i;
  for(int i=0;i<5;i++){var m=c.Member(i);slots[i].interactable=c.CanAct&&m!=null&&m.IsAlive;float charge=c.State(i).Charge/100;if(charges[i]!=null){charges[i].rectTransform.anchorMax=new Vector2(Mathf.Clamp01(charge),1);chargeLabels[i].text=m!=null&&!m.IsAlive?"불능":charge>=1?"READY":$"{charge*100:0}%";}}
  var member=c.Member(selected);int id=member!=null?CampaignRoster.IndexOf(member.Id):-1;var a=CombatAbilityRules.Get(id,false);var u=CombatAbilityRules.Get(id,true);var s=c.State(selected);
  selectedName.text=id>=0?CampaignRoster.Names[id]+" · 개인 스킬":"대원 선택";
  activeText.text=(a!=null?a.Name:"액티브")+"\n"+(s!=null&&s.Cooldown>0?$"재사용 {s.Cooldown:0.0}초":"액티브 · 사용 가능");
  ultimateText.text=(u!=null?u.Name:"필살기")+"\n"+(s!=null&&s.Charge>=100?"필살기 발동":$"충전 {s?.Charge??0:0}/100");
  if(member!=null&&!member.IsAlive){activeText.text="액티브 · 전투불능";ultimateText.text="필살기 · 전투불능";}
  else if(c.IsCasting(selected)){activeText.text="액티브 · 시전 동작 중";ultimateText.text="필살기 · 시전 동작 중";}
  active.interactable=c.Ready(selected,false);ultimate.interactable=c.Ready(selected,true);
  int pending=c.Rogue.Available-c.Rogue.Picks;supply.GetComponentInChildren<Text>().text=pending>0?$"작전 보급 · 선택 {pending}회":"보급 / 강화 보기";supply.interactable=info.interactable=c.CanAct&&modal==null;
  notice.text=c.LastAction;
 }
 static string Description(PersonalSkill s)=>s.Description+(s.Effect==PersonalEffect.Sweep?"\n군집 없으면 조준 부위에 60% 피해":"")+(s.Effect==PersonalEffect.Rally?"\n일반 공격에 적용":"");
 void OpenInfo(){var c=CombatAbilities.Instance;if(c==null||!c.CanAct||modal!=null)return;previousScale=Time.timeScale;ownsPause=true;Time.timeScale=0;BattleTactics.Instance?.SetCover(false);modal=SkillDetails(transform,CampaignRoster.IndexOf(c.Member(selected).Id),CloseSupply);}
 public static GameObject SkillDetails(Transform parent,int id,System.Action close){
  var root=CampaignWidgets.Box(parent,"PersonalSkillDetails",0,0,1280,720,new Color(0,0,0,.8f));var p=CampaignWidgets.PanelBox(root.transform,"SkillDetailsPanel",210,110,1000,500);
  CampaignWidgets.Text(p.transform,"Title",CampaignRoster.Names[id]+" · 개인 스킬",24,18,800,44,28,CampaignWidgets.Gold);CampaignWidgets.Button(p.transform,"CloseSkillDetails","닫기",830,20,145,40,close);
  var a=CombatAbilityRules.Get(id,false);var u=CombatAbilityRules.Get(id,true);
  CampaignWidgets.Text(p.transform,"ActiveName","액티브 · "+a.Name+$"  /  재사용 {a.Cooldown:0}초",24,90,950,42,24,CampaignWidgets.Cyan);
  CampaignWidgets.Text(p.transform,"ActiveDescription",Description(a),24,137,950,85,22);
  CampaignWidgets.Text(p.transform,"UltimateName","필살기 · "+u.Name,24,240,950,42,24,CampaignWidgets.Gold);
  CampaignWidgets.Text(p.transform,"UltimateDescription",Description(u),24,287,950,85,22);
  CampaignWidgets.Text(p.transform,"SkillRules","기본 수치 · 능력 단계마다 효과량 +10% · 작전 강화 추가 적용\n필살기: 시간 +2/초, 본인 확정 명중 +1 (최대 +4/초) · 100 충전 후 발동\n준비 동작: 액티브 0.18초 / 필살기 0.42초 후 타격 · 회수 중 같은 대원 시전 불가\n회복은 생존 아군만. 기존 협동 연계와 별도로 사용합니다.",24,380,950,105,17,CampaignWidgets.Muted);
  return root.gameObject;
 }
 public void OpenSupply()=>OpenSupply(false);
 void OpenSupply(bool preparation){var c=CombatAbilities.Instance;if(c==null||!(preparation?c.Playing:c.CanAct)||modal!=null||GameObject.Find("AbortConfirmation")!=null)return;
  bool choosing=c.Rogue.Prepare();previousScale=preparation?1:Time.timeScale;ownsPause=true;Time.timeScale=0;BattleTactics.Instance?.SetCover(false);
  modal=CampaignWidgets.Box(transform,"RogueModal",0,0,1280,720,new Color(0,0,0,.8f)).gameObject;
  var p=CampaignWidgets.PanelBox(modal.transform,"SupplyPanel",70,90,1140,540);
  CampaignWidgets.Text(p.transform,"Title",choosing?(preparation?"출격 준비 · 첫 보급을 선택하세요":"작전 보급 · 세 가지 중 하나를 선택하세요"):"작전 강화 기록",24,16,850,42,28,CampaignWidgets.Gold);
  CampaignWidgets.Button(p.transform,"CloseSupply",preparation?"바로 시작":"전투로",970,20,145,40,CloseSupply);
  CampaignWidgets.Text(p.transform,"Rules",preparation?"현재 전투 시간 정지 · 선택하면 전투 시작 · 첫 보급은 나중에도 선택 가능":"이 작전에서만 적용 · 같은 강화 최대 2중첩 · 시작 / 20 / 45 / 70초 보급",24,65,1085,38,18,CampaignWidgets.Muted);
  if(choosing){for(int i=0;i<c.Rogue.Offer.Count;i++){int id=c.Rogue.Offer[i];float x=24+i*365;var card=CampaignWidgets.PanelBox(p.transform,"RogueCard_"+id,x,120,350,250);
   CampaignWidgets.Text(card.transform,"Name",RogueRunState.Cards[id].Name,18,15,314,48,25,CampaignWidgets.Cyan);
   CampaignWidgets.Text(card.transform,"Effect",RogueRunState.Cards[id].Description,18,72,314,104,21);
   CampaignWidgets.Button(card.transform,"ChooseRogue_"+id,$"선택 · {c.Rogue.Stack(id)+1}/2",18,191,314,43,()=>{if(c.Choose(id))CloseSupply();},true,true);
  }}else CampaignWidgets.Text(p.transform,"NextSupply","다음 보급은 전투 시간 20 / 45 / 70초에 도착합니다.\n전투로 돌아가면 시간이 다시 흐릅니다.",24,130,1085,130,24);
  CampaignWidgets.Text(p.transform,"Collected","획득 강화\n"+c.Rogue.Summary,24,390,1085,115,20,CampaignWidgets.Muted);
 }
 public void CloseSupply(){if(ownsPause&&CampaignRuntime.Instance!=null)CampaignRuntime.Instance.FinishPreparation();if(modal!=null){modal.SetActive(false);Destroy(modal);modal=null;}if(!ownsPause)return;ownsPause=false;var tutorial=FindObjectOfType<TutorialOverlay>();if(Time.timeScale==0&&(tutorial==null||!tutorial.OwnsPause)&&GameObject.Find("AbortConfirmation")==null)Time.timeScale=previousScale;}
 void OnDisable(){CloseSupply();}void OnDestroy(){CloseSupply();}
}
