// Hands and arms: 21 tracked points per hand -> gloves, claws and sleeves. Same units as character.js.
import { CLOTH, glow } from './character.js';
import { clamp, ease } from './mapping.js';

const mix = (a, b, t) => a + (b - a) * t;
const lerp = (p, q, t) => [mix(p[0], q[0], t), mix(p[1], q[1], t)];
const dist = (p, q) => Math.hypot(p[0] - q[0], p[1] - q[1]);
const INK = '#09070d';
const FINGERS = [[1, 2, 3, 4], [5, 6, 7, 8], [9, 10, 11, 12], [13, 14, 15, 16], [17, 18, 19, 20]];
const SIGN_HOLD = 300, SIGN_REST = 500; // ms a sign must stay to fire / be gone to fire again
const HOLD = 450; // ms a hand may vanish (fast moves blur) before the arm drops

// Where the face is in the picture, and how many character units one pixel is worth.
export function faceFrame(landmarks, w, h) {
  const at = (i) => [landmarks[i].x * w, landmarks[i].y * h];
  const top = at(10), chin = at(152);
  const size = Math.max(dist(top, chin) / 300, dist(at(234), at(454)) / 250); // the larger one: a turned face looks narrow
  return { x: (top[0] + chin[0]) / 2, y: (top[1] + chin[1]) / 2, unit: 1 / Math.max(size, 1e-3) };
}

// Camera points of one hand -> character units, measured from the head.
// Near the face the distance is true (a hand on the chin lands on the chin). Farther out it
// shrinks, because the character has a big head and short arms compared with a person.
export function placeHand(points, frame, w, h) {
  const all = points.map((p) => [(p.x * w - frame.x) * frame.unit, (p.y * h - frame.y) * frame.unit + 25, p.z * w * frame.unit]);
  const palm = lerp(all[0], all[9], 0.6), d = Math.hypot(palm[0], palm[1]);
  const k = d > 200 ? (200 + (d - 200) * 0.68) / d : 1;
  const size = Math.max(dist(all[0], all[9]), dist(all[5], all[17]) * 1.2);
  const cx = palm[0] * k, cy = Math.min(palm[1] * k, 250 + (palm[1] * k - 250) * 0.7); // lift chest-high hands into the frame
  const s = Math.min(0.92, 175 / Math.max(size, 1)); // a hand pushed at the lens must not fill the frame
  return all.map((p) => [cx + (p[0] - palm[0]) * s, cy + (p[1] - palm[1]) * s, p[2] * s]);
}

// The tracker shrinks its picture to 192 px, so hands of a person far from the camera vanish.
// Give it a square around the body instead. The square stays put until the person really moves.
export function handWindow(old, frame, w, h) {
  const side = Math.min(2700 / frame.unit, w); // measured on test clips: 1500 cut off wide arms
  const x = clamp(frame.x - side / 2, 0, w - side);
  const y = side >= h ? (h - side) / 2 : clamp(frame.y - side * 0.3, 0, h - side);
  const moved = !old || Math.abs(old.side - side) > side * 0.15 || Math.hypot(old.x - x, old.y - y) > side * 0.12;
  return moved ? { x, y, side } : old;
}

// 'fist' | 'palm' | 'peace' | null. world: the tracker's 21 points in metres, so a tilted hand still reads right.
// Only a hand held upright counts: hands that rest, or wave about while talking, should set off nothing.
export function readSign(world) {
  const d = (a, b) => Math.hypot(world[a].x - world[b].x, world[a].y - world[b].y, world[a].z - world[b].z);
  const palm = d(0, 9);
  if (world[0].y - world[9].y < palm * 0.7) return null; // y grows downward
  const reach = [5, 9, 13, 17].map((k) => d(k + 3, 0) / d(k + 1, 0)); // fingertip against middle joint
  const open = reach.map((r) => r > 1.25), shut = reach.map((r) => r < 1.05);
  const thumbOut = d(4, 5) > palm * 0.5; // away from the index knuckle
  if (shut.every(Boolean)) return thumbOut ? null : 'fist'; // thumb out = thumbs up
  if (open[0] && open[1] && shut[2] && shut[3]) return d(8, 12) > palm * 0.25 ? 'peace' : null;
  const facing = Math.abs(world[5].x - world[17].x) > palm * 0.3; // flat to the camera, not edge-on
  return open.every(Boolean) && d(4, 5) > palm * 0.4 && facing ? 'palm' : null;
}

