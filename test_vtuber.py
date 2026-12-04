import numpy as np

from vtuber import blend_name, head_quat, mat_to_quat

# identity -> no rotation
assert np.allclose(mat_to_quat(np.eye(3)), (0, 0, 0, 1))
# 90 deg about y
a = np.pi / 2
ry = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
assert np.allclose(mat_to_quat(ry), (0, np.sin(a / 2), 0, np.cos(a / 2)))
# scale in the transform is ignored
t = np.eye(4); t[:3, :3] = ry * 2.5
assert np.allclose(head_quat(t, mirror=True), mat_to_quat(ry))
# no-mirror flips yaw direction
assert np.allclose(head_quat(t, mirror=False), (0, -np.sin(a / 2), 0, np.cos(a / 2)))
# mirror swaps sides
assert blend_name("eyeBlinkLeft", True) == "eyeBlinkRight"
assert blend_name("mouthSmileRight", True) == "mouthSmileLeft"
assert blend_name("jawOpen", True) == "jawOpen"
print("ok")
