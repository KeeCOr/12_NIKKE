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
public class PersonalSkillFlowTests {
 string dir;
 [UnitySetUp]public IEnumerator Setup(){if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);yield return null;dir="D:/CodexBuilds/tasks/skill-flow-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(dir);CampaignRuntime.SavePathOverride=dir+"/save.json";SceneManager.LoadScene("Lobby");yield return Frames();CampaignRuntime.Instance.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;p.cleared[0]=p.cleared[1]=true;e=null;return true;});}
 [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);yield return null;CampaignRuntime.SavePathOverride=null;if(Directory.Exists(dir))Directory.Delete(dir,true);}
 static IEnumerator Frames(){yield return null;yield return null;yield return null;}
 static void Click(string name){var b=GameObject.Find(name)?.GetComponent<Button>();Assert.NotNull(b,name);Assert.IsTrue(b.interactable,name);b.onClick.Invoke();}
 static void Freeze(){foreach(var m in Object.FindObjectsOfType<SquadMemberController>())m.enabled=false;foreach(var w in Object.FindObjectsOfType<WaveSystem>())w.enabled=false;Object.FindObjectOfType<BossController>().enabled=false;}
 static void TextFits(){Canvas.ForceUpdateCanvases();foreach(var t in Object.FindObjectOfType<CombatAbilityHUD>().GetComponentsInChildren<Text>())if(t.isActiveAndEnabled&&!string.IsNullOrEmpty(t.text))Assert.LessOrEqual(t.preferredHeight,t.rectTransform.rect.height+3,t.name+" / "+t.text);}
 static IEnumerator Capture(string name,int w,int h)=> (IEnumerator)typeof(CampaignFlowTests).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name,w,h});
 [UnityTest]public IEnumerator CodexListsAllSixteenSkillSheetsAndBattleDetailsResume(){var r=CampaignRuntime.Instance;Click("Nav_codex");yield return Frames();for(int i=0;i<16;i++){if(i==8){Click("RosterOverseas");yield return Frames();}Click("ViewSkills_"+i);yield return Frames();foreach(var t in Object.FindObjectOfType<CampaignUI>().GetComponentsInChildren<Text>())if(t.isActiveAndEnabled)Assert.LessOrEqual(t.preferredHeight,t.rectTransform.rect.height+3,t.name+" / "+t.text);if(i==15)yield return Capture("skills-codex-longest",1280,720);Click("CloseSkillDetails");yield return Frames();}Assert.IsTrue(r.Launch("training",0));yield return Frames();Freeze();Click("PersonalInfo");yield return Frames();Assert.AreEqual(0,Time.timeScale);TextFits();Click("CloseSkillDetails");yield return Frames();Assert.AreEqual(1,Time.timeScale);}
 [UnityTest]public IEnumerator AllSixteenCitiesApplyTheirRealActiveAndUltimateEffects(){
  var r=CampaignRuntime.Instance;int[][] groups={new[]{0,1,2,3,4},new[]{5,6,7,8,9},new[]{10,11,12,13,14},new[]{15,0,1,2,3}};
  foreach(var group in groups){r.TrainingFormation=group;Assert.IsTrue(r.Launch("training",0));yield return Frames();Freeze();var c=CombatAbilities.Instance;Assert.NotNull(c);var boss=Object.FindObjectOfType<BossController>();typeof(BossController).GetProperty("MaxHp").SetValue(boss,1000000f);typeof(BossController).GetProperty("Hp").SetValue(boss,1000000f);
   for(int slot=0;slot<5;slot++){var m=c.Member(slot);foreach(var ally in Object.FindObjectsOfType<SquadMemberController>()){ally.Heal(ally.MaxHp);ally.TakeDamage(ally.MaxHp*.25f);}
    foreach(bool ultimate in new[]{false,true}){if(ultimate)c.Tick(50);var skill=CombatAbilityRules.Get(group[slot],ultimate);float before=boss.Hp;float allyHp=Object.FindObjectsOfType<SquadMemberController>().Sum(v=>v.Hp);Assert.IsTrue(c.Activate(slot,ultimate),skill.Name);Assert.IsFalse(c.Activate(slot,ultimate),"Cannot double-spend "+skill.Name);
     c.Tick(SkillSequence.Windup(ultimate)+.001f);switch(skill.Effect){case PersonalEffect.Strike:case PersonalEffect.Sweep:Assert.Less(boss.Hp,before,skill.Name);break;case PersonalEffect.Heal:Assert.Greater(Object.FindObjectsOfType<SquadMemberController>().Sum(v=>v.Hp),allyHp,skill.Name);break;case PersonalEffect.Rally:Assert.Greater(c.Damage(m.Id,null),1,skill.Name);break;case PersonalEffect.Guard:Assert.Less(c.Incoming,1,skill.Name);break;case PersonalEffect.Expose:Assert.IsTrue(boss.GetComponentsInChildren<BossPartController>().Any(p=>c.PartBonus(p.PartId)>1),skill.Name);break;}
    }
   }
   Assert.IsTrue(r.Complete(false,0));r.Home();yield return Frames();
  }
 }
 [UnityTest]public IEnumerator ThreeCardsPausePreserveOfferApplyOnceAndRetryResetsWithoutChangingSave(){
  var r=CampaignRuntime.Instance;Assert.IsTrue(r.Launch("training",0));yield return Frames();Freeze();var c=CombatAbilities.Instance;var hud=Object.FindObjectOfType<CombatAbilityHUD>();string saved=File.ReadAllText(r.SavePath);int[,] sizes={{1280,720},{1920,1080},{1600,1000}};
  for(int i=0;i<5;i++){Click("PersonalSlot_"+i);yield return Frames();TextFits();}Click("PersonalSlot_0");
  for(int k=0;k<3;k++)yield return Capture("skills-hud-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  Click("RogueSupply");yield return Frames();Assert.AreEqual(0,Time.timeScale);Assert.IsTrue(hud.OwnsPause);var offer=c.Rogue.Offer.ToArray();Assert.AreEqual(3,offer.Length);Assert.IsFalse(c.Activate(0,false));TextFits();
  for(int k=0;k<3;k++)yield return Capture("skills-choice-"+sizes[k,0],sizes[k,0],sizes[k,1]);
  Click("CloseSupply");yield return Frames();Assert.AreEqual(1,Time.timeScale);Click("RogueSupply");yield return Frames();CollectionAssert.AreEqual(offer,c.Rogue.Offer);int id=offer[0];Click("ChooseRogue_"+id);yield return Frames();Assert.AreEqual(1,c.Rogue.Picks);Assert.AreEqual(1,c.Rogue.Stack(id));Assert.AreEqual(1,Time.timeScale);Assert.IsFalse(c.Choose(id));
  c.Tick(70);yield return Frames();Click("PersonalUltimate");Assert.AreEqual(0,c.State(0).Charge);yield return Frames();Assert.Less(c.State(0).Charge,10);Assert.IsFalse(c.Activate(0,true));
  Assert.AreEqual(saved,File.ReadAllText(r.SavePath),"Skills and run upgrades must not write permanent progress");
  for(int i=1;i<4;i++){Click("RogueSupply");yield return Frames();Click("ChooseRogue_"+c.Rogue.Offer[0]);yield return Frames();}Assert.AreEqual(4,c.Rogue.Picks);Click("RogueSupply");yield return Frames();Assert.AreEqual(0,c.Rogue.Offer.Count);TextFits();Click("CloseSupply");yield return Frames();
  Assert.IsTrue(r.Complete(false,0));r.Home();yield return Frames();Assert.IsTrue(r.Launch("training",0));yield return Frames();Assert.AreEqual(0,CombatAbilities.Instance.Rogue.Picks);Assert.Less(CombatAbilities.Instance.State(0).Charge,2);Assert.AreEqual(1,CombatAbilities.Instance.Damage("alpha",null));
 }
 [UnityTest]public IEnumerator DeadEndedAndPausedSkillsCannotSpendAndGuardExpires(){var r=CampaignRuntime.Instance;r.TrainingFormation=new[]{6,0,1,2,3};Assert.IsTrue(r.Launch("training",0));yield return Frames();Freeze();var c=CombatAbilities.Instance;Assert.IsTrue(c.Activate(0,false));c.Tick(.181f);float hp=c.Member(1).Hp;c.Member(1).TakeDamage(10);Assert.That(hp-c.Member(1).Hp,Is.EqualTo(7.25f).Within(.01f));c.Tick(6);Assert.AreEqual(1,c.Incoming);c.Tick(50);Time.timeScale=0;float charge=c.State(0).Charge;Assert.IsFalse(c.Activate(0,true));Assert.AreEqual(charge,c.State(0).Charge);Time.timeScale=1;c.Member(0).TakeDamage(999999);Assert.IsFalse(c.Activate(0,true));GameEvents.RaiseGameEnded(false);Assert.IsFalse(c.Activate(1,false));Assert.AreEqual(1,c.Incoming);}
 [UnityTest]public IEnumerator SweepHitsEachLivingMinionOnceAndStrongerRallySurvivesActiveRefresh(){var r=CampaignRuntime.Instance;Assert.IsTrue(r.Launch("training",0));yield return Frames();Freeze();var c=CombatAbilities.Instance;var boss=Object.FindObjectOfType<BossController>();float hp=boss.Hp;var targets=new MinionController[2];var hpField=typeof(MinionController).GetField("_hp",BindingFlags.NonPublic|BindingFlags.Instance);for(int i=0;i<2;i++){var go=new GameObject("SkillMinionFixture");go.transform.position=Vector3.right*(i+4);go.AddComponent<BoxCollider2D>();go.AddComponent<BoxCollider2D>();targets[i]=go.AddComponent<MinionController>();targets[i].enabled=false;hpField.SetValue(targets[i],100000f);}float damage=CombatAbilityRules.WeaponDps(c.Member(1).config.weapon)*1.5f*1.1f;Assert.IsTrue(c.Activate(1,false));c.Tick(.181f);foreach(var t in targets)Assert.That((float)hpField.GetValue(t),Is.EqualTo(100000-damage).Within(.01f));Assert.AreEqual(hp,boss.Hp);foreach(var t in targets)Object.Destroy(t.gameObject);c.Tick(50);Assert.IsTrue(c.Activate(2,true));c.Tick(.421f);float buff=c.Damage("charlie",null);c.Tick(.81f);Assert.IsTrue(c.Activate(2,false));c.Tick(.181f);Assert.AreEqual(buff,c.Damage("charlie",null));c.Tick(11);Assert.AreEqual(1,c.Damage("charlie",null));yield return Frames();}
 [UnityTest]public IEnumerator SupplyAndAbortCanCloseInEitherOrderWithoutLeavingTimeFrozen(){var r=CampaignRuntime.Instance;Assert.IsTrue(r.Launch("training",0));yield return Frames();Freeze();var hud=Object.FindObjectOfType<CombatAbilityHUD>();for(int i=0;i<2;i++){Click("RogueSupply");yield return Frames();GameObject.Find("Abort").GetComponent<Button>().onClick.Invoke();yield return Frames();Assert.NotNull(GameObject.Find("AbortConfirmation"));if(i==0){hud.CloseSupply();yield return Frames();Assert.AreEqual(0,Time.timeScale);Click("Cancel");}else{Click("Cancel");yield return Frames();Assert.AreEqual(0,Time.timeScale);hud.CloseSupply();}yield return Frames();Assert.AreEqual(1,Time.timeScale);}}
}


