import assert from 'node:assert/strict';
import { ease, readMood, toExpressions, toFace, toGaze } from './mapping.js';

// Perfect-sync avatar gets matching shapes, any letter case, never gaze shapes
const ps = toExpressions(['JawOpen', 'MouthSmileLeft', 'EyeBlinkLeft', 'EyeLookUpLeft'],
  { jawOpen: 0.4, mouthSmileLeft: 0.9, eyeBlinkLeft: 0.65, eyeLookUpLeft: 1, _neutral: 1 }, 2);
assert.deepEqual(ps, { JawOpen: 0.8, MouthSmileLeft: 1, EyeBlinkLeft: 1 });

// Plain avatar: open jaw = "aa", resting eye stays open, sides stay apart
const plain = toExpressions(['aa', 'oh', 'blinkLeft', 'blinkRight'],
  { jawOpen: 1, eyeBlinkLeft: 0.7, eyeBlinkRight: 0.1 });
assert.deepEqual(plain, { aa: 1, oh: 0, blinkLeft: 1, blinkRight: 0 });

// Looking to own left = positive yaw; looking up = negative pitch
assert.ok(toGaze({ eyeLookOutLeft: 1, eyeLookInRight: 1 }).yaw > 0);
assert.ok(toGaze({ eyeLookUpLeft: 1, eyeLookUpRight: 1 }).pitch < 0);

// Smoothing gives the same result at 30 and 60 fps
const at60 = ease(ease(0, 1, 1 / 60, 0.05), 1, 1 / 60, 0.05);
assert.ok(Math.abs(at60 - ease(0, 1, 1 / 30, 0.05)) < 1e-9);

// 2D character: a wink stays on its own side; moods need a clear face
const wink = toFace({ eyeBlinkLeft: 0.7, eyeBlinkRight: 0.1 });
assert.deepEqual([wink.blinkL, wink.blinkR], [1, 0]);
assert.equal(readMood({}), 'calm');
assert.equal(readMood({ mouthSmileLeft: 0.8, mouthSmileRight: 0.8, jawOpen: 0.6 }), 'joy');
assert.equal(readMood({ jawOpen: 0.6, browInnerUp: 0.7 }), 'shock');
assert.equal(readMood({ browDownLeft: 0.7, browDownRight: 0.7 }), 'rage');
assert.equal(readMood({ browDownLeft: 0.7, browDownRight: 0.7 }, { browDownLeft: 0.6, browDownRight: 0.6 }), 'calm');
console.log('ok');
