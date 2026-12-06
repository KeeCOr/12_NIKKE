using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class ShardRulesTests {
    static CampaignProgress New() { return CampaignRules.Create(1800000000); }
    [Test] public void NewProgressHasThreeTicketsAndOneStarInitialMembers() {
        var p=New();Assert.AreEqual(3,p.tickets);Assert.AreEqual(1,p.shardVersion);
        for(int i=0;i<8;i++){Assert.AreEqual(i<5?1:0,p.stars[i]);Assert.AreEqual(0,p.shards[i]);Assert.AreEqual(1,p.legacyAbilityRankFloor[i]);}
    }
    [Test] public void LegacyMigrationPreservesOldAbilityAndAchievementOwnershipOnlyOnce() {
        var p=New();p.shardVersion=0;p.tickets=0;p.levels[0]=6;p.levels[1]=3;p.cleared[1]=true;p.defenseBest=90;p.partsBest=3;
        CampaignRules.Normalize(p);Assert.AreEqual(3,p.tickets);Assert.IsTrue(p.owned[5]);Assert.IsTrue(p.owned[6]);Assert.IsTrue(p.owned[7]);
        Assert.AreEqual(3,p.legacyAbilityRankFloor[0]);Assert.AreEqual(2,p.legacyAbilityRankFloor[1]);
        Assert.IsFalse(ShardRules.AwardMilestone(p,"campaign-a",0,20));
        p.tickets=1;CampaignRules.Normalize(p);Assert.AreEqual(1,p.tickets);Assert.AreEqual(0,p.shards[0]);
        p.levels[2]=10;CampaignRules.Normalize(p);Assert.AreEqual(1,p.legacyAbilityRankFloor[2]);
    }
    [Test] public void UnlockConsumesOnlyTargetCityShardsAndNeverAutoOwns() {
        var p=New();p.cleared[1]=true;p.defenseBest=90;p.partsBest=3;CampaignRules.Normalize(p);Assert.IsFalse(p.owned[5]);Assert.IsFalse(p.owned[6]);Assert.IsFalse(p.owned[7]);
        p.shards[0]=100;p.shards[5]=19;Assert.IsFalse(ShardRules.TryUnlock(p,5,out _));Assert.AreEqual(19,p.shards[5]);
        p.shards[5]=25;Assert.IsTrue(ShardRules.TryUnlock(p,5,out _));Assert.AreEqual(5,p.shards[5]);Assert.AreEqual(100,p.shards[0]);Assert.AreEqual(1,p.stars[5]);
        Assert.IsFalse(ShardRules.TryUnlock(p,5,out _));Assert.AreEqual(5,p.shards[5]);
    }
    [Test] public void PromotionUsesExactCostsStopsAtFiveAndRankFollowsStars() {
        var p=New();p.shards[0]=220;int[] costs={20,40,60,100};
        for(int star=1;star<5;star++){Assert.AreEqual(costs[star-1],ShardRules.PromotionCost(star));Assert.IsTrue(ShardRules.TryPromote(p,0,out _));}
        Assert.AreEqual(0,p.shards[0]);Assert.AreEqual(5,p.stars[0]);Assert.IsFalse(ShardRules.TryPromote(p,0,out _));
        Assert.AreEqual(1,ShardRules.AbilityRank(2,1));Assert.AreEqual(2,ShardRules.AbilityRank(3,1));Assert.AreEqual(3,ShardRules.AbilityRank(5,1));Assert.AreEqual(3,ShardRules.AbilityRank(1,3));
        p.shards[1]=19;Assert.IsFalse(ShardRules.TryPromote(p,1,out _));Assert.AreEqual(19,p.shards[1]);
        Assert.AreEqual(1.36f,ShardRules.StatGrowth(5,5),.0001f);
    }
    [Test] public void ReceiptPreparationDebitsTicketButCreditsOnlyExactResolutionOnce() {
        var p=New();var draw=new ShardDraw{id="draw-1",memberIndex=7,count=10};
        Assert.IsTrue(ShardRules.TryPrepareDraw(p,draw,out _));Assert.AreEqual(2,p.tickets);Assert.AreEqual(0,p.shards[7]);draw.count=20;
        Assert.IsFalse(ShardRules.TryPrepareDraw(p,new ShardDraw{id="other",memberIndex=0,count=5},out _));Assert.AreEqual(2,p.tickets);
        Assert.IsTrue(ShardRules.TryResolveDraw(p,out var receipt,out _));Assert.AreEqual(10,receipt.count);Assert.AreEqual(10,p.shards[7]);Assert.IsFalse(p.owned[7]);
        Assert.IsFalse(ShardRules.TryResolveDraw(p,out _,out _));Assert.IsFalse(ShardRules.TryPrepareDraw(p,new ShardDraw{id="draw-1",memberIndex=0,count=5},out _));Assert.AreEqual(2,p.tickets);
    }
    [Test] public void InvalidDrawOrEmptyTicketNeverDebitsOrCreatesReceipt() {
        var p=New();Assert.IsFalse(ShardRules.TryPrepareDraw(p,new ShardDraw{id="bad",memberIndex=16,count=10},out _));Assert.AreEqual(3,p.tickets);
        Assert.IsFalse(ShardRules.TryPrepareDraw(p,new ShardDraw{id="bad",memberIndex=1,count=6},out _));p.tickets=0;
        Assert.IsFalse(ShardRules.TryPrepareDraw(p,new ShardDraw{id="valid",memberIndex=1,count=5},out _));Assert.IsNull(p.pendingDraw);
    }
    [Test] public void MilestoneCreditsTargetOnceAndNewLevelDoesNotImproveAbilityFloor() {
        var p=New();Assert.IsTrue(ShardRules.AwardMilestone(p,"campaign-a",0,20));Assert.IsFalse(ShardRules.AwardMilestone(p,"campaign-a",1,20));Assert.AreEqual(20,p.shards[0]);Assert.AreEqual(0,p.shards[1]);
        p.levels[0]=10;CampaignRules.Normalize(p);Assert.AreEqual(1,p.legacyAbilityRankFloor[0]);
    }
    [Test] public void PendingReceiptRoundtripRecoversExactResultAndInlineNullStaysNull() {
        string path=Path.Combine(Path.GetTempPath(),"ShardTest_"+Guid.NewGuid().ToString("N")+".json");
        try {var p=New();Assert.IsTrue(ShardRules.TryPrepareDraw(p,new ShardDraw{id="persist",memberIndex=6,count=20},out _));Assert.IsTrue(CampaignSave.Save(path,p,out var error),error);
            p=CampaignSave.Load(path,out _);Assert.AreEqual(2,p.tickets);Assert.IsTrue(ShardRules.TryResolveDraw(p,out var receipt,out _));Assert.AreEqual("persist",receipt.id);Assert.AreEqual(20,p.shards[6]);
            Assert.IsTrue(CampaignSave.Save(path,p,out error),error);p=CampaignSave.Load(path,out _);Assert.IsNull(p.pendingDraw);Assert.IsFalse(ShardRules.TryResolveDraw(p,out _,out _));Assert.AreEqual(20,p.shards[6]);
            var clone=CampaignRules.Clone(New());CampaignRules.Normalize(clone);Assert.IsNull(clone.pendingDraw);Assert.IsNull(clone.lastDraw);
        } finally {File.Delete(path);File.Delete(path+".bak");}
    }
    [Test] public void CampaignMilestonesAwardTargetShardsAndTicketsWithoutOwningMembers() {
        var p=New();
        for(int stage=0;stage<3;stage++) {
            Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",stage,0,out _));
            Assert.IsTrue(CampaignRules.TrySettleRun(p,p.pendingRun.runId,true,0,0,out _,out _));
        }
        Assert.AreEqual(6,p.tickets);Assert.AreEqual(20,p.shards[0]);Assert.AreEqual(20,p.shards[5]);Assert.AreEqual(20,p.shards[1]);Assert.IsFalse(p.owned[5]);
        Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,0,out _));
        Assert.IsTrue(CampaignRules.TrySettleRun(p,p.pendingRun.runId,true,0,0,out _,out _));Assert.AreEqual(20,p.shards[0]);Assert.AreEqual(7,p.tickets);
        Assert.IsTrue(CampaignRules.TryBeginRun(p,"training",0,0,out _));
        Assert.IsTrue(CampaignRules.TrySettleRun(p,p.pendingRun.runId,true,100,0,out _,out _));Assert.AreEqual(7,p.tickets);
    }
    [Test] public void LegacyPendingRunKeepsSnapshotAbilitiesRatherThanLaterProgressLevels() {
        var p=New();Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,0,out _));p.pendingRun.levels[0]=6;p.pendingRun.levels[1]=3;
        p.pendingRun.stars=null;p.pendingRun.legacyAbilityRankFloor=null;p.shardVersion=0;
        CampaignRules.Normalize(p);Assert.AreEqual(3,p.pendingRun.legacyAbilityRankFloor[0]);Assert.AreEqual(2,p.pendingRun.legacyAbilityRankFloor[1]);Assert.AreEqual(1,p.pendingRun.stars[0]);
    }
    [Test] public void NormalizationDropsInvalidAndSettledReceiptsWithoutMintingResources() {
        var p=New();p.pendingDraw=new ShardDraw{id="bad",memberIndex=2,count=6};p.lastDraw=new ShardDraw();CampaignRules.Normalize(p);
        Assert.IsNull(p.pendingDraw);Assert.IsNull(p.lastDraw);Assert.AreEqual(3,p.tickets);
        p.pendingDraw=new ShardDraw{id="done",memberIndex=2,count=20};p.settledDrawIds=new[]{"done"};CampaignRules.Normalize(p);Assert.IsNull(p.pendingDraw);Assert.AreEqual(0,p.shards[2]);
    }
    [Test] public void RunFreezesStarAndAbilityFloorArrays() {
        var p=New();Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,0,out _));p.stars[0]=5;p.legacyAbilityRankFloor[0]=3;
        Assert.AreEqual(1,p.pendingRun.stars[0]);Assert.AreEqual(1,p.pendingRun.legacyAbilityRankFloor[0]);
    }
}


