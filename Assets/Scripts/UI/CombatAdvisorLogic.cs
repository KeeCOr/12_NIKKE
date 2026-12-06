public struct WaveResultSummary {
    public readonly string title;
    public readonly string reason;
    public readonly string nextAdjustment;
    public readonly string cueLine;

    public WaveResultSummary(string title, string reason, string nextAdjustment)
        : this(title, reason, nextAdjustment, string.Empty) { }

    public WaveResultSummary(string title, string reason, string nextAdjustment, string cueLine) {
        this.title = title;
        this.reason = reason;
        this.nextAdjustment = nextAdjustment;
        this.cueLine = cueLine;
    }
}

public struct SquadReasonChip {
    public readonly string key;
    public readonly string label;
    public readonly string reason;

    public SquadReasonChip(string key, string label, string reason) {
        this.key = key;
        this.label = label;
        this.reason = reason;
    }

    public string ToHudSegment() {
        return $"{label}: {reason}";
    }
}

public struct SquadCompositionPreview {
    public readonly string firepowerLabel;
    public readonly string firepowerTip;
    public readonly string defenseLabel;
    public readonly string defenseTip;
    public readonly string rangeLabel;
    public readonly string rangeTip;
    public readonly string positionLabel;
    public readonly string positionTip;
    public readonly int readinessScore;

    public SquadCompositionPreview(
        string firepowerLabel,
        string firepowerTip,
        string defenseLabel,
        string defenseTip,
        string rangeLabel,
        string rangeTip,
        string positionLabel,
        string positionTip,
        int readinessScore = 0
    ) {
        this.firepowerLabel = firepowerLabel;
        this.firepowerTip = firepowerTip;
        this.defenseLabel = defenseLabel;
        this.defenseTip = defenseTip;
        this.rangeLabel = rangeLabel;
        this.rangeTip = rangeTip;
        this.positionLabel = positionLabel;
        this.positionTip = positionTip;
        this.readinessScore = readinessScore;
    }

    public SquadReasonChip[] GetReasonChips() {
        return new[] {
            new SquadReasonChip("firepower", firepowerLabel, firepowerTip),
            new SquadReasonChip("survival", defenseLabel.Replace("Defense", "Survival"), defenseTip),
            new SquadReasonChip("range", rangeLabel, rangeTip),
            new SquadReasonChip("position", positionLabel, positionTip),
        };
    }

    // Four short chip labels plus only the most urgent reason, so the line stays scannable.
    public string ToHudLabels() {
        SquadReasonChip[] chips = GetReasonChips();
        return $"{chips[0].label} / {chips[1].label} / {chips[2].label} / {chips[3].label}";
    }

    public string ToHudLine() {
        SquadReasonChip[] chips = GetReasonChips();
        string tip = defenseLabel == "Defense C" ? defenseTip
            : firepowerLabel == "Firepower C" ? firepowerTip
            : positionTip;
        return $"Ready {readinessScore}/100  |  {chips[0].label} / {chips[1].label} / {chips[2].label} / {chips[3].label}  |  {tip}";
    }
}

public static class CombatAdvisorLogic {
    public const string DefaultBossTip = "활성 부위를 조준하세요 · 먼저 장갑을 파괴하세요";
    public const string ReadySquadTip = "분대 준비 완료 · 조준점을 약점으로 드래그하세요";

    public static string GetBossPartTip(BossPartHudState[] states) {
        if (states == null || states.Length == 0) return DefaultBossTip;
        foreach (var state in states)
            if (state.partId == "HEAD" && state.isDestroyed)
                return HasActivePart(states, "CORE") ? "충격파 차단 · 코어에 집중 사격!" : "충격파 차단 · 다음은 흉부 장갑 파괴";

        if (HasActivePart(states, "CORE")) return "코어 노출 · 전원 집중 사격!";
        if (HasActivePart(states, "CHEST")) return "흉부 장갑을 파괴하면 코어가 드러납니다";
        if (HasActivePart(states, "LEG_L") || HasActivePart(states, "LEG_R")) return "다리를 공격하면 보스의 접근이 느려집니다";
        if (HasActivePart(states, "ARM_L") || HasActivePart(states, "ARM_R")) return "팔을 파괴하면 보스의 공격이 느려집니다";
        if (HasActivePart(states, "HEAD")) return "머리 약점 노출 · 정밀 사격이 유효합니다";

        return DefaultBossTip;
    }

