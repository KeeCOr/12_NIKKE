using System;
using System.Reflection;
using NUnit.Framework;

public class BattleTacticsTests {
    private object state;
    private Type type;
    [SetUp] public void Setup() {
        type = typeof(SquadMemberController).Assembly.GetType("BattleTacticsState");
        Assert.NotNull(type, "BattleTacticsState rules are not implemented yet");
        state = Activator.CreateInstance(type);
    }
    private object Call(string name, params object[] args) {
        var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
        Assert.NotNull(method, name);
        return method.Invoke(state, args);
    }
    private float Value(string name) => Convert.ToSingle(type.GetProperty(name).GetValue(state));
    private void Charge() { for (int second = 0; second < 10; second++) for (int hit = 0; hit < 20; hit++) Call("RecordHit", "alpha", (float)second); }

    [Test] public void ConfirmedHits_AreCappedPerOwnerPerSecond() {
        for (int i = 0; i < 100; i++) Call("RecordHit", "alpha", 0f);
        Assert.AreEqual(12f, Value("Energy"));
        Call("RecordHit", "bravo", 0f);
        Assert.AreEqual(14f, Value("Energy"));
        Call("RecordHit", "alpha", 1f);
        Assert.AreEqual(16f, Value("Energy"));
    }
    [Test] public void Charge_CapsAt100AndRejectsMissingOwner() {
        Call("RecordHit", "", 0f);
        Assert.AreEqual(0f, Value("Energy"));
        Charge(); Assert.AreEqual(100f, Value("Energy"));
    }
    [Test] public void Chain_RequiresSupportBreakFinisherThenEightSecondsFocus() {
        Charge();
        Assert.IsFalse((bool)Call("Activate", 2, true));
        Assert.IsTrue((bool)Call("Activate", 1, true));
        Assert.AreEqual(0f, Value("Energy")); Assert.AreEqual(1f, Value("ChainStage"));
        Assert.AreEqual(5f, Value("ChainRemaining"));
        Assert.IsTrue((bool)Call("Activate", 2, true));
        Assert.IsTrue((bool)Call("Activate", 3, true));
        Assert.AreEqual(3f, Value("ChainStage")); Assert.AreEqual(8f, Value("FocusRemaining"));
        Call("Tick", 8f); Assert.AreEqual(0f, Value("ChainStage"));
    }
    [Test] public void DeadMemberCannotStartOrAdvanceChain() {
        Charge(); Assert.IsFalse((bool)Call("Activate", 1, false));
        Assert.AreEqual(100f, Value("Energy"));
        Call("Activate", 1, true);
        Assert.IsFalse((bool)Call("Activate", 2, false));
        Assert.AreEqual(1f, Value("ChainStage"));
    }
    [Test] public void Timeout_ConsumesChargeAndReturnsIdle() {
        Charge(); Call("Activate", 1, true); Call("Tick", 5f);
        Assert.AreEqual(0f, Value("ChainStage")); Assert.AreEqual(0f, Value("Energy"));
        Assert.IsFalse((bool)Call("Activate", 2, true));
    }
    [TestCase(true, true, 35f)] [TestCase(true, false, 100f)] [TestCase(false, true, 100f)]
    public void Cover_ProtectsOnlyWhileHeldWithLivingBarricade(bool held, bool alive, float expected) {
        Assert.That((float)Call("CoveredDamage", 100f, held, alive), Is.EqualTo(expected).Within(.001f));
    }
    [Test] public void Reset_ClearsTimersChargeCoverAndHitCaps() {
        Charge(); Call("Activate", 1, true); Call("SetCover", true); Call("Reset");
        Assert.AreEqual(0f, Value("Energy")); Assert.AreEqual(0f, Value("ChainStage"));
        Assert.AreEqual(0f, Value("ChainRemaining")); Assert.AreEqual(0f, Value("FocusRemaining"));
        Assert.IsFalse((bool)type.GetProperty("CoverHeld").GetValue(state));
        Call("RecordHit", "alpha", 0f); Assert.AreEqual(2f, Value("Energy"));
    }
}

