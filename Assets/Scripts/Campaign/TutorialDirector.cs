using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialDirector : MonoBehaviour {
    public static TutorialDirector Instance{get;private set;}
    CampaignRuntime runtime;TutorialOverlay overlay;TutorialBattleEvidence evidence=new TutorialBattleEvidence();bool battle,ending;string scene="";float refresh;int pendingGoals;
    public static bool IsUserAssigned(string owner,string part)=>Instance!=null&&Instance.evidence.Hit(owner,part);
    public static void NotifyFormationVisited(){if(Instance!=null&&CampaignRuntime.Active&&CampaignRuntime.Instance.SelectedMode=="campaign"&&CampaignRuntime.Instance.SelectedStage==0)Instance.pendingGoals|=1<<(int)TutorialGoal.Formation;}
    public static void NotifyShardInventoryVisited(){if(CampaignRuntime.Active&&TutorialRules.Done(CampaignRuntime.Instance.Progress,TutorialGoal.WinA))if(Instance!=null)Instance.pendingGoals|=1<<(int)TutorialGoal.ShardInventory;}
    public static void NotifyMeleeHit(string ownerId){if(Instance!=null&&Instance.Playing())Instance.Mark(TutorialGoal.MeleeHit);}
    void Awake(){Instance=this;runtime=GetComponent<CampaignRuntime>();}
    void OnEnable(){SceneManager.sceneLoaded+=Loaded;GameEvents.OnUserPartAssigned+=Assigned;GameEvents.OnConfirmedPartHit+=Hit;GameEvents.OnGameEnded+=Ended;}
    void Start(){runtime=GetComponent<CampaignRuntime>();runtime.Changed+=Refresh;Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);}
    void OnDisable(){SceneManager.sceneLoaded-=Loaded;GameEvents.OnUserPartAssigned-=Assigned;GameEvents.OnConfirmedPartHit-=Hit;GameEvents.OnGameEnded-=Ended;if(runtime!=null)runtime.Changed-=Refresh;if(overlay!=null){overlay.CloseDialogue();Destroy(overlay.gameObject);}if(Instance==this)Instance=null;}
    void Loaded(Scene s,LoadSceneMode mode){scene=s.name;battle=scene=="Game";ending=false;evidence=new TutorialBattleEvidence();if(overlay!=null){overlay.CloseDialogue();Destroy(overlay.gameObject);}if(scene!="Game"&&scene!="Lobby")return;overlay=new GameObject("TutorialOverlay").AddComponent<TutorialOverlay>();overlay.Initialize(this);if(battle&&runtime.Run!=null&&runtime.Run.mode=="campaign"&&runtime.Run.stage==0)Mark(TutorialGoal.Launch);Refresh();}
    bool Playing()=>battle&&!ending&&runtime!=null&&!runtime.SettlementPending&&GameManager.Instance!=null&&GameManager.Instance.State==GameManager.GameState.Playing;
    bool TeachingBattle()=>Playing()&&runtime.Run!=null&&runtime.Run.mode=="campaign"&&runtime.Run.stage<=1;
    void Assigned(string owner,string part){if(TeachingBattle())evidence.Assign(owner,part);}
    void Hit(string owner,string part){if(TeachingBattle()&&evidence.Hit(owner,part))Mark(TutorialGoal.AimHit);}
    void Ended(bool won){ending=true;if(overlay!=null)overlay.CloseDialogue();}
    void Update(){if(runtime==null||runtime.Progress==null)return;int queued=pendingGoals;pendingGoals=0;for(int i=0;i<TutorialRules.Definitions.Length;i++)if((queued&(1<<i))!=0)Mark((TutorialGoal)i);if(Playing()&&Time.timeScale>0){var tactics=BattleTactics.Instance;var terrain=FindObjectOfType<TerrainManager>();bool valid=false;foreach(var member in FindObjectsOfType<SquadMemberController>())if(member.IsAlive&&terrain!=null&&terrain.HasLivingCoverForSlot(member.SlotIndex)){valid=true;break;}if(tactics!=null){if(TeachingBattle()&&!TutorialRules.Done(runtime.Progress,TutorialGoal.Cover)&&evidence.Cover(Time.deltaTime,tactics.CoverHeld,valid))Mark(TutorialGoal.Cover);if(tactics.ChainStage==3)Mark(TutorialGoal.Chain);}}refresh+=Time.unscaledDeltaTime;if(refresh>.5f){refresh=0;Refresh();}}
    public bool Mark(TutorialGoal goal){if(runtime==null||runtime.Progress==null||TutorialRules.Done(runtime.Progress,goal))return false;return runtime.Mutate((CampaignProgress p,out string e)=>{TutorialRules.Complete(p,goal);e=null;return true;});}
    public void Later(){if(runtime.Mutate((CampaignProgress p,out string e)=>{p.tutorialOptInOffered=true;e=null;return true;}))overlay?.CloseDialogue();}
    public bool Acknowledge(int index){return runtime.Mutate((CampaignProgress p,out string e)=>{p.tutorialDialogue|=1<<index;e=null;return true;});}
    public void Skip(){if(runtime.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;e=null;return true;}))overlay?.CloseDialogue();}
    public bool EnableGuidance(){return runtime.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=false;p.tutorialOptInOffered=true;e=null;return true;});}
    public void Review(){if(EnableGuidance())overlay?.BeginReview();}
    public void Navigate(string panel){var ui=FindObjectOfType<CampaignUI>();if(ui!=null)ui.Navigate(panel);else runtime.Home(panel);}
    public void RefreshForPage(){Refresh();}
    void Refresh(){if(runtime==null||runtime.Progress==null||overlay==null)return;overlay.Render(runtime.Progress,battle,Playing()&&Time.timeScale>0);}
}





