# Native play usability pass — 2026-11-29

Observed 1.12.0 final EXE at 1280×720 using actual mouse input: home → formation → campaign A → skill details (paused correctly) → cover click → first supply → natural victory. No HP/event forcing. Existing saves isolated, mute preference set before launch, -noaudio and QA metrics used.

Findings and scope:
- First supply can be missed while combat immediately advances. Open initial supply before combat on UI launch/retry; later supplies remain voluntary. No balance/reward changes.
- Cover requires held mouse input. Change to explicit click toggle with visible release label; release on focus loss, modal opening, end and scene exit.
- Legacy advisor and result copy is English. Localize displayed advice/results without altering combat thresholds or identifiers.

Verification: reproduce cover regression; test preparation pause/no damage/choice/resume/retry and pause ownership; regression suite; build final; native replay. Preserve original saves/preferences and close owned players.

## Verified result

- Before: actual native1.12.0 home/formation/launch/details/cover/supply/natural victory observed. After: actual native1.12.1 preparation/full ammunition/choice/cover maintained after click/reload/cover release and resumed fire/Korean wave advice observed. Active input was attempted; focus interference prevented confirming its resulting state and final native result/retry. No forced HP or events in native play.
- Red cover regression: completed click expected cover true, actual false. Green6/6. Additional red initial ammunition expected2, actual1; fixed with paused squad Update guard.
- EditMode190/190 + PlayMode48/48 + isolated metrics1/1 =239 distinct passed. Start-button wording followup repeated1 existing test. Final HP followup red label4500/4500 vs expected4950/4950; UI model initialization fix, related16/16 passed. No double-count of repeated tests.
- Actual GPU captures1280×720/1920×1080/1600×1000 reviewed for preparation. Shortened start button to 바로 시작 after1920 clipping found. Full ammunition and scaled initial HP checked; temporary pixel captures removed after review.
- Single final1.12.1 preview built successfully. DLL SHA256: 9f44ad731d140441b7447fd0d811f9666ce02ebc0cad5d8d9c8dca22717daeb0. The engine EXE hash alone does not establish game-code changes.
- Owned native process closed. Original campaign JSON and backup restored with exact pretest SHA256. Test-only mute preference restored to prior absence. No system/browser volume changed, no push/commit/publication.
- Remaining scope: no all16skills or whole-campaign balance/fun certification; post-HP-fix native full loop not reobserved. Full evidence: D:/CodexBuilds/tasks/12-manual-20261129/native-play-report.json.

## Self review

Accuracy4/5: observed inputs and239 distinct tests separated from interrupted native checks; broader final native result/retry remains unobserved.
Completeness4/5: addressed measured preparation/cover/language/initial-ammo/HP-display issues; full roster and participant usability remain outside this pass.
Clarity4/5: explicit 켜기/해제/바로 시작 labels; legacy English part abbreviations remain.
Actionability5/5: one final EXE built and original saves/preferences restored.
Conciseness4/5: changes reuse existing HUD and supply; verification records are detailed. Improvement priority: native end-to-end final retry when desktop input is exclusive; participant usability and balance review. Would the user agree? Expected, with these limits stated.
