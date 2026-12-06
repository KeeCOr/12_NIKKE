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
public class WorldSquadFlowTests {
 string dir;
 [UnitySetUp]public IEnumerator Setup(){if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);yield return null;dir="D:/CodexBuilds/tasks/world-flow-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(dir);CampaignRuntime.SavePathOverride=dir+"/save.json";SceneManager.LoadScene("Lobby");yield return Frames();CampaignRuntime.Instance.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;e=null;return true;});}
 [UnityTearDown]public IEnumerator Clean(){Time.timeScale=1;if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);yield return null;CampaignRuntime.SavePathOverride=null;if(Directory.Exists(dir))Directory.Delete(dir,true);}
 static IEnumerator Frames(){yield return null;yield return null;yield return null;}
 static void Click(string name){var b=GameObject.Find(name)?.GetComponent<Button>();Assert.NotNull(b,name);Assert.IsTrue(b.interactable,name);b.onClick.Invoke();}
 static void TextFits(){Canvas.ForceUpdateCanvases();foreach(var t in Object.FindObjectOfType<CampaignUI>().GetComponentsInChildren<Text>()){if(t.isActiveAndEnabled&&!string.IsNullOrEmpty(t.text))Assert.LessOrEqual(t.preferredHeight,t.rectTransform.rect.height+4,t.name+" / "+t.text);}}
 static IEnumerator Capture(string name,int w,int h){return (IEnumerator)typeof(CampaignFlowTests).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name,w,h});}
 [UnityTest]public IEnumerator OverseasListsContactUnlockAndMixedBattleUseRealAssets(){
  var r=CampaignRuntime.Instance;Assert.AreEqual(16,r.Roster.members.Length);
  for(int i=0;i<16;i++){Assert.NotNull(r.Roster.sprites[i]);Assert.NotNull(r.Roster.battleSprites[i]);Assert.AreEqual(CampaignRoster.Ids[i],r.Roster.members[i].id);if(i==12||i==14)Assert.Greater(r.Roster.battleSprites[i].rect.height/r.Roster.battleSprites[i].rect.width,.9f,"Ranged city transparency must not shrink its combat body");if(WorldSquadRules.SupportsMelee(i)){Assert.NotNull(r.Roster.meleeActive[i]);Assert.NotNull(r.Roster.meleeRecovery[i]);}}
  int[,] sizes={{1280,720},{1920,1080},{1600,1000}};
  foreach(string page in new[]{"recruit","codex","growth"}){Click("Nav_"+page);yield return Frames();Click("RosterOverseas");yield return Frames();TextFits();Assert.IsNull(GameObject.Find("TutorialDialogue"),"Skipped guidance must not cover the roster");for(int k=0;k<3;k++)yield return Capture("world-"+page+"-"+sizes[k,0],sizes[k,0],sizes[k,1]);}
  Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.cleared[0]=p.cleared[1]=true;p.worldWins=1;e=null;return true;}));Click("Nav_contacts");yield return Frames();Click("ClaimContact");yield return Frames();Assert.AreEqual(20,r.Progress.shards[8]);Assert.IsFalse(r.Progress.owned[8]);
  Click("Nav_recruit");yield return Frames();Click("RosterOverseas");yield return Frames();Click("PromoteMember");yield return Frames();Assert.IsTrue(r.Progress.owned[8]);Assert.AreEqual(0,r.Progress.shards[8]);
  Click("Nav_formation");yield return Frames();Click("Assign_8");yield return Frames();Assert.AreEqual(8,r.Progress.formation[0]);Click("Weapon_2");yield return Frames();Assert.AreEqual(1,r.Progress.weaponChoices[2]);
  Assert.IsTrue(r.Launch("campaign",0));yield return Frames();var squad=Object.FindObjectsOfType<SquadMemberController>();Assert.IsTrue(squad.Single(m=>m.Id=="city_tokyo").IsMelee);Assert.IsTrue(squad.Single(m=>m.Id=="charlie").IsMelee);
  Assert.IsFalse(squad.Single(m=>m.Id=="city_tokyo").GetComponent<SpriteRenderer>().flipX);
  for(int k=0;k<3;k++)yield return Capture("world-mixed-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  var saved=CampaignSave.Load(r.SavePath,out _);Assert.IsTrue(saved.owned[8]);Assert.AreEqual(1,saved.weaponChoices[2]);
 }
 [UnityTest]public IEnumerator UnownedTrainingSpearAndFiveMeleeSlotsUseOneActualContactPerSwing(){
  var r=CampaignRuntime.Instance;Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.cleared[0]=p.cleared[1]=true;e=null;return true;}));
  r.TrainingFormation=new[]{6,2,3,8,9};r.SelectedMode="training";Click("Nav_formation");yield return Frames();Click("Weapon_0");yield return Frames();Assert.AreEqual(1,r.TrainingWeaponChoices[6]);Assert.IsFalse(r.Progress.owned[6]);Assert.AreEqual(0,r.Progress.weaponChoices[6]);r.TrainingWeaponChoices[2]=r.TrainingWeaponChoices[3]=1;
  Assert.IsTrue(r.Launch("training",0));yield return Frames();var squad=Object.FindObjectsOfType<SquadMemberController>().OrderBy(m=>m.SlotIndex).ToArray();Assert.AreEqual(5,squad.Count(m=>m.IsMelee));foreach(var m in squad){m.enabled=false;if(m.IsMelee){m.Melee.CancelAndReturn();m.Melee.Tick(3,true);}}
  foreach(var wave in Object.FindObjectsOfType<WaveSystem>())wave.enabled=false;
  Time.timeScale=0;
  foreach(var m in squad){
   var enemy=new GameObject("MeleeContactFixture");enemy.transform.position=m.transform.position+new Vector3(.9f,.34f,0);enemy.AddComponent<BoxCollider2D>().size=new Vector2(.15f,.15f);enemy.AddComponent<BoxCollider2D>().size=new Vector2(.2f,.2f);
   var target=enemy.AddComponent<MinionController>();target.enabled=false;typeof(MinionController).GetField("_hp",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,10000f);Physics2D.SyncTransforms();int hits=0;Action<string> onHit=id=>{if(id==m.Id)hits++;};GameEvents.OnConfirmedCombatHit+=onHit;
   Vector3 home=m.transform.position;for(int k=0;k<200&&m.Melee.State!=MeleeAttackState.Active;k++)m.Melee.Tick(.01f,false);Assert.AreEqual(MeleeAttackState.Active,m.Melee.State);Assert.AreEqual(1,hits);yield return Frames();
   Assert.AreEqual(r.Roster.meleeActive[CampaignRoster.IndexOf(m.Id)],m.GetComponent<SpriteRenderer>().sprite);yield return Capture("melee-active-"+m.SlotIndex,1280,720);
   for(int k=0;k<100;k++)m.Melee.Tick(.01f,true);Assert.AreEqual(1,hits);Assert.AreEqual(home,m.transform.position);GameEvents.OnConfirmedCombatHit-=onHit;Object.Destroy(enemy);yield return Frames();
  }
  var owner=squad[1];var boss=Object.FindObjectOfType<BossController>();boss.enabled=false;var parts=boss.GetComponentsInChildren<BossPartController>().Where(p=>p.IsActive&&!p.IsDestroyed).Take(2).ToArray();foreach(var part in parts)part.transform.position=owner.transform.position+new Vector3(.9f,.34f,0);Physics2D.SyncTransforms();int bossHits=0;Action<string> counter=id=>{if(id==owner.Id)bossHits++;};GameEvents.OnConfirmedCombatHit+=counter;float hp=boss.Hp;
  for(int k=0;k<100&&owner.Melee.State!=MeleeAttackState.Recovery;k++)owner.Melee.Tick(.01f,false);Assert.Greater(hp,boss.Hp);Assert.AreEqual(1,bossHits,"Overlapping boss parts must not multiply one swing");GameEvents.OnConfirmedCombatHit-=counter;
  owner.Melee.CancelAndReturn();owner.Melee.Tick(1,true);Assert.IsFalse(r.Progress.owned[6]);Time.timeScale=1;
 }

 [UnityTest]public IEnumerator MeleeChargesToOriginalDistantBossHitsOnceAndReturnsToOriginalSlot(){
  var r=CampaignRuntime.Instance;Assert.IsTrue(r.Mutate((CampaignProgress p,out string e)=>{p.weaponChoices[2]=1;e=null;return true;}));Assert.IsTrue(r.Launch("campaign",0));yield return Frames();
  var squad=Object.FindObjectsOfType<SquadMemberController>();foreach(var m in squad){m.enabled=false;if(m.IsMelee){m.Melee.CancelAndReturn();m.Melee.Tick(3,true);}}foreach(var w in Object.FindObjectsOfType<WaveSystem>())w.enabled=false;var boss=Object.FindObjectOfType<BossController>();boss.enabled=false;Time.timeScale=0;
  var owner=squad.Single(m=>m.Id=="charlie");owner.Melee.CancelAndReturn();owner.Melee.Tick(3,true);Vector3 home=owner.Melee.HomePosition;Assert.AreEqual(home,owner.transform.position);
  int hits=0;Action<string> counter=id=>{if(id==owner.Id)hits++;};GameEvents.OnConfirmedCombatHit+=counter;float hp=boss.Hp;int[,] sizes={{1280,720},{1920,1080},{1600,1000}};
  for(int k=0;k<3;k++)yield return Capture("charge-home-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  for(int j=0;j<70;j++)owner.Melee.Tick(.01f,false);Assert.Greater(Vector3.Distance(home,owner.transform.position),3);yield return Frames();for(int k=0;k<3;k++)yield return Capture("charge-advance-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  for(int j=0;j<300&&owner.Melee.State!=MeleeAttackState.Active;j++)owner.Melee.Tick(.01f,false);Assert.AreEqual(MeleeAttackState.Active,owner.Melee.State);Assert.AreEqual(1,hits);Assert.Less(boss.Hp,hp);yield return Frames();for(int k=0;k<3;k++)yield return Capture("charge-hit-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  for(int j=0;j<500&&owner.Melee.State!=MeleeAttackState.Waiting;j++)owner.Melee.Tick(.01f,false);Assert.AreEqual(home,owner.transform.position);Assert.AreEqual(1,hits);yield return Frames();for(int k=0;k<3;k++)yield return Capture("charge-return-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  GameEvents.OnConfirmedCombatHit-=counter;Time.timeScale=1;
 }

}
