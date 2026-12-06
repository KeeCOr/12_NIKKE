# Colossal battlefield implementation plan

Goal: Apply the user's approved upper-right colossal enemy / lower-left readable five-member squad concept to 01 전투.
Spec: approved image and user instruction in chat 01a1a526-4b42-7053-a6d1-0bbae40df177, 2026-11-04.
Architecture: retain native Unity scenes, existing art, combat rules and independent sprite animation. A scoped editor pass adjusts the existing scene; boss perspective and squad layout remain explicit runtime configuration. No new dependency or external publication.

## Constraints and review focus
- Preserve existing uncommitted audio, feedback, animation, result and restart work.
- Boss must be large at spawn; active head/chest/leg aiming points must remain visible at opening and wall contact.
- Five squad bodies must fit above the compact bottom HUD at 1280x720 and 1920x1080; retain sprite proportions.
- All seven part HP bindings and emergency/wave advice remain functional; no panel over upper-right entry.
- Keep existing map damage, speed, weapon range, audio, result flow. Update only visual/layout values and accurate part placement if needed.
- Desktop is locked: no desktop input. Verify through native Unity tests and rendered frames; distinguish this from manual input QA.

## Tasks
- [x] Add scene/layout regression tests: compact HUD, squad clearance, opening/near boss target visibility and scale growth; run failing baseline.
- [x] Apply scoped camera, squad and boss framing; compact top HUD, lower-left part strip, bottom cards and airstrike. Add grounded boss shadow/step dust without changing attack timing.
- [x] Run EditMode and PlayMode tests, inspect opening and near rendered frames, batch-fix discovered issues and confirm.
- [x] Update existing Korean MD/HTML design and screen index with verified scope; build to the one established D:/CodexOutputs/SquadVsMonster delivery, verify metadata/hash.


## Completion evidence and rulings
- EditMode70/70; PlayMode14/14; actual native render at 1280x720,1920x1080,1600x1000. Build1.7.3 delivered through existing package script, GPU standalone initialization checked.
- Ruling: preserve uncommitted animation/feedback/audio/result work and implement here because the user directly requested application to the already selected working checkout.
- Ruling: add a shared visible torso anchor and sprite-bounds selection. Independent reviewer found stale logical-root targeting, hidden reticle picking and too-small upper-body click radius; regression tests fail before correction and pass after. Reviewer rechecked and reports no unresolved findings.
- Limitation: direct desktop pointer/drag QA and subjective scale/balance review remain unverified while Windows is locked. Test buttons invoke real UnityEvent paths.
- Self-evaluation: accuracy4 (tests/render/build confirmed; physical pointer QA absent), completeness4 (approved framing applied; balance equivalence unverified), clarity4 (remaining limits documented), actionability4 (one existing EXE path; runtime directory required), conciseness4 (short user handoff; detailed evidence retained here). Mean4.0. Next check: unlock desktop and drag a selected member's reticle onto the visible chest; expected visible lock and damage at that part.


## 2026-11-05 narrow follow-up / natural looming
User requested more visible natural growth during approach. Preserve approved layout. Implement reciprocal-depth1.20→1.95, same-frame movement/scale alignment and body-ground shadows/dust. New actual-walking test failed before fix and passed afterward. Final EditMode70/70, GPU PlayMode15/15. Independent reviewer reports no material issues. Direct physical-input feel and balance equivalence remain unverified. Self-check4/5: objective runtime evidence is strong; subjective perception still needs user play.
