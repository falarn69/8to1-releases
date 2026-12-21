// 8to1. Original button sounds synthesized from noise, modes and pulse waves.
// Node 18+, no packages or samples. Run "node synth.mjs" to render to this
// directory or "node synth.mjs --check" to verify the existing six files.
import { readFileSync, writeFileSync } from 'node:fs';
import { strict as assert } from 'node:assert';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import { createHash } from 'node:crypto';

const dir = dirname(fileURLToPath(import.meta.url));
const checking = process.argv.includes('--check');
const sr = 44100;
const tau = 2 * Math.PI;
const { sin, cos, exp, pow, min, max, abs, sqrt } = Math;
const db = a => 20 * Math.log10(max(a, 1e-10));
const ms = t => Math.round(sr * t / 1000);
const buffer = n => new Float64Array(n);
const clamp = x => max(0, min(1, x));
const ease = x => (1 - cos(Math.PI * clamp(x))) * .5;

function seeded(seed) {
  return () => {
    seed ^= seed << 13;
    seed ^= seed >>> 17;
    seed ^= seed << 5;
    return (seed >>> 0) / 2147483648 - 1;
  };
}

// Superpose a single hit at "at" ms. Oscillator times below are in seconds.
function hit(dst, at, length, fn) {
  const start = ms(at);
  const n = min(ms(length), dst.length - start);
  for (let i = 0; i < n; i++) {
    dst[start + i] += fn(i / sr) * ease((n - 1 - i) / ms(8));
  }
}

// Diffuse impact texture from a few adjacent filtered noise bands.
function texture(seed) {
  const noise = seeded(seed);
  let low = 0, mid = 0, high = 0;
  return () => {
    const n = noise();
    low += .061 * (n - low);
    mid += .293 * (n - mid);
    high += .612 * (n - high);
    return (mid - low) + .21 * (high - mid);
  };
}

function woodKey(dst, at, gain, pitch, seed) {
  const rasp = texture(seed);
  const modes = [
    // natural frequency, amplitude, decay, initial phase
    [241, .51, .014, -.25], [483, .76, .019, -.41],
    [809, .40, .012, .52], [1290, .34, .0105, .15],
    [1891, .25, .0078, -.76], [2518, .14, .0057, -.15],
    [3125, .075, .0041, -.65],
  ];
  hit(dst, at, 99, t => {
    const bend = pitch * (t + .00022 * (1 - exp(-t / .003)));
    let s = .51 * exp(-t / .0066) * rasp();
    for (const [f, a, d, p] of modes)
      s += a * sin(tau * f * bend + p) * exp(-t / d);
    return gain * ease(t / .0008) * s;
  });
  // Soft release of the key.
  hit(dst, at + 16, 40, t => gain * ease(t / .00066) * exp(-t / .0057) *
    (.24 * sin(tau * pitch * 641 * t) + .17 * sin(tau * pitch * 1638 * t) + .29 * rasp()));
}

function wood(confirm) {
  const dst = buffer(ms(confirm ? 164 : 100));
  if (confirm) {
    woodKey(dst, 0, .77, .87, 20261219);
    woodKey(dst, 62, 1.0, 1.18, 814567);
  } else woodKey(dst, 0, 1, 1, 428173);
  return dst;
}

function droplet(dst, at, pitch, gain) {
  const spray = texture(768129);
  hit(dst, at, 127, t => {
    // Integrate an exponentially rising frequency to keep phase continuous.
    const phase = tau * pitch * (924 * t - 602 * .016 * (1 - exp(-t / .016)));
    const pluck = sin(phase) + .18 * sin(phase * 2.003) * exp(-t / .016)
      + .09 * sin(phase * 3.04) * exp(-t / .012);
    const body = .20 * sin(phase / 2) * exp(-t / .034);
    const air = .14 * exp(-t / .006) * spray();
    return gain * ease(t / .0028) * (pluck * exp(-t / .025) + body + air);
  });
}

function drop(confirm) {
  const dst = buffer(ms(confirm ? 210 : 128));
  if (confirm) {
    droplet(dst, 0, .80, .73);
    droplet(dst, 78, 1.065, 1);
  } else droplet(dst, 0, .94, 1);
  return dst;
}

function coin(dst, at, length, freq, gain) {
  hit(dst, at, length, t => {
    const p = tau * freq * t;
    const pulse = sin(p) + .32 * sin(p * 2) + .16 * sin(3 * p)
      + .105 * sin(p * 5) + .05 * sin(p * 7);
    const sub = .31 * sin(p / 2) - .034 * sin(p * 1.5);
    return gain * ease(t / .002) * (.2 + .8 * exp(-t / .034)) * (pulse + sub);
  });
}

function arcade(confirm) {
  const dst = buffer(ms(confirm ? 174 : 92));
  if (confirm) {
    coin(dst, 0, 50, 329.6276, .76);
    coin(dst, 43, 51, 493.8833, .88);
    coin(dst, 87, 84, 659.2551, 1);
  } else {
    coin(dst, 0, 38, 493.8833, 1);
    coin(dst, 31, 59, 329.6276, .80);
  }
  return dst;
}