public class BattleCoverIntegrationTests {
    [Test] public void DestroyedSlotBarricade_DoesNotBorrowNeighbourProtection() {
        var go = new UnityEngine.GameObject("cover terrain");
        var a = new UnityEngine.GameObject("lane0").AddComponent<UnityEngine.SpriteRenderer>();
        var b = new UnityEngine.GameObject("lane1").AddComponent<UnityEngine.SpriteRenderer>();
        try {
            var terrain = go.AddComponent<TerrainManager>();
            typeof(TerrainManager).GetField("barricadeRenderers", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(terrain, new[] { a, b });
            b.transform.position = UnityEngine.Vector3.right * 5f;
            var query = typeof(TerrainManager).GetMethod("HasLivingCoverForSlot");
            Assert.NotNull(query, "Exact slot cover query missing");
            Assert.IsTrue((bool)query.Invoke(terrain, new object[] { 3 }));
            terrain.MinionDamage(a.transform.position, 10000f);
            Assert.IsFalse((bool)query.Invoke(terrain, new object[] { 0 }));
            Assert.IsFalse((bool)query.Invoke(terrain, new object[] { 3 }));
            Assert.IsTrue((bool)query.Invoke(terrain, new object[] { 1 }));
        } finally {
            UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(a.gameObject); UnityEngine.Object.DestroyImmediate(b.gameObject);
        }
    }
    [Test] public void Heal_ClampsToMaximumAndNeverRevivesDeadMember() {
        var go = new UnityEngine.GameObject("healer test");
        var config = UnityEngine.ScriptableObject.CreateInstance<SquadMemberConfigSO>();
        config.id = "alpha"; config.hp = 100; config.weapon = new WeaponConfig { magazineSize = 5 };
        try {
            var member = go.AddComponent<SquadMemberController>(); member.Initialize(config, null);
            var heal = typeof(SquadMemberController).GetMethod("Heal"); Assert.NotNull(heal, "Healing ability missing");
            member.TakeDamage(70f); heal.Invoke(member, new object[] { 1000f }); Assert.AreEqual(100f, member.Hp);
            member.TakeDamage(1000f); heal.Invoke(member, new object[] { 1000f }); Assert.AreEqual(0f, member.Hp); Assert.IsFalse(member.IsAlive);
        } finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(config); }
    }
}

public class BattleCoverReloadTests {
    [Test] public void HoldingCover_SuppressesShotsAndCompletesAnExistingReload() {
        string previousPath = CampaignRuntime.SavePathOverride;
        CampaignRuntime.SavePathOverride = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "tactics-" + Guid.NewGuid().ToString("N") + ".json");
        var runtimeGo = new UnityEngine.GameObject("isolated runtime");
        var tacticsGo = new UnityEngine.GameObject("isolated tactics");
        var memberGo = new UnityEngine.GameObject("covered member");
        var config = UnityEngine.ScriptableObject.CreateInstance<SquadMemberConfigSO>();
        config.id = "alpha"; config.hp = 100;
        config.weapon = new WeaponConfig { magazineSize = 5, reloadTime = 1f, damage = 10f, maxRange = 20f };
        try {
            var runtime = runtimeGo.AddComponent<CampaignRuntime>();
            if (CampaignRuntime.Instance == null) typeof(CampaignRuntime).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(runtime, null);
            var tactics = tacticsGo.AddComponent<BattleTactics>();
            if (BattleTactics.Instance == null) typeof(BattleTactics).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tactics, null);
            var aim = memberGo.AddComponent<AimController>();
            var member = memberGo.AddComponent<SquadMemberController>(); member.Initialize(config, null); member.SlotIndex = 0;
            typeof(AimController).GetProperty("HasTarget").SetValue(aim, true);
            typeof(AimController).GetProperty("AimPosition").SetValue(aim, UnityEngine.Vector2.right);
            var update = typeof(SquadMemberController).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            tactics.SetCover(true);
            update.Invoke(member, null); Assert.AreEqual(5, member.CurrentAmmo, "Covered member fired despite valid target");
            typeof(SquadMemberController).GetProperty("IsReloading").SetValue(member, true);
            typeof(SquadMemberController).GetProperty("CurrentAmmo").SetValue(member, 0);
            typeof(SquadMemberController).GetField("_reloadTimer", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(member, -0.01f);
            update.Invoke(member, null);
            Assert.IsFalse(member.IsReloading); Assert.AreEqual(5, member.CurrentAmmo);
            tactics.SetCover(false); update.Invoke(member, null);
            Assert.AreEqual(4, member.CurrentAmmo, "Released cover did not resume firing");
        } finally {
            UnityEngine.Object.DestroyImmediate(memberGo); UnityEngine.Object.DestroyImmediate(tacticsGo);
            UnityEngine.Object.DestroyImmediate(runtimeGo); UnityEngine.Object.DestroyImmediate(config);
            CampaignRuntime.SavePathOverride = previousPath;
        }
    }
}