    public static string GetSquadTip(int reloadingCount, int downCount) {
        if (downCount > 0) {
            return $"대원 {downCount}명 전투불능 · 방벽을 지키세요";
        }
        if (reloadingCount >= 2) return $"{reloadingCount}명 재장전 중 · 준비된 대원의 조준점을 옮기세요";
        if (reloadingCount == 1) return "1명 재장전 중 · 다른 대원으로 사격을 이어가세요";
        return ReadySquadTip;
    }

    public static SquadCompositionPreview GetSquadCompositionPreview(SquadMemberConfigSO[] squadConfigs) {
        if (squadConfigs == null || squadConfigs.Length == 0) {
            return new SquadCompositionPreview(
                "Firepower C", "No squad data: confirm deployed members.",
                "Defense C", "No squad data: survival risk unknown.",
                "Range Unknown", "No weapon range data: confirm deployed members.",
                "Position Unknown", "No aim plan: assign roles before wave start."
            );
        }

        int count = 0;
        int totalHp = 0;
        float totalDps = 0f;
        float minRange = float.MaxValue;
        float maxRange = 0f;
        bool targetsCoreOrChest = false;
        bool hasWeakPartSpecial = false;
        bool hasCloseControl = false;

        for (int i = 0; i < squadConfigs.Length; i++) {
            var config = squadConfigs[i];
            if (config == null) continue;

            count++;
            totalHp += config.hp;
            totalDps += EstimateDps(config.weapon);

            float range = config.weapon != null && config.weapon.maxRange > 0f
                ? config.weapon.maxRange
                : GameConfig.DEFAULT_MAX_RANGE;
            if (range < minRange) minRange = range;
            if (range > maxRange) maxRange = range;

            if (TargetsPart(config, "CORE") || TargetsPart(config, "CHEST")) targetsCoreOrChest = true;
            if (IsWeakPartSpecial(config.special)) hasWeakPartSpecial = true;
            if (config.special == SpecialType.CloseSplash || config.special == SpecialType.RocketSplash) {
                hasCloseControl = true;
            }
        }

        if (count == 0) {
            return new SquadCompositionPreview(
                "Firepower C", "No squad data: confirm deployed members.",
                "Defense C", "No squad data: survival risk unknown.",
                "Range Unknown", "No weapon range data: confirm deployed members.",
                "Position Unknown", "No aim plan: assign roles before wave start."
            );
        }

        float averageDps = totalDps / count;
        float averageHp = (float)totalHp / count;
        string firepowerLabel = averageDps >= 28f ? "Firepower A" : averageDps >= 18f ? "Firepower B" : "Firepower C";
        string defenseLabel = averageHp >= 800f ? "Defense A" : averageHp >= 600f ? "Defense B" : "Defense C";
        bool mixedRange = maxRange - minRange >= 10f;
        string rangeLabel = mixedRange ? "Range Mixed" : maxRange >= 16f ? "Range Long" : "Range Close";
        string positionLabel = mixedRange && targetsCoreOrChest
            ? "Position Split"
            : targetsCoreOrChest
                ? "Position Focus"
                : hasCloseControl
                    ? "Position Screen"
                    : "Position Flexible";

        string firepowerTip = firepowerLabel == "Firepower A" && hasWeakPartSpecial && targetsCoreOrChest
            ? "Weak-part burst squad: open CHEST/CORE early."
            : firepowerLabel == "Firepower C"
                ? "Low damage squad: stagger reloads and save burst for exposed parts."
                : "Balanced damage: rotate aim lines before reloads overlap.";

        string defenseTip = defenseLabel == "Defense C"
            ? "Thin survival pool: keep one aim line on minion cover."
            : defenseLabel == "Defense B"
                ? "Stable line: avoid stacking all members on boss parts."
                : "Durable line: can hold longer boss-part focus windows.";

        string rangeTip = mixedRange
            ? "Mixed ranges: assign front and back lanes before combat."
            : rangeLabel == "Range Long"
                ? "Long range: preserve distance while parts are exposed."
                : "Close range: prepare cover before breach pressure.";

        string positionTip = mixedRange && targetsCoreOrChest
            ? "Mixed range: front slots cover minions while long range marks CORE."
            : targetsCoreOrChest
                ? "Weak-part focus: keep one cover role while CORE shooters commit."
                : hasCloseControl
                    ? "Front screen: let splash users intercept minions near the wall."
                    : "Flexible roles: assign one cover lane before wave start.";

        int readinessScore = 35;
        readinessScore += firepowerLabel == "Firepower A" ? 25 : firepowerLabel == "Firepower B" ? 16 : 8;
        readinessScore += defenseLabel == "Defense A" ? 20 : defenseLabel == "Defense B" ? 13 : 6;
        if (targetsCoreOrChest) readinessScore += 10;
        if (hasWeakPartSpecial || hasCloseControl) readinessScore += 10;
        readinessScore = readinessScore > 100 ? 100 : readinessScore;
        return new SquadCompositionPreview(
            firepowerLabel, firepowerTip,
            defenseLabel, defenseTip,
            rangeLabel, rangeTip,
            positionLabel, positionTip,
            readinessScore
        );
    }

