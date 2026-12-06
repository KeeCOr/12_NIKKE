#!/usr/bin/env node
/*
 * Generates original, deterministic 44.1 kHz mono PCM WAV feedback for
 * SquadVsMonster. It uses mathematical oscillators/noise only; no sample,
 * recording, or third-party game audio is read by this tool.
 */
const crypto = require('crypto');
const fs = require('fs');
const path = require('path');

const sampleRate = 44100;
const outDir = path.resolve(__dirname, '..', 'Assets', 'Resources', 'Audio', 'generated');
const manifestPath = path.join(outDir, 'event_sfx_manifest_20261203.json');

function seededNoise(seed) {
  let state = seed >>> 0;
  return () => {
    state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
    return state / 4294967296 * 2 - 1;
  };
}

function env(u, attack, decay) {
  if (u < 0 || u > 1) return 0;
  return Math.min(1, u / attack) * Math.pow(1 - u, decay);
}

function click(t, at, amount, noise) {
  const local = t - at;
  return local < 0 ? 0 : noise() * amount * Math.exp(-local * 72);
}

function phaseTone(t, fromHz, toHz, seconds) {
  const ratio = Math.min(1, Math.max(0, t / seconds));
  const cycles = fromHz * t + (toHz - fromHz) * seconds * ratio * ratio / 2;
  return Math.sin(Math.PI * 2 * cycles);
}

function render(spec) {
  const total = Math.round(spec.seconds * sampleRate);
  const values = new Float32Array(total);
  const noise = seededNoise(spec.seed);
  for (let index = 0; index < total; index += 1) {
    const t = index / sampleRate;
    const u = t / spec.seconds;
    let value = 0;
    switch (spec.id) {
      case 'sfx_gunshot':
        value = (noise() * 0.64 * Math.exp(-u * 26))
          + (phaseTone(t, 1680, 280, spec.seconds) * 0.36 * Math.exp(-u * 18))
          + (Math.sin(Math.PI * 2 * 92 * t) * 0.13 * Math.exp(-u * 12));
        break;
      case 'sfx_reload':
        value = click(t, 0.018, 0.42, noise) + click(t, 0.115, 0.34, noise) + click(t, 0.268, 0.48, noise);
        value += Math.sin(Math.PI * 2 * 740 * t) * 0.13 * env(u, 0.03, 2.5);
        value += Math.sin(Math.PI * 2 * 1180 * t) * 0.08 * env(u, 0.04, 3.5);
        break;
      case 'sfx_explosion':
        value = Math.sin(Math.PI * 2 * (94 * t - 47 * t * u)) * 0.50 * Math.exp(-u * 4.3);
        value += noise() * 0.42 * Math.exp(-u * 6.7);
        value += phaseTone(t, 980, 180, spec.seconds) * 0.12 * Math.exp(-u * 11);
        break;
      case 'sfx_boss_attack':
        value = phaseTone(t, 190, 74, spec.seconds) * 0.44 * env(u, 0.035, 1.8);
        value += phaseTone(t, 680, 148, spec.seconds) * 0.16 * env(u, 0.02, 3.0);
        value += noise() * 0.22 * Math.exp(-u * 6.5);
        break;
      case 'sfx_boss_enrage':
        value = phaseTone(t, 104, 310, spec.seconds) * 0.28 * env(u, 0.05, 1.4);
        value += phaseTone(t, 156, 465, spec.seconds) * 0.22 * env(u, 0.05, 1.6);
        value += Math.sign(Math.sin(Math.PI * 2 * 5 * t)) * 0.09 * env(u, 0.06, 1.7);
        value += noise() * 0.12 * Math.exp(-u * 4.2);
        break;
      case 'sfx_victory': {
        const notes = [[0.03, 523.25], [0.24, 659.25], [0.45, 783.99]];
        for (const [start, hz] of notes) {
          const local = t - start;
          if (local >= 0) value += Math.sin(Math.PI * 2 * hz * local) * 0.27 * Math.min(1, local / 0.018) * Math.exp(-local * 4.2);
        }
        value += Math.sin(Math.PI * 2 * 1318.51 * t) * 0.06 * env(u, 0.03, 1.7);
        break;
      }
      case 'sfx_defeat': {
        const notes = [[0.015, 246.94], [0.225, 174.61]];
        for (const [start, hz] of notes) {
          const local = t - start;
          if (local >= 0) value += Math.sin(Math.PI * 2 * hz * local) * 0.34 * Math.min(1, local / 0.025) * Math.exp(-local * 3.4);
        }
        value += noise() * 0.10 * Math.exp(-u * 7);
        break;
      }
      default:
        throw new Error(`Unknown SFX id: ${spec.id}`);
    }
    values[index] = value;
  }
  let peak = 0;
  for (const value of values) peak = Math.max(peak, Math.abs(value));
  const gain = peak > 0 ? Math.min(0.84 / peak, 1) : 1;
  const pcm = Buffer.alloc(44 + values.length * 2);
  pcm.write('RIFF', 0, 'ascii');
  pcm.writeUInt32LE(pcm.length - 8, 4);
  pcm.write('WAVE', 8, 'ascii');
  pcm.write('fmt ', 12, 'ascii');
  pcm.writeUInt32LE(16, 16);
  pcm.writeUInt16LE(1, 20);
  pcm.writeUInt16LE(1, 22);
  pcm.writeUInt32LE(sampleRate, 24);
  pcm.writeUInt32LE(sampleRate * 2, 28);
  pcm.writeUInt16LE(2, 32);
  pcm.writeUInt16LE(16, 34);
  pcm.write('data', 36, 'ascii');
  pcm.writeUInt32LE(values.length * 2, 40);
  for (let i = 0; i < values.length; i += 1) pcm.writeInt16LE(Math.round(Math.max(-1, Math.min(1, values[i] * gain)) * 32767), 44 + i * 2);
  return pcm;
}

