using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MLS
{
    /// <summary>Small pictures of every building, vehicle, component and hull, photographed from our own models.</summary>
    public static class Thumbs
    {
        static readonly Dictionary<string, RenderTexture> pics = new Dictionary<string, RenderTexture>(); static Camera cam; static Transform stage;
        public static Texture Get(string id) => pics.TryGetValue(id, out var t) ? t : (Texture)Texture2D.blackTexture;
        public static void Make(Transform root, MLS.Sim.Database db)
        {
            var g = new GameObject("Photo"); g.transform.SetParent(root); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.fieldOfView = 24; cam.nearClipPlane = 0.1f; cam.farClipPlane = 5000; cam.allowHDR = false; cam.cullingMask = 1 << 30; var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; stage = new GameObject("stage").transform; stage.SetParent(root); stage.position = new Vector3(0, -3000, 0); Look.Studio();
            foreach (var b in db.buildings) Shoot(b.id, b.id, 0, 38, 26); Shoot("hq_town", "hq_town", 0, 38, 26); foreach (var m in db.modules) Shoot("m_" + m.id, "m_" + m.id, 0, 34, 28); Shoot("m_site", "m_site", 0, 34, 28); Shoot("city", "orbital_city", 0, 30, 14); foreach (var u in db.units) Shoot(u.id, u.id, u.hidden ? 6 : 0, 38, 24); foreach (var c in db.components) Shoot("c_" + c.id, "c_" + c.id, 0, 40, 24); foreach (var h in db.hulls) { Shoot("hull:" + h.id, h.id, 0, 58, 26); foreach (var s in new[] { "ommi_", "lumen_", "drovane_", "sarrakh_" }) if (ModelLib.Has(s + h.id)) Shoot("hull:" + s + h.id, s + h.id, s == "ommi_" ? 3 : s == "lumen_" ? 4 : s == "drovane_" ? 5 : 6, 58, 26); } Object.Destroy(g); Object.Destroy(stage.gameObject);
        }
        static void Shoot(string key, string model, int faction, float yaw, float pitch)
        {
            var v = ModelLib.Spawn(model, faction, stage); foreach (var t in v.GetComponentsInChildren<Transform>()) t.gameObject.layer = 30; var b = v.model.bounds; float r = b.extents.magnitude; v.transform.localRotation = Quaternion.Euler(0, 180 + yaw, 0); var c = v.transform.TransformPoint(b.center); cam.transform.rotation = Quaternion.Euler(pitch, 0, 0); float ty = Mathf.Tan(12 * Mathf.Deg2Rad), tx = ty * 224 / 168f, need = 0; var iq = Quaternion.Inverse(cam.transform.rotation); for (int i = 0; i < 8; i++) { var q = iq * (v.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - c); need = Mathf.Max(need, Mathf.Abs(q.x) / tx - q.z, Mathf.Abs(q.y) / ty - q.z); } cam.transform.position = c - cam.transform.forward * need * 0.96f; cam.farClipPlane = r * 10; cam.nearClipPlane = r * 0.5f; var rt = new RenderTexture(224, 168, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, useMipMap = true, autoGenerateMips = true }; rt.Create(); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; pics[key] = rt; Object.DestroyImmediate(v.gameObject);
        }
    }
}
