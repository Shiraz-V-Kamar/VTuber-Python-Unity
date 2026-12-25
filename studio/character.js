// "Dark" character: original art, drawn in code as flat shapes with depth (2.5D).
// Units: head centre = 0,0; x right, y down, z toward the viewer. The face is about 250 wide.
import { clamp } from './mapping.js';

const TAU = Math.PI * 2;
const mix = (a, b, t) => a + (b - a) * t;
const INK = '#09070d';

// Each mood changes the face; the camera still drives lips, blinks and head on top.
const CALM = { lid: 0.9, wide: 0, browY: 0, browTilt: 0, skew: 0, smile: 0, happyEyes: 0, dark: 0, pupil: 1, glow: 0.35, heart: 0, tears: 0, vein: 0, blush: 0, cracks: 0, shade: 0, shake: 0 };
export const MOODS = {
  calm: CALM,
  joy: { ...CALM, lid: 1, browY: -9, smile: 0.9, happyEyes: 1, blush: 0.8, glow: 0.5 },
  smug: { ...CALM, lid: 0.58, browTilt: 0.25, skew: 1, smile: 0.55, glow: 0.55 },
  rage: { ...CALM, lid: 0.82, browY: 9, browTilt: 1, smile: -0.7, dark: 1, pupil: 0.5, glow: 1, vein: 1, shade: 0.7, shake: 1 },
  sad: { ...CALM, lid: 0.7, browY: -3, browTilt: -0.9, smile: -0.7, glow: 0.15, tears: 1, pupil: 1.15 },
  shock: { ...CALM, lid: 1, wide: 0.3, browY: -20, browTilt: -0.3, smile: -0.2, pupil: 0.4, glow: 0.2 },
  love: { ...CALM, lid: 1, browY: -8, browTilt: -0.35, smile: 0.7, heart: 1, blush: 1, glow: 0.7 },
  void: { ...CALM, lid: 1, wide: 0.12, browY: 4, browTilt: 0.35, smile: 0.35, dark: 1, pupil: 0.25, glow: 1, cracks: 1, shade: 1 },
};

// Soft round glow. Each color is painted once, then stamped: hundreds per frame stay cheap.
const stamps = new Map();
export function glow(ctx, x, y, r, rgb, alpha) {
  if (alpha <= 0.004 || r <= 0) return;
  let stamp = stamps.get(rgb);
  if (!stamp) {
    if (stamps.size > 40) stamps.clear(); // dragging the color picker makes many
    stamp = document.createElement('canvas');
    stamp.width = stamp.height = 256;
    const c = stamp.getContext('2d'), g = c.createRadialGradient(128, 128, 0, 128, 128, 128);
    g.addColorStop(0, `rgba(${rgb},1)`); g.addColorStop(0.4, `rgba(${rgb},0.35)`); g.addColorStop(1, `rgba(${rgb},0)`);
    c.fillStyle = g; c.fillRect(0, 0, 256, 256);
    stamps.set(rgb, stamp);
  }
  const was = ctx.globalAlpha;
  ctx.globalAlpha = was * Math.min(1, alpha);
  ctx.drawImage(stamp, x - r, y - r, r * 2, r * 2);
  ctx.globalAlpha = was;
}

export function heartPath(ctx, x, y, r) {
  ctx.beginPath();
  ctx.moveTo(x, y + r);
  ctx.bezierCurveTo(x - r * 1.7, y - r * 0.2, x - r * 0.8, y - r * 1.3, x, y - r * 0.4);
  ctx.bezierCurveTo(x + r * 0.8, y - r * 1.3, x + r * 1.7, y - r * 0.2, x, y + r);
}

// Depth of the face surface at x,y.
const faceZ = (x, y) => 125 * Math.sqrt(Math.max(0.04, 1 - (x / 165) ** 2 - (y / 240) ** 2));

// Things that switch on and off while recording. Numbers ease 0..1.
export const OUTFITS = ['street', 'cyber', 'gothic'];
export const CLOTH = { street: ['#25222b', '#0e0c12'], cyber: ['#1b1d26', '#08090d'], gothic: ['#1d1926', '#0c0a10'] };
export const GEAR = { mask: 1, hood: 0, horns: 1, halo: 0, outfit: 'street' };

