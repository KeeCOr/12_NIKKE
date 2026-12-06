using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using LocalGameMetrics;
using System.Collections.Generic;

public class CampaignRuntime : MonoBehaviour {
    public static CampaignRuntime Instance { get; private set; }
    public static bool Active => Instance != null && Instance.Progress != null;
    public static string Mode => Instance != null && Instance.Run != null ? Instance.Run.mode : "campaign";
    public static int StageIndex => Instance != null && Instance.Run != null ? Instance.Run.stage : 0;
    public CampaignProgress Progress { get; private set; }
    public CampaignRun Run { get; private set; }
    public CampaignReward LastReward { get; private set; }
    public CampaignRoster Roster { get; private set; }
    public string Message { get; private set; } = "";
    public bool PreparingBattle { get; private set; }
    public void FinishPreparation() { PreparingBattle=false; }
    public string LandingPanel = "home";
    public string SavePath { get; private set; }
    public int SelectedStage;
    public string SelectedMode = "campaign";
    public int[] TrainingWeaponChoices;
    public int[] TrainingFormation = {0,1,2,3,4};
    public bool NeedsRecovery => Progress == null;
    public bool SettlementPending => Progress != null && Progress.pendingRun != null && (Progress.pendingRun.completed || (Run != null && Run.completed));
    public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public event Action Changed;
    readonly System.Random recruitmentRandom = new System.Random();
    ShardDraw unsavedDraw;
    bool recruiting;
    public bool HasPendingRecruitment => unsavedDraw != null || (Progress != null && Progress.pendingDraw != null);
    public static string SavePathOverride;
    GameMetrics metrics;
    string metricsRunId;
    bool metricsAbandoned;
    void Awake() {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        Roster = Resources.Load<CampaignRoster>("Campaign/Roster");
        SavePath = string.IsNullOrEmpty(SavePathOverride) ? Path.Combine(Application.persistentDataPath,"campaign-v1.json") : SavePathOverride;
        Progress = CampaignSave.Load(SavePath,out var status);
        if (status != "ok" && status != "new") Message = status;
        if (Progress != null && Progress.pendingRun != null) Run = Progress.pendingRun;
        metrics=UnityMetrics.Create("game-12","metrics-12-20261121-v1",new Dictionary<string,Dictionary<string,string>> {
            {"run_ended",GameMetrics.Fields("score","number","supplies_awarded","number","parts_awarded","number","end_reason","string")},
            {"settlement_committed",GameMetrics.Fields("mode_id","string","stage_id","string","outcome","string","observed_here","boolean","score","number","supplies_awarded","number","parts_awarded","number","tickets_awarded","number")},
            {"resource_committed",GameMetrics.Fields("transaction_id","string","resource_id","string","before","number","delta","number","after","number","mode_id","string","stage_id","string")}
        });
        TrainingWeaponChoices=Progress!=null?(int[])Progress.weaponChoices.Clone():new int[CampaignRules.MemberCount];
        if(Progress==null)for(int i=0;i<TrainingWeaponChoices.Length;i++)TrainingWeaponChoices[i]=WorldSquadRules.DefaultChoice(i);
        SceneManager.sceneLoaded += SceneLoaded;
        gameObject.AddComponent<TutorialDirector>();
    }
    void OnDestroy() { if (Instance == this) { SceneManager.sceneLoaded -= SceneLoaded; Instance = null; Time.timeScale = 1; } }
    void Start() { SceneLoaded(SceneManager.GetActiveScene(),LoadSceneMode.Single); }
    void SceneLoaded(Scene scene, LoadSceneMode _) {
        Time.timeScale = 1;
        if (scene.name == "Game" && Active && Run != null) {
            if (PreparingBattle) Time.timeScale=0;
            if (FindObjectOfType<BattleTactics>() == null) new GameObject("BattleTactics").AddComponent<BattleTactics>();
            if (FindObjectOfType<CampaignBattleHUD>() == null) new GameObject("CampaignBattleHUD").AddComponent<CampaignBattleHUD>();
            if (FindObjectOfType<CombatAbilities>() == null) new GameObject("CombatAbilities").AddComponent<CombatAbilities>();
            if (FindObjectOfType<SkillPresentation>() == null) new GameObject("SkillPresentation").AddComponent<SkillPresentation>();
            if (FindObjectOfType<CombatAbilityHUD>() == null) new GameObject("CombatAbilityHUD").AddComponent<CombatAbilityHUD>();
        }
    }
    public void Notice(string message) { Message = message; Changed?.Invoke(); }
    public bool Commit(CampaignProgress next) {
        bool hadProgress=Progress!=null;
        int beforeSupplies=hadProgress?Progress.supplies:0,beforeParts=hadProgress?Progress.parts:0,beforeTickets=hadProgress?Progress.tickets:0;
        TutorialRules.ObserveSavedChanges(Progress,next);
        CampaignRules.Normalize(next);
        if (!CampaignSave.Save(SavePath,next,out var error)) { Notice("저장 실패: " + error); return false; }
        Progress = next;
        if(hadProgress) {
            string transaction=Guid.NewGuid().ToString();
            RecordResourceCommit(transaction,"supplies",beforeSupplies,next.supplies);
            RecordResourceCommit(transaction,"parts",beforeParts,next.parts);
            RecordResourceCommit(transaction,"tickets",beforeTickets,next.tickets);
        }
        Message = "저장 완료"; Changed?.Invoke(); return true;
    }
    void RecordResourceCommit(string transaction,string resource,int before,int after) {
        if(metrics==null||before==after)return;
        metrics.Record("resource_committed",GameMetrics.Params("transaction_id",transaction,"resource_id",resource,"before",before,"delta",after-before,"after",after,
            "mode_id",metricsRunId!=null&&Run!=null?Run.mode:"base","stage_id",metricsRunId!=null&&Run!=null?"stage_"+Run.stage:"base"),new MetricContext {RunId=metricsRunId,ScreenId="campaign"});
    }
    public delegate bool Mutation(CampaignProgress progress,out string error);
    public bool Mutate(Mutation change) {
        if (Progress == null) return false;
        var next = CampaignRules.Clone(Progress);
        if (!change(next,out var error)) { Notice(error); return false; }
        return Commit(next);
    }
    public bool RecruitFragments() {
        if (Progress == null || recruiting) return false;
        recruiting = true;
        try {
            if (Progress.pendingDraw == null) {
                if (Progress.tickets <= 0) { Notice("모집권이 부족합니다. 작전 승리로 모집권을 얻을 수 있습니다."); return false; }
                if (unsavedDraw == null) {
                    int roll=recruitmentRandom.Next(100);
                    unsavedDraw=new ShardDraw { id=Guid.NewGuid().ToString("N"), memberIndex=recruitmentRandom.Next(CampaignRules.MemberCount), count=roll<70?5:roll<95?10:20 };
                }
                var prepared=CampaignRules.Clone(Progress);
                if (!ShardRules.TryPrepareDraw(prepared,unsavedDraw,out var prepareError)) { Notice(prepareError); return false; }
                if (!Commit(prepared)) return false;
                unsavedDraw=null;
            }
            var resolved=CampaignRules.Clone(Progress);
            if (!ShardRules.TryResolveDraw(resolved,out var result,out var error)) { Notice(error); return false; }
            if (!Commit(resolved)) return false;
            Notice($"{CampaignRoster.Names[result.memberIndex]} 조각 ×{result.count} 획득");
            return true;
        } finally { recruiting=false; }
    }
    public bool Launch(string mode,int stage,bool prepare=false) {
        if (Progress == null || SettlementPending) { Notice("남은 전투 결과를 먼저 정산해 주세요."); return false; }
        if (Progress.pendingRun != null) { Notice("중단된 작전을 먼저 정리해 주세요."); return false; }
        if (!Mutate((CampaignProgress p,out string e) => {
            if (!CampaignRules.TryBeginRun(p,mode,stage,Now,out e)) return false;
            if (mode == "training") {p.pendingRun.formation = (int[])TrainingFormation.Clone();p.pendingRun.weaponChoices=(int[])TrainingWeaponChoices.Clone();}
            return true;
        })) return false;
        Run = CampaignRules.Clone(Progress).pendingRun;
        SelectedMode = mode; SelectedStage = stage; LastReward = null;
        metricsAbandoned=false;
        metricsRunId=metrics.StartRun(GameMetrics.Params("mode_id",mode,"stage_id","stage_"+stage));
        PreparingBattle=prepare;
        Time.timeScale = 1; SceneManager.LoadScene("Game"); return true;
    }
    public bool Complete(bool won,int score) {
        if (Run == null || Progress == null) return false;
        if (Progress.pendingRun == null) return true;
        Run.completed = true; Run.won = won; Run.score = score;
        return RetrySettlement();
    }
    public bool RetrySettlement() {
        if (!SettlementPending) return false;
        if (!Progress.pendingRun.completed) {
            var outcome = CampaignRules.Clone(Progress);
            outcome.pendingRun.completed = true; outcome.pendingRun.won = Run.won; outcome.pendingRun.score = Run.score;
            if (!Commit(outcome)) return false;
        }
        var next = CampaignRules.Clone(Progress); var run = next.pendingRun;
        int beforeSupplies=Progress.supplies,beforeParts=Progress.parts,beforeTickets=Progress.tickets;
        if (!CampaignRules.TrySettleRun(next,run.runId,run.won,run.score,Now,out var reward,out var error)) { Notice(error); return false; }
        if (!Commit(next)) return false;
        LastReward = reward;
        string measuredOutcome=metricsAbandoned?"quit":run.won?"win":"loss";
        int suppliesDelta=Progress.supplies-beforeSupplies,partsDelta=Progress.parts-beforeParts;
        metrics.Record("settlement_committed",GameMetrics.Params("mode_id",run.mode,"stage_id","stage_"+run.stage,"outcome",measuredOutcome,"observed_here",metricsRunId!=null,
            "score",run.score,"supplies_awarded",suppliesDelta,"parts_awarded",partsDelta,"tickets_awarded",Progress.tickets-beforeTickets),new MetricContext {RunId=metricsRunId,ScreenId="result"});
        if(metricsRunId!=null) {
            metrics.EndRun(measuredOutcome,GameMetrics.Params("score",run.score,"supplies_awarded",suppliesDelta,"parts_awarded",partsDelta,"end_reason",metricsAbandoned?"abandon":"combat_result"),new MetricContext {RunId=metricsRunId,ScreenId="result"});
            metricsRunId=null;
        }
        return true;
    }
    public void AbandonPending() {
        if (Progress == null || Progress.pendingRun == null) return;
        if (SettlementPending) { RetrySettlement(); return; }
        Run = Progress.pendingRun;
        if (Run.completed) RetrySettlement(); else {metricsAbandoned=true;Complete(false,0);}
        Changed?.Invoke();
    }
    public void Home(string panel = "home") { PreparingBattle=false; Time.timeScale = 1; LandingPanel = panel; SceneManager.LoadScene("Lobby"); }
    public void Retry() { if (SettlementPending) { Notice("저장/정산을 먼저 재시도해 주세요."); return; } Launch(Run != null ? Run.mode : SelectedMode,Run != null ? Run.stage : SelectedStage,true); }
    public void StartFreshAfterConfirmation() {
        // Preserve corrupt files for manual recovery; never overwrite them with a new campaign.
        try { if (File.Exists(SavePath)) File.Copy(SavePath,SavePath+".corrupt-"+DateTime.UtcNow.Ticks,false); }
        catch (Exception error) { Notice("기존 파일 보존 실패: "+error.Message); return; }
        if(Commit(CampaignRules.Create(Now))){TrainingWeaponChoices=(int[])Progress.weaponChoices.Clone();TrainingFormation=new[]{0,1,2,3,4};unsavedDraw=null;}
    }
    public static int AbilityRankFor(string id) {
        int index=CampaignRoster.IndexOf(id);
        if(!Active || Instance.Run==null || index<0)return 1;
        return CampaignRoster.RunAbilityRank(Instance.Run,index,Mode=="training");
    }
}
