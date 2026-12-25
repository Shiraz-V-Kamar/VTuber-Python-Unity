// Optional 3D style: draws any .vrm avatar on its own canvas. Loaded only when picked.
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { VRMLoaderPlugin, VRMUtils } from '@pixiv/three-vrm';
import { clamp, ease, toExpressions } from './mapping.js';

const MOOD_SHAPES = { joy: 'happy', smug: 'relaxed', rage: 'angry', sad: 'sad', shock: 'surprised', love: 'happy' };

const renderer = new THREE.WebGLRenderer({ alpha: true, antialias: true });
const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(22, 1, 0.1, 20);
const sun = new THREE.DirectionalLight(0xffffff, Math.PI);
sun.position.set(1.5, 1.5, 2);
scene.add(sun);
const loader = new GLTFLoader();
loader.register((parser) => new VRMLoaderPlugin(parser));

let vrm = null, headY = 1.4;
const weights = {}, euler = new THREE.Euler(0, 0, 0, 'YXZ');

// Rotate a bone in viewer space (avatar faces the camera, x = its left).
function turn(bone, x, y, z) {
  const node = vrm.humanoid.getNormalizedBoneNode(bone);
  if (!node) return;
  const f = vrm.meta.metaVersion === '0' ? -1 : 1; // VRM 0.x bones have x and z flipped
  node.quaternion.setFromEuler(euler.set(x * f, y, z * f));
}

export async function loadAvatar(url) {
  const next = (await loader.loadAsync(url)).userData.vrm;
  if (!next) throw new Error('This file is not a VRM avatar.');
  if (vrm) { scene.remove(vrm.scene); VRMUtils.deepDispose(vrm.scene); }
  vrm = next;
  for (const k in weights) delete weights[k];
  VRMUtils.rotateVRM0(vrm); // old VRM 0.x files face backwards
  vrm.scene.traverse((o) => { o.frustumCulled = false; });
  scene.add(vrm.scene);
  // Arms down from the T-pose.
  for (const [side, dir] of [['left', -1], ['right', 1]]) {
    turn(`${side}UpperArm`, 0, 0, dir * 1.25);
    turn(`${side}LowerArm`, 0, 0, dir * 0.1);
  }
  vrm.update(0);
  vrm.scene.updateMatrixWorld(true);
  headY = vrm.humanoid.getNormalizedBoneNode('head').getWorldPosition(new THREE.Vector3()).y + 0.05;
  vrm.springBoneManager?.reset();
}

// Returns a canvas holding the avatar on a see-through background.
export function drawAvatar({ now, dt, pose, scores, gaze, strength, mood, zoom, width, height }) {
  const canvas = renderer.domElement;
  if (canvas.width !== width || canvas.height !== height) renderer.setSize(width, height, false);
  camera.aspect = width / height;
  const visible = 0.52 / zoom; // metres of avatar shown top to bottom
  camera.position.set(0, headY - visible * 0.13, visible / 2 / Math.tan(THREE.MathUtils.degToRad(camera.fov / 2)));
  camera.updateProjectionMatrix();
  if (vrm) {
    // Spread the turn over head, neck and chest so it looks alive.
    const breath = Math.sin(now / 1000 * 1.6) * 0.012;
    turn('head', pose.x * 0.6, pose.y * 0.6, pose.z * 0.6);
    turn('neck', pose.x * 0.3, pose.y * 0.3, pose.z * 0.3);
    turn('chest', pose.x * 0.1 + breath, pose.y * 0.15, pose.z * 0.15);
    turn('spine', 0, 0, clamp(-pose.side, -0.25, 0.25));

    const names = vrm.expressionManager.expressions.map((e) => e.expressionName);
    const target = toExpressions(names, scores, strength);
    const shape = names.find((n) => n.toLowerCase() === MOOD_SHAPES[mood]);
    if (shape) target[shape] = Math.max(target[shape] ?? 0, 0.7);
    for (const name in { ...weights, ...target }) {
      const tau = /blink/i.test(name) ? 0.02 : name === shape ? 0.12 : 0.04; // blinks are short, follow them fast
      weights[name] = ease(weights[name] ?? 0, target[name] ?? 0, dt, tau);
      vrm.expressionManager.setValue(name, weights[name]);
    }
    if (vrm.lookAt) { vrm.lookAt.yaw = gaze.yaw; vrm.lookAt.pitch = gaze.pitch; }
    vrm.update(dt);
  }
  renderer.render(scene, camera);
  return canvas;
}