const newSide = () => ({ up: 0, seen: -Infinity, goal: null, pts: null, sign: null, held: null, since: 0, fired: null });

export class Hands {
  sides = { left: newSide(), right: newSide() };

  // found: [{ side: 'left' | 'right' (the person's own, as the tracker guesses), points, sign }]
  // The guess is often wrong for thin or blurred hands, so it is only one of three hints.
  see(found, now) {
    const cost = (side, f) => {
      const h = this.sides[side], x = f.points[0][0] * (side === 'left' ? 1 : -1); // own left = right of the picture
      return Math.max(0, -x) + (f.side === side ? 0 : 120) + (now - h.seen < HOLD ? Math.min(400, dist(f.points[0], h.goal[0])) : 150);
    };
    const put = (side, f) => Object.assign(this.sides[side], { goal: f.points, seen: now, sign: f.sign ?? null });
    for (const h of Object.values(this.sides)) h.sign = null; // a hand not seen makes no sign
    const [a, b] = found;
    if (!a) return;
    if (!b) return void put(cost('left', a) <= cost('right', a) ? 'left' : 'right', a);
    const straight = cost('left', a) + cost('right', b) <= cost('left', b) + cost('right', a);
    put('left', straight ? a : b); put('right', straight ? b : a);
  }

  update(now, dt) {
    for (const h of Object.values(this.sides)) {
      const on = now - h.seen < HOLD;
      if (on && h.up < 0.03) h.pts = h.goal.map((p) => [...p]); // fresh hand: start in place
      h.up = ease(h.up, on ? 1 : 0, dt, on ? 0.09 : 0.2);
      if (h.pts && on) h.pts.forEach((p, i) => { for (let j = 0; j < 3; j++) p[j] = ease(p[j], h.goal[i][j], dt, 0.045); });
    }
  }
}

// Signs that were just made: [{ sign, at: [x, y] from the head }]. One sign fires once, however long it is held.
export function newSigns(hands, now) {
  const out = [];
  for (const h of Object.values(hands.sides)) {
    const sign = now - h.seen < 200 ? h.sign : null;
    if (sign !== h.held) { h.held = sign; h.since = now; }
    const kept = now - h.since;
    if (sign && sign !== h.fired && kept >= SIGN_HOLD) { h.fired = sign; out.push({ sign, at: h.pts ? h.pts[9] : h.goal[9] }); }
    if (!sign && kept >= SIGN_REST) h.fired = null;
  }
  return out;
}

