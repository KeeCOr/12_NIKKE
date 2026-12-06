using System;
using System.IO;
using NUnit.Framework;

public class CampaignProgressTests {
    const long Now = 1800000000;
    static CampaignProgress New() { return CampaignRules.Create(Now); }
    static CampaignReward Finish(CampaignProgress p,string mode,int stage,bool won,int score=0,long now=Now) {
        Assert.IsTrue(CampaignRules.TryBeginRun(p,mode,stage,now,out var e),e);
        var id=p.pendingRun.runId;
        Assert.IsTrue(CampaignRules.TrySettleRun(p,id,won,score,now,out var r,out e),e);
        return r;
    }
    [Test] public void NewProgress_HasFiveDistinctOwnedMembersAndNoCurrency() {
        var p=New(); Assert.AreEqual(0,p.supplies); Assert.AreEqual(0,p.parts);
        CollectionAssert.AreEqual(new[]{0,1,2,3,4},p.formation);
        Assert.AreEqual(16,p.levels.Length); Assert.AreEqual(16,p.weaponLevels.Length);
        for(int i=0;i<8;i++){Assert.AreEqual(1,p.levels[i]);Assert.AreEqual(i<5,p.owned[i]);}
        Assert.IsFalse(CampaignRules.IsStageUnlocked(p,1));
    }
    [Test] public void CampaignFirstAndRepeatRewards_AreExclusiveAndUnlockStages() {
        var p=New(); int[] first={150,200,250},repeat={40,55,70};
        for(int s=0;s<3;s++){Assert.AreEqual(first[s],Finish(p,"campaign",s,true).supplies);Assert.AreEqual(repeat[s],Finish(p,"campaign",s,true).supplies);}
        Assert.AreEqual(765,p.supplies);Assert.IsFalse(p.owned[5]);Assert.AreEqual(20,p.shards[5]);
    }
    [Test] public void DefeatAndDuplicateSettlement_CannotMintCurrency() {
        var p=New();Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,Now,out _));var id=p.pendingRun.runId;
        Assert.IsTrue(CampaignRules.TrySettleRun(p,id,false,0,Now,out var r,out _)); Assert.AreEqual(0,r.supplies);
        Assert.IsFalse(CampaignRules.TrySettleRun(p,id,true,0,Now,out _,out _));Assert.AreEqual(0,p.supplies);Assert.IsFalse(p.cleared[0]);
    }
    [Test] public void MemberUpgrade_ChargesCurrentLevelAndStopsAtTen() {
        var p=New();p.supplies=10000;
        for(int l=1;l<10;l++){int before=p.supplies;Assert.IsTrue(CampaignRules.TryUpgradeMember(p,0,out _));Assert.AreEqual(50*l,before-p.supplies);}
        int balance=p.supplies;Assert.IsFalse(CampaignRules.TryUpgradeMember(p,0,out _));Assert.AreEqual(balance,p.supplies);
        p.supplies=0;Assert.IsFalse(CampaignRules.TryUpgradeMember(p,1,out _));Assert.AreEqual(1,p.levels[1]);
    }
    [Test] public void FormationValidation_DoesNotPartiallyChangeFormation() {
        var p=New();Assert.IsFalse(CampaignRules.TrySetFormation(p,new[]{0,1,2,3,7},out _));
        Assert.IsFalse(CampaignRules.TrySetFormation(p,new[]{0,0,2,3,4},out _));CollectionAssert.AreEqual(new[]{0,1,2,3,4},p.formation);
        Assert.IsTrue(CampaignRules.TrySetFormation(p,new[]{4,3,2,1,0},out _));
    }
    [Test] public void Idle_CapsAtEightHoursAndRollbackNeverReissuesTime() {
        var p=New();Finish(p,"campaign",0,true);
        Assert.IsTrue(CampaignRules.TryClaimIdle(p,Now+12*3600,out var n,out _));Assert.AreEqual(160,n);
        Assert.IsFalse(CampaignRules.TryClaimIdle(p,Now+3600,out _,out _));
        Assert.IsFalse(CampaignRules.TryClaimIdle(p,Now+12*3600,out _,out _));
        Assert.IsTrue(CampaignRules.TryClaimIdle(p,Now+13*3600,out n,out _));Assert.AreEqual(20,n);
    }
    [Test] public void DispatchRequiresThirtyMinutesAndClaimsOnlyOnce() {
        var p=New();for(int i=0;i<3;i++)Finish(p,"campaign",i,true);
        Assert.IsTrue(CampaignRules.TryStartDispatch(p,new[]{0,1},Now,out _));
        Assert.IsFalse(CampaignRules.TryClaimDispatch(p,Now+1799,out _,out _));
        Assert.IsTrue(CampaignRules.TryClaimDispatch(p,Now+1800,out var n,out _));Assert.AreEqual(50,n);
        Assert.IsFalse(CampaignRules.TryClaimDispatch(p,Now+3600,out _,out _));
    }
    [Test] public void RepeatBonusIsThreeDailyAndRollbackDoesNotResetIt() {
        var p=New();Finish(p,"campaign",0,true);
        var a=Finish(p,"defense",0,true,90);var b=Finish(p,"defense",0,true,90);var c=Finish(p,"defense",0,true,90);var d=Finish(p,"defense",0,true,90);
        Assert.Greater(a.supplies,d.supplies);Assert.AreEqual(a.supplies,b.supplies);Assert.AreEqual(a.supplies,c.supplies);
        Assert.AreEqual(d.supplies,Finish(p,"defense",0,true,90,Now-86400).supplies);
        Assert.AreEqual(a.supplies,Finish(p,"defense",0,true,90,Now+86400).supplies);Assert.IsFalse(p.owned[6]);Assert.AreEqual(20,p.shards[6]);
    }
    [Test] public void PartsAchievementUnlocksRecruitAndTrainingChangesNoRecords() {
        var p=New();Finish(p,"campaign",0,true);Finish(p,"campaign",1,true);
        Assert.Greater(Finish(p,"parts",0,true,3).parts,0);Assert.IsFalse(p.owned[7]);Assert.AreEqual(20,p.shards[7]);
        int cash=p.supplies,parts=p.parts,best=p.partsBest;var reward=Finish(p,"training",0,true,99);
        Assert.AreEqual(0,reward.supplies);Assert.AreEqual(cash,p.supplies);Assert.AreEqual(parts,p.parts);Assert.AreEqual(best,p.partsBest);
    }
    [Test] public void WeaponAndResearchUseResourcesAndRespectCaps() {
        var p=New();p.supplies=100000;p.parts=100000;
        for(int i=1;i<10;i++)Assert.IsTrue(CampaignRules.TryUpgradeWeapon(p,0,out _));
        Assert.IsFalse(CampaignRules.TryUpgradeWeapon(p,0,out _));
        Assert.IsFalse(CampaignRules.TryResearch(p,out _));for(int i=0;i<3;i++)Finish(p,"campaign",i,true);
        for(int i=0;i<3;i++)Assert.IsTrue(CampaignRules.TryResearch(p,out _));Assert.IsFalse(CampaignRules.TryResearch(p,out _));
        Assert.Less(p.parts,100000);
    }
    [Test] public void CloneAndRunSnapshotsDoNotShareMutableArrays() {
        var p=New();var clone=CampaignRules.Clone(p);Assert.IsNull(clone.pendingRun);Assert.IsNull(clone.dispatch);clone.levels[0]=7;Assert.AreEqual(1,p.levels[0]);
        Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,Now,out _));p.levels[0]=9;Assert.AreEqual(1,p.pendingRun.levels[0]);
    }
    [Test] public void NormalizeRepairsMalformedArraysAndRejectsInvalidWalletValues() {
        var p=New();p.levels=new[]{-1,999};p.formation=new[]{7,7};p.supplies=-9;p.parts=-3;
        CampaignRules.Normalize(p);Assert.AreEqual(16,p.levels.Length);Assert.AreEqual(1,p.levels[0]);Assert.AreEqual(10,p.levels[1]);Assert.AreEqual(0,p.supplies);
        CollectionAssert.AreEqual(new[]{0,1,2,3,4},p.formation);
    }
    [Test] public void SaveRoundtripAndCorruptionRecoverPreviousGoodBackup() {
        string dir=Path.Combine(Path.GetTempPath(),"CampaignTests_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{string path=Path.Combine(dir,"save.json");var p=New();p.supplies=150;
            Assert.IsTrue(CampaignSave.Save(path,p,out var e),e);p.supplies=200;Assert.IsTrue(CampaignSave.Save(path,p,out e),e);
            Assert.AreEqual(200,CampaignSave.Load(path,out _).supplies);File.WriteAllText(path,"broken");
            var recovered=CampaignSave.Load(path,out var status);Assert.AreEqual(150,recovered.supplies);StringAssert.Contains("backup",status.ToLowerInvariant());
        }finally{Directory.Delete(dir,true);}
    }
    [Test] public void FailedWriteLeavesOriginalProgressAndPendingRunRecoverable() {
        string dir=Path.Combine(Path.GetTempPath(),"CampaignTests_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{string path=Path.Combine(dir,"save.json");var p=New();Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,Now,out _));Assert.IsTrue(CampaignSave.Save(path,p,out _));
            var clone=CampaignRules.Clone(p);CampaignRules.TrySettleRun(clone,clone.pendingRun.runId,true,0,Now,out _,out _);
            using(var locked=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.None))Assert.IsFalse(CampaignSave.Save(path,clone,out _));
            var loaded=CampaignSave.Load(path,out _);Assert.AreEqual(0,loaded.supplies);Assert.NotNull(loaded.pendingRun);Assert.AreEqual(0,p.supplies);
        }finally{Directory.Delete(dir,true);}
    }
    [Test] public void CorruptSaveWithoutBackupDoesNotSilentlyResetUserProgress() {
        string path=Path.Combine(Path.GetTempPath(),"CampaignTests_"+Guid.NewGuid().ToString("N")+".json");
        try{File.WriteAllText(path,"{}");Assert.IsNull(CampaignSave.Load(path,out var status));StringAssert.Contains("corrupt",status);Assert.AreEqual("{}",File.ReadAllText(path));}finally{File.Delete(path);}
    }
    [Test] public void CompletedPendingRunRoundtripCanSettleExactlyOnceAfterRestart() {
        string path=Path.Combine(Path.GetTempPath(),"CampaignTests_"+Guid.NewGuid().ToString("N")+".json");
        try{var p=New();Assert.IsTrue(CampaignRules.TryBeginRun(p,"campaign",0,Now,out _));var run=p.pendingRun;run.completed=true;run.won=true;run.score=1;
            Assert.IsTrue(CampaignSave.Save(path,p,out _));var loaded=CampaignSave.Load(path,out _);Assert.IsTrue(loaded.pendingRun.completed);
            Assert.IsTrue(CampaignRules.TrySettleRun(loaded,run.runId,loaded.pendingRun.won,loaded.pendingRun.score,Now,out _,out _));Assert.AreEqual(150,loaded.supplies);
            Assert.IsFalse(CampaignRules.TrySettleRun(loaded,run.runId,true,1,Now,out _,out _));
        }finally{File.Delete(path);File.Delete(path+".bak");}
    }
    [Test] public void TrainingFormationAcceptsUnownedMembersWithoutChangingCampaignFormation() {
        var p=New();Finish(p,"campaign",0,true);Finish(p,"campaign",1,true);int[] training={3,4,5,6,7};
        Assert.IsTrue(CampaignRules.ValidTrainingFormation(training));
        Assert.IsFalse(CampaignRules.ValidTrainingFormation(new[]{3,4,5,6,6}));
        Assert.IsFalse(CampaignRules.ValidTrainingFormation(new[]{3,4,5,6,16}));
        Assert.IsTrue(CampaignRules.TryBeginRun(p,"training",0,Now,out _));p.pendingRun.formation=training;
        CampaignRules.Normalize(p);Assert.NotNull(p.pendingRun);CollectionAssert.AreEqual(training,p.pendingRun.formation);
        CollectionAssert.AreEqual(new[]{0,1,2,3,4},p.formation);Assert.IsFalse(p.owned[7]);
        p.pendingRun.mode="campaign";CampaignRules.Normalize(p);Assert.IsNull(p.pendingRun);
    }
    [Test] public void TrainingFacilityRequiresBClearAndResearchIsFrozenAtRunStart() {
        var p=New();Assert.IsFalse(CampaignRules.IsModeUnlocked(p,"training"));
        Assert.IsFalse(CampaignRules.TryBeginRun(p,"training",0,Now,out _));
        Finish(p,"campaign",0,true);Assert.IsFalse(CampaignRules.IsModeUnlocked(p,"training"));
        Finish(p,"campaign",1,true);Assert.IsTrue(CampaignRules.IsModeUnlocked(p,"training"));
        p.researchLevel=2;Assert.IsTrue(CampaignRules.TryBeginRun(p,"training",0,Now,out _));
        Assert.AreEqual(2,p.pendingRun.researchLevel);p.researchLevel=3;Assert.AreEqual(2,p.pendingRun.researchLevel);
        p.pendingRun.researchLevel=99;CampaignRules.Normalize(p);Assert.AreEqual(3,p.pendingRun.researchLevel);
    }
}

