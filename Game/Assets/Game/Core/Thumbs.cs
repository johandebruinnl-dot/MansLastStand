using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MLS
{
    /// <summary>Small pictures of every building, vehicle, component and hull, photographed from our own models. What the peoples of the sky build is photographed when somebody first looks at it.</summary>
    public static class Thumbs
    {
        static readonly Dictionary<string, RenderTexture> pics = new Dictionary<string, RenderTexture>(); static Camera cam; static Transform stage;
        public static Texture Get(string id)
        {
            if (pics.TryGetValue(id, out var t)) return t; bool ship = id.StartsWith("hull:"); string model = ship ? id.Substring(5) : id; if (cam == null || !ModelLib.Has(model)) return Texture2D.blackTexture;
            var back = Look.Remember(); Look.Studio(); Shoot(id, model, model == "strider" || model == "skimmer" ? 6 : 0, ship ? 58 : 38, ship ? 26 : 24); back(); return pics[id];
        }
        public static void Make(Transform root, MLS.Sim.Database db)
        {
            var g = new GameObject("Photo"); g.transform.SetParent(root); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.fieldOfView = 24; cam.nearClipPlane = 0.1f; cam.farClipPlane = 5000; cam.allowHDR = false; cam.cullingMask = 1 << 30; var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; stage = new GameObject("stage").transform; stage.SetParent(root); stage.position = new Vector3(0, -3000, 0); Look.Studio();
            foreach (var b in db.buildings) Shoot(b.id, b.id, 0, 38, 26); Shoot("hq_town", "hq_town", 0, 38, 26); foreach (var m in db.modules) Shoot("m_" + m.id, "m_" + m.id, 0, 34, 28); Shoot("m_site", "m_site", 0, 34, 28); Shoot("city", "orbital_city", 0, 30, 14); foreach (var u in db.units) if (!u.hidden) Shoot(u.id, u.id, 0, 38, 24); foreach (var c in db.components) Shoot("c_" + c.id, "c_" + c.id, 0, 40, 24); foreach (var h in db.hulls) Shoot("hull:" + h.id, h.id, 0, 58, 26);
        }
        static RenderTexture world;
        /// <summary>A photograph of a planet, for the menu.</summary>
        public static Texture World(Material m, float turn)
        {
            if (world == null) { world = new RenderTexture(300, 300, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; world.Create(); } m.SetVector("_SunPos", new Vector4(-0.62f, 0.42f, -0.66f, 0)); var v = ModelLib.Shape(ModelLib.Sphere, m, stage, "world"); v.gameObject.layer = 30; v.transform.localScale = Vector3.one * 10; v.transform.localRotation = Quaternion.Euler(-14, turn, 8);
            var at = stage.position; cam.transform.rotation = Quaternion.identity; cam.transform.position = at - Vector3.forward * 60; float f = cam.fieldOfView; cam.fieldOfView = 2 * Mathf.Atan2(ModelLib.Sphere.bounds.extents.x * 10 * 1.05f, 60) * Mathf.Rad2Deg; cam.nearClipPlane = 1; cam.farClipPlane = 200; cam.targetTexture = world; cam.Render(); cam.targetTexture = null; cam.fieldOfView = f; Object.DestroyImmediate(v.gameObject); return world;
        }
        static void Shoot(string key, string model, int faction, float yaw, float pitch)
        {
            var v = ModelLib.Spawn(model, faction, stage); foreach (var t in v.GetComponentsInChildren<Transform>()) t.gameObject.layer = 30; var b = v.model.bounds; float r = b.extents.magnitude; v.transform.localRotation = Quaternion.Euler(0, 180 + yaw, 0); var c = v.transform.TransformPoint(b.center); cam.transform.rotation = Quaternion.Euler(pitch, 0, 0); float ty = Mathf.Tan(12 * Mathf.Deg2Rad), tx = ty * 224 / 168f, need = 0; var iq = Quaternion.Inverse(cam.transform.rotation); for (int i = 0; i < 8; i++) { var q = iq * (v.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - c); need = Mathf.Max(need, Mathf.Abs(q.x) / tx - q.z, Mathf.Abs(q.y) / ty - q.z); } cam.transform.position = c - cam.transform.forward * need * 0.96f; cam.farClipPlane = r * 10; cam.nearClipPlane = r * 0.5f; var rt = new RenderTexture(224, 168, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, useMipMap = true, autoGenerateMips = true }; rt.Create(); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; pics[key] = rt; Object.DestroyImmediate(v.gameObject);
        }
    }
}
