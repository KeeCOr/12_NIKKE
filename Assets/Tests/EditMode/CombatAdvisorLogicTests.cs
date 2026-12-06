using NUnit.Framework;

public class CombatAdvisorLogicTests {
    [Test]
    public void BossTipPrioritizesCoreWhenItIsActive() {
        var states = new[] {
            new BossPartHudState("HEAD", 10f, 100f, true, false),
            new BossPartHudState("CORE", 80f, 100f, true, false),
            new BossPartHudState("CHEST", 0f, 100f, true, true),
        };

        Assert.AreEqual("코어 노출 · 전원 집중 사격!", CombatAdvisorLogic.GetBossPartTip(states));
    }

    [Test]
    public void BossTipPointsToChestBeforeCoreIsActive() {
        var states = new[] {
            new BossPartHudState("HEAD", 10f, 100f, true, false),
            new BossPartHudState("CORE", 100f, 100f, false, false),
            new BossPartHudState("CHEST", 80f, 100f, true, false),
        };

        Assert.AreEqual("흉부 장갑을 파괴하면 코어가 드러납니다", CombatAdvisorLogic.GetBossPartTip(states));
    }

    [Test]
    public void BossTipFallsBackToLegsForSlowdown() {
        var states = new[] {
            new BossPartHudState("HEAD", 90f, 100f, true, false),
            new BossPartHudState("LEG_L", 100f, 100f, true, false),
            new BossPartHudState("LEG_R", 100f, 100f, true, false),
            new BossPartHudState("CHEST", 100f, 100f, false, false),
        };

        Assert.AreEqual("다리를 공격하면 보스의 접근이 느려집니다", CombatAdvisorLogic.GetBossPartTip(states));
    }

    [Test]
    public void SquadTipWarnsWhenMultipleMembersReload() {
        Assert.AreEqual("3명 재장전 중 · 준비된 대원의 조준점을 옮기세요", CombatAdvisorLogic.GetSquadTip(3, 0));
    }

    [Test]
    public void SquadTipWarnsWhenMemberIsDown() {
        Assert.AreEqual("대원 1명 전투불능 · 방벽을 지키세요", CombatAdvisorLogic.GetSquadTip(0, 1));
    }

    [Test]
    public void VictoryWithoutHitHistoryDoesNotInventWeakpointSuccess() {
        // No CORE hit count is supplied. A clean finish cannot prove a weakpoint plan.
        var summary = CombatAdvisorLogic.GetWaveResultSummary(true, 0f, 0.78f, 0, 1);
        Assert.That(summary.title, Is.EqualTo("승리 · 작전 완료"));
        Assert.That(summary.reason, Does.Contain("보스 HP 0%").And.Contain("방벽 HP 78%").And.Contain("전투불능 0명"));
        Assert.That(summary.cueLine, Does.Not.Contain("승리 요인").And.Not.Contain("약점을 꾸준히 공격"));
        Assert.That(summary.nextAdjustment, Does.Contain("노출되면"));
    }

    [Test]
    public void ReloadSnapshotIsReportedAsAnEndStateWithoutClaimingDamageCause() {
        var summary = CombatAdvisorLogic.GetWaveResultSummary(false, 0.72f, 0.66f, 0, 2);
        Assert.That(summary.reason, Does.Contain("보스 HP 72%").And.Contain("방벽 HP 66%"));
        Assert.That(summary.cueLine, Does.Contain("종료 시 재장전 2명"));
        Assert.That(summary.reason + summary.cueLine, Does.Not.Contain("재장전이 겹쳐 화력이 부족"));
        Assert.That(summary.nextAdjustment, Does.Contain("겹친다면"));
    }

    [Test]
    public void LowBossHpWithHealthyWallDoesNotInventADefenseCollapse() {
        var summary = CombatAdvisorLogic.GetWaveResultSummary(false, 0.12f, 0.90f, 0, 0);
        Assert.That(summary.reason, Does.Contain("보스 HP 12%").And.Contain("방벽 HP 90%"));
        Assert.That(summary.title + summary.reason + summary.cueLine, Does.Not.Contain("무너").And.Not.Contain("붕괴"));
        Assert.That(summary.nextAdjustment, Does.Contain("노출되면"));
    }

    [Test]
    public void ZeroWallHpReportsADestroyedWallWithoutInventingAttackHistory() {
        var summary = CombatAdvisorLogic.GetWaveResultSummary(false, 0.34f, 0f, 2, 0);
        Assert.That(summary.title, Is.EqualTo("패배 · 방벽 파괴"));
        Assert.That(summary.reason, Does.Contain("방벽 HP 0%").And.Contain("전투불능 2명"));
        Assert.That(summary.nextAdjustment, Does.Contain("잡졸 저지"));
    }

