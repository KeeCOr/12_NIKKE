using UnityEngine;
using UnityEngine.UI;

public class CampaignBattleHUD : MonoBehaviour {
    Text status; Button[] skills=new Button[5]; Button cover,auto,abortButton; Text coverLabel,autoLabel; GameObject abort;Image energy;
    public float Elapsed { get; private set; }
    public int BrokenParts { get; private set; }
    public int Score => CampaignRuntime.Mode=="defense"?Mathf.FloorToInt(Elapsed):BrokenParts;
    void Start() {
        BattleHudCompactLayout.Ensure();
        CampaignWidgets.Canvas(gameObject,150);CampaignWidgets.EnsureEvents();
        var hint=GameObject.Find("HintText");if(hint!=null)hint.SetActive(false);
        var plate=CampaignWidgets.Box(transform,"TacticsPlate",12,590,900,2,CampaignWidgets.Panel);plate.raycastTarget=false;
        status=CampaignWidgets.Text(transform,"TacticsStatus","",574,590,330,30,13,CampaignWidgets.Cyan);
        var track=CampaignWidgets.Box(plate.transform,"EnergyTrack",0,0,900,2,new Color(.1f,.18f,.21f));track.raycastTarget=false;energy=CampaignWidgets.Box(track.transform,"EnergyFill",0,0,0,2,CampaignWidgets.Gold);energy.raycastTarget=false;
        for(int i=0;i<5;i++){int slot=i;int id=CampaignRuntime.Instance.Run.formation[i];skills[i]=CampaignWidgets.Button(transform,"Skill_"+i,TacticalFormationInfo.Badge(CampaignUI.StageFor(id)),15+i*145,218,138,36,()=>BattleTactics.Instance?.ActivateStage(slot));TacticalHudLayout.DockChain(skills[i],i);}
        cover=CampaignWidgets.Button(transform,"Cover","엄폐 켜기",12,608,112,30,()=>{var tactics=BattleTactics.Instance;if(tactics!=null&&Time.timeScale>0)tactics.SetCover(!tactics.CoverHeld);});
        auto=CampaignWidgets.Button(transform,"AutoChain","연계 수동",132,608,112,30,()=>{if(BattleTactics.Instance!=null)BattleTactics.Instance.AutoChain=!BattleTactics.Instance.AutoChain;});
        coverLabel=cover.GetComponentInChildren<Text>();autoLabel=auto.GetComponentInChildren<Text>();
        abortButton=CampaignWidgets.Button(transform,"Abort","본부",500,608,64,30,ShowAbort);
        Bottom(plate.rectTransform,12,72);Bottom(status.rectTransform,574,74);
        Bottom(cover.GetComponent<RectTransform>(),12,74);Bottom(auto.GetComponent<RectTransform>(),132,74);Bottom(abortButton.GetComponent<RectTransform>(),500,74);
        foreach(var b in new[]{cover,auto,abortButton})b.GetComponentInChildren<Text>().fontSize=14;
        GameEvents.OnBossPartDestroyed+=PartBroken;
    }
    static void Bottom(RectTransform r,float x,float y){r.anchorMin=r.anchorMax=Vector2.zero;r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);}
    void PartBroken(string id){if(id!="CORE")BrokenParts++;}
    void OnDestroy(){GameEvents.OnBossPartDestroyed-=PartBroken;if(BattleTactics.Instance!=null)BattleTactics.Instance.SetCover(false);Time.timeScale=1;}
    void OnApplicationFocus(bool focus){if(!focus)BattleTactics.Instance?.SetCover(false);}
    void Update() {
        if(!CampaignRuntime.Active || status==null)return;
        bool playing=GameManager.Instance!=null && GameManager.Instance.State==GameManager.GameState.Playing;
        if(playing) {
            Elapsed+=Time.deltaTime;
            if(Elapsed>=90 && (CampaignRuntime.Mode=="defense"||CampaignRuntime.Mode=="parts"))GameManager.Instance.CompleteObjective(true);
        }
        var t=BattleTactics.Instance;if(t==null)return;
        string timer=(CampaignRuntime.Mode=="defense"||CampaignRuntime.Mode=="parts")?$"{Mathf.Max(0,90-Mathf.FloorToInt(Elapsed))}초 · 부위 {BrokenParts}개":"";
        status.text=$"{CampaignUI.ModeName(CampaignRuntime.Mode)} {timer} · 연계 {t.Energy:0}% | "+(t.FocusRemaining>0?$"집중 사격 {t.FocusRemaining:0.0}초":t.ChainStage>0?$"다음 {t.ChainStage+1}단계 · {t.ChainRemaining:0.0}초":"I → II → III");
        energy.rectTransform.sizeDelta=new Vector2(900*Mathf.Clamp01(t.Energy/100),2);
        var members=FindObjectsOfType<SquadMemberController>();
        for(int i=0;i<skills.Length;i++){int slot=i;var m=System.Array.Find(members,v=>v.SlotIndex==slot);skills[i].interactable=playing&&m!=null&&m.IsAlive&&t.FocusRemaining<=0&&CampaignUI.StageFor(CampaignRuntime.Instance.Run.formation[i])==t.ChainStage+1&&(t.ChainStage>0||t.Energy>=100);}
        for(int i=0;i<skills.Length;i++){var label=skills[i].GetComponentInChildren<Text>();label.text=(skills[i].interactable?"▶ ":"")+TacticalFormationInfo.Badge(CampaignUI.StageFor(CampaignRuntime.Instance.Run.formation[i]));label.color=skills[i].interactable?CampaignWidgets.Gold:CampaignWidgets.Muted;}
        cover.interactable=auto.interactable=playing;coverLabel.text=t.CoverHeld?"엄폐 해제":"엄폐 켜기";autoLabel.text=t.AutoChain?"연계 자동":"연계 수동";
        var boss=FindObjectOfType<BossController>();
        abortButton.interactable=playing&&(CampaignRuntime.Mode=="defense" || boss==null || boss.IsAlive);
    }
    void ShowAbort(){
        if(abort!=null || GameManager.Instance==null || GameManager.Instance.State!=GameManager.GameState.Playing)return;
        var boss=FindObjectOfType<BossController>();if(CampaignRuntime.Mode!="defense"&&boss!=null&&!boss.IsAlive)return;
        float priorScale=Time.timeScale;var tutorial=FindObjectOfType<TutorialOverlay>();bool tutorialPaused=tutorial!=null&&tutorial.OwnsPause;var personal=FindObjectOfType<CombatAbilityHUD>();bool personalPaused=personal!=null&&personal.OwnsPause;
        Time.timeScale=0;BattleTactics.Instance?.SetCover(false);
        var panel=CampaignWidgets.PanelBox(transform,"AbortConfirmation",330,215,620,225);abort=panel.gameObject;
        CampaignWidgets.Text(panel.transform,"Prompt","작전을 중단하고 본부로 돌아갈까요?\n진행 중인 전투는 보상을 받지 않습니다.",25,22,570,90,23);
        CampaignWidgets.Button(panel.transform,"Cancel","계속 전투",25,140,260,55,()=>{abort.SetActive(false);Destroy(abort);abort=null;Time.timeScale=tutorialPaused||personalPaused?((tutorial!=null&&tutorial.OwnsPause)||(personal!=null&&personal.OwnsPause)?0:1):priorScale;});
        CampaignWidgets.Button(panel.transform,"Confirm","중단 · 본부 복귀",310,140,285,55,()=>{Time.timeScale=1;CampaignRuntime.Instance.Complete(false,0);CampaignRuntime.Instance.Home();},true,true);
    }
}
