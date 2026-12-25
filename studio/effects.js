// Backdrop, particles and one-shot effects. Same coordinates as character.js.
import { glow, heartPath } from './character.js';

const TAU = Math.PI * 2;
const rand = (a, b) => a + Math.random() * (b - a);

// What each mood adds on its own: particles per second, by kind.
const MOOD_FX = {
  calm: { ember: 5, smoke: 2 },
  joy: { spark: 16 },
  smug: { ember: 9, smoke: 4 },
  rage: { flame: 75, ember: 45 },
  sad: { rain: 70, smoke: 3 },
  shock: {},
  love: { heart: 9, spark: 4 },
  void: { shadow: 26, ember: 12 },
};

const KINDS = {
  ember: (b) => ({ x: rand(-b.w, b.w), y: b.bottom, vx: rand(-15, 15), vy: rand(-150, -60), life: rand(3, 6), r: rand(2, 5), front: Math.random() < 0.35 }),
  smoke: (b) => ({ x: rand(-b.w, b.w), y: rand(b.bottom - 260, b.bottom), vx: rand(-22, 22), vy: rand(-40, -12), life: rand(4, 7), r: rand(120, 240) }),
  shadow: () => { const a = rand(0, TAU); return { x: Math.cos(a) * 170, y: Math.sin(a) * 200 + 60, vx: Math.cos(a) * 60, vy: Math.sin(a) * 40 - 90, life: rand(1, 2.2), r: rand(50, 120) }; },
  flame: () => { const x = rand(-260, 260); return { x, y: rand(200, 480), vx: -x * 0.25, vy: rand(-430, -230), life: rand(0.6, 1.3), r: rand(45, 100) }; },
  spark: (b) => ({ x: rand(-b.w, b.w), y: rand(b.top, 300), vx: 0, vy: rand(-25, -5), life: rand(0.8, 1.8), r: rand(6, 17), front: Math.random() < 0.4 }),
  rain: (b) => ({ x: rand(-b.w - 150, b.w), y: b.top - 30, vx: 90, vy: rand(1100, 1500), life: 1.2, r: rand(18, 38), front: Math.random() < 0.25 }),
  heart: () => ({ x: rand(-330, 330), y: rand(80, 420), vx: rand(-20, 20), vy: rand(-140, -70), life: rand(1.8, 3), r: rand(9, 24), front: Math.random() < 0.5, spin: rand(0, TAU) }),
};

function bolt(x, y, angle, length) {
  const pts = [[x, y]], c = Math.cos(angle), s = Math.sin(angle);
  for (let go = 0; go < length; ) { const f = rand(35, 80), o = rand(-55, 55); go += f; x += c * f - s * o; y += s * f + c * o; pts.push([x, y]); }
  return pts;
}

export class Effects {
  parts = [];
  debt = {};
  shots = {}; // one-shot name -> seconds since it fired
  bolts = [];

  // at: where it starts, e.g. a hand. Without it, effects start at the head.
  fire(name, at) {
    const [x, y] = at ?? [0, 0];
    this.shots[name] = 0;
    if (name === 'lightning') {
      this.from = at;
      this.bolts = at ? [-2.8, -2.2, -1.57, -0.94, -0.34].map((a) => bolt(x, y, a + rand(-0.2, 0.2), rand(300, 620)))
        : [-1, 1].map((d) => bolt(d * rand(230, 420), -420, Math.PI / 2, 920));
    }
    if (name === 'hearts') for (let i = 0; i < 34; i++) {
      const a = rand(-Math.PI, 0), v = rand(90, 420), heart = i % 2;
      this.parts.push({ kind: heart ? 'heart' : 'spark', x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, r: heart ? rand(10, 24) : rand(8, 20), life: rand(0.8, 1.8), age: 0, front: true, spin: rand(0, TAU) });
    }
    if (name === 'burst') for (let i = 0; i < 46; i++) {
      const a = rand(0, TAU), v = rand(200, 620);
      this.parts.push({ kind: i % 3 ? 'shadow' : 'ember', x: x + Math.cos(a) * (at ? 30 : 90), y: y + Math.sin(a) * (at ? 30 : 110), vx: Math.cos(a) * v, vy: Math.sin(a) * v, r: i % 3 ? rand(70, 160) : rand(3, 7), life: rand(0.6, 1.5), age: 0, front: i % 3 === 0 });
    }
  }

  // 1 when fired, falling to 0 after `sec`
  pulse(name, sec) { const a = this.shots[name]; return a === undefined || a >= sec ? 0 : 1 - a / sec; }

  update(dt, mood, amount, box) {
    for (const k in this.shots) this.shots[k] += dt;
    for (const [kind, rate] of Object.entries(MOOD_FX[mood])) {
      this.debt[kind] = (this.debt[kind] ?? 0) + rate * amount * dt;
      while (this.debt[kind] >= 1) { this.debt[kind] -= 1; this.parts.push({ kind, age: 0, ...KINDS[kind](box) }); }
    }
    for (const p of this.parts) { p.age += dt; p.x += p.vx * dt; p.y += p.vy * dt; }
    this.parts = this.parts.filter((p) => p.age < p.life);
  }

  // Dark room: soft light, a ring behind the head, a vignette.
  room(ctx, box, rgb, t) {
    const g = ctx.createRadialGradient(0, -20, 60, 0, 60, Math.max(box.w, 560) * 1.15);
    g.addColorStop(0, '#2c2236'); g.addColorStop(0.5, '#15101c'); g.addColorStop(1, '#060509');
    ctx.fillStyle = g; ctx.fillRect(-box.w - 60, box.top - 60, box.w * 2 + 120, box.bottom - box.top + 120);
    glow(ctx, 0, -40, 430, rgb, 0.2 + Math.sin(t * 0.9) * 0.03);
    ctx.strokeStyle = `rgba(${rgb},0.5)`; ctx.lineWidth = 3;
    ctx.beginPath(); ctx.arc(0, -40, 292, 0, TAU); ctx.stroke();
    ctx.strokeStyle = `rgba(${rgb},0.22)`; ctx.lineWidth = 12; ctx.setLineDash([2, 21]);
    ctx.lineDashOffset = t * 9; ctx.beginPath(); ctx.arc(0, -40, 314, 0, TAU); ctx.stroke(); ctx.setLineDash([]);
  }

