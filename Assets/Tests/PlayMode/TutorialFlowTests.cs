using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// These fixtures exercise scene/UI/save/physics integration. Only the pointer assignment
// event is injected; hits use a real Bullet trigger against a real active boss collider.
public class TutorialFlowTests {
    string directory;
    [UnitySetUp] public IEnumerator Setup(){
        Time.timeScale=1;if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);yield return null;
        directory="D:/CodexBuilds/tasks/tutorial-tests-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(directory);CampaignRuntime.SavePathOverride=Path.Combine(directory,"save.json");
        SceneManager.LoadScene("Lobby");yield return Frames();
    }
    [UnityTearDown] public IEnumerator Cleanup(){
        Time.timeScale=1;if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);yield return null;CampaignRuntime.SavePathOverride=null;
        if(Directory.Exists(directory))Directory.Delete(directory,true);
    }
    static IEnumerator Frames(){yield return null;yield return null;yield return null;}
    static void Click(string name){var go=GameObject.Find(name);Assert.IsNotNull(go,name);var b=go.GetComponent<Button>();Assert.IsNotNull(b,name);Assert.IsTrue(b.interactable,name);b.onClick.Invoke();}
    static bool Done(TutorialGoal g)=>TutorialRules.Done(CampaignRuntime.Instance.Progress,g);
    static IEnumerator Dismiss(){for(int i=0;i<18;i++){var dialogue=GameObject.Find("TutorialDialogue");if(dialogue==null)yield break;var b=dialogue.transform.Find("Continue").GetComponent<Button>();b.onClick.Invoke();yield return Frames();}}
    static IEnumerator WaitUntilRealtime(Func<bool> condition,float seconds=5){float until=Time.realtimeSinceStartup+seconds;while(!condition()&&Time.realtimeSinceStartup<until)yield return null;Assert.IsTrue(condition(),"Timed out waiting for tutorial integration state");}
    static IEnumerator Captures(string name){
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SVM_CAMPAIGN_CAPTURE_DIR")))yield break;
        var capture=typeof(CampaignFlowTests).GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic);Assert.IsNotNull(capture);
        int[,] sizes={{1280,720},{1920,1080},{1600,1000}};
        for(int i=0;i<3;i++){Screen.SetResolution(sizes[i,0],sizes[i,1],false);yield return Frames();yield return (IEnumerator)capture.Invoke(null,new object[]{name+"-"+sizes[i,0],sizes[i,0],sizes[i,1]});}
    }
    static GameObject Shot(BossController boss,BossPartController part,string name){
        var go=new GameObject(name);go.SetActive(false);var circle=go.AddComponent<CircleCollider2D>();circle.isTrigger=true;circle.radius=.06f;go.AddComponent<Rigidbody2D>().gravityScale=0;
        var bullet=go.AddComponent<Bullet>();var collider=part.GetComponent<Collider2D>();Vector2 position=collider.bounds.center;
        bullet.Initialize(new BulletData{origin=position,damage=1,ownerId="alpha",targetPartId=part.PartId},boss);return go;
    }
    static void StopAutomaticAttacks(){foreach(var m in Object.FindObjectsOfType<SquadMemberController>())m.enabled=false;foreach(var m in Object.FindObjectsOfType<MeleeAttackController>())m.enabled=false;}
    IEnumerator RestartLobby(){if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);yield return null;SceneManager.LoadScene("Lobby");yield return Frames();}

    [UnityTest] public IEnumerator ActualBasicFlowUsesSavedGoalsRealBulletCoverVictoryAndDeterministicPromotion(){
        var r=CampaignRuntime.Instance;Assert.IsFalse(r.Progress.tutorialSkipped);yield return WaitUntilRealtime(()=>GameObject.Find("TutorialDialogue")!=null);Assert.IsNotNull(GameObject.Find("TutorialDialogue"));yield return Captures("tutorial-home-dialogue");yield return Dismiss();
        Click("StartOperation");yield return Frames();Assert.IsTrue(Done(TutorialGoal.Formation));yield return Dismiss();Click("Loadout_0");yield return Frames();Assert.IsTrue(Done(TutorialGoal.Loadout));yield return Dismiss();
        Click("Launch");yield return Frames();Click("CloseSupply");yield return Frames();yield return WaitUntilRealtime(()=>Time.timeScale==0);Assert.AreEqual("Game",SceneManager.GetActiveScene().name);Assert.IsTrue(Done(TutorialGoal.Launch));Assert.IsNotNull(GameObject.Find("TutorialDialogue"));
        var hud=Object.FindObjectOfType<CampaignBattleHUD>();float elapsed=hud.Elapsed;yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(elapsed,hud.Elapsed,.001f,"Dialogue must stop gameplay time");yield return Captures("tutorial-battle-aim-paused");yield return Dismiss();Assert.AreEqual(1,Time.timeScale);
        StopAutomaticAttacks();var boss=Object.FindObjectOfType<BossController>();var part=boss.GetComponentsInChildren<BossPartController>().First(p=>p.IsActive&&!p.IsDestroyed&&p.GetComponent<Collider2D>()!=null);
        float beforeAutomatic=boss.Hp;var automatic=Shot(boss,part,"TutorialAutomaticShot");automatic.SetActive(true);yield return new WaitForSecondsRealtime(.15f);Assert.IsFalse(automatic.activeSelf,"Actual automatic bullet must collide");Assert.Less(boss.Hp,beforeAutomatic,"Automatic shot must apply real positive damage");Assert.IsFalse(Done(TutorialGoal.AimHit));Object.Destroy(automatic);
        var inFlight=Shot(boss,part,"TutorialPreAssignmentShot");GameEvents.RaiseUserPartAssigned("alpha",part.PartId);inFlight.SetActive(true);yield return new WaitForSecondsRealtime(.15f);Assert.IsFalse(inFlight.activeSelf);Assert.IsFalse(Done(TutorialGoal.AimHit),"A bullet fired before assignment must not qualify");Object.Destroy(inFlight);
        var assigned=Shot(boss,part,"TutorialAssignedShot");assigned.SetActive(true);yield return WaitUntilRealtime(()=>Done(TutorialGoal.AimHit));Assert.IsFalse(assigned.activeSelf);Object.Destroy(assigned);yield return Frames();yield return Dismiss();
        var terrain=Object.FindObjectOfType<TerrainManager>();Assert.IsTrue(Object.FindObjectsOfType<SquadMemberController>().Any(m=>m.IsAlive&&terrain.HasLivingCoverForSlot(m.SlotIndex)));
        BattleTactics.Instance.SetCover(true);yield return WaitUntilRealtime(()=>Done(TutorialGoal.Cover),3);BattleTactics.Instance.SetCover(false);yield return Frames();yield return Captures("tutorial-battle-cover-complete");yield return Dismiss();
        boss.ApplyWeakspotBonus(999999,Vector3.zero);yield return WaitUntilRealtime(()=>SceneManager.GetActiveScene().name=="Result");Assert.IsTrue(Done(TutorialGoal.WinA));Assert.AreEqual(150,r.Progress.supplies);Assert.AreEqual(20,r.Progress.shards[0]);Assert.IsNull(r.Progress.pendingRun);
        Click("ReturnHome");yield return Frames();yield return Dismiss();Object.FindObjectOfType<CampaignUI>().Navigate("growth");yield return Frames();yield return Dismiss();Click("UpgradeMember");yield return Frames();Assert.IsTrue(Done(TutorialGoal.Growth));Assert.AreEqual(TutorialRules.BasicMask,r.Progress.tutorialCompleted&TutorialRules.BasicMask);Assert.AreEqual(100,r.Progress.supplies);
        yield return Dismiss();Object.FindObjectOfType<CampaignUI>().Navigate("recruit");yield return Frames();yield return Dismiss();Assert.IsTrue(Done(TutorialGoal.ShardInventory));Click("ShardMember_0");yield return Frames();yield return Dismiss();Click("PromoteMember");yield return Frames();Assert.AreEqual(2,r.Progress.stars[0]);Assert.AreEqual(0,r.Progress.shards[0]);Assert.IsTrue(Done(TutorialGoal.Promotion));
        var saved=CampaignSave.Load(r.SavePath,out var status);Assert.AreEqual(r.Progress.tutorialCompleted,saved.tutorialCompleted);Assert.AreEqual(100,saved.supplies);Assert.AreEqual(2,saved.stars[0]);
    }

    [UnityTest] public IEnumerator SaveFailureRestartSkipAndReviewKeepGoalsAndNeverGrantRewards(){
        var r=CampaignRuntime.Instance;yield return Dismiss();Click("StartOperation");yield return Frames();yield return Dismiss();Assert.IsTrue(Done(TutorialGoal.Formation));
        string path=r.SavePath;typeof(CampaignRuntime).GetProperty("SavePath").SetValue(r,directory);
        Click("Loadout_0");yield return Frames();Assert.AreEqual(0,r.Progress.loadouts[0]);Assert.IsFalse(Done(TutorialGoal.Loadout));Assert.IsFalse(TutorialRules.Done(CampaignSave.Load(path,out var failedStatus),TutorialGoal.Loadout));
        typeof(CampaignRuntime).GetProperty("SavePath").SetValue(r,path);Click("Loadout_0");yield return Frames();Assert.IsTrue(Done(TutorialGoal.Loadout));yield return Dismiss();int mask=r.Progress.tutorialCompleted;
        TutorialDirector.Instance.Skip();yield return Frames();yield return RestartLobby();r=CampaignRuntime.Instance;Assert.IsTrue(r.Progress.tutorialSkipped);Assert.AreEqual(mask,r.Progress.tutorialCompleted);Assert.IsNull(GameObject.Find("TutorialDialogue"));
        int supplies=r.Progress.supplies,tickets=r.Progress.tickets;var shards=(int[])r.Progress.shards.Clone();TutorialDirector.Instance.Review();yield return Frames();Assert.IsNotNull(GameObject.Find("TutorialDialogue"));yield return Dismiss();TutorialDirector.Instance.Skip();yield return Frames();
        Assert.AreEqual(mask,r.Progress.tutorialCompleted);Assert.AreEqual(supplies,r.Progress.supplies);Assert.AreEqual(tickets,r.Progress.tickets);CollectionAssert.AreEqual(shards,r.Progress.shards);
        yield return RestartLobby();Assert.IsTrue(CampaignRuntime.Instance.Progress.tutorialSkipped);Assert.AreEqual(mask,CampaignRuntime.Instance.Progress.tutorialCompleted);
    }

    [UnityTest] public IEnumerator LegacyOptInIsOptionalAndDialogueReleasesOnlyItsOwnPause(){
        var r=CampaignRuntime.Instance;yield return Dismiss();Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.tutorialVersion=0;p.tutorialSkipped=false;p.tutorialOptInOffered=false;p.cleared[0]=true;p.levels[0]=2;e=null;return true;}));yield return RestartLobby();r=CampaignRuntime.Instance;
        Assert.IsTrue(r.Progress.tutorialSkipped);yield return WaitUntilRealtime(()=>GameObject.Find("TutorialOptIn")!=null);Assert.IsNotNull(GameObject.Find("TutorialOptIn"));Assert.AreEqual(1,Time.timeScale);Click("Later");yield return Frames();Assert.IsTrue(r.Progress.tutorialOptInOffered);Assert.IsTrue(r.Progress.tutorialSkipped);
        Assert.IsTrue(r.Launch("campaign",0));yield return Frames();yield return new WaitForSecondsRealtime(.6f);Assert.AreEqual(1,Time.timeScale);Assert.IsNull(GameObject.Find("TutorialDialogue"));
        Assert.IsTrue(TutorialDirector.Instance.EnableGuidance());yield return WaitUntilRealtime(()=>Time.timeScale==0);Assert.IsNotNull(GameObject.Find("TutorialDialogue"));
        Click("Abort");Assert.IsNotNull(GameObject.Find("AbortConfirmation"));Click("Cancel");yield return Frames();Assert.AreEqual(0,Time.timeScale);Assert.IsNotNull(GameObject.Find("TutorialDialogue"));Click("Abort");Click("Continue");yield return Frames();Assert.AreEqual(0,Time.timeScale,"Continue must not release abort confirmation's pause");Click("Cancel");yield return Frames();Assert.AreEqual(1,Time.timeScale);
        Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.tutorialDialogue=0;e=null;return true;}));yield return WaitUntilRealtime(()=>GameObject.Find("TutorialDialogue")!=null);Assert.AreEqual(0,Time.timeScale);Click("Skip");yield return Frames();Assert.AreEqual(1,Time.timeScale);Assert.IsTrue(r.Progress.tutorialSkipped);Assert.AreEqual(0,r.Progress.supplies);
    }
}
