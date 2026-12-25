// Effects made in Unity: every particle prefab in Resources/Effects becomes a button and a key.
// File name = key, space, name ("y confetti"). To make your own: copy one, change it in the editor, save it with a free key.
// Order in Layer below 0 draws behind the character (blocky one only). 1 Unity unit = 100 stage units.
using System.Collections.Generic;
using UnityEngine;

public class Particles
{
    const int FRONT = 30, BACK = 31; // layers only this camera sees
    public readonly List<(char key, string name)> Names = new();
    readonly Dictionary<string, ParticleSystem> all = new();
    readonly Camera camera;

    public Particles()
    {
        foreach (var prefab in Resources.LoadAll<ParticleSystem>("Effects"))
        {
            if (prefab.transform.parent != null || prefab.name.Length < 3 || prefab.name[1] != ' ') continue;
            var p = Object.Instantiate(prefab);
            string name = prefab.name.Substring(2);
            foreach (var r in p.GetComponentsInChildren<ParticleSystemRenderer>()) r.gameObject.layer = r.sortingOrder < 0 ? BACK : FRONT;
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Names.Add((prefab.name[0], name)); all[name] = p;
        }
        camera = new GameObject("Effects camera").AddComponent<Camera>();
        camera.enabled = false; camera.orthographic = true; camera.clearFlags = CameraClearFlags.Depth; camera.nearClipPlane = 0.1f; camera.farClipPlane = 100; camera.allowHDR = false;
    }

    public void Fire(string name) { if (all.TryGetValue(name, out var p)) { p.Stop(true, ParticleSystemStopBehavior.StopEmitting); p.Play(); } }
    public void Keep(string name) { if (all.TryGetValue(name, out var p) && !p.isEmitting) p.Play(); } // call every frame to keep it going

    // scale, cx, cy: where the stage sits in the picture, same as Pen.SetTransform.
    public void Draw(RenderTexture to, bool front, double scale, double cx, double cy)
    {
        camera.targetTexture = to; camera.cullingMask = 1 << (front ? FRONT : BACK);
        camera.orthographicSize = (float)(to.height / 2.0 / scale / 100);
        camera.transform.position = new Vector3((float)((to.width / 2.0 - cx) / scale / 100), (float)(-(to.height / 2.0 - cy) / scale / 100), -50);
        camera.Render();
        camera.targetTexture = null;
    }
}