    [Test]
    public void InjuredButStandingWallIsNotCalledDestroyed() {
        var summary = CombatAdvisorLogic.GetWaveResultSummary(false, 0.34f, 0.16f, 2, 0);
        Assert.That(summary.title, Is.EqualTo("패배 · 생존 위험"));
        Assert.That(summary.reason, Does.Contain("방벽 HP 16%").And.Contain("전투불능 2명"));
        Assert.That(summary.title + summary.reason, Does.Not.Contain("붕괴").And.Not.Contain("방벽 파괴"));
    }

    [Test]
    public void CostlyVictoryStillReportsObservedSurvivalRisk() {
        var summary = CombatAdvisorLogic.GetWaveResultSummary(true, 0f, 0.32f, 1, 0);
        Assert.That(summary.title, Is.EqualTo("승리 · 생존 주의"));
        Assert.That(summary.reason, Does.Contain("방벽 HP 32%").And.Contain("전투불능 1명"));
        Assert.That(summary.nextAdjustment, Does.Contain("잡졸 저지"));
    }

    [Test]
    public void ObjectiveVictoryDoesNotClaimTheSurvivingBossWasKilled() {
        var summary = CombatAdvisorLogic.GetWaveResultSummary(true, 0.64f, 0.80f, 0, 0);
        Assert.That(summary.title, Does.StartWith("승리"));
        Assert.That(summary.reason, Does.Contain("보스 HP 64%"));
        Assert.That(summary.reason, Does.Not.Contain("쓰러뜨"));
    }

