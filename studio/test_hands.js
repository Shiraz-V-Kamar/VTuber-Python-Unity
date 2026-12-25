import assert from 'node:assert/strict';
import { faceFrame, Hands, handWindow, newSigns, placeHand } from './hands.js';

// A 1000x1000 picture: face centred at 500,400 and 300 px tall = 1 unit per pixel
const face = []; face[10] = { x: 0.5, y: 0.25 }; face[152] = { x: 0.5, y: 0.55 }; face[234] = { x: 0.4, y: 0.4 }; face[454] = { x: 0.6, y: 0.4 };
const frame = faceFrame(face, 1000, 1000);
assert.ok(Math.abs(frame.unit - 1) < 1e-9);
const handAt = (x, y) => Array.from({ length: 21 }, (_, i) => ({ x: x + (i % 4) * 0.01, y: y - i * 0.002, z: 0 }));
// Picture right stays right; far hands are pulled in, but keep their direction
const far = placeHand(handAt(0.95, 0.4), frame, 1000, 1000);
assert.ok(far[0][0] > 200 && far[0][0] < 450);
// Two hands with the same label still end up on both sides
const hands = new Hands();
const L = placeHand(handAt(0.8, 0.7), frame, 1000, 1000), R = placeHand(handAt(0.2, 0.7), frame, 1000, 1000);
hands.see([{ side: 'left', points: R }, { side: 'left', points: L }], 0);
assert.equal(hands.sides.left.goal, L); assert.equal(hands.sides.right.goal, R);
// A hand far on one side belongs to that side, whatever the label says
const one = new Hands(); one.see([{ side: 'right', points: L }], 0);
assert.ok(one.sides.left.goal && !one.sides.right.goal);
// The tracker window stays inside the picture sideways, is centred when taller than it, and ignores small moves
const v = handWindow(null, { x: 640, y: 200, unit: 3 }, 1280, 720);
assert.ok(v.x >= 0 && v.x + v.side <= 1280);
assert.equal(v.y, (720 - v.side) / 2);
assert.equal(handWindow(v, { x: 650, y: 205, unit: 3 }, 1280, 720), v);
// Arm comes up while seen, drops after the hand is gone
for (let i = 0; i < 9; i++) hands.update(i * 33, 0.033);
assert.ok(hands.sides.left.up > 0.9);
for (let i = 0; i < 60; i++) hands.update(1000 + i * 33, 0.033);
assert.ok(hands.sides.left.up < 0.01);
// A held sign fires once, survives a dropped frame, and fires again only after a rest
const h2 = new Hands(); let fired = [];
const show = (sign, from, to) => { for (let t = from; t < to; t += 66) { h2.see([{ side: 'left', points: L, sign }], t); fired.push(...newSigns(h2, t).map((m) => m.sign)); } };
show('fist', 0, 200); assert.deepEqual(fired, []); // too short
show('fist', 200, 1500); show(null, 1500, 1560); show('fist', 1566, 2500); assert.deepEqual(fired, ['fist']);
show(null, 2500, 3300); show('fist', 3300, 4000); assert.deepEqual(fired, ['fist', 'fist']);
show('peace', 4000, 4600); assert.deepEqual(fired, ['fist', 'fist', 'peace']);
console.log('ok');
