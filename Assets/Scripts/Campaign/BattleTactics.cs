using System;
using System.Collections.Generic;
using UnityEngine;

// Scene independent rules: energy comes only from confirmed hits and part breaks.
public sealed class BattleTacticsState {
    private readonly Dictionary<string, Queue<float>> hits = new Dictionary<string, Queue<float>>();
    public float Energy { get; private set; }
    // 0 idle, 1 support complete, 2 break complete, 3 focus fire.
    public int ChainStage { get; private set; }
    public float ChainRemaining { get; private set; }
    public float FocusRemaining { get; private set; }
    public bool CoverHeld { get; private set; }
    public void RecordHit(string ownerId, float time) {
        if (string.IsNullOrEmpty(ownerId) || float.IsNaN(time) || float.IsInfinity(time) || ChainStage != 0) return;
        if (!hits.TryGetValue(ownerId, out var recent)) { recent = new Queue<float>(); hits.Add(ownerId, recent); }
        while (recent.Count > 0 && time - recent.Peek() >= 1f) recent.Dequeue();
        if (recent.Count >= 6) return;
        recent.Enqueue(time); Energy = Mathf.Min(100f, Energy + 2f);
    }
    public void RecordPartBreak() { if (ChainStage == 0) Energy = Mathf.Min(100f, Energy + 15f); }
    public bool Activate(int stage, bool alive) {
        if (!alive || stage < 1 || stage > 3 || ChainStage == 3) return false;
        if (ChainStage == 0) {
            if (stage != 1 || Energy < 100f) return false;
            Energy = 0f;
        } else if (stage != ChainStage + 1 || ChainRemaining <= 0f) return false;
        ChainStage = stage;
        ChainRemaining = stage == 3 ? 0f : 5f;
        FocusRemaining = stage == 3 ? 8f : 0f;
        return true;
    }
    public void Tick(float deltaTime) {
        if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        if (ChainStage == 3) {
            FocusRemaining = Mathf.Max(0f, FocusRemaining - deltaTime);
            if (FocusRemaining <= 0f) CancelChain();
        } else if (ChainStage > 0) {
            ChainRemaining = Mathf.Max(0f, ChainRemaining - deltaTime);
            if (ChainRemaining <= 0f) CancelChain();
        }
    }
    public void CancelChain() { ChainStage = 0; ChainRemaining = 0f; FocusRemaining = 0f; }
    public void SetCover(bool held) { CoverHeld = held; }
    public void Reset() { Energy = 0f; CancelChain(); CoverHeld = false; hits.Clear(); }
    public static float CoveredDamage(float amount, bool held, bool aliveBarricade) => Mathf.Max(0f, amount) * (held && aliveBarricade ? .35f : 1f);
}

