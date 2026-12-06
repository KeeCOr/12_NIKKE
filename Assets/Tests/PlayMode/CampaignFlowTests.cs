using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public class CampaignFlowTests {
    string directory;
    [UnitySetUp] public IEnumerator Setup() {
        if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);
        yield return null;
        directory="D:/CodexBuilds/tasks/campaign-tests-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(directory);
        CampaignRuntime.SavePathOverride=Path.Combine(directory,"save.json");
        SceneManager.LoadScene("Lobby");yield return null;yield return null;yield return null;
        CampaignRuntime.Instance.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;e=null;return true;});
    }
    [UnityTearDown] public IEnumerator Cleanup() {
        Time.timeScale=1;if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);
        if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);
        CampaignRuntime.SavePathOverride=null;yield return null;
        if(Directory.Exists(directory))Directory.Delete(directory,true);
    }
    static void Click(string name){var button=GameObject.Find(name)?.GetComponent<Button>();Assert.IsNotNull(button,name+" · visible: "+string.Join(" | ",Object.FindObjectsOfType<Text>().Select(t=>t.text)));Assert.IsTrue(button.interactable,name);button.onClick.Invoke();}
    static IEnumerator Frames(){yield return null;yield return null;yield return null;}
    static IEnumerator Capture(string file,int width=1280,int height=720){
        string dir=Environment.GetEnvironmentVariable("SVM_CAMPAIGN_CAPTURE_DIR");if(string.IsNullOrEmpty(dir))yield break;
        var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;
        var canvases=Object.FindObjectsOfType<Canvas>();var modes=canvases.Select(c=>c.renderMode).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var planes=canvases.Select(c=>c.planeDistance).ToArray();
        var scalers=canvases.Select(c=>c.GetComponent<CanvasScaler>()).ToArray();var factors=canvases.Select(c=>c.scaleFactor).ToArray();
        for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=camera;canvases[i].planeDistance=5;}
        for(int i=0;i<scalers.Length;i++)if(scalers[i]!=null){scalers[i].enabled=false;var reference=scalers[i].referenceResolution;float blend=scalers[i].matchWidthOrHeight;canvases[i].scaleFactor=Mathf.Pow(width/reference.x,1-blend)*Mathf.Pow(height/reference.y,blend);}
        camera.GetComponent<BattlefieldCameraFrame>()?.Fit();
        Canvas.ForceUpdateCanvases();
        if(file.StartsWith("result-",StringComparison.Ordinal)){
            var tip=Object.FindObjectsOfType<Text>().First(t=>t.isActiveAndEnabled&&t.text==GameManager.Instance.LastWaveResultSummary.nextAdjustment);
            var tipCorners=new Vector3[4];var rewardCorners=new Vector3[4];tip.rectTransform.GetWorldCorners(tipCorners);GameObject.Find("RewardPanel").GetComponent<RectTransform>().GetWorldCorners(rewardCorners);
            Assert.GreaterOrEqual(tipCorners[0].y,rewardCorners[2].y,"Next-operation advice must stay above the reward panel at "+width+"x"+height);
        }
        if(file.StartsWith("formation-",StringComparison.Ordinal)){
            var root=GameObject.Find("Content");var portraits=root.GetComponentsInChildren<Image>().Where(i=>i.name.StartsWith("Portrait_",StringComparison.Ordinal));
            foreach(var portrait in portraits){var points=new Vector3[4];portrait.rectTransform.GetWorldCorners(points);var art=Rect.MinMaxRect(points[0].x,points[0].y,points[2].x,points[2].y);
                foreach(var control in root.GetComponentsInChildren<Button>()){control.GetComponent<RectTransform>().GetWorldCorners(points);Assert.IsFalse(art.Overlaps(Rect.MinMaxRect(points[0].x,points[0].y,points[2].x,points[2].y)),control.name+" obscures "+portrait.name);}
                foreach(var plate in root.GetComponentsInChildren<Image>().Where(i=>i.name.StartsWith("RolePlate_",StringComparison.Ordinal))){plate.rectTransform.GetWorldCorners(points);Assert.IsFalse(art.Overlaps(Rect.MinMaxRect(points[0].x,points[0].y,points[2].x,points[2].y)),plate.name+" obscures "+portrait.name);}
            }
        }
        camera.Render();RenderTexture.active=target;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();Directory.CreateDirectory(dir);File.WriteAllBytes(Path.Combine(dir,file+".png"),image.EncodeToPNG());
        for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=planes[i];}
        for(int i=0;i<scalers.Length;i++)if(scalers[i]!=null){scalers[i].enabled=true;canvases[i].scaleFactor=factors[i];}
        camera.targetTexture=old;RenderTexture.active=active;target.Release();Object.Destroy(target);Object.Destroy(image);yield return null;
    }
    [UnityTest] public IEnumerator MenusAndAllResolutionLayoutsHaveReachableActions() {
        var ui=Object.FindObjectOfType<CampaignUI>();Assert.IsNotNull(ui);
        int[,] sizes={{1280,720},{1920,1080},{1600,1000}};
        for(int r=0;r<3;r++){
            Screen.SetResolution(sizes[r,0],sizes[r,1],false);yield return Frames();
            foreach(string page in new[]{"home","operations","formation","growth","recruit","codex","base","repeat","contacts"}){
                Click("Nav_"+page);yield return Frames();Assert.AreEqual(page,ui.CurrentPage);
                foreach(var b in Object.FindObjectsOfType<Button>()){
                    var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);
                    Assert.GreaterOrEqual(corners[0].x,-2,b.name);Assert.LessOrEqual(corners[2].x,Screen.width+2,b.name);
                    Assert.GreaterOrEqual(corners[0].y,-2,b.name);Assert.LessOrEqual(corners[2].y,Screen.height+2,b.name);
                }
                yield return Capture(page+"-"+sizes[r,0],sizes[r,0],sizes[r,1]);
            }
        }
    }
    [UnityTest] public IEnumerator HomeCharacterViewHidesInterfaceAndRestoresActionsWithoutProgressMutation(){
        var ui=Object.FindObjectOfType<CampaignUI>();var runtime=CampaignRuntime.Instance;string before=JsonUtility.ToJson(runtime.Progress);
        Click("ViewCharacter");yield return Frames();Assert.IsNull(GameObject.Find("Nav_home"));Assert.IsNull(GameObject.Find("StartOperation"));Assert.IsNull(GameObject.Find("TutorialGoal"));Assert.IsNotNull(GameObject.Find("Portrait_"+runtime.Progress.formation[0]));
        for(int i=0;i<3;i++){int w=i==0?1280:i==1?1920:1600;yield return Capture("character-view-"+w,w,i==2?1000:w*9/16);}
        Click("ShowInterface");yield return Frames();Assert.IsNotNull(GameObject.Find("StartOperation"));foreach(string page in new[]{"home","operations","formation","growth","recruit","base","codex","repeat","contacts"})Assert.IsNotNull(GameObject.Find("Nav_"+page));
        Assert.AreEqual(before,JsonUtility.ToJson(runtime.Progress));Click("StartOperation");yield return Frames();Assert.AreEqual("formation",ui.CurrentPage);
    }
    [UnityTest] public IEnumerator HomeCharacterViewPreservesPendingRun(){
        var runtime=CampaignRuntime.Instance;Assert.IsTrue(runtime.Mutate((CampaignProgress p,out string e)=>CampaignRules.TryBeginRun(p,"campaign",0,CampaignRuntime.Now,out e)));yield return Frames();string before=JsonUtility.ToJson(runtime.Progress);Assert.IsNotNull(GameObject.Find("RecoverPending"));
        Click("ViewCharacter");yield return Frames();Assert.IsNull(GameObject.Find("RecoverPending"));Assert.IsNotNull(GameObject.Find("Portrait_0"));Click("ShowInterface");yield return Frames();Assert.IsNotNull(GameObject.Find("RecoverPending"));Assert.AreEqual(before,JsonUtility.ToJson(runtime.Progress));Assert.IsNotNull(runtime.Progress.pendingRun);
    }
    [UnityTest] public IEnumerator FullCoreLoopUsesRealBossVictoryAndPersistsRewardsGrowthAndRecruit() {
        var runtime=CampaignRuntime.Instance;Assert.AreEqual(0,runtime.Progress.supplies);
        Click("StartOperation");yield return Frames();Click("Loadout_0");yield return Frames();
        Assert.AreEqual(1,runtime.Progress.loadouts[0]);Click("Launch");yield return Frames();Click("CloseSupply");yield return Frames();
        Assert.AreEqual("Game",SceneManager.GetActiveScene().name);Assert.AreEqual(5,Object.FindObjectsOfType<SquadMemberController>().Length);
        var alpha=Object.FindObjectsOfType<SquadMemberController>().Single(m=>m.Id=="alpha");
        Assert.AreEqual(runtime.Roster.members[0].weapon.damage*1.15f,alpha.config.weapon.damage,.01f);
        Assert.AreEqual(0,alpha.SlotIndex);
        Object.FindObjectOfType<BossController>().ApplyWeakspotBonus(999999,Vector3.zero);
        yield return new WaitForSeconds(1.3f);GameObject.Find("Abort").GetComponent<Button>().onClick.Invoke();Assert.IsNull(GameObject.Find("AbortConfirmation"));yield return new WaitForSeconds(1.2f);yield return Frames();
        Assert.AreEqual("Result",SceneManager.GetActiveScene().name);Assert.AreEqual(150,runtime.Progress.supplies);Assert.IsTrue(runtime.Progress.cleared[0]);
        for(int captureIndex=0;captureIndex<3;captureIndex++){int w=captureIndex==0?1280:captureIndex==1?1920:1600;int h=captureIndex==2?1000:w*9/16;yield return Capture("result-"+w,w,h);}
        Assert.IsFalse(runtime.Complete(true,0)&&runtime.Progress.supplies!=150);
        Click("ReturnHome");yield return Frames();Object.FindObjectOfType<CampaignUI>().Navigate("growth");yield return Frames();
        Click("UpgradeMember");yield return Frames();Assert.AreEqual(100,runtime.Progress.supplies);Assert.AreEqual(2,runtime.Progress.levels[0]);
        Assert.IsTrue(runtime.Launch("campaign",1));yield return Frames();
        Object.FindObjectOfType<BossController>().ApplyWeakspotBonus(999999,Vector3.zero);yield return new WaitForSeconds(2.5f);yield return Frames();
        Assert.AreEqual(300,runtime.Progress.supplies);Assert.IsFalse(runtime.Progress.owned[5]);Assert.AreEqual(20,runtime.Progress.shards[5]);
        Click("ReturnHome");yield return Frames();
        Object.FindObjectOfType<CampaignUI>().Navigate("recruit");yield return Frames();Click("ShardMember_5");yield return Frames();Click("PromoteMember");yield return Frames();Assert.IsTrue(runtime.Progress.owned[5]);
        var loaded=CampaignSave.Load(runtime.SavePath,out var status);Assert.AreEqual(300,loaded.supplies);Assert.AreEqual(2,loaded.levels[0]);Assert.IsTrue(loaded.owned[5]);
        var formation=new[]{5,2,1,3,4};Assert.IsTrue(runtime.Mutate((CampaignProgress p,out string e)=>CampaignRules.TrySetFormation(p,formation,out e)));
        Assert.IsTrue(runtime.Launch("campaign",2));yield return Frames();
        var f=Object.FindObjectsOfType<SquadMemberController>().Single(m=>m.Id=="foxtrot");Assert.AreEqual(0,f.SlotIndex);Assert.IsTrue(f.IsSelected);
        Assert.IsFalse(Object.FindObjectsOfType<SquadMemberController>().Single(m=>m.Id=="charlie").GetComponent<SpriteRenderer>().flipX);
        Assert.IsFalse(Object.FindObjectsOfType<SquadMemberController>().Single(m=>m.Id=="bravo").GetComponent<SpriteRenderer>().flipX);
        Assert.AreEqual("광주",GameObject.Find("Col_ALPHA/NameText").GetComponent<Text>().text);
        yield return Capture("new-member-battle");
    }
    [UnityTest] public IEnumerator TrainingAllowsAllMembersEqualizesLevelsAndChargesOnlyConfirmedHits() {
        var r=CampaignRuntime.Instance;Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.cleared[0]=p.cleared[1]=true;p.owned[5]=true;e=null;return true;}));r.TrainingFormation=new[]{5,6,7,2,3};Assert.IsTrue(r.Launch("training",0));yield return Frames();
        var members=Object.FindObjectsOfType<SquadMemberController>();Assert.AreEqual(5,members.Length);Assert.IsTrue(members.Any(m=>m.Id=="hotel"));
        var medic=members.Single(m=>m.Id=="foxtrot");Assert.AreEqual(120,medic.MaxHp);
        Assert.AreEqual(0,BattleTactics.Instance.Energy);var boss=Object.FindObjectOfType<BossController>();var part=boss.GetComponentsInChildren<BossPartController>().First(p=>p.IsActive);
        var shot=new GameObject("EnergyPhysicsShot");shot.SetActive(false);shot.AddComponent<CircleCollider2D>().isTrigger=true;shot.AddComponent<Rigidbody2D>().gravityScale=0;
        var bullet=shot.AddComponent<Bullet>();bullet.Initialize(new BulletData{origin=part.transform.position,damage=1,ownerId="foxtrot"},boss);shot.SetActive(true);
        yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();yield return null;
        Assert.Greater(BattleTactics.Instance.Energy,0);Object.Destroy(shot);
        // 5 owners x 12 confirmed rounds guarantees the 100 cap without incidental auto-fire hits.
        for(int i=0;i<12;i++){foreach(var m in members)GameEvents.RaiseConfirmedCombatHit(m.Id);yield return new WaitForSeconds(.21f);}
        Assert.AreEqual(100,BattleTactics.Instance.Energy);
        medic.TakeDamage(30);float hurt=medic.Hp;
        Assert.IsTrue(BattleTactics.Instance.ActivateStage(0));Assert.Greater(medic.Hp,hurt);
        Assert.IsTrue(BattleTactics.Instance.ActivateStage(2));Assert.IsTrue(BattleTactics.Instance.ActivateStage(3));Assert.Greater(BattleTactics.Instance.FocusRemaining,0);
        BattleTactics.Instance.SetCover(true);Assert.IsTrue(BattleTactics.Instance.CoverHeld);
        Assert.IsTrue(r.Complete(true,5));Assert.AreEqual(0,r.Progress.supplies);Assert.AreEqual(0,r.Progress.parts);Assert.IsFalse(r.Progress.owned[6]);Assert.IsFalse(r.Progress.owned[7]);
        r.Home();yield return Frames();Assert.IsNull(BattleTactics.Instance);Assert.AreEqual(1,Time.timeScale);
    }
    [UnityTest] public IEnumerator TimedModesRecruitSupportAndBaseClaimRefreshesWithoutNavigating() {
        var r=CampaignRuntime.Instance;Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.cleared[0]=p.cleared[1]=p.cleared[2]=true;p.owned[5]=true;e=null;return true;}));
        Assert.IsTrue(r.Launch("defense",0));yield return Frames();
        Object.FindObjectOfType<BossController>().ApplyWeakspotBonus(999999,Vector3.zero);yield return new WaitForSeconds(1.4f);
        Assert.AreEqual(GameManager.GameState.Playing,GameManager.Instance.State,"Early boss death must not finish survival objective");
        typeof(CampaignBattleHUD).GetProperty("Elapsed").SetValue(Object.FindObjectOfType<CampaignBattleHUD>(),90f);
        yield return new WaitForSeconds(1.2f);yield return Frames();Assert.AreEqual("Result",SceneManager.GetActiveScene().name);
        Assert.AreEqual(60,r.Progress.supplies);Assert.IsFalse(r.Progress.owned[6]);Assert.AreEqual(20,r.Progress.shards[6]);
        r.Home();yield return Frames();Assert.IsTrue(r.Launch("parts",0));yield return Frames();
        var boss=Object.FindObjectOfType<BossController>();boss.ApplyWeakspotBonus(999999,Vector3.zero);Assert.IsTrue(boss.IsAlive);
        foreach(var part in boss.GetComponentsInChildren<BossPartController>().Where(p=>p.PartId!="CORE").Take(3))part.TakeDamage(99999);
        Assert.AreEqual(3,Object.FindObjectOfType<CampaignBattleHUD>().BrokenParts);
        typeof(CampaignBattleHUD).GetProperty("Elapsed").SetValue(Object.FindObjectOfType<CampaignBattleHUD>(),90f);
        yield return new WaitForSeconds(1.2f);yield return Frames();Assert.AreEqual(11,r.Progress.parts);Assert.IsFalse(r.Progress.owned[7]);Assert.AreEqual(20,r.Progress.shards[7]);
        r.Home("base");yield return Frames();
        Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.idleLastClaim=CampaignRuntime.Now-3600;return CampaignRules.TryStartDispatch(p,new[]{0,1},CampaignRuntime.Now,out e);}));
        yield return Frames();var dispatch=GameObject.Find("Dispatch").GetComponent<Button>();Assert.IsFalse(dispatch.interactable);
        // Advance only this fixture's deadline. No Changed event/navigation may refresh the UI.
        r.Progress.dispatch.endsAt=CampaignRuntime.Now-1;yield return Frames();Assert.AreSame(dispatch,GameObject.Find("Dispatch").GetComponent<Button>());Assert.IsTrue(dispatch.interactable);
        int balance=r.Progress.supplies;Click("Dispatch");yield return Frames();Assert.AreEqual(balance+50,r.Progress.supplies);
        Click("ClaimIdle");yield return Frames();Assert.GreaterOrEqual(r.Progress.supplies,balance+70);
        yield return Capture("base-unlocked");
    }
}
