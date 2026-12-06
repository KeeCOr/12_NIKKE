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

public class ShardRecruitmentFlowTests {
    string dir;
    [UnitySetUp] public IEnumerator Setup(){
        if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);yield return null;
        dir="D:/CodexBuilds/tasks/shard-flow-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(dir);CampaignRuntime.SavePathOverride=Path.Combine(dir,"save.json");
        SceneManager.LoadScene("Lobby");yield return null;yield return null;yield return null;
        CampaignRuntime.Instance.Mutate((CampaignProgress p,out string e)=>{p.tutorialSkipped=true;p.tutorialOptInOffered=true;e=null;return true;});
    }
    [UnityTearDown] public IEnumerator Cleanup(){if(CampaignRuntime.Instance!=null)Object.Destroy(CampaignRuntime.Instance.gameObject);if(GameManager.Instance!=null)Object.Destroy(GameManager.Instance.gameObject);CampaignRuntime.SavePathOverride=null;Time.timeScale=1;yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);}
    void Click(string name){var b=GameObject.Find(name)?.GetComponent<Button>();Assert.NotNull(b,name);Assert.IsTrue(b.interactable,name);b.onClick.Invoke();}
    IEnumerator Frames(){yield return null;yield return null;yield return null;}
    [UnityTest] public IEnumerator FailedPrepareRetriesSameReceiptWithoutSpendingTwice(){
        var r=CampaignRuntime.Instance;
        Assert.IsTrue(r.Commit(CampaignRules.Clone(r.Progress)));
        ShardDraw expected;
        using(var locked=new FileStream(r.SavePath,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
            Assert.IsFalse(r.RecruitFragments());Assert.AreEqual(3,r.Progress.tickets);
            expected=(ShardDraw)typeof(CampaignRuntime).GetField("unsavedDraw",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(r);
            Assert.NotNull(expected);Assert.IsTrue(r.HasPendingRecruitment);
        }
        Assert.IsTrue(r.RecruitFragments());Assert.AreEqual(2,r.Progress.tickets);
        Assert.AreEqual(expected.id,r.Progress.lastDraw.id);Assert.AreEqual(expected.count,r.Progress.shards[expected.memberIndex]);
        yield return Frames();
    }
    [UnityTest] public IEnumerator FailedResolutionReloadsExactReceiptAndPromotionChangesBattleStats(){
        var r=CampaignRuntime.Instance;
        var p=CampaignRules.Clone(r.Progress);Assert.IsTrue(ShardRules.TryPrepareDraw(p,new ShardDraw{id="durable",memberIndex=0,count=20},out _));Assert.IsTrue(r.Commit(p));
        using(var locked=new FileStream(r.SavePath,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
            Assert.IsFalse(r.RecruitFragments());Assert.AreEqual(2,r.Progress.tickets);Assert.AreEqual(0,r.Progress.shards[0]);
        }
        Object.Destroy(r.gameObject);yield return null;SceneManager.LoadScene("Lobby");yield return Frames();r=CampaignRuntime.Instance;
        Assert.IsTrue(r.RecruitFragments());Assert.AreEqual("durable",r.Progress.lastDraw.id);Assert.AreEqual(2,r.Progress.tickets);Assert.AreEqual(20,r.Progress.shards[0]);
        Click("Nav_recruit");yield return Frames();Click("PromoteMember");yield return Frames();Assert.AreEqual(2,r.Progress.stars[0]);Assert.AreEqual(0,r.Progress.shards[0]);
        Assert.IsTrue(r.Launch("campaign",0));yield return Frames();
        var config=r.Roster.BuildConfig(0,r.Run,false);Assert.AreEqual(Mathf.RoundToInt(r.Roster.members[0].hp*1.04f),config.hp);Assert.AreEqual(r.Roster.members[0].weapon.damage*1.04f,config.weapon.damage,.001f);Object.Destroy(config);
        Assert.AreEqual(2,r.Run.stars[0]);
    }
    [UnityTest] public IEnumerator RecruitmentPanelGivesOnlyFragmentsAndPreservesExistingOwnership(){
        Click("Nav_recruit");yield return Frames();Click("RecruitOnce");yield return Frames();
        var r=CampaignRuntime.Instance;
        var fields=typeof(CampaignProgress);var tickets=fields.GetField("tickets");Assert.NotNull(tickets);Assert.AreEqual(2,(int)tickets.GetValue(r.Progress));
        var shards=(int[])fields.GetField("shards").GetValue(r.Progress);Assert.That(shards.Sum(),Is.EqualTo(5).Or.EqualTo(10).Or.EqualTo(20));
        Assert.AreEqual(5,r.Progress.owned.Count(x=>x),"A draw must not award a complete character");
        Assert.IsTrue(Object.FindObjectsOfType<Text>().Any(t=>t.text.Contains("조각")&&t.text.Contains("×")));
        var saved=CampaignSave.Load(r.SavePath,out _);Assert.AreEqual(2,(int)tickets.GetValue(saved));CollectionAssert.AreEqual(shards,(int[])fields.GetField("shards").GetValue(saved));
    }
}