    [Test]
    public void ResultWithoutManagerDoesNotFabricateEndState() {
        Assert.That(GameManager.Instance, Is.Null);
        Assert.That(CampaignRuntime.Active, Is.False);
        var uiObject = new UnityEngine.GameObject("MissingResultRecord");
        var textObject = new UnityEngine.GameObject("Reason", typeof(UnityEngine.RectTransform), typeof(UnityEngine.UI.Text));
        var titleObject = new UnityEngine.GameObject("Title", typeof(UnityEngine.RectTransform), typeof(UnityEngine.UI.Text));
        try {
            var ui = uiObject.AddComponent<ResultUI>();
            var text = textObject.GetComponent<UnityEngine.UI.Text>();
            const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ResultUI).GetField("reasonText", Private).SetValue(ui, text);
            var title = titleObject.GetComponent<UnityEngine.UI.Text>();
            typeof(ResultUI).GetField("resultText", Private).SetValue(ui, title);
            typeof(ResultUI).GetMethod("Start", Private).Invoke(ui, null);
            Assert.That(text.text, Does.Contain("전투 기록을 불러오지 못했습니다"));
            Assert.That(title.text, Is.EqualTo("전투 결과 확인 불가"), "Missing records prove neither victory nor defeat");
            Assert.That(title.color, Is.EqualTo(CampaignWidgets.Muted), "An unknown result needs a neutral label");
            Assert.That(text.text, Does.Not.Contain("방벽 HP").And.Not.Contain("붕괴"));
        } finally {
            UnityEngine.Object.DestroyImmediate(uiObject);
            UnityEngine.Object.DestroyImmediate(textObject);
            UnityEngine.Object.DestroyImmediate(titleObject);
        }
    }

    [Test]
    public void SquadCompositionPreviewHighlightsHighFirepowerWeakPartBurst() {
        var preview = CombatAdvisorLogic.GetSquadCompositionPreview(new[] {
            MakeMember("Alpha", 900, 18f, 3.0f, 6, 1.2f, 20f, SpecialType.WeakpointBonus, 1.5f, "CORE"),
            MakeMember("Bravo", 850, 12f, 5.0f, 8, 1.6f, 14f, SpecialType.BurstAccuracy, 0.3f, "CHEST"),
            MakeMember("Charlie", 950, 10f, 4.0f, 10, 1.8f, 12f, SpecialType.RocketSplash, 1.0f, "ARM_L"),
        });

        Assert.AreEqual("Firepower A", preview.firepowerLabel);
        Assert.AreEqual("Weak-part burst squad: open CHEST/CORE early.", preview.firepowerTip);
    }

    [Test]
    public void SquadCompositionPreviewWarnsWhenSurvivalPoolIsThin() {
        var preview = CombatAdvisorLogic.GetSquadCompositionPreview(new[] {
            MakeMember("Glass", 420, 20f, 2.0f, 4, 2.2f, 18f, SpecialType.WeakpointBonus, 1.2f, "CORE"),
            MakeMember("Scout", 450, 10f, 4.0f, 8, 1.6f, 10f, SpecialType.None, 0f, "HEAD"),
        });

        Assert.AreEqual("Defense C", preview.defenseLabel);
        Assert.AreEqual("Thin survival pool: keep one aim line on minion cover.", preview.defenseTip);
    }

    [Test]
    public void SquadCompositionPreviewCallsOutMixedRangePositioning() {
        var preview = CombatAdvisorLogic.GetSquadCompositionPreview(new[] {
            MakeMember("Close", 800, 16f, 2.0f, 5, 1.5f, 7f, SpecialType.CloseSplash, 1.0f, "ARM_L"),
            MakeMember("Long", 760, 15f, 2.5f, 5, 1.5f, 22f, SpecialType.WeakpointMark, 1.0f, "CORE"),
        });

        Assert.AreEqual("Position Split", preview.positionLabel);
        Assert.AreEqual("Mixed range: front slots cover minions while long range marks CORE.", preview.positionTip);
    }

    [Test]
    public void SquadCompositionPreviewBuildsFourScanFriendlyReasonChips() {
        var preview = CombatAdvisorLogic.GetSquadCompositionPreview(new[] {
            MakeMember("Close", 800, 16f, 2.0f, 5, 1.5f, 7f, SpecialType.CloseSplash, 1.0f, "ARM_L"),
            MakeMember("Long", 760, 15f, 2.5f, 5, 1.5f, 22f, SpecialType.WeakpointMark, 1.0f, "CORE"),
        });

        SquadReasonChip[] chips = preview.GetReasonChips();

        Assert.AreEqual(4, chips.Length);
        Assert.AreEqual("firepower", chips[0].key);
        Assert.AreEqual("survival", chips[1].key);
        Assert.AreEqual("range", chips[2].key);
        Assert.AreEqual("Range Mixed", chips[2].label);
        Assert.AreEqual("position", chips[3].key);
        Assert.AreEqual("Position Split", chips[3].label);
        StringAssert.Contains("Ready", preview.ToHudLine());
    }

    [Test]
    public void SquadCompositionHudLineShowsChipLabelsAndOneWeakestTip() {
        var preview = CombatAdvisorLogic.GetSquadCompositionPreview(new[] {
            MakeMember("Glass", 420, 20f, 2.0f, 4, 2.2f, 18f, SpecialType.WeakpointBonus, 1.2f, "CORE"),
            MakeMember("Scout", 450, 10f, 4.0f, 8, 1.6f, 10f, SpecialType.None, 0f, "HEAD"),
        });

        string line = preview.ToHudLine();

        StringAssert.Contains("Survival C", line);
        StringAssert.Contains(preview.defenseTip, line);
        StringAssert.DoesNotContain(preview.rangeTip, line);
    }

    [Test]
    public void WavePressureAdviceKeepsSquadOnPartsDuringLightRunnerPhase() {
        string advice = CombatAdvisorLogic.GetWavePressureAdvice(WaveSystem.GetPhaseParams(0f, false), RealLikeSquad(), true);

        Assert.AreEqual("다음: 약함 1-1/4초 - 전원 보스 부위 집중", advice);
    }

    [Test]
    public void WavePressureAdviceAssignsSplashMemberToHeavyBerserkerPhase() {
        string advice = CombatAdvisorLogic.GetWavePressureAdvice(WaveSystem.GetPhaseParams(50f, false), RealLikeSquad(), false);

        Assert.AreEqual("현재: 강함 4-8/3초 (돌격병 30%) - Delta 범위 공격으로 잡졸 저지 · 나머지는 부위 집중", advice);
    }

    [Test]
    public void WavePressureAdviceAsksForTwoCoverLinesWhenSwarmHasNoSplash() {
        var squad = new[] {
            MakeMember("Alpha", 90, 120f, 1f, 1, 2f, 0f, SpecialType.WeakpointBonus, 2f, "CORE"),
            MakeMember("Charlie", 100, 18f, 4f, 20, 2f, 12f, SpecialType.None, 1f, "HEAD"),
        };

        string advice = CombatAdvisorLogic.GetWavePressureAdvice(WaveSystem.GetPhaseParams(70f, false), squad, true);

        Assert.AreEqual("다음: 군집 6-10/2.5초 (돌격병 35%) - 범위 공격 없음 · Charlie 외 1명 잡졸 저지", advice);
    }

    [Test]
    public void WavePressureAdviceWithoutSquadDataStillReportsPressure() {
        string advice = CombatAdvisorLogic.GetWavePressureAdvice(WaveSystem.GetPhaseParams(30f, false), null, true);

        Assert.AreEqual("다음: 증가 2-4/4.5초 (돌격병 15%) - 접근 전에 잡졸 저지 역할을 정하세요", advice);
    }

    [Test]
    public void WavePressureAdviceDoesNotAssignFallenSplashMember() {
        var squad = RealLikeSquad();
        squad[1].id = "delta";
        var down = new System.Collections.Generic.HashSet<string> { "delta" };
        string advice = CombatAdvisorLogic.GetWavePressureAdvice(WaveSystem.GetPhaseParams(50f, false), squad, false, down);
        StringAssert.DoesNotContain("Delta 범위 공격", advice);
        StringAssert.Contains("범위 공격 없음", advice);
    }

    [Test]
    public void WavePressureAdviceChecksWeaponRadiusInsteadOfSpecialName() {
        var squad = RealLikeSquad();
        squad[1].weapon.splashRadius = 0f;
        string advice = CombatAdvisorLogic.GetWavePressureAdvice(WaveSystem.GetPhaseParams(50f, false), squad, false);
        StringAssert.Contains("범위 공격 없음", advice);
    }

    [Test]
    public void AdvisorKeepsCompositionVisibleAndRefreshesFallenRoleBehindAlert() {
        var panel = new UnityEngine.GameObject("Advisor test");
        var textObject = new UnityEngine.GameObject("Advisor text", typeof(UnityEngine.RectTransform));
        var squad = RealLikeSquad();
        squad[1].id = "delta";
        try {
            var text = textObject.AddComponent<UnityEngine.UI.Text>();
            var advisor = panel.AddComponent<CombatAdvisorUI>();
            advisor.Bind(text, null);
            advisor.BindSquadComposition(squad);
            // EditMode does not run the player lifecycle for this component automatically.
            InvokeAdvisor(advisor, "OnDisable");
            InvokeAdvisor(advisor, "OnEnable");
            GameEvents.RaiseWavePressureChanged(WaveSystem.GetPhaseParams(50f, false), false);
            StringAssert.StartsWith("Firepower", text.text);
            StringAssert.Contains("\n현재: 강함", text.text);
            StringAssert.Contains("Delta 범위 공격", text.text);
            GameEvents.RaiseMemberDied("delta");
            StringAssert.Contains("DELTA 전투불능", text.text);
            typeof(CombatAdvisorUI).GetField("_alertUntil", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(advisor, -1f);
            InvokeAdvisor(advisor, "Update");
            StringAssert.StartsWith("Firepower", text.text);
            StringAssert.Contains("범위 공격 없음", text.text);
            StringAssert.DoesNotContain("Delta 범위 공격", text.text);
        } finally {
            var advisor = panel.GetComponent<CombatAdvisorUI>();
            if (advisor != null) InvokeAdvisor(advisor, "OnDisable");
            UnityEngine.Object.DestroyImmediate(panel);
            UnityEngine.Object.DestroyImmediate(textObject);
            foreach (var member in squad) UnityEngine.Object.DestroyImmediate(member);
        }
    }

    private static void InvokeAdvisor(CombatAdvisorUI advisor, string method) {
        typeof(CombatAdvisorUI).GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(advisor, null);
    }

    private static SquadMemberConfigSO[] RealLikeSquad() {
        var squad = new[] {
            MakeMember("Alpha", 90, 120f, 1f, 1, 2f, 0f, SpecialType.WeakpointBonus, 2f, "CORE", "HEAD"),
            MakeMember("Delta", 130, 90f, 1f, 2, 2f, 15f, SpecialType.RocketSplash, 1.8f, "CHEST", "CORE"),
            MakeMember("Echo", 80, 280f, 1f, 1, 2f, 16f, SpecialType.WeakpointMark, 1.4f, "CORE"),
        };
        squad[1].weapon.splashRadius = 150f;
        return squad;
    }

    private static SquadMemberConfigSO MakeMember(
        string label,
        int hp,
        float damage,
        float fireRate,
        int magazine,
        float reload,
        float range,
        SpecialType special,
        float specialVal,
        params string[] aimPriority
    ) {
        var config = UnityEngine.ScriptableObject.CreateInstance<SquadMemberConfigSO>();
        config.label = label;
        config.hp = hp;
        config.weapon = new WeaponConfig {
            damage = damage,
            fireRate = fireRate,
            magazineSize = magazine,
            reloadTime = reload,
            maxRange = range,
        };
        config.special = special;
        config.specialVal = specialVal;
        config.aimPriority = aimPriority;
        return config;
    }
}