const specs = [
  { id: 'sfx_gunshot', event: 'OnFireBullet', seconds: 0.16, seed: 0x119a04c1, role: 'short weapon report, distinct from UI action' },
  { id: 'sfx_reload', event: 'OnReloadComplete', seconds: 0.36, seed: 0x229a04c1, role: 'three-step mechanical reload closure' },
  { id: 'sfx_explosion', event: 'OnBombActivated', seconds: 0.56, seed: 0x339a04c1, role: 'low tactical strike with a short debris tail' },
  { id: 'sfx_boss_attack', event: 'OnBossAttack', seconds: 0.48, seed: 0x449a04c1, role: 'heavy hostile telegraph / impact' },
  { id: 'sfx_boss_enrage', event: 'OnBossEnraged', seconds: 0.76, seed: 0x559a04c1, role: 'rising two-layer warning' },
  { id: 'sfx_victory', event: 'OnGameEnded(true)', seconds: 0.82, seed: 0x669a04c1, role: 'compact upward confirmation' },
  { id: 'sfx_defeat', event: 'OnGameEnded(false)', seconds: 0.72, seed: 0x779a04c1, role: 'compact downward failure marker' },
];

const targets = [...specs.map(spec => path.join(outDir, `${spec.id}.wav`)), manifestPath];
const existing = targets.filter(file => fs.existsSync(file));
if (existing.length) throw new Error(`Refusing to overwrite existing generated outputs: ${existing.join(', ')}`);

fs.mkdirSync(outDir, { recursive: true });
const created = [];
try {
  const files = specs.map(spec => {
    const file = path.join(outDir, `${spec.id}.wav`);
    const buffer = render(spec);
    fs.writeFileSync(file, buffer, { flag: 'wx' });
    created.push(file);
    return {
      file: `Assets/Resources/Audio/generated/${spec.id}.wav`,
      cue: spec.id,
      event: spec.event,
      role: spec.role,
      seconds: spec.seconds,
      sample_rate_hz: sampleRate,
      channels: 1,
      bit_depth: 16,
      bytes: buffer.length,
      sha256: crypto.createHash('sha256').update(buffer).digest('hex'),
    };
  });
  const manifest = {
    project: '12_NIKKE / SquadVsMonster',
    generated_at: '2026-12-03',
    generator: 'tools/generate_event_sfx.cjs',
    generation_method: 'Original deterministic mathematical oscillators and seeded noise. No recordings, samples, external game audio, or third-party waveform data are used.',
    reference: {
      game: 'GODDESS OF VICTORY: NIKKE',
      source: 'https://nikke-en.com/',
      inspected_scope: 'Official site identifies it as an RPG Shooter. This pack adopts only the event hierarchy of readable tactical shooter feedback.',
      excluded: 'No original-game audio, music, voices, samples, waveforms, branding, or character material is copied or included.'
    },
    integration: 'RuntimeAudioDirector loads each cue from Resources and AudioManager maps the existing GameEvents without editing the dirty Game.unity scene.',
    license: 'CC0-1.0; see Assets/Resources/Audio/generated/LICENSE.txt',
    files,
  };
  fs.writeFileSync(manifestPath, `${JSON.stringify(manifest, null, 2)}\n`, { flag: 'wx' });
  created.push(manifestPath);
  console.log(JSON.stringify(manifest, null, 2));
} catch (error) {
  for (const file of created.reverse()) if (fs.existsSync(file)) fs.unlinkSync(file);
  throw error;
}
