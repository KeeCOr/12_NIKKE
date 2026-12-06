# Audio Assets (monster)

Audio layer assembled 2026-09-08 from a Kenney Music Loops CC0 track and original deterministic 44.1kHz PCM WAV SFX.

- `bgm_loop.ogg`: Kenney Music Loops CC0 — `Infinite Descent` (renamed for runtime use)
- `ui_click.wav`: input feedback
- `action_primary.wav`: primary action
- `danger_warning.wav`: danger cue
- `transition.wav`: state transition
- `result_success.wav`: success result
- `result_failure.wav`: failure result

Licenses: `KENNEY_MUSIC_LOOPS_LICENSE.txt` for BGM and `LICENSE.txt` for the generated SFX.

## Event feedback pack — 2026-12-03

Seven additional original deterministic 44.1 kHz mono PCM WAV files give the actual combat events distinct feedback without changing combat rules, timing, or saves:

- `sfx_gunshot.wav` — `OnFireBullet`
- `sfx_reload.wav` — `OnReloadComplete`
- `sfx_explosion.wav` — `OnBombActivated`
- `sfx_boss_attack.wav` — `OnBossAttack`
- `sfx_boss_enrage.wav` — `OnBossEnraged`
- `sfx_victory.wav` — `OnGameEnded(true)`
- `sfx_defeat.wav` — `OnGameEnded(false)`

`RuntimeAudioDirector` owns mute, volume, pitch variation, and BGM ducking; `AudioManager` routes the existing events through that path, so `Game.unity` does not need serialized clip assignments. `event_sfx_manifest_20261203.json` records the exact hashes, event mapping, method, and reference boundary. Recreate the same bytes with `node tools/generate_event_sfx.cjs` from the project root. The synthesizer uses only mathematical oscillators and seeded noise—no recorded samples or third-party game audio.
