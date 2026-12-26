using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MLS
{
    /// <summary>Light, sky, materials and colour grading for every place in the game.</summary>
    public static class Look
    {
        public static Camera Cam; public static Light Sun; static Material sky; static Bloom bloom; static ColorAdjustments grade; static Vignette vignette;
        static Texture2D envEarth, envSpace, envStudio; static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static Texture2D White; static Texture2D soft; static Texture2D Soft { get { if (soft != null) return soft; soft = new Texture2D(32, 1, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 32; i++) { float d = (i + 0.5f) / 16f - 1; float a = Mathf.Exp(-d * d * 5) * (1 - Mathf.Pow(Mathf.Abs(d), 6)); soft.SetPixel(i, 0, new Color(a, a, a, a)); } soft.Apply(); return soft; } }

        /// <summary>The whole picture of a people, if there is one.</summary>
        public static Texture2D Art(string n) { if (!arts.TryGetValue(n, out var t)) arts[n] = t = Resources.Load<Texture2D>("Textures/art_" + n); return t; } static readonly Dictionary<string, Texture2D> arts = new Dictionary<string, Texture2D>();
        public static Texture2D Tex(string n) { if (tex.TryGetValue(n, out var t) && t != null) return t; t = Resources.Load<Texture2D>("Textures/" + n); if (t == null) { Debug.LogWarning("No texture " + n); t = Texture2D.whiteTexture; } return tex[n] = t; }
        public static Shader Sh(string n) { var s = Resources.Load<Shader>("Shaders/" + n); if (s == null) Debug.LogError("No shader " + n); return s; }
        public static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);

        public static void Init(Transform root)
        {
            White = Texture2D.whiteTexture; var c = new GameObject("Camera"); c.transform.SetParent(root); c.tag = "MainCamera"; Cam = c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); Cam.allowHDR = true; Cam.allowMSAA = true; var d = Cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.requiresColorOption = CameraOverrideOption.On; d.requiresDepthOption = CameraOverrideOption.On; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var l = new GameObject("Sun"); l.transform.SetParent(root); Sun = l.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowBias = 0.6f; Sun.shadowNormalBias = 0.6f; RenderSettings.sun = Sun;
            sky = new Material(Sh("Sky")); sky.SetTexture("_Neb", Tex("nebula")); RenderSettings.skybox = sky; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black;
            Shader.SetGlobalTexture("_NoiseTex", Tex("noise")); Shader.SetGlobalTexture("_FowTex", Texture2D.whiteTexture);
            var v = new GameObject("Grading").AddComponent<Volume>(); v.transform.SetParent(root); v.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
            bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f; bloom.highQualityFiltering.value = true; p.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES; grade = p.Add<ColorAdjustments>(true); vignette = p.Add<Vignette>(true); vignette.intensity.value = 0.24f; vignette.smoothness.value = 0.5f;
            var sun = new Vector3(-0.42f, 0.62f, -0.40f).normalized; envEarth = Env(q => { float y = Mathf.Clamp01(q.y); var s = Color.Lerp(C(0.72f, 0.74f, 0.76f), C(0.12f, 0.26f, 0.55f), Mathf.Pow(y, 0.45f)); if (q.y < 0) s = Color.Lerp(C(0.62f, 0.62f, 0.60f), C(0.12f, 0.13f, 0.09f), Mathf.Clamp01(-q.y * 5)); float g = Mathf.Max(0, Vector3.Dot(q, sun)); return s + C(1, 0.82f, 0.6f) * (Mathf.Pow(g, 60) * 5 + Mathf.Pow(g, 6) * 0.35f); });
            envSpace = Env(q => { float n = Mathf.PerlinNoise(q.x * 2.2f + 9, q.y * 2.2f + q.z * 1.7f + 4); var s = Color.Lerp(C(0.012f, 0.016f, 0.03f), C(0.09f, 0.10f, 0.17f), Mathf.SmoothStep(0, 1, n * 1.5f - 0.4f)); float g = Mathf.Max(0, Vector3.Dot(q, new Vector3(-0.5f, 0.5f, -0.6f).normalized)); s += C(0.5f, 0.55f, 0.7f) * Mathf.Pow(g, 5) * 0.7f; return s + C(0.3f, 0.35f, 0.5f) * Mathf.Pow(Mathf.Max(0, Vector3.Dot(q, new Vector3(0.8f, -0.1f, 0.5f).normalized)), 8) * 0.6f; });
            envStudio = Env(q => { float bar = Mathf.SmoothStep(0.72f, 0.80f, q.y) * 2.2f + Mathf.SmoothStep(0.86f, 0.92f, Vector3.Dot(q, new Vector3(-0.8f, 0.25f, -0.4f).normalized)) * 2.6f + Mathf.SmoothStep(0.90f, 0.96f, Vector3.Dot(q, new Vector3(0.9f, 0.1f, 0.3f).normalized)) * 1.6f; return C(0.10f, 0.12f, 0.15f) * (1 + q.y * 0.6f) + C(0.85f, 0.92f, 1) * bar; });
        }
        static Texture2D Env(Func<Vector3, Color> f)
        {
            const int w = 256, h = 128; var t = new Texture2D(w, h, TextureFormat.RGBAHalf, true, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var px = new Color[w * h];
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { float a = ((i + 0.5f) / w - 0.5f) * Mathf.PI * 2, b = ((j + 0.5f) / h - 0.5f) * Mathf.PI; px[j * w + i] = f(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b))); }
            t.SetPixels(px); t.Apply(true, true); return t;
        }
        static void Globals(Color sk, Color side, Color ground, Color haze, Color hazeSun, float density, Vector3 fill, Color fillC, Texture env, float envPower)
        {
            Shader.SetGlobalColor("_AmbSky", sk); Shader.SetGlobalColor("_AmbSide", side); Shader.SetGlobalColor("_AmbGround", ground); Shader.SetGlobalColor("_HazeColor", haze); Shader.SetGlobalColor("_HazeSun", hazeSun); Shader.SetGlobalFloat("_HazeDensity", density); Shader.SetGlobalVector("_FillDir", fill.normalized); Shader.SetGlobalColor("_FillColor", fillC); Shader.SetGlobalTexture("_EnvTex", env); Shader.SetGlobalFloat("_EnvPower", envPower);
        }
        static void Light(Vector3 from, Color c, float power, float shadow, float dist) { Sun.transform.rotation = Quaternion.LookRotation(-from.normalized); Sun.color = c; Sun.intensity = power; Sun.shadowStrength = shadow; var a = UniversalRenderPipeline.asset; if (a != null) a.shadowDistance = dist; }

        /// <summary>Daylight on our own world, with the air of its climate and the light of its star.</summary>
        public static void Earth(Climate c, string star = "G")
        {
            Earth(); if (c.id == "green" && star == "G") return; Sun.color = Color.Lerp(c.sun, StarColor(star), star == "G" ? 0 : 0.18f); Shader.SetGlobalColor("_HazeColor", c.haze); Shader.SetGlobalColor("_HazeSun", c.hazeSun); Shader.SetGlobalFloat("_HazeDensity", c.density); sky.SetColor("_Zenith", c.zenith); sky.SetFloat("_CloudAmt", c.clouds); var side = Color.Lerp(C(0.42f, 0.45f, 0.48f), c.haze * 0.7f, 0.5f); Shader.SetGlobalColor("_AmbSide", side);
        }
        public static void Earth()
        {
            Light(new Vector3(-0.52f, 0.66f, -0.36f), C(1.0f, 0.91f, 0.78f), 2.05f, 0.90f, 420); Globals(C(0.42f, 0.52f, 0.68f), C(0.42f, 0.45f, 0.48f), C(0.24f, 0.22f, 0.17f), C(0.56f, 0.64f, 0.74f), C(0.32f, 0.22f, 0.10f), 0.00115f, new Vector3(0.6f, 0.4f, 0.5f), C(0.10f, 0.13f, 0.18f), envEarth, 0.8f);
            sky.SetFloat("_Mode", 0); sky.SetColor("_Zenith", C(0.10f, 0.24f, 0.52f)); sky.SetFloat("_CloudAmt", 0.85f); grade.postExposure.value = 0.50f; grade.contrast.value = 8; grade.saturation.value = 10; bloom.intensity.value = 0.45f; Cam.nearClipPlane = 1.5f; Cam.farClipPlane = 4000; Cam.fieldOfView = 42; Shader.SetGlobalFloat("_FowOn", 1);
        }
        public static void Space(Vector3 sunFrom, Color sun, Color nebula, float power = 1.4f, float turn = 0, float shadow = 900, float near = 0.5f, float far = 9000)
        {
            Light(sunFrom, Color.Lerp(sun, C(1.02f, 1.0f, 0.97f), 0.62f), 2.3f, 0.95f, shadow); Globals(C(0.095f, 0.115f, 0.165f), C(0.070f, 0.080f, 0.110f), C(0.055f, 0.050f, 0.075f), Color.black, Color.black, 0, new Vector3(-sunFrom.x, 0.35f, -sunFrom.z), C(0.14f, 0.21f, 0.36f), envSpace, 1.25f);
            sky.SetFloat("_Mode", 1); sky.SetColor("_Tint", nebula); sky.SetFloat("_Power", power); sky.SetFloat("_Turn", turn); grade.postExposure.value = 0.25f; grade.contrast.value = 10; grade.saturation.value = 8; bloom.intensity.value = 0.75f; Cam.nearClipPlane = near; Cam.farClipPlane = far; Cam.fieldOfView = 45; Shader.SetGlobalFloat("_FowOn", 0);
        }
        /// <summary>On the ground of another world. Without air the sky is black and full of stars.</summary>
        public static void World(string type, Color star, Color tint)
        {
            var from = new Vector3(-0.60f, 0.46f, -0.42f); bool air = type == "desert" || type == "toxic" || type == "ocean" || type == "earth" || type == "lava" || type == "hive" || type == "bloom" || type == "cloud" || type == "storm"; Space(from, star, tint, 1.3f, 1.1f, 320, 0.8f, 4000);
            if (!air) { bool ice = type == "ice"; Globals(C(0.17f, 0.185f, 0.22f), C(0.15f, 0.155f, 0.17f), ice ? C(0.20f, 0.23f, 0.27f) : C(0.14f, 0.13f, 0.12f), Color.black, Color.black, 0, new Vector3(0.7f, 0.35f, 0.4f), C(0.13f, 0.17f, 0.24f), envSpace, 0.9f); grade.postExposure.value = 0.42f; bloom.intensity.value = 0.55f; return; }
            Color haze = C(0.60f, 0.40f, 0.28f), zenith = C(0.42f, 0.27f, 0.20f); float dense = 0.0016f, clouds = 0.10f, power = 1.75f; if (type == "toxic") { haze = C(0.62f, 0.47f, 0.22f); zenith = C(0.40f, 0.29f, 0.12f); dense = 0.0034f; clouds = 0.30f; power = 1.5f; } if (type == "ocean" || type == "earth") { haze = C(0.55f, 0.66f, 0.76f); zenith = C(0.08f, 0.26f, 0.50f); dense = 0.0011f; clouds = 0.8f; power = 2.0f; } if (type == "bloom") { haze = C(0.60f, 0.62f, 0.66f); zenith = C(0.17f, 0.27f, 0.50f); dense = 0.0013f; clouds = 0.6f; power = 2.0f; } if (type == "cloud") { haze = C(0.86f, 0.72f, 0.58f); zenith = C(0.30f, 0.36f, 0.52f); dense = 0.0019f; clouds = 0.9f; power = 1.9f; } if (type == "storm") { haze = C(0.36f, 0.31f, 0.47f); zenith = C(0.10f, 0.09f, 0.18f); dense = 0.0024f; clouds = 0.75f; power = 1.5f; } if (type == "lava") { haze = C(0.25f, 0.10f, 0.055f); zenith = C(0.055f, 0.030f, 0.030f); dense = 0.0030f; clouds = 0.12f; power = 2.3f; } if (type == "hive") { haze = C(0.24f, 0.08f, 0.17f); zenith = C(0.06f, 0.02f, 0.06f); dense = 0.0030f; clouds = 0.12f; power = 1.4f; }
            Sun.intensity = power; Globals(Color.Lerp(haze, zenith, 0.4f) * 0.85f, haze * 0.62f, haze * 0.34f, haze, C(0.26f, 0.17f, 0.09f) * power * 0.5f, dense, new Vector3(0.6f, 0.4f, 0.5f), haze * 0.25f, type == "lava" || type == "hive" ? envSpace : envEarth, 0.7f); sky.SetFloat("_Mode", 0); sky.SetColor("_Zenith", zenith); sky.SetFloat("_CloudAmt", clouds); grade.postExposure.value = 0.40f; bloom.intensity.value = 0.5f;
        }
        /// <summary>For a view over a whole city: less haze, and dark worlds a little lighter.</summary>
        public static void Clear_(float haze, float light) { Shader.SetGlobalFloat("_HazeDensity", Shader.GetGlobalFloat("_HazeDensity") * haze); grade.postExposure.value += light; }
        /// <summary>Remembers the light as it is now, and gives back the way to return to it.</summary>
        public static Action Remember()
        {
            var rot = Sun.transform.rotation; var sc = Sun.color; float si = Sun.intensity, ss = Sun.shadowStrength, ex = grade.postExposure.value, co = grade.contrast.value, sa = grade.saturation.value, bl = bloom.intensity.value, nc = Cam.nearClipPlane, fc = Cam.farClipPlane, fv = Cam.fieldOfView; var u = UniversalRenderPipeline.asset; float sd = u != null ? u.shadowDistance : 0; var env = Shader.GetGlobalTexture("_EnvTex");
            string[] vn = { "_AmbSky", "_AmbSide", "_AmbGround", "_HazeColor", "_HazeSun", "_FillDir", "_FillColor" }, fn = { "_HazeDensity", "_EnvPower", "_FowOn" }, kn = { "_Mode", "_CloudAmt", "_Power", "_Turn" }; var vv = Array.ConvertAll(vn, Shader.GetGlobalVector); var ff = Array.ConvertAll(fn, Shader.GetGlobalFloat); var kk = Array.ConvertAll(kn, sky.GetFloat); Color ze = sky.GetColor("_Zenith"), ti = sky.GetColor("_Tint");
            return () => { Sun.transform.rotation = rot; Sun.color = sc; Sun.intensity = si; Sun.shadowStrength = ss; grade.postExposure.value = ex; grade.contrast.value = co; grade.saturation.value = sa; bloom.intensity.value = bl; Cam.nearClipPlane = nc; Cam.farClipPlane = fc; Cam.fieldOfView = fv; if (u != null) u.shadowDistance = sd; Shader.SetGlobalTexture("_EnvTex", env); for (int i = 0; i < vn.Length; i++) Shader.SetGlobalVector(vn[i], vv[i]); for (int i = 0; i < fn.Length; i++) Shader.SetGlobalFloat(fn[i], ff[i]); for (int i = 0; i < kn.Length; i++) sky.SetFloat(kn[i], kk[i]); sky.SetColor("_Zenith", ze); sky.SetColor("_Tint", ti); };
        }
        public static void Studio()
        {
            Light(new Vector3(-0.5f, 0.75f, -0.55f), C(1, 0.96f, 0.9f), 1.5f, 0.85f, 900); Globals(C(0.20f, 0.23f, 0.28f), C(0.14f, 0.16f, 0.19f), C(0.07f, 0.07f, 0.08f), Color.black, Color.black, 0, new Vector3(0.8f, 0.2f, -0.2f), C(0.18f, 0.28f, 0.42f), envStudio, 0.9f);
            sky.SetFloat("_Mode", 1); sky.SetColor("_Tint", C(0.5f, 0.6f, 0.9f)); sky.SetFloat("_Power", 0.35f); grade.postExposure.value = 0.1f; grade.contrast.value = 8; grade.saturation.value = 4; bloom.intensity.value = 0.5f; Shader.SetGlobalFloat("_FowOn", 0);
        }

        // ---------------------------------------------------------------- materials
        static readonly Color[] Paint = { C(0.52f, 0.55f, 0.59f), C(0.27f, 0.26f, 0.27f), C(0.60f, 0.55f, 0.45f), C(0.72f, 0.78f, 0.78f), C(0.74f, 0.72f, 0.82f), C(0.38f, 0.33f, 0.28f), C(0.22f, 0.15f, 0.20f) };
        public static readonly Color[] GlowC = { C(0.18f, 0.72f, 1.5f), C(1.6f, 0.28f, 0.08f), C(1.5f, 0.92f, 0.20f), C(0.22f, 1.4f, 0.95f), C(0.95f, 0.62f, 1.7f), C(1.6f, 0.62f, 0.10f), C(1.7f, 0.06f, 0.42f) };
        /// <summary>Whose shipbuilding a people follows: 0 to 6. New peoples build like one of the old ones, in their own colours.</summary>
        public static int StyleNo(int f) { if (f < 7) return Mathf.Max(0, f); var g = Main.I.G; if (g == null) return 3; switch (g.CultureOf(f).style) { case "lumen": return 4; case "drovane": return 5; case "sarrakh": return 6; default: return 3; } }
        static Color PaintOf(int f) => f < 7 ? Paint[f] : Color.Lerp(Paint[StyleNo(f)], Team(f), StyleNo(f) == 6 ? 0.30f : 0.38f);
        /// <summary>Which people a side is, by its name in peoples.json. Empty for us and for our neighbours on Earth.</summary>
        public static string RaceOf(int f) { if (f < 3) return ""; if (f < 7) return Main.I.Db.factions[f].key; var g = Main.I.G; return g == null ? "" : g.CultureOf(f).id; }
        public static Color GlowOf(string race) { var l = Main.I.Db.Culture(race).look.glow; return new Color(l[0], l[1], l[2]); }
        public static Color GlowOf(int f) { string race = RaceOf(f); if (race != "") return GlowOf(race); if (f < 7) return GlowC[Mathf.Max(0, f)]; var c = Team(f); float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), q = Mathf.Min(c.r, Mathf.Min(c.g, c.b)) * 0.75f; return new Color(c.r - q, c.g - q, c.b - q) * (1.6f / Mathf.Max(0.05f, m - q)); }
        static string MatKey(string n, int f) { if (f < 7) return n + f; var c = Team(f); return n + f + "." + (int)(c.r * 99) + "." + (int)(c.g * 99) + "." + (int)(c.b * 99) + StyleNo(f); }
        public static Color Team(int f) { var c = f < 7 || Main.I.G == null ? Main.I.Db.factions[Mathf.Clamp(f, 0, 6)].color : Main.I.G.FDef(f).color; return new Color(c[0], c[1], c[2]); }

        static bool Own(string n) => n == "skin" || n == "skin2" || n == "trim" || n == "glow" || n == "blossom";
        /// <summary>f: whose colours. race: the people that made it, for the surfaces that only they have.</summary>
        public static Material Mat(string n, int f, string race = "")
        {
            string key = race != "" && Own(n) ? n + "@" + race : MatKey(n, f); if (mats.TryGetValue(key, out var m)) return m; if (n == "leaf" || n == "needle") { m = new Material(Sh("Foliage")) { enableInstancing = true }; m.SetTexture("_MainTex", Tex(n == "leaf" ? "leaves" : "needles")); m.SetColor("_Color", n == "leaf" ? C(1.15f, 1.22f, 1.0f) : C(1.15f, 1.3f, 1.2f)); return mats[key] = m; }
            m = new Material(Sh("Surface")) { name = n, enableInstancing = true }; Color col = C(0.5f, 0.5f, 0.5f), em = Color.black; string t = "panel"; float scale = 0.12f, metal = 0.5f, smooth = 0.6f, bump = 0.8f, mode = 0, fres = 0;
            if (n == "pane") return mats[key] = Glow(null, 7, false, C(0.50f, 0.80f, 0.92f, 0.10f)); int skin = n[n.Length - 1] - '0'; if (skin >= 1 && skin <= 3 && (n.StartsWith("hull") || n.StartsWith("plate") || n.StartsWith("lights"))) n = n.Substring(0, n.Length - 1); else skin = 0; // a hull of exotic alloy or of starsteel
            switch (n)
            {
                case "skin": case "skin2": case "trim": { if (race == "") break; var l = Main.I.Db.Culture(race).look; var q = n == "skin" ? l.skin : n == "skin2" ? l.skin2 : l.trim; col = C(q.c[0], q.c[1], q.c[2]); t = q.t; metal = q.m; smooth = q.s; scale = q.k; bump = q.b; fres = q.f; em = col * q.e; em.a = 1; break; }
                case "blossom": col = C(0.80f, 0.36f, 0.48f); t = "cobble"; metal = 0; smooth = 0.5f; scale = 0.8f; bump = 1.6f; fres = 0.2f; break;
                case "hull": col = PaintOf(f); metal = 0.45f; smooth = 0.62f; break;
                case "dark": col = C(0.125f, 0.133f, 0.148f); metal = 0.55f; smooth = 0.55f; break;
                case "team": { var q = Team(f); float gr = (q.r + q.g + q.b) / 3; q = Color.Lerp(q, C(gr, gr, gr), 0.30f); col = new Color(Mathf.Pow(q.r, 1.6f) * 0.50f, Mathf.Pow(q.g, 1.6f) * 0.50f, Mathf.Pow(q.b, 1.6f) * 0.50f) + C(0.015f, 0.015f, 0.015f, 0); metal = 0.25f; smooth = 0.72f; break; }
                case "metal": col = C(0.50f, 0.50f, 0.50f); t = "plate"; metal = 0.95f; smooth = 0.72f; scale = 0.2f; break;
                case "plate": col = PaintOf(f) * 0.62f; t = "plate"; metal = 0.7f; smooth = 0.6f; scale = 0.10f; break;
                case "concrete": col = C(0.40f, 0.39f, 0.37f); t = "concrete"; metal = 0; smooth = 0.45f; scale = 0.09f; break;
                case "windows": col = f == 1 ? C(0.40f, 0.36f, 0.35f) : f == 2 ? C(0.62f, 0.56f, 0.46f) : C(0.52f, 0.56f, 0.61f); t = "windows"; metal = 0.35f; smooth = 0.9f; scale = 0.072f; em = C(0.72f, 0.50f, 0.25f); mode = 1; break;
                case "sheet": col = f == 1 ? C(0.30f, 0.27f, 0.26f) : C(0.46f, 0.48f, 0.49f); t = "sheet"; metal = 0.45f; smooth = 0.6f; scale = 0.14f; break;
                case "warm": em = C(3.4f, 2.0f, 0.75f); col = C(0.3f, 0.2f, 0.1f); break; case "red": em = C(4.2f, 0.35f, 0.15f); col = C(0.3f, 0.02f, 0.02f); break;
                case "glow": { var q = race != "" ? GlowOf(race) : GlowOf(f); em = q * (race != "" ? 1.0f : 2.6f); col = q * 0.1f; break; }
                case "glass": col = C(0.030f, 0.055f, 0.080f); metal = 0.35f; smooth = 1.7f; bump = 0.1f; fres = 1.6f; break;
                case "black": col = C(0.008f, 0.008f, 0.010f); metal = 0; smooth = 0.2f; break; case "coal": col = C(0.020f, 0.020f, 0.022f); t = "concrete"; metal = 0; smooth = 0.8f; scale = 0.5f; bump = 2; break;
                case "ore": col = C(0.40f, 0.19f, 0.10f); t = "concrete"; metal = 0.6f; smooth = 0.9f; scale = 0.4f; bump = 1.8f; break; case "rust": col = C(0.30f, 0.14f, 0.075f); t = "sheet"; metal = 0.35f; smooth = 0.4f; break;
                case "track": col = C(0.035f, 0.034f, 0.034f); t = "plate"; metal = 0.3f; smooth = 0.4f; scale = 0.4f; break;
                case "bone": col = C(0.105f, 0.070f, 0.115f); t = "concrete"; metal = 0.35f; smooth = 1.15f; scale = 0.16f; bump = 1.4f; fres = 0.5f; break; case "flesh": col = C(0.34f, 0.035f, 0.10f); t = "concrete"; metal = 0.1f; smooth = 1.2f; scale = 0.25f; bump = 1.5f; em = C(0.10f, 0.004f, 0.025f); if (f > 6) { col = Team(f) * 0.42f; em = Team(f) * 0.10f; } break;
                case "pearl": col = C(0.72f, 0.69f, 0.82f); t = "plate"; metal = 0.35f; smooth = 1.25f; scale = 0.05f; bump = 0.3f; fres = 0.5f; break; case "crystal": col = C(0.42f, 0.30f, 0.95f); t = "plate"; metal = 0.2f; smooth = 1.5f; bump = 0.2f; em = C(0.45f, 0.28f, 1.25f) * 0.8f; fres = 2.2f; if (f > 6) { col = Team(f) * 0.8f; em = GlowOf(f) * 0.45f; } break;
                case "starglass": col = C(0.80f, 0.66f, 0.38f); t = "plate"; metal = 0.15f; smooth = 1.7f; bump = 0.12f; em = C(0.62f, 0.42f, 0.16f); fres = 2.2f; break; case "mirror": col = C(0.86f, 0.90f, 0.95f); t = "plate"; metal = 1; smooth = 1.7f; bump = 0.05f; scale = 0.03f; fres = 0.8f; break;
                case "brass": col = C(0.72f, 0.47f, 0.18f); t = "plate"; metal = 1; smooth = 0.95f; bump = 0.4f; break; case "solar": col = C(0.022f, 0.040f, 0.125f); t = "windows"; metal = 0.6f; smooth = 1.4f; scale = 0.16f; bump = 0.5f; break;
                case "lights": col = PaintOf(f); metal = 0.45f; smooth = 0.62f; em = f > 6 ? Color.Lerp(GlowOf(f), Color.white, 0.4f) * 1.4f : f == 6 ? C(1.8f, 0.1f, 0.5f) : f == 5 ? C(2.4f, 0.9f, 0.2f) : C(2.4f, 1.9f, 1.2f); mode = 2; break; case "warnpaint": col = C(0.80f, 0.44f, 0.03f); metal = 0.1f; smooth = 0.7f; break;
                case "white": col = C(0.72f, 0.71f, 0.67f); t = "concrete"; metal = 0; smooth = 0.6f; bump = 0.3f; break; case "plaster": col = C(0.66f, 0.58f, 0.45f); t = "concrete"; metal = 0; smooth = 0.4f; scale = 0.16f; bump = 0.5f; break;
                case "brick": col = C(0.40f, 0.165f, 0.11f); t = "brick"; metal = 0; smooth = 0.6f; scale = 0.34f; bump = 1; break; case "roof": col = C(0.42f, 0.15f, 0.085f); t = "tiles"; metal = 0; smooth = 0.7f; scale = 0.26f; bump = 1.2f; break;
                case "thatch": col = C(0.38f, 0.29f, 0.165f); t = "planks"; metal = 0; smooth = 0.3f; scale = 0.9f; bump = 1.6f; break; case "wood": col = C(0.25f, 0.155f, 0.085f); t = "planks"; metal = 0; smooth = 0.6f; scale = 0.42f; break; case "wood2": col = C(0.40f, 0.46f, 0.44f); t = "planks"; metal = 0; smooth = 0.5f; scale = 0.36f; break;
                case "soil": col = C(0.20f, 0.145f, 0.095f); t = "concrete"; metal = 0; smooth = 0.3f; scale = 0.3f; bump = 1.6f; break; case "soil2": col = C(0.30f, 0.28f, 0.26f); t = "concrete"; metal = 0; smooth = 0.3f; scale = 0.4f; bump = 1.8f; break; case "cobble": col = C(0.36f, 0.33f, 0.29f); t = "cobble"; metal = 0; smooth = 0.6f; scale = 0.22f; bump = 1.2f; break;
                case "grassy": col = C(0.115f, 0.165f, 0.055f); t = "concrete"; metal = 0; smooth = 0.25f; scale = 0.4f; bump = 1.4f; break; case "green": col = C(0.085f, 0.175f, 0.045f); t = "cobble"; metal = 0; smooth = 0.5f; scale = 0.8f; bump = 1.8f; fres = 0.15f; break;
                case "canvas": col = C(0.74f, 0.67f, 0.54f); t = "concrete"; metal = 0; smooth = 0.3f; scale = 0.5f; break; case "warm2": em = C(1.35f, 0.80f, 0.34f); col = C(0.30f, 0.22f, 0.13f); smooth = 1.2f; break; case "grow": em = C(1.7f, 0.55f, 2.0f); col = C(0.2f, 0.1f, 0.2f); break;
                case "bark": col = C(0.16f, 0.115f, 0.075f); t = "concrete"; metal = 0; smooth = 0.3f; scale = 0.6f; bump = 1.6f; break; case "rock": col = C(0.36f, 0.33f, 0.29f); t = "concrete"; metal = 0; smooth = 0.4f; scale = 0.3f; bump = 1.5f; break;
            }
            if (skin == 1) { float l = (col.r + col.g + col.b) / 3; col = C(l * 0.86f, l * 0.98f, l * 1.22f); metal = 0.75f; smooth = 0.85f; } if (skin == 3) { float l = (col.r + col.g + col.b) / 3; col = C(l * 0.92f, l * 0.50f, l * 0.22f); t = "planks"; scale = 0.16f; metal = 0.35f; smooth = 1.25f; bump = 1.1f; fres = 0.55f; } if (skin == 2) { float l = (col.r + col.g + col.b) / 3; col = C(l * 1.02f, l * 0.97f, l * 1.16f); metal = 0.9f; smooth = 1.1f; fres = 0.45f; }
            m.SetColor("_Color", col); m.SetColor("_Emis", em); m.SetTexture("_MaskTex", Tex(t + "_m")); m.SetTexture("_NormalTex", Tex(n == "rock" ? "rock_n" : t + "_n")); m.SetFloat("_Scale", scale); m.SetFloat("_Metal", metal); m.SetFloat("_Smooth", smooth); m.SetFloat("_Bump", bump); m.SetFloat("_EmisMode", mode); m.SetFloat("_Fres", fres); m.SetFloat("_Cut", 1000); if (mode == 2) m.SetTexture("_LightTex", Tex("shiplights")); return mats[key] = m;
        }

        /// <summary>See-through material. kind as in Glow.shader; add = light is added, otherwise blended.</summary>
        public static Material Glow(string texture, int kind, bool add, Color c, bool overlay = false, float soft = 0)
        {
            var m = new Material(Sh("Glow")) { enableInstancing = true }; if (texture != null) m.SetTexture("_MainTex", texture == "white" ? White : texture == "soft" ? Soft : Tex(texture)); m.SetColor("_Color", c); m.SetFloat("_Kind", kind); m.SetFloat("_Src", add ? 1 : 5); m.SetFloat("_Dst", add ? 1 : 10); m.SetFloat("_Cull", kind == 1 ? 1 : kind == 4 ? 2 : kind == 6 ? 2 : kind == 7 ? 2 : 0); m.SetFloat("_ZT", overlay ? 8 : 4); m.SetFloat("_Soft", soft);
            if (kind == 4) { m.SetFloat("_Src", 1); m.SetFloat("_Dst", 0); } m.renderQueue = overlay ? 3500 : add ? 3010 : 3000; return m;
        }
        public static Material Planet(string type)
        {
            string k = "pl:" + type; if (mats.TryGetValue(k, out var m)) return m; m = new Material(Sh("Planet")); m.SetTexture("_Map", Tex("pl_" + type)); m.SetTexture("_MapN", Tex("pl_" + type + "_n")); m.SetTexture("_Clouds", Tex("pl_clouds")); Color rim = C(0.30f, 0.55f, 1); float air = 0, clouds = 0, ocean = 0, glow = 0, night = 0;
            switch (type) { case "earth": air = 0.85f; clouds = 0.9f; ocean = 1; night = 1; m.SetTexture("_Night", Tex("pl_earth_night")); break; case "bloom": air = 0.85f; clouds = 0.55f; ocean = 1; rim = C(0.45f, 0.72f, 0.95f); break; case "ocean": air = 0.85f; clouds = 0.95f; ocean = 1; rim = C(0.25f, 0.7f, 0.95f); break; case "toxic": air = 0.9f; clouds = 0.3f; rim = C(0.95f, 0.75f, 0.35f); break; case "gas": case "ringed": air = 0.45f; rim = C(0.95f, 0.8f, 0.62f); break; case "desert": air = 0.4f; rim = C(0.95f, 0.6f, 0.42f); clouds = 0.05f; break; case "lava": glow = 3.4f; air = 0.35f; rim = C(1, 0.4f, 0.15f); break; case "hive": glow = 3; air = 0.7f; rim = C(0.9f, 0.1f, 0.45f); break; case "ice": air = 0.35f; rim = C(0.6f, 0.8f, 1); break; }
            m.SetFloat("_RimAmt", air); m.SetFloat("_CloudAmt", clouds); m.SetFloat("_Ocean", ocean); m.SetFloat("_GlowAmt", glow); m.SetFloat("_NightAmt", night); m.SetColor("_Rim", rim); m.SetFloat("_Bump", type == "gas" || type == "ringed" ? 0.3f : 1.1f); return mats[k] = m;
        }
        public static Color StarColor(string s) { switch (s) { case "M": return C(1.0f, 0.42f, 0.20f); case "K": return C(1.0f, 0.62f, 0.32f); case "A": return C(0.72f, 0.85f, 1.15f); case "F": return C(1.0f, 0.97f, 0.92f); case "H": return C(0.75f, 0.08f, 0.32f); } return C(1.0f, 0.84f, 0.58f); }
    }
}