function rms(x) {
  return sqrt(x.reduce((s, v) => s + v * v, 0) / x.length);
}
function peak(x) {
  return x.reduce((p, v) => max(p, abs(v)), 0);
}
// K-weighting at 44.1 kHz. A relative level reference for short sounds,
// distinct from gated integrated loudness measurements for longer audio.
function weighted(x) {
  const filter = (input, a, b, c, d, e) => {
    const y = buffer(input.length);
    let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
    for (let i = 0; i < y.length; i++) {
      y[i] = a * input[i] + b * x1 + c * x2 - d * y1 - e * y2;
      x2 = x1; x1 = input[i]; y2 = y1; y1 = y[i];
    }
    return y;
  };
  const shelf = filter(x, 1.53084123, -2.65097999, 1.16907908, -1.66365511, .71259543);
  return filter(shelf, 1, -2, 1, -1.98916967, .98919904);
}

function render(x) {
  // Gentle transient rounding, then match the average perceived level.
  const pole = exp(-tau * 42 / sr);
  let low = 0;
  const saturated = x.map((v, i) => {
    const sample = Math.tanh(1.40 * v);
    low = pole * low + (1 - pole) * sample;
    return (sample - low) * ease((x.length - 1 - i) / ms(3));
  });
  const scale = min(pow(10, -17.5 / 20) / rms(weighted(saturated)), .71 / peak(saturated));
  const audio = saturated.map(v => scale * v);
  const out = Buffer.alloc(44 + x.length * 2);
  out.write('RIFF', 0);
  out.writeUInt32LE(out.length - 8, 4);
  out.write('WAVEfmt ', 8);
  out.writeUInt32LE(16, 16);
  out.writeUInt16LE(1, 20);
  out.writeUInt16LE(1, 22);
  out.writeUInt32LE(sr, 24);
  out.writeUInt32LE(sr * 2, 28);
  out.writeUInt16LE(2, 32);
  out.writeUInt16LE(16, 34);
  out.write('data', 36);
  out.writeUInt32LE(x.length * 2, 40);
  const rand = seeded(471108);
  for (let i = 0; i < audio.length; i++) {
    const dither = (rand() + rand()) * .5;
    const sample = audio[i] === 0 ? 0 : Math.round(audio[i] * 32767 + dither);
    out.writeInt16LE(sample, 44 + 2 * i);
  }
  return out;
}

function measure(wav) {
  assert.equal(wav.toString('ascii', 0, 4), 'RIFF');
  assert.equal(wav.readUInt32LE(4), wav.length - 8);
  assert.equal(wav.toString('ascii', 8, 16), 'WAVEfmt ');
  assert.equal(wav.readUInt16LE(20), 1);
  assert.equal(wav.readUInt16LE(22), 1);
  assert.equal(wav.readUInt32LE(24), sr);
  assert.equal(wav.readUInt16LE(34), 16);
  assert.equal(wav.readUInt32LE(40), wav.length - 44);
  const y = buffer((wav.length - 44) / 2);
  for (let i = 0; i < y.length; i++) y[i] = wav.readInt16LE(44 + 2 * i) / 32768;
  const dc = y.reduce((s, v) => s + v, 0) / y.length;
  const avg = db(rms(weighted(y)));
  assert(y[0] === 0 && y[y.length-1] === 0, 'nonzero boundary');
  assert(peak(y) <= .711, 'peak too high');
  assert(abs(dc) <= .002, 'excessive DC bias');
  assert(avg > -21 && avg < -16, 'level mismatch: ' + avg);
  assert(y.length > ms(75) && y.length < ms(230), 'unexpected length');
  return {
    durationMs: Math.round(y.length * 1000 / sr),
    peakDbFS: +db(peak(y)).toFixed(2),
    rmsDbFS: +db(rms(y)).toFixed(2),
    kWeightedRmsDb: +avg.toFixed(2),
    mean: +dc.toFixed(6),
    sha256: createHash('sha256').update(wav).digest('hex'),
  };
}

const report = {};
for (const [name, make] of Object.entries({ wood, drop, arcade })) {
  for (const confirm of [false, true]) {
    const file = name + (confirm ? '-confirm' : '-nav') + '.wav';
    const data = render(make(confirm));
    if (!checking) writeFileSync(join(dir, file), data);
    const actual = readFileSync(join(dir, file));
    assert(actual.equals(data), file + ' differs from source');
    report[file] = measure(actual);
    console.log(file, report[file].durationMs + ' ms, peak', report[file].peakDbFS, 'dBFS, weighted RMS', report[file].kWeightedRmsDb, 'dB');
  }
}
assert.equal(new Set(Object.values(report).map(v => v.sha256)).size, 6);
if (!checking) writeFileSync(join(dir, 'metrics.json'), JSON.stringify(report, null, 2) + '\n');
