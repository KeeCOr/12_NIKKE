using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class CampaignProgress {
    public int schemaVersion=1,supplies,parts,researchLevel,defenseBest,partsBest;
    public int[] levels,weaponLevels,formation,loadouts,weaponChoices;
    public int worldVersion,worldWins,worldClaimed;
    public int tutorialVersion,tutorialCompleted,tutorialDialogue; public bool tutorialSkipped,tutorialOptInOffered;
    public int shardVersion,tickets; public int[] shards,stars,legacyAbilityRankFloor;
    public ShardDraw pendingDraw,lastDraw; public string[] settledDrawIds,shardMilestones;
    public bool[] cleared,owned;
    public CampaignRun pendingRun;
    public string[] settledRunIds=new string[0];
    public long idleLastClaim;
    public string dailyDate="";
    public int defenseBonusClaims,partsBonusClaims;
    public CampaignDispatch dispatch;
}
[Serializable] public class CampaignRun {
    public string runId,mode; public int stage; public bool completed,won; public int score,researchLevel;
    public int[] formation,levels,weaponLevels,loadouts,stars,legacyAbilityRankFloor,weaponChoices;
}
[Serializable] public class CampaignDispatch {
    public string id; public int[] members; public long endsAt; public bool claimed;
}
[Serializable] public class CampaignReward { public int supplies,parts,tickets; public int[] shards=new int[CampaignRules.MemberCount]; public bool firstClear; }

