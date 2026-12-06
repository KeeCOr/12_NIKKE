# Shard Recruitment Implementation Plan

> Use superpowers:subagent-driven-development for scoped rules implementation and independent final review. Preserve existing dirty work; no commit/push/publication.

**Goal:** Implement fragment-only recruitment, manual unlock/promotion and old-progress preservation in the current8-member local game.
**Architecture:** ShardRules adds versioned progress/migration, deterministic receipt transactions and progression rules. CampaignRuntime prepares a durable result/ticket debit then resolves exact receipt to shards. UI displays pool odds, receipts, costs and real combat growth. Stable IDs retained.
**Tech Stack:** Unity2022.3.62f3 C#/uGUI/NUnit, no dependency.
**Spec:** approved shard section9 of docs/superpowers/specs/2026-11-06-city-squad-melee-view-design.md; user requested implementation2026-11-06.

## Constraints and rulings
- User implementation approval applies to shard system. Domestic/overseas new art, melee and dialogue tutorial remain separate pending designs; do not claim them implemented.
- Current8 roster gets domestic city display names while stable IDs/portraits remain. Future roster length expansion is not faked by adding nonfunctional entries.
- New progress/migrated saves receive3 free recruitment tickets once. Winning campaign/valid repeat operation yields1 ticket, training/defeat0.
- Equal probability each8 city (12.5%). Stack distribution5/10/20 with70%/25%/5%; display joint odds and no guarantee. Actual purchases absent.
- Manual unlock20 shards ->1star; promote1→2:20,2→3:40,3→4:60,4→5:100. Stars add base HP/damage4%perstar above1. Ability rank1/2/3 at1/3/5stars, max with one-time oldLv3/6 ability floor.
- Milestones award20 targeted shards once: firstA alpha,firstB foxtrot,firstC bravo,defense90 golf,parts3 hotel. Old owned units/claimed milestone state preserved without retroactive double rewards.

## Review focus
- Crash/savefail between reserved result and shard credit must retain same draw/ticket exactlyonce.
- Missing legacy fields cannot reset owned units, level, weapon, wallet or acquired abilities.
- Normalization cannot resurrect empty inline JSON receipts or mint ticket/shard rewards repeatedly.
- Promotion/receipt stats must come from run snapshot; training fixedLv5/star1/rank2 no rewards.
- Old achievement auto-recruit paths must not bypass manual shard consumption in new system.

## Task1 Rules/save (worker exclusive)
Files CampaignProgress.cs,CampaignSave.cs,ShardRules.cs,EditMode/ShardRulesTests.cs, existing CampaignProgressTests.cs updates for intentional semanticchange.
- [x] Write red tests: migration idempotent/oldabilityfloor;city-specificshards;unlock20;promotecost/cap;noinsufficientdebit;draw ticket/resultprepare/resolution exactonce;targetedmilestoneonce; save roundtrip/pendingrecover.
- [x] ParentUnity red then implement staticShardRules. Add progress arrays shards,stars,legacyAbilityRankFloor;shardVersion,tickets,pendingDraw,lastDraw,settledDrawIds,shardMilestones. CampaignRun snapshots stars/abilityfloor. Rewardtickets/shards.
- [x] Root executesEditgreen; review.

## Task2 Runtime/UI/combat (root)
Files CampaignRuntime.cs,CampaignUI.cs,CampaignRoster.cs,ResultUI.cs,PlayMode/ShardRecruitmentFlowTests.cs.
- [x] Red missingUIflow test.
- [x] Persist result+ticketdebit beforecredit; retry same pending/unsaved result; no reroll onfailure. Manualunlock/promotion via clone/save transaction.
- [x] 모집·승급 panel:8portraits/shards/stars,odds,receipt,nextcost/abilitypreview,ticketcount;targeted questsources. City names,legacyIDs retained. Growthstats/formation/result show consistent star/ability state.
- [x] BuildConfig/AbilityRankFor consume frozenstars/floor. Trainingfixedrank2.
- [x] Flownew3tickets→draw→receipt→A targeted20→promotion→actualstats/reload;unlockF afterBshardcredit; restart/savefail/legacy tests.

## Task3 Verification/delivery
- [x] Independent scopedreview and fixes. FullEdit/GPUPlay regression,3resolutionrenders, finalcode diff check.
- [x] UpdateKorean MD/HTML,update log,screenindex,resourceinventory;version1.8.1 preview; package-unity.cjs;verifyDLL/hash and8sfinalstartup. Onlyownplayerstop.
- [x] Sharedcontext recordsactual checks and remaining designs; remove own temporaryPNG afterinspection.

## Ledger
- Existing verified branch codex/squad-matchup-20261104 reused, no worktree copy that would omit uncommitted art.

최종 근거/범위 제한: 기존 업데이트 내역서 v1.8.1 절. 최초 디스크 쓰기 전 결과는 프로세스 종료 시 보존 불가.
자체 검토: 정확성4(통제 테스트 범위), 완결성4(현재8인 조각 구현, 다른 디자인 별도), 명확성4, 실행가능성4(최종 EXE), 간결성4.
