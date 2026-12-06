# Command UI / v1.13.0 — 2026-11-29

User asks to improve overall UI design using NIKKE, following accepted1.12 card/skill hierarchy and1.12.1 actual-play fixes. Existing checkout/dirty edits preserved. Implementation continues within the user's requested redesign; no additional approval gate.

Design contract: character-led headquarters, industrial battlefield background reused under graphite overlays, warm-white compact buttons and saffron primary actions, quiet blue information text. Bottom anchored navigation exposes all9 existing destinations. Internal pages retain their existing1008 logical-pixel content layout centered in the wider shell. Selected roster/card states use a common gold edge. Battle card selection uses the same palette; personal skills/modals inherit shared buttons. No combat, saving, recruitment probability, fragment costs or preparation/cover behavior changes.

References inspected: NIKKE App Store developer description https://apps.apple.com/us/app/goddess-of-victory-nikke/id1585915174 (character identity/squad growth); existing reviewed Prydwen beg_1/beg_6 squad/skill stills; GameWith actual lobby screenshot https://img.gamewith.jp/img/cfe54fb057a68b076ec1dca1e6bdc21a.png via https://gamewith.jp/nikke/article/show/372161 (large character behind UI, compact top resources). The lobby reference is cropped and does not verify every menu or a full play session. Adopt hierarchy/character presence/resource strip, adapt bottom dock for this landscape game. Do not copy commercial artwork, logos or menu assets. Existing city cast/map retained. NIKKE's promotional/shop density and portrait-only proportions excluded.

Implementation:
1. CampaignWidgets palette/button roles; remove metal-frame drawing, retain atlas asset/history. Reuse local oblique map as a Resources sprite with new GUID.
2. CampaignUI shell: top identity/page/resources, centered content, bottom nav. Home: enlarged existing representative, mission panel with actual stage/reward, growth shortcut. Formation/growth/recruit/codex/contact surfaces share selection accents and portrait grounding.
3. Combat cards and tutorial footer align to the new shell. Preserve names/callbacks, existing pause and protection rules.
4. Exercise all9 navigation buttons and existing full flow tests; render home/all pages/preparation/HUD3resolutions. Inspect min/default/tall views for text/target overlap. Build single final EXE, record hashes/source/limits and shared context.

Validation pending. No native desktop inputs planned while the user uses the PC; GPU scene renders and real-handler tests are separate evidence from earlier manual play.

## Final verification / complete

- EditMode190/190, non-metrics PlayMode48/48, fresh-process isolated metrics1/1 =239 distinct tests passed. Menu layout test now clicks each of the9 actual navigation handlers, including contacts, at1280×720/1920×1080/1600×1000. Existing full campaign/growth/recruitment/tutorial/skills/cover/preparation flows retained.
- Actual scene GPU renders reviewed: home, formation, growth, recruitment, codex, operations, base, repeat, contacts, skill/supply/preparation/HUD and result views. Detected status-footer overlap on home; moved status to header. Refined selection edges to distinguish selected card from fragment progress.
- Result screenshot at1600×1000 revealed next-adjustment/reward overlap from mixed native/campaign CanvasScalers. Added a geometry regression which failed specifically at1600×1000, then placed campaign result title/reason/next-advice/reward/actions in one canvas. Related campaign/tutorial/personal-skill/shard16/16 passed after fix; results3res reviewed without overlap. This16-test rerun overlaps the239 and is not counted twice.
- One final1.13.0 preview built to D:/CodexOutputs/SquadVsMonster/SquadVsMonster.exe. Game DLL SHA256: f204641a11b3a64909468f58e0235e18d34c7b8d318ca09b633a5d2ff44468ad. Engine launcher SHA alone is unchanged and does not prove game-code updates.
- Final hidden native startup stayed alive8sec, log Error/Exception0; QA actor/QA metrics and noaudio+prelaunch game mute used. Original two campaign files restored with exact hashes; prior mute preference restored. Owned process closed. No new native manual inputs in this turn; earlier1.12.1 manual play is separate evidence.
- No remote push/commit/publication. Existing map resource copied byte-identically with a new importer GUID; no commercial reference asset in product. Unused existing metal atlas retained. All temporary verification/reference PNGs removed after review, none delivered as extra artifacts.

## Self evaluation

Accuracy4/5:239 distinct tests and16 overlapping reruns separated; native check proves startup, not full human play.
Completeness4/5:all9 destinations plus combat popups/result share the new system; all16 combinations and participant usability are not separately reviewed.
Clarity4/5:mission/primary action, selected navigation and shard progress distinguished;9-item footer density still merits user feedback.
Actionability5/5:single final EXE built and original state restored.
Conciseness4/5:reused existing widgets/map/portraits and retained page actions; manual validation record is necessarily longer than user summary.
Overall4.2. Next improvements: participant navigation/contrast review and full manual flow with exclusive desktop input. User agreement expected, without claiming a measured fun/usability gain.
