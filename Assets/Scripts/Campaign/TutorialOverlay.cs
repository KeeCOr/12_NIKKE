using UnityEngine;
using UnityEngine.UI;

public class TutorialOverlay : MonoBehaviour {
    TutorialDirector director;GameObject card,dialogue;Text label;int shown=-1,reviewIndex=-1;bool ownsPause,isOptIn;float previousScale;
    public bool OwnsPause => ownsPause;
    public bool HasDialogue => dialogue!=null;
    public void Initialize(TutorialDirector value){director=value;CampaignWidgets.Canvas(gameObject,175);CampaignWidgets.EnsureEvents();}
    public void Render(CampaignProgress p,bool battle,bool canPause){
        if(dialogue!=null&&p.tutorialSkipped&&!isOptIn)CloseDialogue();
        var ui=FindObjectOfType<CampaignUI>();bool home=!battle&&(ui==null||ui.CurrentPage=="home");
        var next=TutorialRules.Next(p,battle);
        if(battle&&canPause&&!TutorialRules.Done(p,TutorialGoal.MeleeHit))foreach(var m in FindObjectsOfType<SquadMemberController>())if(m.IsAlive&&m.config!=null&&m.config.weapon.attackMode!=AttackMode.Ranged){if(TutorialRules.Done(p,TutorialGoal.AimHit)&&TutorialRules.Done(p,TutorialGoal.Cover))next=TutorialRules.Definitions[(int)TutorialGoal.MeleeHit];break;}
        string title=next!=null?next.title:(p.tutorialCompleted&TutorialRules.BasicMask)==TutorialRules.BasicMask?"기본 훈련 완료":"미완료 전투 목표는 다음 출격에서 이어서";
        if(card==null){var box=CampaignWidgets.Box(transform,"TutorialGoal",battle?15:32,battle?277:90,battle?425:360,battle?48:84,CampaignWidgets.Panel);card=box.gameObject;box.raycastTarget=false;label=CampaignWidgets.Text(box.transform,"Goal","",12,4,battle?400:336,battle?40:30,battle?16:14,CampaignWidgets.Cyan);if(!battle){CampaignWidgets.Button(box.transform,"Go","목표로 이동",12,40,156,34,()=>{var d=TutorialRules.Next(CampaignRuntime.Instance.Progress,false);director.Navigate(d!=null?d.panel:"formation");});CampaignWidgets.Button(box.transform,"Review","안내 보기",180,40,168,34,()=>director.Review());}}
        bool artView=ui!=null&&ui.ArtView;
        card.SetActive(battle?!p.tutorialSkipped&&next!=null:home&&!artView);label.text=p.tutorialSkipped?"훈련 안내 · 다시 시작할 수 있습니다":title;
        if(artView)return;
        if(dialogue!=null)return;
        if(p.tutorialSkipped){if(home&&!p.tutorialOptInOffered)Offer();return;}
        if(!battle&&!home&&(next==null||ui==null||ui.CurrentPage!=next.panel))return;
        if(battle&&!canPause)return;
        if(!battle&&(p.tutorialCompleted&TutorialRules.BasicMask)==TutorialRules.BasicMask&&(p.tutorialDialogue&(1<<13))==0){Show(new TutorialDefinition(TutorialGoal.Formation,"첫 지휘 완료","alpha","첫 지휘를 마쳤습니다. 이제 작전과 분대를 직접 선택해 주세요. 필요한 안내는 본부에서 다시 볼 수 있습니다.","home"),13,false);return;}
        if(next==null)return;int index=(int)next.goal;if((p.tutorialDialogue&(1<<index))==0)Show(next,index,battle);
    }
    void Offer(){isOptIn=true;var box=CampaignWidgets.PanelBox(transform,"TutorialOptIn",32,190,400,230);dialogue=box.gameObject;CampaignWidgets.Text(box.transform,"Prompt","진행 기록이 있습니다. 퀘스트와 대화로 훈련 안내를 볼까요?\n보유 대원과 성장, 보상은 그대로 유지됩니다.",12,12,376,130,18);CampaignWidgets.Button(box.transform,"Start","안내 시작",12,174,176,40,()=>{if(director.EnableGuidance())CloseDialogue();});CampaignWidgets.Button(box.transform,"Later","나중에",200,174,188,40,()=>director.Later());}
    public void BeginReview(){reviewIndex=0;CloseDialogue();Show(TutorialRules.Definitions[0],0,false);}
    void Show(TutorialDefinition d,int index,bool pause){isOptIn=false;shown=index;bool home=FindObjectOfType<CampaignUI>()?.CurrentPage=="home";var box=CampaignWidgets.PanelBox(transform,"TutorialDialogue",home?32:450,home?190:180,home?400:710,home?300:185);dialogue=box.gameObject;
        var runtime=CampaignRuntime.Instance;int member=CampaignRoster.IndexOf(d.speaker);if(runtime.Roster!=null&&member>=0&&member<runtime.Roster.sprites.Length){var portrait=CampaignWidgets.Box(box.transform,"SpeakerPortrait",12,12,home?76:100,home?90:105,Color.white);portrait.sprite=runtime.Roster.sprites[member];portrait.preserveAspect=true;portrait.raycastTarget=false;}
        string speaker=member>=0?CampaignRoster.Names[member]:d.speaker;CampaignWidgets.Text(box.transform,"Speaker",speaker+" · "+d.title,home?100:125,8,home?286:565,home?45:32,home?17:20,CampaignWidgets.Gold);CampaignWidgets.Text(box.transform,"Dialogue",d.dialogue,home?12:125,home?105:42,home?376:565,home?125:82,home?16:18);
        CampaignWidgets.Button(box.transform,"Continue",reviewIndex>=0?"다음 안내":pause?"계속":"알겠어",home?12:125,home?246:132,home?176:230,home?40:42,()=>{if(!director.Acknowledge(shown))return;CloseDialogue();if(reviewIndex>=0){reviewIndex++;if(reviewIndex<TutorialRules.Definitions.Length)Show(TutorialRules.Definitions[reviewIndex],reviewIndex,false);else reviewIndex=-1;}});CampaignWidgets.Button(box.transform,"Skip","안내 건너뛰기",home?200:375,home?246:132,home?188:250,home?40:42,()=>{reviewIndex=-1;director.Skip();});
        if(pause&&Time.timeScale>0){previousScale=Time.timeScale;ownsPause=true;Time.timeScale=0;}
    }
    public void CloseDialogue(){if(dialogue!=null){dialogue.SetActive(false);Destroy(dialogue);}dialogue=null;if(ownsPause){ownsPause=false;if(Time.timeScale==0&&GameManager.Instance!=null&&GameManager.Instance.State==GameManager.GameState.Playing&&GameObject.Find("AbortConfirmation")==null)Time.timeScale=previousScale;}}
    void OnDisable(){CloseDialogue();}void OnDestroy(){CloseDialogue();}
}