public static class CampaignRules {
    public const int MemberCount=16,MemberLevelCap=10,WeaponLevelCap=10,ResearchCap=3;
    public static CampaignProgress Create(long now) {
        var p=new CampaignProgress { idleLastClaim=Math.Max(0,now),levels=new int[CampaignRules.MemberCount],weaponLevels=new int[CampaignRules.MemberCount],formation=new[]{0,1,2,3,4},loadouts=new int[CampaignRules.MemberCount],cleared=new bool[3],owned=new bool[CampaignRules.MemberCount] };
        for(int i=0;i<MemberCount;i++){p.levels[i]=p.weaponLevels[i]=1;p.owned[i]=i<5;}ShardRules.InitializeNew(p);WorldSquadRules.Normalize(p);TutorialRules.InitializeNew(p);return p;
    }
    public static CampaignProgress Clone(CampaignProgress p) {
        var copy=JsonUtility.FromJson<CampaignProgress>(JsonUtility.ToJson(p));
        // Unity inline serialization materializes null nested objects. Clear invalid empty
        // run/dispatch instances before a cloned progress is exposed to UI or mutations.
        Normalize(copy); return copy;
    }
    static int Clamp(int n,int min,int max){return Math.Max(min,Math.Min(max,n));}
    static int[] Resize(int[] old,int count,int fallback,int min,int max){var a=new int[count];for(int i=0;i<count;i++)a[i]=Clamp(old!=null&&i<old.Length?old[i]:fallback,min,max);return a;}
    static bool[] Resize(bool[] old,int count){var a=new bool[count];if(old!=null)Array.Copy(old,a,Math.Min(old.Length,count));return a;}
    public static void Normalize(CampaignProgress p) {
        if(p==null)throw new ArgumentNullException("p");
        p.supplies=Math.Max(0,p.supplies);p.parts=Math.Max(0,p.parts);p.researchLevel=Clamp(p.researchLevel,0,3);
        p.levels=Resize(p.levels,MemberCount,1,1,10);p.weaponLevels=Resize(p.weaponLevels,MemberCount,1,1,10);p.loadouts=Resize(p.loadouts,MemberCount,0,0,1);
        p.owned=Resize(p.owned,MemberCount);p.cleared=Resize(p.cleared,3);
        if(p.cleared[2])p.cleared[1]=true;if(p.cleared[1])p.cleared[0]=true;
        p.defenseBest=Math.Max(0,p.defenseBest);p.partsBest=Math.Max(0,p.partsBest);
        ShardRules.Normalize(p);WorldSquadRules.Normalize(p);TutorialRules.Normalize(p);
        if(!ValidFormation(p,p.formation))p.formation=new[]{0,1,2,3,4};
        var ids=new HashSet<string>();if(p.settledRunIds!=null)foreach(var id in p.settledRunIds)if(!string.IsNullOrEmpty(id))ids.Add(id);p.settledRunIds=new List<string>(ids).ToArray();
        p.idleLastClaim=Math.Max(0,p.idleLastClaim);p.dailyDate=p.dailyDate??"";p.defenseBonusClaims=Clamp(p.defenseBonusClaims,0,3);p.partsBonusClaims=Clamp(p.partsBonusClaims,0,3);
        if(p.pendingRun!=null){var r=p.pendingRun;if(string.IsNullOrEmpty(r.runId)||!ValidMode(r.mode)||r.stage<0||r.stage>2||ids.Contains(r.runId)||(r.mode=="training"?!ValidTrainingFormation(r.formation):!ValidFormation(p,r.formation)))p.pendingRun=null;
            else{r.researchLevel=Clamp(r.researchLevel,0,3);r.levels=Resize(r.levels,MemberCount,1,1,10);r.weaponLevels=Resize(r.weaponLevels,MemberCount,1,1,10);r.loadouts=Resize(r.loadouts,MemberCount,0,0,1);}}
        if(p.dispatch!=null&&(string.IsNullOrEmpty(p.dispatch.id)||p.dispatch.members==null||p.dispatch.members.Length!=2||!Owned(p,p.dispatch.members[0])||!Owned(p,p.dispatch.members[1])||p.dispatch.members[0]==p.dispatch.members[1]||p.dispatch.endsAt<0))p.dispatch=null;
    }
    static bool Fail(string message,out string error){error=message;return false;}
    static bool Owned(CampaignProgress p,int i){return i>=0&&i<MemberCount&&p.owned[i];}
    static bool ValidFormation(CampaignProgress p,int[] a){if(a==null||a.Length!=5)return false;var seen=new HashSet<int>();foreach(int i in a)if(!Owned(p,i)||!seen.Add(i))return false;return true;}
    public static bool ValidTrainingFormation(int[] values){if(values==null||values.Length!=5)return false;var seen=new HashSet<int>();foreach(int index in values)if(index<0||index>=MemberCount||!seen.Add(index))return false;return true;}
    static bool ValidMode(string mode){return mode=="campaign"||mode=="defense"||mode=="parts"||mode=="training";}
    public static bool IsStageUnlocked(CampaignProgress p,int stage){return stage>=0&&stage<3&&(stage==0||p.cleared[stage-1]);}
    public static int UpgradeCost(int level){return 50*Clamp(level,1,10);}
    public static int WeaponSupplyCost(int level){return 40*Clamp(level,1,10);}
    public static int WeaponPartsCost(int level){return 5*Clamp(level,1,10);}
    public static int ResearchSupplyCost(int level){return 100*(Clamp(level,0,2)+1);}
    public static int ResearchPartsCost(int level){return 20*(Clamp(level,0,2)+1);}
    public static bool TrySetFormation(CampaignProgress p,int[] values,out string error){if(!ValidFormation(p,values))return Fail("Select five distinct owned members.",out error);p.formation=(int[])values.Clone();error=null;return true;}
    public static bool TrySetLoadout(CampaignProgress p,int member,int value,out string error){if(!Owned(p,member)||value<0||value>1)return Fail("Invalid member or loadout.",out error);p.loadouts[member]=value;error=null;return true;}
    public static bool TryUpgradeMember(CampaignProgress p,int index,out string error){if(!Owned(p,index)||p.levels[index]>=10)return Fail("Member unavailable or maximum level.",out error);int cost=UpgradeCost(p.levels[index]);if(p.supplies<cost)return Fail("Insufficient supplies.",out error);p.supplies-=cost;p.levels[index]++;error=null;return true;}
    public static bool TryUpgradeWeapon(CampaignProgress p,int index,out string error){if(!Owned(p,index)||p.weaponLevels[index]>=10)return Fail("Weapon unavailable or maximum level.",out error);int s=WeaponSupplyCost(p.weaponLevels[index]),b=WeaponPartsCost(p.weaponLevels[index]);if(p.supplies<s||p.parts<b)return Fail("Insufficient supplies or parts.",out error);p.supplies-=s;p.parts-=b;p.weaponLevels[index]++;error=null;return true;}
    public static bool TryResearch(CampaignProgress p,out string error){if(!p.cleared[2]||p.researchLevel>=3)return Fail("Clear C to research; maximum research level is 3.",out error);int s=ResearchSupplyCost(p.researchLevel),b=ResearchPartsCost(p.researchLevel);if(p.supplies<s||p.parts<b)return Fail("Insufficient supplies or parts.",out error);p.supplies-=s;p.parts-=b;p.researchLevel++;error=null;return true;}
    public static bool TryRecruit(CampaignProgress p,int index,out string error){return ShardRules.TryUnlock(p,index,out error);}
    public static bool TryBeginRun(CampaignProgress p,string mode,int stage,long now,out string error){
        if(p.pendingRun!=null)return Fail("Resolve the pending run first.",out error);
        if(!ValidMode(mode)||stage<0||stage>2||!ValidFormation(p,p.formation))return Fail("Invalid run configuration.",out error);
        if(mode=="campaign"&&!IsStageUnlocked(p,stage)||mode=="defense"&&!p.cleared[0]||mode=="parts"&&!p.cleared[1]||mode=="training"&&!p.cleared[1])return Fail("Operation locked.",out error);
        p.pendingRun=new CampaignRun {runId=Guid.NewGuid().ToString("N"),mode=mode,stage=stage,researchLevel=p.researchLevel,formation=(int[])p.formation.Clone(),levels=(int[])p.levels.Clone(),weaponLevels=(int[])p.weaponLevels.Clone(),loadouts=(int[])p.loadouts.Clone(),stars=(int[])p.stars.Clone(),legacyAbilityRankFloor=(int[])p.legacyAbilityRankFloor.Clone(),weaponChoices=(int[])p.weaponChoices.Clone()};error=null;return true;
    }
    static int Add(int balance,int amount){return (int)Math.Min(int.MaxValue,(long)balance+Math.Max(0,amount));}
    static string Day(long now){return DateTimeOffset.FromUnixTimeSeconds(Math.Max(0,Math.Min(now,253402214400L))).LocalDateTime.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);}
    static void AdvanceDay(CampaignProgress p,long now){string day=Day(now);if(string.CompareOrdinal(day,p.dailyDate)>0){p.dailyDate=day;p.defenseBonusClaims=p.partsBonusClaims=0;}}
    public static bool TrySettleRun(CampaignProgress p,string runId,bool won,int score,long now,out CampaignReward reward,out string error){
        reward=new CampaignReward();var run=p.pendingRun;
        if(run==null||run.runId!=runId||Array.IndexOf(p.settledRunIds,runId)>=0)return Fail("Run is missing or already settled.",out error);
        score=Math.Max(0,score);
        if(won&&run.mode=="campaign") {reward.firstClear=!p.cleared[run.stage];reward.supplies=reward.firstClear?new[]{150,200,250}[run.stage]:new[]{40,55,70}[run.stage];p.cleared[run.stage]=true;if(run.stage==0&&reward.firstClear)p.idleLastClaim=Math.Max(p.idleLastClaim,now);reward.tickets=1;AwardRunMilestone(p,reward,new[]{"campaign-a","campaign-b","campaign-c"}[run.stage],new[]{0,5,1}[run.stage]);}
        else if(won&&run.mode=="defense"&&score>=90){AdvanceDay(p,now);reward.supplies=30+(p.defenseBonusClaims<3?30:0);p.defenseBonusClaims=Math.Min(3,p.defenseBonusClaims+1);p.defenseBest=Math.Max(p.defenseBest,score);reward.tickets=1;AwardRunMilestone(p,reward,"defense-90",6);}
        else if(won&&run.mode=="parts"){AdvanceDay(p,now);reward.parts=(int)Math.Min(20L,(long)score*2)+(p.partsBonusClaims<3?5:0);p.partsBonusClaims=Math.Min(3,p.partsBonusClaims+1);p.partsBest=Math.Max(p.partsBest,score);reward.tickets=1;if(score>=3)AwardRunMilestone(p,reward,"parts-3",7);}
        if(won&&run.mode=="campaign")p.worldWins=Add(p.worldWins,1);
        p.tickets=Add(p.tickets,reward.tickets);p.supplies=Add(p.supplies,reward.supplies);p.parts=Add(p.parts,reward.parts);var ids=new List<string>(p.settledRunIds){runId};p.settledRunIds=ids.ToArray();p.pendingRun=null;error=null;return true;
    }
    static void AwardRunMilestone(CampaignProgress p,CampaignReward reward,string id,int member){if(ShardRules.AwardMilestone(p,id,member,20))reward.shards[member]=20;}
    public static bool IsModeUnlocked(CampaignProgress p,string mode){return mode=="campaign"||mode=="training"&&p.cleared[1]||mode=="defense"&&p.cleared[0]||mode=="parts"&&p.cleared[1];}
    public static int IdleAmount(CampaignProgress p,long now){if(!p.cleared[0]||now<=p.idleLastClaim)return 0;return (int)(Math.Min(28800L,now-p.idleLastClaim)/180);}
    public static bool TryClaimIdle(CampaignProgress p,long now,out int amount,out string error){amount=0;if(!p.cleared[0])return Fail("Supply depot locked.",out error);if(now<=p.idleLastClaim)return Fail("No production available.",out error);long elapsed=now-p.idleLastClaim;amount=(int)(Math.Min(28800,elapsed)/180);if(amount<=0)return Fail("Production requires three minutes.",out error);p.supplies=Add(p.supplies,amount);p.idleLastClaim=elapsed>=28800?now:now-elapsed%180;error=null;return true;}
    public static bool TryStartDispatch(CampaignProgress p,int[] members,long now,out string error){if(!p.cleared[2])return Fail("Clear C to dispatch.",out error);if(p.dispatch!=null&&!p.dispatch.claimed)return Fail("Dispatch already active.",out error);if(members==null||members.Length!=2||members[0]==members[1]||!Owned(p,members[0])||!Owned(p,members[1]))return Fail("Select two distinct owned members.",out error);p.dispatch=new CampaignDispatch{id=Guid.NewGuid().ToString("N"),members=(int[])members.Clone(),endsAt=Math.Max(0,now)+1800};error=null;return true;}
    public static bool TryClaimDispatch(CampaignProgress p,long now,out int amount,out string error){amount=0;if(p.dispatch==null||p.dispatch.claimed||now<p.dispatch.endsAt)return Fail("Dispatch unavailable or unfinished.",out error);amount=50;p.supplies=Add(p.supplies,amount);p.dispatch.claimed=true;error=null;return true;}
}


