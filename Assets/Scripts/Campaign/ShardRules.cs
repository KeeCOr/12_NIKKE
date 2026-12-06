using System;
using System.Collections.Generic;

[Serializable] public class ShardDraw { public string id; public int memberIndex,count; }
public static class ShardRules {
    public const int Version=1;
    static int Clamp(int value,int min,int max) { return Math.Max(min,Math.Min(max,value)); }
    static int[] Values(int[] source,int fallback,int max) {var a=new int[CampaignRules.MemberCount];for(int i=0;i<CampaignRules.MemberCount;i++)a[i]=Clamp(source!=null&&i<source.Length?source[i]:fallback,0,max);return a;}
    static string[] Ids(string[] source) {var ids=new List<string>();if(source!=null)foreach(string id in source)if(!string.IsNullOrWhiteSpace(id)&&!ids.Contains(id))ids.Add(id);return ids.ToArray();}
    static int Add(int balance,int amount) {return (int)Math.Min(int.MaxValue,(long)balance+Math.Max(0,amount));}
    static bool Fail(string message,out string error) {error=message;return false;}
    static bool Member(int index) {return index>=0&&index<CampaignRules.MemberCount;}
    static bool Valid(ShardDraw draw) {return draw!=null&&!string.IsNullOrWhiteSpace(draw.id)&&Member(draw.memberIndex)&&(draw.count==5||draw.count==10||draw.count==20);}
    static ShardDraw Copy(ShardDraw draw) {return new ShardDraw{id=draw.id,memberIndex=draw.memberIndex,count=draw.count};}
    public static void InitializeNew(CampaignProgress p) {
        p.shardVersion=Version;p.tickets=3;p.shards=new int[CampaignRules.MemberCount];p.stars=new int[CampaignRules.MemberCount];p.legacyAbilityRankFloor=new int[CampaignRules.MemberCount];
        for(int i=0;i<CampaignRules.MemberCount;i++){p.stars[i]=p.owned[i]?1:0;p.legacyAbilityRankFloor[i]=1;}
        p.pendingDraw=p.lastDraw=null;p.settledDrawIds=new string[0];p.shardMilestones=new string[0];
    }
    public static void Normalize(CampaignProgress p) {
        bool legacy=p.shardVersion<Version;
        p.shards=Values(p.shards,0,int.MaxValue);p.stars=Values(p.stars,0,5);p.legacyAbilityRankFloor=Values(p.legacyAbilityRankFloor,1,3);
        p.settledDrawIds=Ids(p.settledDrawIds);p.shardMilestones=Ids(p.shardMilestones);p.tickets=Math.Max(0,p.tickets);
        if(legacy) {
            for(int i=0;i<5;i++)p.owned[i]=true;
            if(p.cleared[1])p.owned[5]=true;if(p.defenseBest>=90)p.owned[6]=true;if(p.partsBest>=3)p.owned[7]=true;
            for(int i=0;i<CampaignRules.MemberCount;i++){p.stars[i]=p.owned[i]?Math.Max(1,p.stars[i]):0;p.legacyAbilityRankFloor[i]=p.levels[i]>=6?3:p.levels[i]>=3?2:1;}
            var claimed=new List<string>(p.shardMilestones);
            if(p.cleared[0])claimed.Add("campaign-a");if(p.cleared[1])claimed.Add("campaign-b");if(p.cleared[2])claimed.Add("campaign-c");if(p.defenseBest>=90)claimed.Add("defense-90");if(p.partsBest>=3)claimed.Add("parts-3");
            p.shardMilestones=Ids(claimed.ToArray());p.tickets=Add(p.tickets,3);p.shardVersion=Version;
        }
        for(int i=0;i<CampaignRules.MemberCount;i++){p.stars[i]=p.owned[i]?Math.Max(1,p.stars[i]):0;p.legacyAbilityRankFloor[i]=Math.Max(1,p.legacyAbilityRankFloor[i]);}
        if(!Valid(p.pendingDraw)||Array.IndexOf(p.settledDrawIds,p.pendingDraw.id)>=0)p.pendingDraw=null;
        if(!Valid(p.lastDraw))p.lastDraw=null;
        if(p.pendingRun!=null) {
            var run=p.pendingRun;bool missingStars=run.stars==null||run.stars.Length<8;bool missingFloor=run.legacyAbilityRankFloor==null||run.legacyAbilityRankFloor.Length<8;
            run.stars=Values(run.stars,1,5);run.legacyAbilityRankFloor=Values(run.legacyAbilityRankFloor,1,3);
            for(int i=0;i<CampaignRules.MemberCount;i++){if(missingStars)run.stars[i]=Math.Max(1,p.stars[i]);if(missingFloor)run.legacyAbilityRankFloor[i]=legacy&&run.levels!=null&&i<run.levels.Length?(run.levels[i]>=6?3:run.levels[i]>=3?2:1):p.legacyAbilityRankFloor[i];run.stars[i]=Math.Max(1,run.stars[i]);run.legacyAbilityRankFloor[i]=Math.Max(1,run.legacyAbilityRankFloor[i]);}
        }
    }
    public static int PromotionCost(int star) {return star>=1&&star<5?new[]{20,40,60,100}[star-1]:0;}
    public static int AbilityRank(int star,int floor) {return Math.Max(Clamp(floor,1,3),star>=5?3:star>=3?2:1);}
    public static float StatGrowth(int level,int star) {return 1+.05f*(Clamp(level,1,10)-1)+.04f*(Clamp(star,1,5)-1);}
    public static bool TryPrepareDraw(CampaignProgress p,ShardDraw draw,out string error) {
        if(!Valid(draw))return Fail("Invalid recruitment receipt.",out error);
        if(p.pendingDraw!=null)return Fail("Resolve the pending recruitment first.",out error);
        if(Array.IndexOf(p.settledDrawIds,draw.id)>=0)return Fail("Recruitment already settled.",out error);
        if(p.tickets<1)return Fail("Insufficient recruitment tickets.",out error);
        p.tickets--;p.pendingDraw=Copy(draw);error=null;return true;
    }
    public static bool TryResolveDraw(CampaignProgress p,out ShardDraw result,out string error) {
        result=null;var draw=p.pendingDraw;
        if(!Valid(draw)||Array.IndexOf(p.settledDrawIds,draw.id)>=0)return Fail("Recruitment missing or already settled.",out error);
        p.shards[draw.memberIndex]=Add(p.shards[draw.memberIndex],draw.count);var ids=new List<string>(p.settledDrawIds){draw.id};p.settledDrawIds=ids.ToArray();p.lastDraw=Copy(draw);result=Copy(draw);p.pendingDraw=null;error=null;return true;
    }
    public static bool TryUnlock(CampaignProgress p,int index,out string error) {
        if(!Member(index)||p.owned[index])return Fail("Member unavailable or already recruited.",out error);
        if(p.shards[index]<20)return Fail("Requires 20 matching city shards.",out error);
        p.shards[index]-=20;p.owned[index]=true;p.stars[index]=1;error=null;return true;
    }
    public static bool TryPromote(CampaignProgress p,int index,out string error) {
        if(!Member(index)||!p.owned[index]||p.stars[index]>=5)return Fail("Member unavailable or maximum stars.",out error);
        int cost=PromotionCost(p.stars[index]);if(cost<=0||p.shards[index]<cost)return Fail("Insufficient matching city shards.",out error);
        p.shards[index]-=cost;p.stars[index]++;error=null;return true;
    }
    public static bool AwardMilestone(CampaignProgress p,string id,int index,int count) {
        if(string.IsNullOrWhiteSpace(id)||!Member(index)||count<=0||Array.IndexOf(p.shardMilestones,id)>=0)return false;
        p.shards[index]=Add(p.shards[index],count);var ids=new List<string>(p.shardMilestones){id};p.shardMilestones=ids.ToArray();return true;
    }
}