export function drawArms(ctx, { hands, head, body, gear, rgb, t }) {
  const look = gear.outfit === 'cyber' ? 'cyber' : gear.mask > 0.5 ? 'bone' : 'skin';
  const cloth = CLOTH[gear.outfit];
  const line = (pts, color, width) => { ctx.beginPath(); pts.forEach((p) => ctx.lineTo(p[0], p[1])); ctx.strokeStyle = color; ctx.lineWidth = width; ctx.stroke(); };
  const shape = (pts, fill, stroke, width = 3) => { ctx.beginPath(); pts.forEach((p) => ctx.lineTo(p[0], p[1])); ctx.closePath(); if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = width; ctx.stroke(); } if (fill) { ctx.fillStyle = fill; ctx.fill(); } };
  const dot = (p, r, color) => { ctx.beginPath(); ctx.arc(p[0], p[1], r, 0, Math.PI * 2); ctx.fillStyle = color; ctx.fill(); };
  ctx.lineJoin = ctx.lineCap = 'round';

  for (const [side, d] of [['right', -1], ['left', 1]]) {
    const h = hands.sides[side];
    if (!h.pts || h.up < 0.02) continue;
    const drop = (1 - h.up) ** 1.5 * 900; // comes up from below the frame
    const P = h.pts.map((p) => [p[0] + head[0], p[1] + head[1] + drop, p[2]]);
    const wrist = P[0], size = Math.max(dist(P[0], P[9]), dist(P[5], P[17]) * 1.2), w = size * 0.23;

    // ---- arm: the elbow hangs down and outward, and is pulled along by the hand ----
    const S = [d * 220 + body[0], 424 + body[1]];
    const elbow = [S[0] + d * 62 + (wrist[0] - S[0]) * 0.35, S[1] + 290 + Math.min(0, wrist[1] - S[1]) * 0.3 + drop * 0.2];
    const mid = lerp(P[0], P[9], 0.12); // sleeve covers the wrist
    const len = Math.max(dist(elbow, mid), 1), ux = (mid[0] - elbow[0]) / len, uy = (mid[1] - elbow[1]) / len, nx = -uy, ny = ux;
    const cuff = clamp(w * 1.75, 34, 62), wide = 55;
    const at = (along, out) => [elbow[0] + ux * along + nx * out, elbow[1] + uy * along + ny * out];

    // upper arm: same color as the coat and no line across the shoulder, so the two melt together
    const ul = Math.max(dist(S, elbow), 1), ox = -(elbow[1] - S[1]) / ul * d, oy = (elbow[0] - S[0]) / ul * d; // points to the outer side
    const up = (t, out) => { const q = lerp(S, elbow, t); return [q[0] - ox * out, q[1] - oy * out]; };
    const skin = ctx.createLinearGradient(0, 230, 0, 640); skin.addColorStop(0, cloth[0]); skin.addColorStop(1, cloth[1]);
    const from = gear.outfit === 'cyber' ? 0.2 : 0.05; // below the shoulder plate
    shape([up(from, -46), up(from, 40), up(1, 54), up(1, -54)], skin);
    dot(elbow, 55, INK); dot(elbow, 52, cloth[1]);
    line([up(from + 0.16, -47), up(1, -54)], INK, 5); line([up(from, 42), up(1, 54)], INK, 5);
    line([up(from + 0.05, 46), up(0.95, 57)], `rgba(${rgb},0.5)`, 3);

    // ---- hand ----
    const base = { bone: '#1d1a22', cyber: '#2a2e3a', skin: '#dccbd4' }[look];
    const palmZ = (P[0][2] + P[5][2] + P[17][2]) / 3;
    const finger = (joints, i) => {
      const q = joints.map((j) => P[j]), fw = w * [1.08, 1, 1.02, 0.97, 0.84][i];
      const tip = q[3], l = Math.max(dist(q[2], tip), 1), vx = (tip[0] - q[2][0]) / l, vy = (tip[1] - q[2][1]) / l;
      // claw / nail
      const long = fw * (look === 'skin' ? 0.75 : 1.15), root = [tip[0] - vx * fw * 0.1, tip[1] - vy * fw * 0.1];
      shape([[root[0] - vy * fw * 0.42, root[1] + vx * fw * 0.42], [tip[0] + vx * long, tip[1] + vy * long], [root[0] + vy * fw * 0.42, root[1] - vx * fw * 0.42]], look === 'skin' ? '#17111b' : `rgb(${rgb})`, INK, 6);
      line(q, INK, fw + 8); line(q, base, fw);
      for (let k = 0; k < 3; k++) {
        const a = lerp(q[k], q[k + 1], 0.2), b = lerp(q[k], q[k + 1], 0.8);
        if (look === 'bone') { line([a, b], '#e4dad8', fw * 0.34); for (const e of [a, b]) dot(e, fw * 0.27, '#e4dad8'); }
        else if (look === 'cyber') { line([a, b], '#4b5164', fw * 0.62); if (k) dot(q[k], fw * 0.2, `rgb(${rgb})`); }
        else line([lerp(a, b, 0.1), b], 'rgba(255,255,255,0.22)', fw * 0.25);
      }
    };
    const depth = (j) => (P[j[1]][2] + P[j[2]][2] + P[j[3]][2]) / 3 - palmZ;
    const order = FINGERS.map((j, i) => ({ j, i, z: depth(j) })).sort((a, b) => b.z - a.z); // far ones first
    const behind = (f) => f.z > size * 0.22;
    order.filter(behind).forEach((f) => finger(f.j, f.i));

    const px = P[9][0] - wrist[0], py = P[9][1] - wrist[1], pl = Math.max(Math.hypot(px, py), 1);
    const heel = (o) => [wrist[0] - (py / pl) * o * w * 0.85, wrist[1] + (px / pl) * o * w * 0.85];
    // the wrist corner nearest the thumb goes next to the thumb
    const flip = dist(heel(1), P[1]) < dist(heel(-1), P[1]) ? 1 : -1;
    const palm = [heel(flip), P[1], P[5], P[9], P[13], P[17], heel(-flip)];
    shape(palm, null, INK, w * 0.7 + 8); shape(palm, base, base, w * 0.7);
    if (look !== 'skin') for (const j of [5, 9, 13, 17]) {
      const a = lerp(wrist, P[j], 0.34), b = lerp(wrist, P[j], 0.86);
      if (look === 'bone') { line([a, b], '#cfc4c4', w * 0.3); dot(b, w * 0.24, '#cfc4c4'); } else line([a, b], `rgba(${rgb},0.85)`, w * 0.13);
    }
    if (look === 'cyber') { const c = lerp(wrist, P[9], 0.6); dot(c, w * 0.42, '#0b0b10'); dot(c, w * 0.24, `rgb(${rgb})`); glow(ctx, c[0], c[1], w * 2.4, rgb, 0.4 + Math.sin(t * 3) * 0.1); }
    order.filter((f) => !behind(f)).forEach((f) => finger(f.j, f.i));

    // ---- forearm sleeve, over the wrist ----
    const g = ctx.createLinearGradient(...at(0, -wide), ...at(0, wide));
    g.addColorStop(0, cloth[1]); g.addColorStop(0.45, look === 'cyber' ? '#343846' : cloth[0]); g.addColorStop(1, cloth[1]);
    shape([at(-20, -wide), at(len, -cuff), at(len, cuff), at(-20, wide)], g, INK, 8);
    for (const k of [0.35, 0.55]) line([at(len * k, wide * -0.7), at(len * k + 14, -8)], 'rgba(0,0,0,0.4)', 4); // folds
    line([at(0, d * -wide * 0.98), at(len, d * -cuff * 0.98)], `rgba(${rgb},0.5)`, 3);
    if (gear.outfit === 'cyber') {
      line([at(len - 16, -cuff), at(len - 16, cuff)], `rgba(${rgb},0.35)`, 14); line([at(len - 16, -cuff), at(len - 16, cuff)], `rgb(${rgb})`, 5);
      line([at(len * 0.3, 0), at(len - 40, 0)], `rgb(${rgb})`, 3.5);
    } else if (gear.outfit === 'street') {
      shape([at(len - 24, -cuff - 3), at(len + 4, -cuff + 3), at(len + 4, cuff - 3), at(len - 24, cuff + 3)], '#38333f', INK, 6); // ribbed cuff
      for (let i = -2; i <= 2; i++) line([at(len - 20, i * cuff * 0.36), at(len, i * cuff * 0.34)], 'rgba(0,0,0,0.45)', 3);
      line([at(len - 38, -cuff), at(len - 38, cuff)], `rgb(${rgb})`, 5);
    } else {
      shape([at(len - 34, -cuff - 5), at(len + 8, -cuff - 13), at(len + 8, cuff + 13), at(len - 34, cuff + 5)], cloth[0], INK, 6); // flared cuff
      line([at(len + 2, -cuff - 9), at(len + 2, cuff + 9)], `rgb(${rgb})`, 3.5);
    }
  }
}
