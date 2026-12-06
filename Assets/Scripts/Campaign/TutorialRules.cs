using System;
using System.Collections.Generic;

public enum TutorialGoal { Formation, Loadout, Launch, AimHit, Cover, WinA, Growth, ShardInventory, Promotion, MeleeHit, Chain, Idle, RecruitFormation }
public sealed class TutorialDefinition {
    public readonly TutorialGoal goal; public readonly string title,speaker,dialogue,panel; public readonly bool battle;
    public TutorialDefinition(TutorialGoal g,string t,string s,string d,string p,bool b=false){goal=g;title=t;speaker=s;dialogue=d;panel=p;battle=b;}
}
public static class TutorialRules {
    public const int Version=1, BasicMask=(1<<7)-1;
    public static readonly TutorialDefinition[] Definitions={
        new TutorialDefinition(TutorialGoal.Formation,"분대 확인","alpha","출격 전에 우리 분대부터 확인해 주세요.","formation"),
        new TutorialDefinition(TutorialGoal.Loadout,"장비 설정 변경","bravo","보유 대원 한 명의 표준 / 정밀 설정을 바꾸고 저장해 주세요.","formation"),
        new TutorialDefinition(TutorialGoal.Launch,"A 작전 출격","delta","준비됐으면 A 작전으로 출격하죠.","formation"),
        new TutorialDefinition(TutorialGoal.AimHit,"직접 지정한 부위 명중","alpha","하단 대원 카드를 선택한 다음 전장에서 활성 부위를 드래그해 지정하세요. 그 부위에 실제로 명중하면 됩니다.","formation",true),
        new TutorialDefinition(TutorialGoal.Cover,"유효 엄폐 1초","charlie","엄폐 켜기를 눌러 보세요. 한 번 누르면 유지되고 다시 누르면 해제돼요. 방벽 뒤에서 피해를 줄이며 재장전은 계속됩니다.","formation",true),
        new TutorialDefinition(TutorialGoal.WinA,"A 작전 승리","echo","가슴 장갑을 부수면 코어가 드러납니다. 진입로를 지켜 주세요.","formation",true),
        new TutorialDefinition(TutorialGoal.Growth,"대원 레벨업","bravo","받은 보급으로 한 명을 성장시켜 보죠. 조각 승급과 보급품 레벨업은 별개예요.","growth"),
        new TutorialDefinition(TutorialGoal.ShardInventory,"확정 조각 확인","alpha","A 첫 승리로 받은 서울 조각20개를 모집·승급 화면에서 확인해 주세요.","recruit"),
        new TutorialDefinition(TutorialGoal.Promotion,"조각으로 별 승급","alpha","서울 조각을 사용해 별을 올려 주세요. 안내를 다시 봐도 조각은 중복 지급되지 않아요.","recruit"),
        new TutorialDefinition(TutorialGoal.MeleeHit,"근접 실제 타격","charlie","먼 곳까지 검이 닿지는 않아요. 가까워진 적을 기다려 실제로 한 번 타격해 보세요.","formation",true),
        new TutorialDefinition(TutorialGoal.Chain,"연계 3단계 완주","delta","지원, 파쇄, 집중 공격 순서로 이어 보죠. 자동 연계도 괜찮아요.","formation",true),
        new TutorialDefinition(TutorialGoal.Idle,"생산된 보급 수령","echo","우리가 비운 동안에도 보급은 쌓입니다. 생산된 보급을 수령해 주세요.","base"),
        new TutorialDefinition(TutorialGoal.RecruitFormation,"광주를 분대에 편성","foxtrot","조각을 모아 합류시킨 뒤 다음 출격에 함께하면 동료를 돌보겠습니다.","formation")};
    public static bool Done(CampaignProgress p,TutorialGoal g)=>p!=null&&(p.tutorialCompleted&(1<<(int)g))!=0;
    public static void Complete(CampaignProgress p,TutorialGoal g){p.tutorialCompleted|=1<<(int)g;}
    public static void InitializeNew(CampaignProgress p){p.tutorialVersion=Version;}
    public static void Normalize(CampaignProgress p){
        if(p.tutorialVersion==0){bool veteran=p.cleared!=null&&Array.Exists(p.cleared,x=>x)||p.levels!=null&&Array.Exists(p.levels,x=>x>1);p.tutorialSkipped=veteran;p.tutorialVersion=Version;}
        p.tutorialCompleted&=(1<<Definitions.Length)-1;p.tutorialDialogue&=(1<<(Definitions.Length+1))-1;
        if(p.cleared!=null&&p.cleared.Length>0&&p.cleared[0])Complete(p,TutorialGoal.WinA);
        if(p.levels!=null&&Array.Exists(p.levels,x=>x>=2))Complete(p,TutorialGoal.Growth);
    }
    public static void ObserveSavedChanges(CampaignProgress before,CampaignProgress after){
        if(before==null||after==null)return;
        for(int i=0;i<Math.Min(before.loadouts.Length,after.loadouts.Length);i++)if(before.loadouts[i]!=after.loadouts[i])Complete(after,TutorialGoal.Loadout);
        for(int i=0;i<after.levels.Length;i++)if(after.levels[i]>=2)Complete(after,TutorialGoal.Growth);
        if(after.cleared[0])Complete(after,TutorialGoal.WinA);
        if(after.stars!=null&&after.stars.Length>0&&after.stars[0]>=2)Complete(after,TutorialGoal.Promotion);
        if(after.supplies>before.supplies&&after.idleLastClaim>before.idleLastClaim&&before.cleared[0])Complete(after,TutorialGoal.Idle);
        if(after.owned.Length>5&&after.owned[5]&&Array.IndexOf(after.formation,5)>=0)Complete(after,TutorialGoal.RecruitFormation);
    }
    public static TutorialDefinition Next(CampaignProgress p,bool battle){
        if(p==null||p.tutorialSkipped)return null;
        foreach(var d in Definitions){if(Done(p,d.goal)||d.battle!=battle)continue;
            if((int)d.goal>=7&&!Done(p,TutorialGoal.WinA))continue;
            if(d.goal==TutorialGoal.Promotion&&!Done(p,TutorialGoal.ShardInventory))continue;
            if(d.goal==TutorialGoal.MeleeHit)continue; // shown only when the director observes an equipped melee member
            if(d.goal==TutorialGoal.RecruitFormation&&(p.owned.Length<=5||!p.owned[5]))continue;
            return d;}
        return null;
    }
}
public sealed class TutorialBattleEvidence {
    readonly Dictionary<string,string> targets=new Dictionary<string,string>();public float CoverSeconds{get;private set;}
    public void Assign(string owner,string part){if(!string.IsNullOrEmpty(owner)&&!string.IsNullOrEmpty(part))targets[owner]=part;}
    public bool Hit(string owner,string part)=>!string.IsNullOrEmpty(part)&&owner!=null&&targets.TryGetValue(owner,out var assigned)&&assigned==part;
    public bool Cover(float dt,bool held,bool livingMemberAndWall){if(held&&livingMemberAndWall&&dt>0&&!float.IsNaN(dt)&&!float.IsInfinity(dt))CoverSeconds+=dt;return CoverSeconds>=1;}
}



