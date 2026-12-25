// Pure math: MediaPipe face scores -> avatar expression weights. Check: node studio/test_mapping.js

export const clamp = (v, lo = 0, hi = 1) => Math.min(hi, Math.max(lo, v));

// Frame-rate independent smoothing. tau = seconds to cover ~63% of the gap.
export const ease = (from, to, dt, tau) => from + (to - from) * (1 - Math.exp(-dt / tau));

// MediaPipe blink rests near 0.1 and rarely reaches 1 on a real closed eye.
const blink = (v) => clamp((v - 0.15) / 0.45);

// names: expression names the avatar has. s: {eyeBlinkLeft: 0..1, ...}
export function toExpressions(names, s, strength = 1) {
  const byLower = new Map(names.map((n) => [n.toLowerCase(), n]));
  const get = (k) => s[k] ?? 0;
  const out = {};

  if (byLower.has('jawopen') && byLower.has('mouthsmileleft')) {
    // "Perfect sync" avatar: one shape per tracked face movement.
    for (const key of Object.keys(s)) {
      const name = byLower.get(key.toLowerCase());
      if (!name || key.startsWith('eyeLook')) continue; // gaze goes through the eye bones
      out[name] = key.startsWith('eyeBlink') ? blink(get(key)) : clamp(get(key) * strength);
    }
    return out;
  }

  // Plain VRM avatar: only blinks, five vowels and moods.
  const open = clamp(get('jawOpen') * 1.6 * strength);
  const round = clamp((Math.max(get('mouthPucker'), get('mouthFunnel')) - 0.3) * 1.4 * strength); // pressed lips also score a bit
  const smile = (get('mouthSmileLeft') + get('mouthSmileRight')) / 2;
  const wide = clamp(((get('mouthStretchLeft') + get('mouthStretchRight')) / 2) * strength);
  const plain = {
    blinkLeft: blink(get('eyeBlinkLeft')),
    blinkRight: blink(get('eyeBlinkRight')),
    aa: open * (1 - round) * (1 - wide),
    oh: open * round,
    ou: (1 - open) * round,
    ee: open * (1 - round) * wide,
    // Half strength: full "happy" closes the eyes on many avatars.
    happy: clamp(smile * strength) * 0.5,
    surprised: clamp((get('browInnerUp') - 0.3) * strength) * 0.5,
  };
  for (const [k, v] of Object.entries(plain)) {
    const name = byLower.get(k.toLowerCase());
    if (name) out[name] = v;
  }
  return out;
}

// Eye direction in degrees. +yaw = avatar's own left, +pitch = down.
export function toGaze(s) {
  const get = (k) => s[k] ?? 0;
  const left = (get('eyeLookOutLeft') + get('eyeLookInRight')) / 2;
  const right = (get('eyeLookInLeft') + get('eyeLookOutRight')) / 2;
  const up = (get('eyeLookUpLeft') + get('eyeLookUpRight')) / 2;
  const down = (get('eyeLookDownLeft') + get('eyeLookDownRight')) / 2;
  return { yaw: (left - right) * 35, pitch: (down - up) * 25 };
}

// Camera scores -> controls of the drawn 2D character (character.js).
export function toFace(s, strength = 1) {
  const get = (k) => s[k] ?? 0, avg = (k) => (get(k + 'Left') + get(k + 'Right')) / 2;
  const gaze = toGaze(s);
  return {
    blinkL: blink(get('eyeBlinkLeft')), blinkR: blink(get('eyeBlinkRight')),
    open: clamp((get('jawOpen') - 0.03) * 1.4 * strength),
    round: clamp((Math.max(get('mouthPucker'), get('mouthFunnel')) - 0.3) * 1.4 * strength),
    wide: clamp((avg('mouthStretch') + avg('mouthSmile') * 0.5) * strength),
    smile: clamp((avg('mouthSmile') - avg('mouthFrown')) * strength, -1, 1),
    browUp: clamp(Math.max(get('browInnerUp'), avg('browOuterUp')) * strength),
    browDown: clamp(avg('browDown') * strength),
    gx: clamp(gaze.yaw / 20, -1, 1), gy: clamp(gaze.pitch / 14, -1, 1),
  };
}

// Which mood does the real face show? Only clear, big expressions count, measured from the
// person's own resting face: some people have low brows or a turned-down mouth all the time.
export function readMood(s, rest = {}) {
  const get = (k) => clamp(((s[k] ?? 0) - (rest[k] ?? 0)) / Math.max(0.3, 1 - (rest[k] ?? 0))), avg = (k) => (get(k + 'Left') + get(k + 'Right')) / 2;
  if (avg('mouthSmile') > 0.55) return 'joy';
  if (get('jawOpen') > 0.45 && Math.max(get('browInnerUp'), avg('browOuterUp')) > 0.45) return 'shock';
  if (avg('browDown') > 0.5) return 'rage';
  if (avg('mouthFrown') > 0.4) return 'sad';
  return 'calm';
}