public class BattleAbilityGrowthTests {
    [TestCase(1, 30f, 8f, 1.2f)]
    [TestCase(3, 35f, 10f, 1.25f)]
    [TestCase(6, 40f, 12f, 1.3f)]
    public void AbilityRank_ScalesHealShieldAndSnapshotsPartMark(int level, float hpAfterHeal, float shieldDuration, float markMultiplier) {
        string oldPath = CampaignRuntime.SavePathOverride;
        CampaignRuntime.SavePathOverride = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "ability-" + Guid.NewGuid().ToString("N") + ".json");
        var objects = new System.Collections.Generic.List<UnityEngine.GameObject>();
        var configs = new System.Collections.Generic.List<SquadMemberConfigSO>();
        try {
            var runtimeGo = new UnityEngine.GameObject("ability runtime"); objects.Add(runtimeGo);
            var runtime = runtimeGo.AddComponent<CampaignRuntime>();
            if (CampaignRuntime.Instance == null) typeof(CampaignRuntime).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(runtime, null);
            var run = new CampaignRun { mode = "campaign", levels = new int[8] };
            for (int i = 0; i < 8; i++) run.levels[i] = level;
            typeof(CampaignRuntime).GetProperty("Run").SetValue(runtime, run);
            var tacticsGo = new UnityEngine.GameObject("ability tactics"); objects.Add(tacticsGo);
            var tactics = tacticsGo.AddComponent<BattleTactics>();
            if (BattleTactics.Instance == null) typeof(BattleTactics).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tactics, null);
            string[] ids = { "alpha", "foxtrot", "golf", "hotel" };
            var members = new SquadMemberController[4];
            for (int i = 0; i < 4; i++) {
                var go = new UnityEngine.GameObject(ids[i]); objects.Add(go);
                var cfg = UnityEngine.ScriptableObject.CreateInstance<SquadMemberConfigSO>(); configs.Add(cfg);
                cfg.id = ids[i]; cfg.hp = 100; cfg.weapon = new WeaponConfig { magazineSize = 5 };
                members[i] = go.AddComponent<SquadMemberController>(); members[i].Initialize(cfg, null); members[i].SlotIndex = i; tactics.RegisterMember(members[i]);
            }
            var state = typeof(BattleTactics).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(tactics);
            var charge = state.GetType().GetMethod("RecordPartBreak");
            for (int i = 0; i < 7; i++) charge.Invoke(state, null);
            members[0].TakeDamage(90f);
            Assert.IsTrue(tactics.ActivateStage(1)); Assert.That(members[0].Hp, Is.EqualTo(hpAfterHeal).Within(.001f));
            state.GetType().GetMethod("Reset").Invoke(state, null);
            for (int i = 0; i < 7; i++) charge.Invoke(state, null);
            Assert.IsTrue(tactics.ActivateStage(2));
            Assert.That(Convert.ToSingle(typeof(BattleTactics).GetField("shieldRemaining", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(tactics)), Is.EqualTo(shieldDuration));
            Assert.IsTrue(tactics.StructureProtected);
            Assert.IsTrue(tactics.ActivateStage(3));
            for (int i = 0; i < 8; i++) run.levels[i] = 1;
            Assert.That(tactics.DamageMultiplier("alpha", "CORE") / tactics.DamageMultiplier("alpha"), Is.EqualTo(markMultiplier).Within(.001f), "Active mark must retain its activation rank");
            Assert.That(tactics.DamageMultiplier("alpha", "HEAD"), Is.EqualTo(tactics.DamageMultiplier("alpha")), "Unmarked part received the bonus");
        } finally {
            for (int i = objects.Count - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(objects[i]);
            foreach (var cfg in configs) UnityEngine.Object.DestroyImmediate(cfg);
            CampaignRuntime.SavePathOverride = oldPath;
        }
    }
}
