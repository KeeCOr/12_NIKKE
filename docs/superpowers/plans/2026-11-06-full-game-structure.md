# Full Game Structure Implementation Plan

> **For agentic workers:** Use superpowers:subagent-driven-development task by task. Preserve all existing uncommitted changes. No commits, push or publishing requested.

**Goal:** Apply all P1–P4 systems from the approved design to the local Unity game.
**Architecture:** Pure serializable progression rules + atomic local save; persistent CampaignRuntime owns menus/run snapshots and routes; scene-local BattleTactics integrates cover, chain and repeat goals. Existing battle art/camera are preserved.
**Tech Stack:** Unity 2022.3.62f3, C#, Unity UI, NUnit. No new dependencies.
**Spec:** docs/superpowers/specs/2026-11-06-game-structure-design.md (user approved all on 2026-11-06).

## Global Constraints
- All P1–P4 included, single local preview EXE at D:/CodexOutputs/SquadVsMonster/SquadVsMonster.exe.
- No commercial art copying. Preserve scene layout, giant boss approach, animation and existing assets.
- New 3 characters require original visual identity; distinguish role overlays and original outfit assets, never label reused portrait as newly painted art.
- No server/payment/account/dependency changes. Existing local save is never silently reset.

## Review Focus
1. Duplicate result/reload must not duplicate rewards or recruit unlocks.
2. Atomic save failure must leave original progress and recoverable run unchanged.
3. Formation reorder must keep correct ID/art/UI/stats associations.
4. Scene changes must clean pause, cover, chain and singleton events.
5. Clock rollback and repeat/dispatch claims must never create negative or duplicate currency.

## Task 1 — Progression, collection, base and repeat rules
Files: Assets/Scripts/Campaign/CampaignProgress.cs, CampaignSave.cs, Assets/Tests/EditMode/CampaignProgressTests.cs.
Interfaces: serializable CampaignProgress with supplies, parts, levels[8], weaponLevels[8], formation[5], loadouts[8], cleared[3], owned[8], pendingRun; CampaignRules pure functions. SaveStore Load/Save uses JsonUtility, tmp+backup atomic replacement. Agent publishes exact API before UI integration.
- [x] Write failing tests for new progress, 150/200/250 first rewards;40/55/70 repeat; no defeat reward; duplicate run;50*level upgrade; cap10; unlock/recruit; 8h idle cap, rollback;30m dispatch once; repeat bonus daily3; save roundtrip/corruption/failed write.
- [x] Parent runs Unity EditMode red, then implementation begins.
- [x] Implement P1–P4 data/rules with transactional mutations only after save success.
- [x] Run EditMode green and review.

## Task 2 — Battle tactics and repeat goals
Files: Assets/Scripts/Campaign/BattleTactics.cs, Entities/Squad/SquadMemberController.cs, Systems/TerrainManager.cs, tests/EditMode/BattleTacticsTests.cs. No other ownership.
Consumes CampaignRuntime.Active (bool), Mode (string campaign/defense/parts/training), StageIndex, StartBattle snapshot. Public BattleTactics.Instance, Energy, ChainStage, ChainRemaining, FocusRemaining, CoverHeld, AutoChain; ActivateStage(int memberSlot), SetCover(bool), DamageMultiplier(string memberId). Root supplies runtime + combat HUD.
- [x] Write red tests for time-capped hit energy, support→break→focus, timeout/dead member, cover/barricade destruction.
- [x] Parent red; implement real hit-charge,8s focus,5s chain step,auto skip,healing/shield/mark roles, cover halts fire while reload continues;90s defense/parts goals, no training rewards.
- [x] All tactics reset between scenes. Parent GPU PlayMode green and review.

## Task 3 — Menus, roster/art, run integration
Files: CampaignRuntime.cs, CampaignUI.cs, CampaignRoster.cs, Core/GameManager.cs, UI/ResultUI.cs, Entities/Squad/SquadRuntimeSpawner.cs, Entities/Boss/BossController.cs, Systems/WaveSystem.cs, Editor/CampaignSetup.cs, PlayMode/CampaignFlowTests.cs. Root owns.
- [x] Write red scene/flow tests; then add Lobby with responsive Canvas (1280x720 reference), persistent manager, real panels for operations/formation/growth/codex/base/repeat.
- [x] Snapshot cloned configs per run (HP/damage/weapon growth+loadout), stage multipliers, five selected units with correct art, cards and first selection.
- [x] Add three original support roster definitions and distinct role/visual accents using project-owned assets; ability implementation in Task2.
- [x] EndGame transactional settlement before Result; proper retry/formation/home, failed save retry UI, abort confirmation; new run IDs;90s modes.
- [x] Base/recruitment/weapon levels/idle/dispatch/daily rewards wired to real rules. Training equalized/no permanent changes.
- [x] End-to-end PlayMode tests for launch, win→reward→grow→B, recruit/formation/chain/cover, reentry and persistence. No tests write user save path.

## Task 4 — Integration, review and delivery
- [x] Independent scoped/final review, fix findings, EditMode+GPU PlayMode all pass.
- [x] Verify UI at3 resolutions, packaged startup/native input, full flow; distinguish long-term balance not certified.
- [x] Update existing Korean MD/HTML GDD, update log, screen index, resource inventory. Version1.8.0 preview, build using package-unity.cjs, verify final payload and stop own test player.
- [x] Shared context records approved whole scope and actual final verification. No push/publish.

## Ledger
- Ruling: reuse verified isolated branch codex/squad-matchup-20261104 and preserve existing dirty edits; new worktree would drop active uncommitted game improvements.
- Ruling: finite local singleplayer preview covers all stages, with numerical tuning explicit proposals; no claims of live-service maturity.

- Tasks1–4: complete — progression/save/collection/base/repeat, tactics/cover/ability ranks,menus/roster/run,134tests/final4/review/package. No commits or publication.
- Ruling: ability ranks atLv3/6 with no additional currency, Codex personal records. Parts bossHPmin1 for90second scoring. Native startup verified; full manual clicks interrupted by user activity.
