using System.Collections;
using System.IO;
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;
public class SkillPresentationTimingTests {
 string dir;
 [UnitySetUp]public IEnumerator Setup(){if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);yield return null;dir="D:/CodexBuilds/tasks/cast-test-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(dir);CampaignRuntime.SavePathOverride=dir+"/save.json";SceneManager.LoadScene("Lobby");yield return null;yield return null;yield return null;CampaignRuntime.Instance.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;p.cleared[0]=p.cleared[1]=true;e=null;return true;});Assert.IsTrue(CampaignRuntime.Instance.Launch("training",0));yield return null;yield return null;yield return null;foreach(var m in Object.FindObjectsOfType<SquadMemberController>())m.enabled=false;foreach(var w in Object.FindObjectsOfType<WaveSystem>())w.enabled=false;Object.FindObjectOfType<BossController>().enabled=false;}
 [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);yield return null;CampaignRuntime.SavePathOverride=null;if(Directory.Exists(dir))Directory.Delete(dir,true);}
 [UnityTest]public IEnumerator ActiveDamageWaitsForAnticipationAndOccursOnlyOnce(){var c=CombatAbilities.Instance;var b=Object.FindObjectOfType<BossController>();float hp=b.Hp;Assert.IsTrue(c.Activate(0,false));Assert.AreEqual(hp,b.Hp,"Damage must wait for preparation");c.Tick(.1f);Assert.AreEqual(hp,b.Hp);c.Tick(.09f);Assert.Less(b.Hp,hp);float hit=b.Hp;c.Tick(.3f);Assert.AreEqual(hit,b.Hp);yield break;}
 [UnityTest]public IEnumerator DeathAndEndCancelPendingCastAndPauseDoesNotAdvanceIt(){var c=CombatAbilities.Instance;var b=Object.FindObjectOfType<BossController>();float hp=b.Hp;c.Tick(50);Assert.IsTrue(c.Activate(0,true));var cue=c.CastFor(0);Assert.IsFalse(c.Activate(0,false));Time.timeScale=0;yield return null;yield return null;Assert.AreEqual(0,cue.Age);Assert.IsFalse(c.Activate(1,false));Time.timeScale=1;c.Member(0).TakeDamage(999999);c.Tick(.5f);Assert.IsTrue(cue.Cancelled);Assert.AreEqual(hp,b.Hp);Assert.IsTrue(c.Activate(1,false));var ending=c.CastFor(1);GameEvents.RaiseGameEnded(false);c.Tick(1);Assert.IsTrue(ending.Cancelled);Assert.AreEqual(hp,b.Hp);yield return null;yield return null;Assert.AreEqual(0,Object.FindObjectsOfType<CitySkillVisual>().Length);}
 [UnityTest]public IEnumerator TargetLostDuringWindupDoesNotApplyDamageOrLeaveEffect(){var c=CombatAbilities.Instance;var b=Object.FindObjectOfType<BossController>();float hp=b.Hp;Assert.IsTrue(c.Activate(0,false));var cue=c.CastFor(0);typeof(BossController).GetProperty("IsAlive").SetValue(b,false);c.Tick(.2f);Assert.AreEqual(hp,b.Hp);Assert.IsTrue(cue.Cancelled);yield return null;yield return null;Assert.AreEqual(0,Object.FindObjectsOfType<CitySkillVisual>().Length);}
 static IEnumerator Frames(){yield return null;yield return null;yield return null;}
 static IEnumerator Capture(string name,int w=1280,int h=720)=>(IEnumerator)typeof(CampaignFlowTests).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name,w,h});
 [UnityTest]public IEnumerator AllCityAnimationsRenderWithoutMovingRootsOrChangingAimBoundsAndCleanUp(){
  var r=CampaignRuntime.Instance;var groups=new[]{new[]{0,1,2,3,4},new[]{5,6,7,8,9},new[]{10,11,12,13,14},new[]{15,0,1,2,3}};
  foreach(var group in groups){Time.timeScale=1;r.Complete(false,0);r.Home();yield return Frames();r.TrainingFormation=group;for(int i=0;i<16;i++)r.TrainingWeaponChoices[i]=WorldSquadRules.SupportsMelee(i)?1:0;Assert.IsTrue(r.Launch("training",0));yield return Frames();
   foreach(var m in Object.FindObjectsOfType<SquadMemberController>()){m.enabled=false;if(m.IsMelee){m.Melee.CancelAndReturn();m.Melee.Tick(3,true);}}foreach(var w in Object.FindObjectsOfType<WaveSystem>())w.enabled=false;var b=Object.FindObjectOfType<BossController>();b.enabled=false;typeof(BossController).GetProperty("MaxHp").SetValue(b,1000000f);typeof(BossController).GetProperty("Hp").SetValue(b,1000000f);Object.FindObjectOfType<SkillPresentation>().GetComponent<AudioSource>().mute=true;Time.timeScale=0;yield return Frames();
   var c=CombatAbilities.Instance;
   for(int slot=0;slot<5;slot++){int id=group[slot];if(group[0]==15&&slot>0)break;var m=c.Member(slot);foreach(var ally in Object.FindObjectsOfType<SquadMemberController>()){ally.Heal(ally.MaxHp);ally.TakeDamage(ally.MaxHp*.2f);}Vector3 root=m.transform.position;var body=m.GetComponent<SpriteRenderer>();Bounds bounds=body.bounds;
    Time.timeScale=1;Assert.IsTrue(c.Activate(slot,false));Time.timeScale=0;c.Tick(.181f);yield return Frames();if(id==0||id==2||id==6||id==12)yield return Capture("cast-active-"+id);c.Tick(2);yield return Frames();c.Tick(50);
    Time.timeScale=1;Assert.IsTrue(c.Activate(slot,true));Time.timeScale=0;var cue=c.CastFor(slot);c.Tick(.25f);yield return Frames();Assert.IsNotNull(Object.FindObjectsOfType<CitySkillVisual>().Single(v=>v.Cue==cue));if(id==0||id==2||id==6||id==8)yield return Capture("cast-prep-"+id);
    c.Tick(.20f);yield return Frames();Assert.IsTrue(cue.Impacted);Assert.AreEqual(root,m.transform.position);Assert.That(Vector3.Distance(bounds.center,body.bounds.center),Is.LessThan(.001f));Assert.That(Vector3.Distance(bounds.size,body.bounds.size),Is.LessThan(.001f));
    yield return Capture("cast-impact-"+id);if(id==0||id==8||id==15){yield return Capture("cast-impact-"+id+"-1920",1920,1080);yield return Capture("cast-impact-"+id+"-1600",1600,1000);}
    foreach(var t in Object.FindObjectOfType<SkillPresentation>().GetComponentsInChildren<Text>())if(t.isActiveAndEnabled)Assert.LessOrEqual(t.preferredHeight,t.rectTransform.rect.height+3,t.text);
    c.Tick(2);yield return Frames();Assert.IsFalse(c.IsCasting(slot));Assert.AreEqual(0,Object.FindObjectsOfType<CitySkillVisual>().Length);
   }
  }
  Time.timeScale=1;
 }
}