public class BattleTactics : MonoBehaviour {
    public static BattleTactics Instance { get; private set; }
    private readonly BattleTacticsState state = new BattleTacticsState();
    private readonly List<SquadMemberController> members = new List<SquadMemberController>();
    private TerrainManager terrain;
    private bool autoChain;
    private float supportRemaining, shieldRemaining, markRemaining;
    private bool ended;
    private readonly Dictionary<string, float> partBuffRemaining = new Dictionary<string, float>();
    private readonly Dictionary<string, float> partBuffMultiplier = new Dictionary<string, float>();
    private MinionController rioTarget;
    private float rioRemaining, rioMultiplier = 1f;
    private float speedRemaining, speedMultiplier = 1f;
    private float hotRemaining, hotAccumulator, hotFraction;
    public float AttackSpeedMultiplier => (IsActive && speedRemaining > 0f ? speedMultiplier : 1f) * (CombatAbilities.Instance != null ? CombatAbilities.Instance.AttackRate : 1f);
    public float MinionDamageMultiplier(MinionController target) => IsActive && rioRemaining > 0f && target != null && target.IsAlive && target == rioTarget ? rioMultiplier : 1f;
    private string markedPartId;
    private float markMultiplier = 1.2f;
    public bool IsActive => isActiveAndEnabled && CampaignRuntime.Active && !ended && (GameManager.Instance == null || GameManager.Instance.State == GameManager.GameState.Playing);
    public float Energy => state.Energy;
    public int ChainStage => state.ChainStage;
    public float ChainRemaining => state.ChainRemaining;
    public float FocusRemaining => state.FocusRemaining;
    public bool CoverHeld => IsActive && state.CoverHeld;
    public bool StructureProtected => IsActive && shieldRemaining > 0f;
    public bool AutoChain {
        get => autoChain;
        set { if (autoChain == value) return; autoChain = value; state.CancelChain(); supportRemaining = 0f; }
    }
    public static int StageForId(string memberId) {
        switch (memberId) {
            case "alpha": case "foxtrot": case "golf": case "city_london": case "city_singapore": case "city_istanbul": return 1;
            case "bravo": case "echo": case "hotel": case "city_paris": case "city_cairo": case "city_rio": return 2;
            case "charlie": case "delta": case "city_tokyo": case "city_newyork": return 3;
            default: return 0;
        }
    }
    void Awake() {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
    void OnEnable() {
        GameEvents.OnConfirmedCombatHit += HandleHit;
        GameEvents.OnBossPartDestroyed += HandlePartBreak;
        GameEvents.OnMemberDied += HandleMemberDied;
        GameEvents.OnGameEnded += HandleEnded;
    }
    void Start() { RefreshMembers(); terrain = FindObjectOfType<TerrainManager>(); }
    void OnDisable() {
        GameEvents.OnConfirmedCombatHit -= HandleHit;
        GameEvents.OnBossPartDestroyed -= HandlePartBreak;
        GameEvents.OnMemberDied -= HandleMemberDied;
        GameEvents.OnGameEnded -= HandleEnded;
        ResetState();
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
    private void ResetState() {
        state.Reset(); autoChain = false; supportRemaining = shieldRemaining = markRemaining = 0f;
        markedPartId = null; markMultiplier = 1.2f;
        partBuffRemaining.Clear(); partBuffMultiplier.Clear(); rioTarget = null; rioRemaining = 0f; rioMultiplier = 1f;
        speedRemaining = hotRemaining = hotAccumulator = hotFraction = 0f; speedMultiplier = 1f;
    }
    private void RefreshMembers() {
        members.Clear(); members.AddRange(FindObjectsOfType<SquadMemberController>());
        members.Sort((a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
    }
    public void RegisterMember(SquadMemberController member) {
        if (member == null || members.Contains(member)) return;
        members.Add(member); members.Sort((a, b) => a.SlotIndex.CompareTo(b.SlotIndex));
    }
    void Update() {
        if (!IsActive) { if (state.CoverHeld) state.SetCover(false); return; }
        float dt = Time.deltaTime;
        state.Tick(dt); supportRemaining = Mathf.Max(0f, supportRemaining - dt);
        shieldRemaining = Mathf.Max(0f, shieldRemaining - dt); markRemaining = Mathf.Max(0f, markRemaining - dt);
        TickEffects(dt);
        if (!autoChain || ChainStage == 3 || (ChainStage == 0 && Energy < 100f)) return;
        // Each frame advances at most one stage so the HUD can show the transition.
        int required = ChainStage + 1;
        foreach (var member in members) {
            if (member != null && member.IsAlive && StageForId(member.Id) == required) {
                ActivateStage(member.SlotIndex); break;
            }
        }
    }
    // Uses elapsed simulation time so a slow frame cannot extend effects or lose healing ticks.
    public void TickEffects(float dt) {
        if (!IsActive || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
        foreach (var id in new List<string>(partBuffRemaining.Keys)) partBuffRemaining[id] = Mathf.Max(0f, partBuffRemaining[id] - dt);
        rioRemaining = Mathf.Max(0f, rioRemaining - dt);
        if (rioRemaining <= 0f || rioTarget == null || !rioTarget.IsAlive) rioTarget = null;
        speedRemaining = Mathf.Max(0f, speedRemaining - dt);
        float healTime = Mathf.Min(dt, hotRemaining);
        hotRemaining = Mathf.Max(0f, hotRemaining - dt);
        hotAccumulator += healTime;
        while (hotAccumulator >= .99999f) {
            hotAccumulator = Mathf.Max(0f, hotAccumulator - 1f);
            SquadMemberController lowest = null;
            foreach (var ally in members) {
                if (ally == null || !ally.IsAlive || ally.Hp >= ally.MaxHp || ally.MaxHp <= 0f) continue;
                if (lowest == null || ally.GetHpRatio() < lowest.GetHpRatio()) lowest = ally;
            }
            if (lowest != null) lowest.Heal(lowest.MaxHp * hotFraction);
        }
    }
    public bool ActivateStage(int memberSlot) {
        if (!IsActive) return false;
        if (members.Count == 0) RefreshMembers();
        var member = members.Find(m => m != null && m.SlotIndex == memberSlot);
        if (member == null || !member.IsAlive || !state.Activate(StageForId(member.Id), member.IsAlive)) return false;
        if (ChainStage == 1) supportRemaining = 5f;
        int rank = Mathf.Clamp(CampaignRuntime.AbilityRankFor(member.Id), 1, 3);
        if (member.Id == "foxtrot") foreach (var ally in members) { if (ally != null) ally.Heal(ally.MaxHp * (.2f + .05f * (rank - 1))); }
        if (member.Id == "golf") shieldRemaining = 8f + 2f * (rank - 1);
        if (member.Id == "hotel") {
            var aim = member.GetComponent<AimController>();
            markedPartId = aim != null && !string.IsNullOrEmpty(aim.TargetPartId) ? aim.TargetPartId : "CORE";
            markRemaining = 8f;
            markMultiplier = 1.2f + .05f * (rank - 1);
        }
        if (member.Id == "city_london") {
            if (terrain == null) terrain = FindObjectOfType<TerrainManager>();
            terrain?.RepairLivingCoverForSlot(member.SlotIndex, .15f + .05f * (rank - 1));
        }
        if (member.Id == "city_singapore") { hotRemaining = 6f; hotAccumulator = 0f; hotFraction = .05f + .01f * (rank - 1); }
        if (member.Id == "city_paris" || member.Id == "city_cairo") {
            partBuffRemaining[member.Id] = 8f; partBuffMultiplier[member.Id] = 1.25f + .05f * (rank - 1);
        }
        if (member.Id == "city_rio") {
            rioTarget = null; float nearest = float.MaxValue;
            foreach (var minion in FindObjectsOfType<MinionController>()) {
                if (!minion.IsAlive) continue;
                float distance = (minion.transform.position - member.transform.position).sqrMagnitude;
                if (distance < nearest) { nearest = distance; rioTarget = minion; }
            }
            rioRemaining = rioTarget != null ? 8f : 0f; rioMultiplier = 1.2f + .05f * (rank - 1);
        }
        if (member.Id == "city_istanbul") { speedRemaining = 6f; speedMultiplier = 1.1f + .05f * (rank - 1); }
        return true;
    }
    public void SetCover(bool held) { state.SetCover(IsActive && held); }
    public float DamageMultiplier(string memberId) {
        if (!IsActive || StageForId(memberId) == 0) return 1f;
        return (FocusRemaining > 0f ? 1.5f : 1f) * (supportRemaining > 0f ? 1.1f : 1f) * (CombatAbilities.Instance != null ? CombatAbilities.Instance.Damage(memberId,null) : 1f);
    }
    public float DamageMultiplier(string memberId, string targetPartId) {
        float ownPartBonus = IsActive && !string.IsNullOrEmpty(memberId) && !string.IsNullOrEmpty(targetPartId) && partBuffRemaining.TryGetValue(memberId, out var remaining) && remaining > 0f ? partBuffMultiplier[memberId] : 1f;
        return DamageMultiplier(memberId) * ownPartBonus * (IsActive && markRemaining > 0f && targetPartId == markedPartId ? markMultiplier : 1f) * (CombatAbilities.Instance != null ? CombatAbilities.Instance.PartBonus(targetPartId) : 1f);
    }
    public string MarkedPartId => IsActive && markRemaining > 0f ? markedPartId : null;
    public float IncomingDamage(float damage, int slotIndex) {
        if (!IsActive) return Mathf.Max(0f, damage);
        if (terrain == null) terrain = FindObjectOfType<TerrainManager>();
        return BattleTacticsState.CoveredDamage(damage, CoverHeld, terrain != null && terrain.HasLivingCoverForSlot(slotIndex)) * (CombatAbilities.Instance != null ? CombatAbilities.Instance.Incoming : 1f);
    }
    private void HandleHit(string ownerId) { if (IsActive && members.Exists(m => m != null && m.IsAlive && m.Id == ownerId)) state.RecordHit(ownerId, Time.time); }
    private void HandlePartBreak(string partId) { if (IsActive) state.RecordPartBreak(); }
    private void HandleMemberDied(string memberId) {
        if (ChainStage < 1 || ChainStage > 2) return;
        if (!members.Exists(m => m != null && m.IsAlive && StageForId(m.Id) == ChainStage + 1)) state.CancelChain();
    }
    private void HandleEnded(bool win) { ended = true; ResetState(); }
}