  draw(ctx, front, rgb) {
    ctx.save();
    for (const p of this.parts) {
      if (Boolean(p.front) !== front) continue;
      const k = p.age / p.life, a = Math.min(1, k * 5) * (1 - k);
      const add = p.kind !== 'smoke' && p.kind !== 'shadow';
      ctx.globalCompositeOperation = add ? 'lighter' : 'source-over';
      if (p.kind === 'ember') { const x = p.x + Math.sin(p.age * 3 + p.r) * 12; glow(ctx, x, p.y, p.r * 5, rgb, a * 0.7); glow(ctx, x, p.y, p.r * 1.4, '255,225,215', a); }
      else if (p.kind === 'smoke') glow(ctx, p.x, p.y, p.r * (0.7 + k), '92,78,112', a * 0.2);
      else if (p.kind === 'shadow') glow(ctx, p.x, p.y, p.r * (0.6 + k), '8,3,14', a * 0.85);
      else if (p.kind === 'flame') { glow(ctx, p.x, p.y, p.r * (1.1 - k * 0.7), rgb, a * 0.5); glow(ctx, p.x, p.y, p.r * 0.4 * (1 - k), '255,190,120', a * 0.5); }
      else if (p.kind === 'rain') { ctx.strokeStyle = `rgba(150,175,220,${0.4 * Math.min(1, p.age * 9)})`; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(p.x, p.y); ctx.lineTo(p.x + p.r * 0.07, p.y + p.r); ctx.stroke(); }
      else if (p.kind === 'heart') { ctx.globalCompositeOperation = 'source-over'; ctx.globalAlpha = Math.min(1, a * 2); heartPath(ctx, p.x + Math.sin(p.age * 3 + p.spin) * 14, p.y, p.r); ctx.fillStyle = `rgb(${rgb})`; ctx.fill(); ctx.strokeStyle = '#1a0610'; ctx.lineWidth = 2.5; ctx.stroke(); ctx.globalAlpha = 1; }
      else if (p.kind === 'spark') {
        const r = p.r * Math.sin(k * Math.PI); ctx.fillStyle = `rgba(255,235,225,${a * 1.4})`; ctx.beginPath();
        for (let i = 0; i < 8; i++) { const q = i % 2 ? r * 0.2 : r, an = i * Math.PI / 4; ctx.lineTo(p.x + Math.cos(an) * q, p.y + Math.sin(an) * q); }
        ctx.fill(); glow(ctx, p.x, p.y, r * 2.4, rgb, a * 0.6);
      }
    }
    if (front === Boolean(this.from)) { // from a hand: in front of the body
      const z = this.pulse('lightning', 0.7);
      if (z && (z > 0.75 || Math.random() < z)) {
        ctx.globalCompositeOperation = 'lighter';
        glow(ctx, ...(this.from ?? [0, -40]), this.from ? 330 : 640, rgb, z * 0.65);
        for (const pts of this.bolts) for (const [w, c] of [[22, `rgba(${rgb},${z * 0.3})`], [9, `rgba(${rgb},${z * 0.8})`], [3.5, `rgba(255,245,250,${z})`]]) {
          ctx.lineWidth = w; ctx.strokeStyle = c; ctx.beginPath(); pts.forEach((q) => ctx.lineTo(...q)); ctx.stroke();
        }
      }
    }
    ctx.restore();
  }

  // Shock lines pointing at the head.
  lines(ctx, power, box, t) {
    if (power < 0.02) return;
    const step = Math.floor(t * 12); // redraw 12 times a second, like hand animation
    ctx.fillStyle = `rgba(235,228,245,${0.8 * power})`;
    ctx.beginPath();
    for (let i = 0; i < 54; i++) {
      const j = Math.abs(Math.sin(i * 91.7 + step * 47.3)), a = (i + j * 0.7) / 54 * TAU, far = Math.max(box.w, box.bottom) * 1.6;
      const near = 330 + j * 130, w = 0.004 + j * 0.011;
      ctx.moveTo(Math.cos(a) * near, Math.sin(a) * near);
      ctx.lineTo(Math.cos(a - w) * far, Math.sin(a - w) * far); ctx.lineTo(Math.cos(a + w) * far, Math.sin(a + w) * far);
    }
    ctx.fill();
  }

  // Works on finished pixels: torn, shifted strips. Call with an untransformed context.
  glitch(ctx, power, solid) {
    if (power < 0.02) return;
    const { width: w, height: h } = ctx.canvas;
    for (let i = 0; i < 12 * power; i++) {
      const y = Math.floor(rand(0, h * 0.95)), sh = Math.ceil(rand(h * 0.006, h * 0.07)), dx = Math.round(rand(-0.06, 0.06) * w * power);
      if (!solid) { // see-through video: move the strip, do not leave the old one behind
        const strip = this.strip ??= document.createElement('canvas');
        strip.width = w; strip.height = sh; strip.getContext('2d').drawImage(ctx.canvas, 0, y, w, sh, 0, 0, w, sh);
        ctx.clearRect(0, y, w, sh); ctx.drawImage(strip, dx, y);
      } else ctx.drawImage(ctx.canvas, 0, y, w, sh, dx, y, w, sh);
    }
  }
}