// state: { gear: GEAR row, yaw, pitch, roll (radians), side (-1..1), sway: {x,y}, t (s), rgb: 'r,g,b',
//          face: {blinkL, blinkR, open, round, wide, smile, browUp, browDown, gx, gy}, mood: blended MOODS row }
export function drawCharacter(ctx, s) {
  const { face: f, mood: m, gear, rgb, t } = s;
  const masked = gear.mask > 0.5, hoodUp = gear.hood > 0.5;
  const breath = Math.sin(t * 1.6) * 3;
  const cy = Math.cos(s.yaw), sy = Math.sin(s.yaw), cp = Math.cos(s.pitch), sp = Math.sin(s.pitch);
  const cr = Math.cos(s.roll), sr = Math.sin(s.roll);
  const PIVOT = 190; // the neck: the head turns and tilts around it

  // Head point -> canvas. w = how loosely it hangs (hair tips).
  const P = (x, y, z = 0, w = 0) => {
    const x1 = x * cy + z * sy, z1 = z * cy - x * sy;
    const y1 = y * cp + z1 * sp;
    const px = x1 + s.sway.x * w, py = y1 + s.sway.y * w - PIVOT;
    return [px * cr - py * sr + s.side * 34, px * sr + py * cr + PIVOT + breath * 0.6];
  };
  // Body point: follows a little.
  const B = (x, y, k = 0.4) => [x + s.side * 34 * k + s.yaw * 14 * k, y + breath * k];
  const F = (x, y, lift = 0) => P(x, y, faceZ(x, y) + lift);

  // path: first point, then [end], [ctrl, end] or [ctrl, ctrl, end]
  const trace = (start, ...segs) => {
    ctx.beginPath();
    ctx.moveTo(...start);
    for (const g of segs) {
      if (g.length === 1) ctx.lineTo(...g[0]);
      else if (g.length === 2) ctx.quadraticCurveTo(...g[0], ...g[1]);
      else ctx.bezierCurveTo(...g[0], ...g[1], ...g[2]);
    }
  };
  const paint = (fill, stroke, width = 3) => {
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (stroke) { ctx.strokeStyle = stroke; ctx.lineWidth = width; ctx.stroke(); }
  };
  const fade = (y0, y1, ...stops) => {
    const g = ctx.createLinearGradient(0, y0, 0, y1);
    stops.forEach((c, i) => g.addColorStop(i / (stops.length - 1), c));
    return g;
  };
  ctx.lineJoin = ctx.lineCap = 'round';

  // One pointed strand: two roots, a tip, and how far it bows sideways.
  const lock = (ax, ay, bx, by, tx, ty, bow, z, tz, w) => {
    const my = mix(ay, ty, 0.55);
    trace(P(ax, ay, z), [P(mix(ax, tx, 0.4) + bow, my, mix(z, tz, 0.6), w * 0.4), P(tx, ty, tz, w)],
      [P(mix(bx, tx, 0.4) + bow, my, mix(z, tz, 0.6), w * 0.4), P(bx, by, z)]);
  };
  const hair = fade(-230, 330, '#2b2536', '#17131f', '#0d0b12');

  // ---- halo, floating behind the head: a ring broken into drifting pieces ----
  if (gear.halo > 0.02) {
    ctx.save(); ctx.globalAlpha = gear.halo;
    const lift = -300 - gear.hood * 22 - (1 - gear.halo) * 60 + Math.sin(t * 1.3) * 5;
    const ring = (a, k) => P(Math.cos(a) * 128 * k, lift + Math.sin(a) * 34 * k, -20 + Math.sin(a) * 60);
    for (const [from, to, drift] of [[0.1, 1.2, 0], [1.35, 2.5, 0.05], [2.62, 2.95, 0.22], [3.15, 4.4, 0], [4.62, 4.8, 0.26], [4.95, 5.95, 0.03]]) {
      const k = 1 + drift + Math.sin(t * 1.7 + from * 3) * drift * 0.3, spin = t * 0.12;
      const arc = () => { ctx.beginPath(); for (let i = 0; i <= 14; i++) ctx.lineTo(...ring(mix(from, to, i / 14) + spin, k)); };
      ctx.lineCap = 'butt';
      arc(); paint(null, `rgba(${rgb},0.25)`, 26); arc(); paint(null, `rgb(${rgb})`, 11); arc(); paint(null, 'rgba(255,205,200,0.9)', 3.5);
    }
    ctx.lineCap = 'round';
    glow(ctx, ...P(0, lift, -20), 190, rgb, 0.3);
    ctx.restore();
  }

  // ---- back hair: shaggy wolf cut, down to the neck ----
  const cloth = CLOTH[gear.outfit];
  if (hoodUp) { // dark inside of the hood
    trace(P(-120, 262, -20), [P(-215, 60, -40), P(-170, -230, -40), P(0, -250, -40)], [P(170, -230, -40), P(215, 60, -40), P(120, 262, -20)]);
    paint('#060508', INK, 4);
  } else {
    // hood lying on the back
    trace(B(-130, 300), [B(-168, 205), B(-70, 176)], [B(0, 160), B(70, 176)], [B(168, 205), B(130, 300)]);
    ctx.closePath(); paint(fade(165, 300, cloth[0], cloth[1]), INK, 4);
    for (const [ax, bx, tx, ty, bow, w] of [
      [-120, -30, -112, 292, -26, 0.8], [30, 120, 116, 288, 26, 0.8], [-80, 20, -52, 300, -10, 0.7], [-20, 80, 48, 304, 10, 0.7],
      [-150, -70, -172, 236, -34, 0.9], [70, 150, 176, 230, 34, 0.9], [-158, -90, -206, 166, -30, 0.8], [90, 158, 204, 172, 30, 0.8], [-158, -100, -204, 78, -20, 0.6], [100, 158, 208, 72, 20, 0.6]]) {
      lock(ax, -60, bx, -90, tx, ty, bow, -60, -70, w);
      paint(hair, INK, 4);
    }
    trace(P(-150, 40, -50), [P(-190, -120, -50), P(-120, -222, -30), P(0, -222, -20)], [P(120, -222, -30), P(190, -120, -50), P(150, 40, -50)], [P(130, 250, -60, 0.4), P(-130, 250, -60, 0.4), P(-150, 40, -50)]);
    paint(hair, INK, 4);
    ctx.globalAlpha = 0.5;
    for (const d of [-1, 1]) { lock(d * 70, 80, d * 118, 80, d * 132, 236, d * 18, -50, -60, 0.8); paint(`rgba(${rgb},0.5)`); }
    ctx.globalAlpha = 1;
  }

  // ---- body ----
  const coat = fade(230, 640, ...cloth);
  trace(B(-78, 252), [B(-120, 290), B(-235, 322), B(-272, 390)], [B(-310, 480), B(-330, 760)], [B(330, 760)], [B(310, 480), B(272, 390)], [B(235, 322), B(120, 290), B(78, 252)]);
  paint(coat, INK, 4);
  // rim light on the shoulders
  trace(B(100, 279), [B(215, 318), B(268, 388)], [B(300, 470), B(318, 640)]);
  paint(null, `rgba(${rgb},0.55)`, 3);
  trace(B(-100, 279), [B(-215, 318), B(-268, 388)]);
  paint(null, 'rgba(190,190,225,0.22)', 3);
  // neck, blended between head and body
  const N = (x, y, k) => { const a = P(x, y, 10), b = B(x, y); return [mix(b[0], a[0], k), mix(b[1], a[1], k)]; };
  trace(N(-44, 110, 1), [N(-40, 200, 0.6), N(-62, 262, 0)], [N(0, 345, 0)], [N(62, 262, 0)], [N(40, 200, 0.6), N(44, 110, 1)]);
  paint(masked ? fade(120, 330, '#0c0a0f', '#1c1820', '#141118') : fade(120, 330, '#8d7588', '#c9b3c0', '#b79fae'), INK, 3);
  // collarbones
  for (const d of [-1, 1]) { trace(N(d * 12, 300, 0), [N(d * 30, 285, 0), N(d * 56, 284, 0)]); paint(null, 'rgba(90,60,85,0.55)', 2.5); }
  if (masked) for (const d of [-1, 1]) { trace(N(d * 20, 170, 0.7), [N(d * 34, 205, 0.5), N(d * 22, 244, 0.2)]); paint(null, `rgba(${rgb},0.5)`, 2.5); } // glowing veins
  // choker with a gem
  trace(N(-47, 214, 0.45), [N(0, 240, 0.45), N(47, 214, 0.45)], [N(49, 232, 0.4)], [N(0, 260, 0.4), N(-49, 232, 0.4)]);
  ctx.closePath(); paint('#0b090f', INK, 2);
  const gem = N(0, 250, 0.4);
  glow(ctx, ...gem, 40, rgb, 0.45);
  trace([gem[0], gem[1] - 12], [[gem[0] + 9, gem[1]]], [[gem[0], gem[1] + 17]], [[gem[0] - 9, gem[1]]]);
  ctx.closePath(); paint(`rgb(${rgb})`, INK, 2);
  if (gear.outfit === 'street') {
    // hoodie: thick folded neck, cords, harness, claw print, headphones
    trace(B(-88, 236), [B(-70, 330), B(0, 352)], [B(70, 330), B(88, 236)], [B(150, 262), B(142, 316)], [B(90, 402), B(0, 408)], [B(-90, 402), B(-142, 316)], [B(-150, 262), B(-88, 236)]);
    paint(fade(236, 408, '#312d39', '#17141c'), INK, 4);
    for (const d of [-1, 1]) { trace(B(d * 104, 272), [B(d * 92, 344), B(d * 20, 384)]); paint(null, 'rgba(0,0,0,0.45)', 4); }
    trace(B(0, 352), [B(4, 380), B(0, 408)]); paint(null, INK, 4);
    for (const x of [-52, -30, -8]) { // claw marks
      trace(B(x + 34, 424), [B(x + 14, 468), B(x, 540)], [B(x + 26, 474), B(x + 34, 424)]); paint(`rgb(${rgb})`);
      glow(ctx, ...B(x + 18, 478), 60, rgb, 0.22);
    }
    for (const d of [-1, 1]) {
      trace(B(d * 168, 312), [B(d * 132, 420), B(d * 146, 760)]); paint(null, INK, 25); paint(null, '#2c2833', 18); // strap
      const q = B(d * 143, 408); ctx.save(); ctx.translate(...q); ctx.rotate(d * 0.14); ctx.beginPath(); ctx.rect(-15, -10, 30, 20); paint(null, '#8d8896', 4.5); ctx.restore();
      const top = B(d * 40, 366), tip = [top[0] + s.sway.x * 0.5 + d * 4, top[1] + 92]; // cord
      trace(top, [[top[0] + d * 7, top[1] + 50], tip]); paint(null, INK, 9); paint(null, `rgb(${rgb})`, 5);
      trace(tip, [[tip[0], tip[1] + 17]]); paint(null, INK, 11); paint(null, '#aaa5b4', 6);
      const c = B(d * 108, 262); // headphones resting on the shoulders
      trace(B(d * 70, 212), [B(d * 112, 206), c]); paint(null, INK, 20); paint(null, '#37323f', 12);
      ctx.beginPath(); ctx.ellipse(...c, 25, 36, d * 0.35, 0, TAU); paint(fade(226, 300, '#3b3644', '#131017'), INK, 4);
      ctx.beginPath(); ctx.ellipse(...c, 13, 21, d * 0.35, 0, TAU); paint('#0a080c', `rgb(${rgb})`, 4.5); glow(ctx, ...c, 48, rgb, 0.4);
    }
  } else if (gear.outfit === 'cyber') {
    // tech jacket: armor plates, stand-up collar, light lines running from a chest core
    const pulse = 0.75 + Math.sin(t * 3) * 0.25;
    const wire = (...pts) => { ctx.beginPath(); pts.forEach((q) => ctx.lineTo(...B(...q))); paint(null, `rgba(${rgb},${0.25 * pulse})`, 12); paint(null, `rgb(${rgb})`, 3.5); };
    const plate = (...pts) => { ctx.beginPath(); pts.forEach((q) => ctx.lineTo(...B(...q))); ctx.closePath(); paint(fade(280, 520, '#343846', '#12131a'), INK, 4); };
    for (const d of [-1, 1]) {
      plate([d * 128, 318], [d * 226, 316], [d * 292, 384], [d * 304, 462], [d * 204, 414], [d * 148, 392]);
      plate([d * 158, 410], [d * 204, 428], [d * 306, 480], [d * 312, 600], [d * 196, 560]);
      wire([d * 140, 326], [d * 222, 326], [d * 282, 388]);
      wire([d * 34, 440], [d * 74, 440], [d * 104, 402], [d * 104, 356], [d * 84, 330]);
      wire([d * 30, 462], [d * 92, 478], [d * 122, 530], [d * 122, 700]);
      for (let i = 0; i < 3; i++) { ctx.beginPath(); ctx.arc(...B(d * (172 + i * 20), 372 + i * 9), 4, 0, TAU); paint(i === Math.floor(t * 3) % 3 ? '#ffd9d6' : `rgb(${rgb})`); }
    }
    // collar; one side taller
    plate([-60, 196], [-104, 216], [-134, 304], [-70, 352], [0, 404], [-8, 356], [-52, 296]);
    plate([64, 168], [112, 196], [140, 304], [72, 352], [0, 404], [8, 356], [56, 296]);
    wire([-60, 200], [-54, 294], [-4, 366]); wire([64, 174], [58, 294], [4, 366]);
    const core = B(0, 446);
    ctx.beginPath(); for (let i = 0; i < 6; i++) ctx.lineTo(core[0] + Math.cos(i * TAU / 6) * 31, core[1] + Math.sin(i * TAU / 6) * 31);
    ctx.closePath(); paint('#0a0a0e', '#4a4e5e', 5);
    ctx.beginPath(); for (let i = 0; i < 6; i++) ctx.lineTo(core[0] + Math.cos(i * TAU / 6) * 17, core[1] + Math.sin(i * TAU / 6) * 17);
    ctx.closePath(); paint(`rgb(${rgb})`, '#ffb9b4', 2); glow(ctx, ...core, 110, rgb, 0.6 * pulse);
  } else {
  // open coat: tall collar flaps, seam, chain
  for (const d of [-1, 1]) {
    trace(B(d * 60, 214), [B(d * 122, 236), B(d * 150, 306)], [B(d * 88, 372), B(d * 14, 470)], [B(d * 30, 380), B(d * 66, 292)]);
    ctx.closePath(); paint(fade(210, 470, '#2a2436', '#121019'), INK, 4);
    trace(B(d * 66, 292), [B(d * 30, 380), B(d * 14, 470)]);
    paint(null, `rgba(${rgb},0.8)`, 3);
    trace(B(d * 146, 318), [B(d * 178, 420), B(d * 168, 700)]);
    paint(null, 'rgba(120,110,150,0.18)', 3);
  }
  trace(B(0, 470), [B(0, 760)]); paint(null, INK, 4);
  for (let i = 0; i < 4; i++) { const b = B(20, 505 + i * 44); ctx.beginPath(); ctx.arc(...b, 5, 0, TAU); paint('#8f8a9c', INK, 2); }
  trace(B(-108, 420), [B(-60, 510), B(-6, 470)]); ctx.setLineDash([7, 6]); paint(null, '#8f8a9c', 3.5); ctx.setLineDash([]);
  }

  // ---- horns: behind the fringe, or through the hood. They grow in and out. ----
  const horns = () => {
   if (gear.horns > 0.02) for (const d of [-1, 1]) {
    const g = gear.horns, h = (x, y) => P(d * mix(92, x, g), mix(-168, y, g), 20);
    trace(h(58, -188), [h(74, -250), h(150, -268), h(148, -338)], [h(186, -262), h(150, -205), h(112, -158)]);
    ctx.closePath();
    paint(fade(-340, -165, `rgb(${rgb})`, '#2a1f2c', '#141018'), INK, 4);
    for (let i = 0; i < 4; i++) { const k = i / 4; trace(h(70 + k * 58, -200 - k * 52), [h(92 + k * 56, -196 - k * 50), h(114 + k * 42, -178 - k * 58)]); paint(null, 'rgba(0,0,0,0.5)', 3); }
   }
  };
  if (!hoodUp) horns();

  // ---- ears ----
  if (!masked && !hoodUp) for (const d of [-1, 1]) {
    trace(P(d * 116, -4, 0), [P(d * 150, -36, -12), P(d * 186, -52, -30)], [P(d * 170, 26, -18), P(d * 112, 58, 0)]);
    ctx.closePath(); paint('#cdb6c3', INK, 3);
    trace(P(d * 124, 8, 0), [P(d * 148, -12, -12), P(d * 168, -30, -24)]); paint(null, 'rgba(90,55,85,0.6)', 3);
    const e = P(d * 128, 62, 0, 0.15);
    trace(e, [[e[0], e[1] + 30]]); paint(null, '#a7a2b4', 2.5);
    trace([e[0], e[1] + 28], [[e[0] + 6, e[1] + 38]], [[e[0], e[1] + 54]], [[e[0] - 6, e[1] + 38]]); ctx.closePath(); paint(`rgb(${rgb})`, INK, 2);
  }

  // ---- face ----
  const jaw = f.open * (masked ? 30 : 9);
  const outline = () => trace(P(-122, -40, 10), [P(-126, 50, 14), P(-104, 98, 26)], [P(-70, 146 + jaw * 0.6, 50), P(0, 178 + jaw, 72)], [P(70, 146 + jaw * 0.6, 50), P(104, 98, 26)],
    [P(126, 50, 14), P(122, -40, 10)], [P(118, -170, 10), P(0, -190, 20)], [P(-118, -170, 10), P(-122, -40, 10)]);
  outline();
  paint(masked ? '#0f0c12' : fade(-120, 190, '#e6dbe3', '#ddcdd8', '#bfa6b7'), INK, 4);
  if (masked) mask();
  ctx.save();
  outline(); ctx.clip();
  // cel shadow down one side + colored bounce light on the other
  trace(F(-128, -80), [F(-96, 40), F(-70, 110)], [F(-30, 160), F(10, 190)], [P(-150, 210, 0)], [P(-170, -80, 0)]);
  paint('rgba(96,66,104,0.34)');
  trace(P(126, -40, 0), [F(112, 60), F(50, 158)], [P(140, 170, 0)]);
  paint(`rgba(${rgb},0.16)`);
  // shadow thrown by the fringe
  bangs(16);
  // cold gloom over the eyes for the darkest moods
  if (m.shade > 0.01) {
    const [, y0] = F(0, -110), [, y1] = F(0, 75);
    ctx.fillStyle = fade(y0, y1, `rgba(14,6,22,${0.78 * m.shade})`, 'rgba(14,6,22,0)');
    ctx.fillRect(-400, y0 - 200, 800, y1 - y0 + 200);
  }
  ctx.restore();

  // The mask: a bone plate on top, a jaw plate with teeth that drops when you talk.
  function mask() {
    const smile = clamp(m.smile + f.smile * 0.8, -1, 1.2), M = (x, y, z = 12) => F(x, y, z);
    const bite = (x) => 100 - smile * 17 * (x / 70) ** 2 + smile * 4 - m.skew * x * 0.12; // the line where teeth meet
    const bone = fade(-150, 200, '#efe8e6', '#dcd1d1', '#a89a9f');
    const across = [-70, -52, -35, -17, 0, 17, 35, 52, 70];
    // glowing throat
    glow(ctx, ...M(0, 112 + jaw * 0.6), 74, rgb, 0.25 + f.open * 0.75);
    // jaw plate
    trace(M(-72, bite(-70) + 12 + jaw), ...across.slice(1).map((x) => [M(x, bite(x) + 14 + jaw)]), [M(64, 142 + jaw), P(34, 164 + jaw, 66)], [P(0, 190 + jaw, 78), P(-34, 164 + jaw, 66)], [M(-64, 142 + jaw), M(-72, bite(-70) + 12 + jaw)]);
    paint(bone, INK, 3.5);
    for (let i = 0; i < 8; i++) { const x = mix(across[i], across[i + 1], 0.5); trace(M(x - 8, bite(x) + 15 + jaw), [M(x, bite(x) + 1 + jaw)], [M(x + 8, bite(x) + 15 + jaw)]); paint('#e6dcdb', INK, 2.5); }
    trace(P(0, 150 + jaw, 90), [P(0, 178 + jaw, 82)]); paint(null, 'rgba(40,20,30,0.6)', 3);
    for (const d of [-1, 1]) { trace(M(d * 44, 134 + jaw), [M(d * 36, 146 + jaw), P(d * 20, 160 + jaw, 74)]); paint(null, 'rgba(40,20,30,0.45)', 3); }
    // top plate, sharp at the cheeks
    trace(P(-121, -50, 14), [P(-128, 24, 20), P(-114, 78, 30)], [M(-96, 74), M(-76, bite(-70) + 6)], ...across.slice(1, -1).map((x) => [M(x, bite(x))]), [M(76, bite(70) + 6)], [M(96, 74), P(114, 78, 30)], [P(128, 24, 20), P(121, -50, 14)], [P(118, -170, 10), P(0, -190, 20)], [P(-118, -170, 10), P(-121, -50, 14)]);
    paint(bone, INK, 3.5);
    for (let i = 0; i < 8; i++) { const x = mix(across[i], across[i + 1], 0.5), long = i === 1 || i === 6 ? 25 : 13; trace(M(x - 8.5, bite(x) - 1), [M(x, bite(x) + long)], [M(x + 8.5, bite(x) - 1)]); paint('#f3ebe9', INK, 2.5); }
    // nose slits, cheek lines, blood marks through the eyes, a gem on the brow
    for (const d of [-1, 1]) {
      trace(M(d * 3, 50), [M(d * 12, 60), M(d * 9, 74)], [M(d * 3, 68), M(d * 3, 50)]); paint('#150d13');
      trace(M(d * 104, 34), [M(d * 84, 58), M(d * 62, 64)]); paint(null, 'rgba(60,35,45,0.5)', 3);
      trace(M(d * 58, 48), [M(d * 66, 72), M(d * 62, 92)], [M(d * 72, 72), M(d * 74, 46)]); ctx.closePath(); paint(`rgba(${rgb},0.9)`);
      trace(M(d * 54, -26), [M(d * 62, -60), M(d * 60, -96)], [M(d * 72, -60), M(d * 74, -28)]); ctx.closePath(); paint(`rgba(${rgb},0.9)`);
    }
    trace(M(-26, -128), [M(-18, -84)], [M(-30, -62)], [M(-22, -40)]); paint(null, 'rgba(40,20,30,0.7)', 3);
  }

  // blush
  if (m.blush > 0.01) for (const d of [-1, 1]) {
    const b = F(d * 72, 66);
    glow(ctx, ...b, 42, '225,60,100', 0.5 * m.blush);
    for (let i = -1; i < 2; i++) { trace([b[0] + i * 11 + 4, b[1] - 7], [[b[0] + i * 11 - 4, b[1] + 7]]); paint(null, `rgba(170,30,70,${0.55 * m.blush})`, 2.5); }
  }
  // cracks spreading from the eye
  if (m.cracks > 0.01) {
    ctx.globalAlpha = m.cracks;
    for (const line of [[[84, 50], [92, 74], [82, 92], [90, 118]], [[92, 74], [106, 84]], [[-88, 48], [-94, 70], [-84, 84], [-88, 104]], [[60, -30], [72, -56], [64, -78], [76, -104]]]) {
      trace(F(...line[0]), ...line.slice(1).map((q) => [F(...q)]));
      paint(null, `rgba(${rgb},0.35)`, 8); paint(null, INK, 3.5);
    }
    ctx.globalAlpha = 1;
  }

  // ---- nose ----
  if (!masked) trace(F(4, 48, 10), [F(11, 62, 20), F(1, 67, 18)]), paint(null, 'rgba(98,58,88,0.75)', 3);

  // ---- mouth ----
  if (!masked) {
    const smile = clamp(m.smile + f.smile * 0.8, -1, 1.2);
    const open = clamp(f.open), half = 27 + 11 * f.wide + 9 * Math.max(0, smile) - 13 * f.round + 5 * open;
    const up = m.skew * 7, my = 108;
    const L = F(-half, my - smile * 8 + up * 0.3), R = F(half, my - smile * 8 - up);
    const dip = my + smile * 7 - open * 3;
    if (open > 0.06) {
      const low = my + 8 + open * 52;
      const mouth = () => trace(L, [F(-half * 0.4, dip), F(half * 0.4, dip), R], [F(half * 0.9, low), F(half * 0.3, low + 4), F(0, low + 4)], [F(-half * 0.3, low + 4), F(-half * 0.9, low), L]);
      mouth(); paint('#260812');
      ctx.save(); mouth(); ctx.clip();
      const tongue = F(0, low + 6 - open * 6);
      ctx.beginPath(); ctx.ellipse(...tongue, half * 0.62, 9 + open * 11, 0, 0, TAU); paint('#8f2c4a');
      trace(F(-half, my - 22), [F(-half * 0.8, dip + 5)], [F(0, dip + 9), F(half * 0.8, dip + 5)], [F(half, my - 22)]); ctx.closePath(); paint('#efe6ea');
      ctx.restore();
      for (const d of [-1, 1]) { const q = half * 0.52 * d; trace(F(q - 5, dip + 3), [F(q + 1, dip + 9 + 11 * Math.min(1, open * 2.5))], [F(q + 6, dip + 3)]); paint('#f7f0f3'); }
      mouth(); paint(null, INK, 3.5);
    } else {
      trace(L, [F(-half * 0.4, dip + 2), F(half * 0.4, dip + 2), R]); paint(null, '#2a1020', 4);
      if (smile > 0.35) { const a = F(half * 0.5, my + 1 - up * 0.4), k = clamp((smile - 0.35) * 3); trace([a[0] - 5, a[1]], [[a[0] + 1, a[1] + 12 * k]], [[a[0] + 6, a[1] - 1]]); paint('#f7f0f3', INK, 1.5); }
    }
    trace(F(-11, my + 21 + open * 48), [F(0, my + 25 + open * 48), F(11, my + 21 + open * 48)]); paint(null, 'rgba(98,58,88,0.5)', 3);
  }

  // ---- eyes ----
  const iris = [];
  for (const d of [-1, 1]) {
    const blink = d > 0 ? f.blinkL : f.blinkR; // the avatar's left eye is on the viewer's right
    const squint = m.skew * (d < 0 ? 0.1 : 0);
    const open = clamp((m.lid + m.wide + f.browUp * 0.12 - squint) * (1 - blink) * (1 - m.happyEyes), 0, 1.35);
    const E = (o, y, lift = 0) => F(d * (60 + o), 22 + y, lift);
    const shutY = mix(13, -13, m.happyEyes);
    const top = mix(shutY, -39, open), low = mix(shutY, 21, Math.min(1, open * 1.4)), tilt = m.browTilt * 6 * open;
    const inY = mix(8, 9, open) + tilt, outY = mix(2, -7, open);
    const upper = [E(-16, top + tilt), E(18, top), E(39, outY)];
    const shape = () => { trace(E(-36, inY), upper, [E(30, low + 2), E(-10, low + 5), E(-36, inY)]); };

    if (masked) { // light burning in a black socket; its shape carries the mood
      const X = (o, y) => E(o, y, 12), tl = m.browTilt * 9;
      trace(X(-34, 12 + tl), [X(-12, -36 + tl), X(46, -24 - tl * 0.6)], [X(48, 12), X(12, 29)], [X(-20, 31), X(-34, 12 + tl)]); ctx.closePath(); paint('#060306', INK, 4);
      const c = X(4 + f.gx * d * 7, f.gy * 5 - 1); iris.push([c, Math.max(open, m.happyEyes * 0.8)]);
      glow(ctx, ...c, 44, rgb, 0.65);
      const hot = '#ffd2cc', lit = `rgb(${rgb})`;
      if (m.happyEyes > 0.5 || open < 0.12) { // ^ when happy, a thin line when shut
        const up = m.happyEyes > 0.5 ? -22 : 9; trace(X(-24, 9), [X(5, 2 + up), X(36, 1)]); paint(null, lit, 11); paint(null, hot, 4);
      } else if (m.heart > 0.5) { heartPath(ctx, ...c, 21); paint(lit); heartPath(ctx, ...c, 11); paint(hot); }
      else if (m.pupil < 0.45) { // shock: small dot. void: dot in a ring
        ctx.beginPath(); ctx.arc(...c, 8 * Math.min(1, open), 0, TAU); paint(hot, lit, 5);
        if (m.cracks > 0.5) { ctx.beginPath(); ctx.arc(...c, 19, 0, TAU); paint(null, lit, 3.5); }
      } else {
        const o = Math.min(1.1, open), glare = (k) => { trace(X(4 - 30 * k, 4 + (5 + tl) * k), [X(4 - 4 * k, 2 + (-34 * o + tl) * k), X(4 + 34 * k, -2 + (-12 * o - tl * 0.5) * k)], [X(4 + 12 * k, 4 + 24 * o * k), X(4 - 30 * k, 4 + (5 + tl) * k)]); };
        glare(1); paint(lit); glare(0.62); paint(hot);
        ctx.beginPath(); ctx.ellipse(...c, 3.2 * m.pupil + 0.8, 13 * o, s.roll, 0, TAU); paint('#120306');
      }
      continue;
    }

    // tired shadow under and around the eye
    const u = E(2, 24); glow(ctx, ...u, 46, '74,32,70', 0.42 + m.dark * 0.35);

    if (open > 0.04) {
      shape();
      const v = Math.round(mix(222, 10, m.dark)); paint(`rgb(${v},${Math.round(v * 0.95)},${v})`);
      ctx.save(); shape(); ctx.clip();
      const gx = f.gx * 15, gyy = f.gy * 11 - 5;
      const c = F(d * 61 + gx, 20 + gyy), e = F(d * 61 + gx + 10, 20 + gyy);
      const sx = clamp((e[0] - c[0]) / 10, 0.4, 1.1), r = 24 * mix(0.86, 1, clamp(m.pupil));
      iris.push([c, open]);
      const g = ctx.createLinearGradient(0, c[1] - r, 0, c[1] + r * 1.15);
      g.addColorStop(0, '#14060c'); g.addColorStop(0.45, `rgb(${rgb})`); g.addColorStop(1, '#ffe9ee');
      ctx.beginPath(); ctx.ellipse(...c, r * sx, r * 1.16, s.roll, 0, TAU); paint(g, '#12060c', 4);
      if (m.heart > 0.5) { heartPath(ctx, c[0], c[1], 13 * sx); paint('#fff0f4'); }
      else { ctx.beginPath(); ctx.ellipse(...c, clamp(5.5 * m.pupil, 2, 9) * sx, 16 * mix(0.55, 1, clamp(m.pupil)), s.roll, 0, TAU); paint('#0a0308'); }
      ctx.beginPath(); ctx.arc(c[0] - 8 * sx, c[1] - 11, 5.5, 0, TAU); paint('rgba(255,255,255,0.95)');
      ctx.beginPath(); ctx.arc(c[0] + 8 * sx, c[1] + 10, 2.8, 0, TAU); paint('rgba(255,255,255,0.7)');
      // lid shadow
      trace(E(-36, inY), upper, [E(18, top + 15), E(-16, top + 15 + tilt), E(-36, inY + 8)]); paint('rgba(20,8,26,0.55)');
      ctx.restore();
    }
    // heavy upper lashes with a flick; thinner line below
    trace(E(-39, inY + 2), [E(-18, top - 5 + tilt), E(18, top - 8), E(44, outY - 4)], [E(56, outY - 14)], [E(50, outY + 3), E(38, outY + 5)], [E(18, top + 3), E(-16, top + 2 + tilt), E(-39, inY + 2)]);
    paint(INK, INK, 2);
    trace(E(40, outY - 2), [E(52, outY + 2), E(58, outY - 1)]); paint(null, INK, 3);
    if (open > 0.15) {
      trace(E(-20, low + 3), [E(6, low + 7), E(32, low - 2)]); paint(null, 'rgba(20,8,20,0.8)', 3);
      trace(E(-22, top - 7 + tilt), [E(4, top - 17), E(34, outY - 17)]); paint(null, 'rgba(70,38,66,0.7)', 2.5);
    }

    // brow: + tilt = inner end down (angry)
    const by = -56 + m.browY - f.browUp * 15 + f.browDown * 9 - (d > 0 ? m.skew * 13 : 0);
    const tl = m.browTilt * 15 + f.browDown * 5;
    trace(E(-33, by + tl + 3, 8), [E(4, by - 12, 8), E(46, by - tl * 0.35 + 2, 8)], [E(4, by - 3, 8), E(-32, by + tl + 11, 8)]); ctx.closePath();
    paint('#191320', INK, 2);
  }

  // ---- hair on top ----
  function bangs(drop) {
    // fringe strands: root a, root b, tip, bow
    for (const [ax, bx, tx, ty, bow] of [[-122, -58, -112, 42, -16], [58, 122, 114, 40, 16], [-104, -30, -78, 8, -8], [36, 108, 82, 4, 10], [-66, 6, -36, 14, -6], [-8, 74, 48, -6, 12], [-34, 34, 6, 30, 5]]) {
      lock(ax, -118 + drop, bx, -128 + drop, tx, ty + drop, bow, drop ? 118 : 122, drop ? 128 : 142, 0.22);
      paint(drop ? 'rgba(78,46,88,0.5)' : hair, drop ? null : INK, 3.5);
    }
  }
  bangs(0);
  // side strands framing the face; the first closes the gap at the temple when the head turns
  for (const d of [-1, 1]) {
    lock(d * 138, -100, d * 84, -118, d * 124, 92, d * 8, 82, 84, 0.4); paint(hair, INK, 3.5);
    lock(d * 142, -90, d * 92, -120, d * 130, 168, d * 20, 40, 50, 0.7); paint(hair, INK, 4);
    if (!hoodUp) lock(d * 150, -70, d * 112, -110, d * 190, 104, d * 26, 20, 10, 0.6); paint(hair, INK, 4);
  }
  // crown
  trace(P(-146, -58, 40), [P(-168, -170, 30), P(-92, -232, 20), P(4, -232, 30)], [P(98, -232, 20), P(168, -168, 30), P(146, -58, 40)], [P(120, -112, 112), P(60, -112, 128)], [P(20, -128, 134), P(-10, -106, 134)], [P(-64, -126, 128), P(-104, -96, 108)], [P(-130, -92, 80), P(-146, -58, 40)]);
  paint(hair, null);
  trace(P(-146, -58, 40), [P(-168, -170, 30), P(-92, -232, 20), P(4, -232, 30)], [P(98, -232, 20), P(168, -168, 30), P(146, -58, 40)]); paint(null, INK, 4);
  // loose hairs
  for (const [x, tx, ty] of [[-20, -62, -262], [14, 52, -270], [2, 14, -252]]) { trace(P(x - 12, -222, 24), [P(mix(x, tx, 0.4), -250, 24, 0.2), P(tx, ty, 24, 0.5)], [P(mix(x, tx, 0.7), -238, 24, 0.2), P(x + 14, -222, 24)]); paint('#1f1a29', INK, 3); }
  // shine band + colored streaks + rim light
  for (const [x, w] of [[-98, 26], [-70, 40], [-32, 50], [12, 44], [50, 42], [84, 28]]) {
    const y = -176 + (x / 100) ** 2 * 22; // band follows the round head
    trace(P(x - w / 2, y, 90), [P(x, y - 7, 92), P(x + w / 2, y, 90)], [P(x + w * 0.2, y + 14, 98), P(x + w * 0.05, y + 34, 106)], [P(x - w * 0.12, y + 12, 98), P(x - w / 2, y, 90)]); paint('rgba(160,150,205,0.26)');
  }
  for (const [ax, tx, ty, bow] of [[70, 84, -14, 10], [-88, -106, 18, -14], [-14, 2, 12, 5]]) { lock(ax - 7, -116, ax + 7, -120, tx, ty, bow, 124, 143, 0.22); paint(`rgba(${rgb},0.75)`); }
  if (!hoodUp) trace(P(150, -40, 30), [P(172, -166, 28), P(98, -230, 20), P(10, -232, 30)]), paint(null, `rgba(${rgb},0.75)`, 3.5);
  if (hoodUp) {
    const inner = (k) => { // edge of the opening; k pushes it outward
      const q = (x, y, z) => P(x * k, y * k, z);
      ctx.bezierCurveTo(...q(152, 130, 60), ...q(166, -60, 80), ...q(112, -158, 100)); ctx.bezierCurveTo(...q(54, -212, 118), ...q(-54, -212, 118), ...q(-112, -158, 100)); ctx.bezierCurveTo(...q(-166, -60, 80), ...q(-152, 130, 60), ...q(-88, 246, 40)); };
    trace(B(-146, 330), [P(-240, 90, -10), P(-202, -196, -10), P(-64, -270, -10)], [P(0, -304, -20), P(64, -270, -10)], [P(202, -196, -10), P(240, 90, -10), B(146, 330)], [P(88, 246, 40)]);
    inner(1); ctx.closePath(); paint(fade(-290, 280, '#38333f', cloth[0], cloth[1]), INK, 4);
    for (const d of [-1, 1]) { trace(P(d * 128, -196, 40), [P(d * 186, -90, 20), P(d * 180, 60, 20)]); paint(null, 'rgba(0,0,0,0.4)', 5); trace(P(d * 156, 110, 30), [P(d * 164, 180, 20), P(d * 132, 244, 20)]); paint(null, 'rgba(0,0,0,0.4)', 5); }
    ctx.beginPath(); ctx.moveTo(...P(88 * 1.05, 246 * 1.05, 40)); inner(1.05);
    if (gear.outfit === 'cyber') { paint(null, `rgba(${rgb},0.3)`, 13); paint(null, `rgb(${rgb})`, 4); } else paint(null, 'rgba(0,0,0,0.5)', 3);
    trace(P(62, -266, -10), [P(199, -192, -10), P(236, 90, -10), B(143, 324)]); paint(null, `rgba(${rgb},0.6)`, 3.5);
    horns();
  }

  // ---- things that sit on the face ----
  if (m.tears > 0.01) for (const d of [-1, 1]) {
    ctx.globalAlpha = m.tears;
    trace(F(d * 52, 46), [F(d * 62, 80), F(d * 56, 116)], [F(d * 72, 84), F(d * 68, 46)]); ctx.closePath(); paint(masked ? `rgba(${rgb},0.75)` : 'rgba(170,205,255,0.5)');
    const k = (t * 0.55 + (d > 0 ? 0.45 : 0)) % 1, q = F(d * 60, 50 + k * 95);
    ctx.beginPath(); ctx.ellipse(q[0], q[1], 5.5, 9, 0, 0, TAU); paint(`rgba(${masked ? '255,120,110' : '205,228,255'},${0.95 * (1 - k * k)})`);
    ctx.globalAlpha = 1;
  }
  if (m.vein > 0.01) {
    const q = F(80, -66, 34), r = 21 * m.vein * (1 + Math.sin(t * 9) * 0.1);
    for (let i = 0; i < 4; i++) { const a = i * Math.PI / 2 + 0.3, c = Math.cos(a), n = Math.sin(a), r2 = (u, v) => [q[0] + (u * c - v * n) * r, q[1] + (u * n + v * c) * r];
      trace(r2(0.28, 1), [r2(0.24, 0.24), r2(1, 0.28)]); paint(null, INK, 9); paint(null, `rgb(${rgb})`, 5); }
  }
  // eye light, last so it spills over the hair
  ctx.save(); ctx.globalCompositeOperation = 'lighter';
  for (const [c, open] of iris) {
    const a = m.glow * clamp(open * 1.6) * (0.9 + Math.sin(t * 7) * 0.1);
    glow(ctx, ...c, 95, rgb, 0.42 * a);
    if (m.glow > 0.8) { ctx.save(); ctx.translate(...c); ctx.scale(1, 0.07); glow(ctx, 0, 0, 170, rgb, (m.glow - 0.8) * 4 * a); ctx.restore(); }
  }
  ctx.restore();
  return { head: P(0, 0, 0), body: B(0, 0) }; // hands.js hangs the arms on these
}