    // Minions per second from the real WaveSystem phase table: average spawn count / interval.
    private const float LightPressureRate = 0.6f;
    private const float RisingPressureRate = 1.5f;
    private const float HeavyPressureRate = 2.5f;

    public static string GetWavePressureAdvice(WaveSystem.PhaseParams phase, SquadMemberConfigSO[] squadConfigs, bool isUpcoming,
        System.Collections.Generic.ISet<string> downMemberIds = null) {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        float interval = phase.interval > 0f ? phase.interval : 1f;
        float rate = (phase.countMin + phase.countMax) * 0.5f / interval;
        string tier = rate < LightPressureRate ? "약함"
            : rate < RisingPressureRate ? "증가"
            : rate < HeavyPressureRate ? "강함"
            : "군집";

        bool berserkerLeads = phase.berserkerW >= phase.spitterW;
        float threatWeight = berserkerLeads ? phase.berserkerW : phase.spitterW;
        float totalWeight = phase.runnerW + phase.berserkerW + phase.spitterW;
        string threat = threatWeight > 0f && totalWeight > 0f
            ? string.Format(inv, " ({0} {1:0}%)", berserkerLeads ? "돌격병" : "산성병", threatWeight / totalWeight * 100f)
            : string.Empty;

        string pressure = string.Format(inv, "{0} {1} {2}-{3}/{4:0.#}초{5}",
            isUpcoming ? "다음:" : "현재:", tier, phase.countMin, phase.countMax, interval, threat);
        return $"{pressure} - {GetPressureRoleTip(tier, squadConfigs, downMemberIds)}";
    }

    private static string GetPressureRoleTip(string tier, SquadMemberConfigSO[] squadConfigs,
        System.Collections.Generic.ISet<string> downMemberIds) {
        string splash = null;
        string cover = null;
        string first = null;
        if (squadConfigs != null) {
            for (int i = 0; i < squadConfigs.Length; i++) {
                var config = squadConfigs[i];
                if (config == null || (downMemberIds != null && downMemberIds.Contains(config.id))) continue;
                string name = string.IsNullOrEmpty(config.label) ? config.id : config.label;
                if (first == null) first = name;
                bool hasSplash = config.weapon != null && config.weapon.splashRadius > 0f
                    && (config.special != SpecialType.RocketSplash || config.specialVal > 0f);
                if (splash == null && hasSplash) splash = name;
                if (cover == null && !IsWeakPartSpecial(config.special)) cover = name;
            }
        }

        if (first == null) return "접근 전에 잡졸 저지 역할을 정하세요";
        if (tier == "약함") return "전원 보스 부위 집중";
        if (splash != null) return $"{splash} 범위 공격으로 잡졸 저지 · 나머지는 부위 집중";
        string coverName = cover ?? first;
        return tier == "군집"
            ? $"범위 공격 없음 · {coverName} 외 1명 잡졸 저지"
            : $"범위 공격 없음 · {coverName} 잡졸 저지";
    }

