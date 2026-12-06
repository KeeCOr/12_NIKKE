using UnityEngine;

[CreateAssetMenu(menuName = "SquadVsMonster/Campaign Roster")]
public class CampaignRoster : ScriptableObject {
    public SquadMemberConfigSO[] members;
    public Sprite[] sprites;
    public Sprite[] battleSprites,meleeReady,meleeActive,meleeRecovery;
    public Sprite battlefield;
    public static readonly string[] Ids = { "alpha","bravo","charlie","delta","echo","foxtrot","golf","hotel","city_tokyo","city_paris","city_london","city_newyork","city_singapore","city_cairo","city_rio","city_istanbul" };
    public static readonly string[] Names = { "서울","부산","대구","인천","대전","광주","울산","제주","도쿄","파리","런던","뉴욕","싱가포르","카이로","리우","이스탄불" };
    public static readonly string[] Roles = { "코어 저격", "지속 사격", "근접 제압", "군집 폭격", "부위 표식", "전투 의무", "방벽 공병", "정찰 표식","기동 절단","정밀 관통","엄폐 보수","군집 강타","지속 회복","장갑 파쇄","위협 관측","전열 연결" };
    public static readonly string[] Unlocks = { "초기 합류","초기 합류","초기 합류","초기 합류","초기 합류","광주 조각20 · B 보상","울산 조각20 · 방어90초","제주 조각20 · 부위3개","도쿄 조각20 · 연락1","파리 조각20 · 연락2","런던 조각20 · 연락3","뉴욕 조각20 · 연락4","싱가포르 조각20 · 연락5","카이로 조각20 · 연락6","리우 조각20 · 연락7","이스탄불 조각20 · 연락8" };
    public static readonly string[] Records = { "침착한 저격수. 코어가 열릴 순간을 기다린다.","철수로를 지키던 사수. 끊임없는 탄막으로 시간을 번다.","전열의 돌파수. 가장 가까운 위협부터 제거한다.","화력 지원 담당. 밀려오는 군집을 한 번에 끊는다.","적의 장갑 구조를 읽는 관측수. 약한 부위를 드러낸다.","진입로 구호소의 의무병. 끝까지 살아 돌아오는 것이 목표다.","붕괴한 도시의 공병. 엄폐물을 동료처럼 보살핀다.","외곽 정찰대의 관측수. 거인의 움직임을 표식에 기록한다.","교통망의 경로를 기억하는 연락 장교. 먼저 길을 연다.","균열과 하중을 읽는 보강 설계사. 정확한 접촉을 노린다.","안개 속 철수로를 지키는 방벽 보수사.","무너진 도심에 구조 통로를 여는 중장 돌파수.","남은 자원을 계산하며 대피 경로를 돌보는 의무사.","지하 시설의 지지선을 기록하는 탐사 대원.","고저차가 큰 철수로에서 가장 빠른 위협을 찾는 정찰수.","떨어진 분대 사이를 오가며 신호와 장비를 잇는 연락수." };
    public static readonly string[] Stages = { "A · 진입로 방어", "B · 물결 공세", "C · 거인 저지" };
    public static int IndexOf(string id) => System.Array.IndexOf(Ids, id);
    public static int RunAbilityRank(CampaignRun run,int index,bool training) {
        if(training)return 2;
        if(run.stars!=null && run.stars.Length>index) {
            int floor=run.legacyAbilityRankFloor!=null&&run.legacyAbilityRankFloor.Length>index?run.legacyAbilityRankFloor[index]:1;
            return ShardRules.AbilityRank(run.stars[index],floor);
        }
        int level=run.levels[index];return level>=6?3:level>=3?2:1;
    }
    public SquadMemberConfigSO BuildConfig(int index, CampaignRun run, bool training) {
        var copy = Instantiate(members[index]);
        copy.label=Names[index];
        copy.weapon = JsonUtility.FromJson<WeaponConfig>(JsonUtility.ToJson(members[index].weapon));
        int level = training ? 5 : run.levels[index];
        int weaponLevel = training ? 1 : run.weaponLevels[index];
        int star=training?1:run.stars!=null&&run.stars.Length>index?run.stars[index]:1;
        float growth = ShardRules.StatGrowth(level,star);
        copy.hp = Mathf.RoundToInt(copy.hp * growth);
        copy.weapon.damage *= growth * (1 + .04f * (weaponLevel - 1));
        int rank=RunAbilityRank(run,index,training);
        if(copy.special!=SpecialType.None)copy.specialVal*=1+.05f*(rank-1);
        int choice=run.weaponChoices!=null&&index<run.weaponChoices.Length?run.weaponChoices[index]:WorldSquadRules.DefaultChoice(index);
        if (choice==0 && run.loadouts[index] == 1) { copy.weapon.damage *= 1.15f; copy.weapon.fireRate /= .85f; }
        copy.weapon=MeleeWeaponPresets.Apply(copy.weapon,Ids[index],choice);
        return copy;
    }
}