    private static bool IsWeakPartSpecial(SpecialType special) {
        return special == SpecialType.WeakpointBonus || special == SpecialType.BurstAccuracy || special == SpecialType.WeakpointMark;
    }

    // These are end-state observations, not a history of hits, reload gaps or loss causes.
    public static WaveResultSummary GetWaveResultSummary(bool isWin, float bossHpRatio, float wallHpRatio, int downCount, int reloadingCount) {
        bossHpRatio = Clamp01(bossHpRatio);
        wallHpRatio = Clamp01(wallHpRatio);
        string observed = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "종료 상태: 보스 HP {0:0}% · 방벽 HP {1:0}% · 전투불능 {2}명",
            bossHpRatio * 100f, wallHpRatio * 100f, downCount);
        string cue = $"종료 시 재장전 {reloadingCount}명 · 원인은 아직 확정되지 않았습니다";

        if (isWin) {
            bool survivalRisk = downCount > 0 || wallHpRatio < 0.45f;
            return new WaveResultSummary(
                survivalRisk ? "승리 · 생존 주의" : "승리 · 작전 완료",
                observed,
                survivalRisk
                    ? "다음 시도: 한 명을 잡졸 저지에 배치해 비교하세요"
                    : "다음 시도: 코어가 노출되면 집중 사격을 시험하세요",
                cue
            );
        }

        if (wallHpRatio <= 0f || downCount >= 2 || wallHpRatio <= 0.25f) {
            return new WaveResultSummary(
                wallHpRatio <= 0f ? "패배 · 방벽 파괴" : "패배 · 생존 위험",
                observed,
                "다음 시도: 잡졸 저지와 부위 공격 역할을 나눠 보세요",
                cue
            );
        }

        return new WaveResultSummary(
            bossHpRatio >= 0.55f ? "패배 · 보스 체력 잔존" : "패배 · 작전 미완료",
            observed,
            reloadingCount >= 2
                ? "다음 시도: 재장전이 겹친다면 사격 역할을 나눠 보세요"
                : "다음 시도: 코어가 노출되면 스킬을 집중해 비교하세요",
            cue
        );
    }

    private static float EstimateDps(WeaponConfig weapon) {
        if (weapon == null) return 0f;
        float pellets = weapon.pellets > 0 ? weapon.pellets : 1f;
        float burstDamage = weapon.damage * pellets;
        float reload = weapon.reloadTime > 0f ? weapon.reloadTime : 1f;
        float magazine = weapon.magazineSize > 0 ? weapon.magazineSize : 1f;
        float fireRate = weapon.fireRate > 0f ? weapon.fireRate : 1f;
        float cycleSeconds = (magazine / fireRate) + reload;
        return cycleSeconds > 0f ? burstDamage * magazine / cycleSeconds : burstDamage;
    }

    private static bool TargetsPart(SquadMemberConfigSO config, string partId) {
        if (config == null || config.aimPriority == null) return false;
        for (int i = 0; i < config.aimPriority.Length; i++) {
            if (config.aimPriority[i] == partId) return true;
        }
        return false;
    }

    private static bool HasActivePart(BossPartHudState[] states, string id) {
        for (int i = 0; i < states.Length; i++) {
            if (states[i].partId == id && states[i].isActive && !states[i].isDestroyed && states[i].hp > 0f) {
                return true;
            }
        }
        return false;
    }

    private static float Clamp01(float value) {
        if (value < 0f) return 0f;
        if (value > 1f) return 1f;
        return value;
    }

    private static string FormatMemberCount(int count) {
        if (count <= 0) return "No members";
        if (count == 1) return "One member";
        if (count == 2) return "Two members";
        if (count == 3) return "Three members";
        return $"{count} members";
    }
}
