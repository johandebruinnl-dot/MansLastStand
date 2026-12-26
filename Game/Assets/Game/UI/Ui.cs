using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MLS
{
    /// <summary>Small kit to build the interface in code. Positions are from the top left, in pixels of a 1920 x 1080 screen.</summary>
    public static class Ui
    {
        public static Font F; public static Sprite Fill, Edge, Soft; static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        public static readonly Color Bg = new Color(0.020f, 0.038f, 0.066f, 0.90f), Bg2 = new Color(0.055f, 0.095f, 0.150f, 0.92f), Line = new Color(0.20f, 0.44f, 0.66f, 0.60f), Text = new Color(0.87f, 0.93f, 0.98f), Dim = new Color(0.55f, 0.66f, 0.77f), Acc = new Color(0.36f, 0.80f, 1.0f), Warm = new Color(1.0f, 0.73f, 0.32f), Bad = new Color(1.0f, 0.40f, 0.30f), Good = new Color(0.42f, 0.95f, 0.62f);
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c); public static string Col(string s, Color c) => $"<color={Hex(c)}>{s}</color>";
        public static void Init()
        {
            F = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 32); const int N = 48, C = 10; Sprite Make(Func<int, int, float> f) { var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(f(x, y)))); t.Apply(); return Sprite.Create(t, new Rect(0, 0, N, N), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 16); }
            float D(int x, int y) { float dx = Mathf.Min(x + 0.5f, N - x - 0.5f), dy = Mathf.Min(y + 0.5f, N - y - 0.5f); float d = Mathf.Min(dx, dy); bool cut = (x < N / 2) == (y > N / 2); if (cut) d = Mathf.Min(d, (dx + dy - C) * 0.7071f); return d; } Fill = Make((x, y) => D(x, y)); Edge = Make((x, y) => Mathf.Min(D(x, y), 2.0f - D(x, y))); Soft = Make((x, y) => { float r = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f); return (1 - r) * (1 - r) * 1.2f; });
        }
        public static Sprite Icon(string n) { if (icons.TryGetValue(n, out var s)) return s; var t = Look.Tex("ic_" + n); return icons[n] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect); }

        public static RectTransform Rt(string n, Transform p) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); g.layer = 5; return (RectTransform)g.transform; }
        public static RectTransform Pos(this RectTransform r, float x, float y, float w, float h) => r.Pin(0, 1, x, -y, w, h);
        public static RectTransform Pin(this RectTransform r, float ax, float ay, float x, float y, float w, float h) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r; }
        public static RectTransform Stretch(this RectTransform r, float l = 0, float t = 0, float rr = 0, float b = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); return r; }
        public static RectTransform R(this Component c) => (RectTransform)c.transform;
        public static Image Img(Transform p, Sprite s, Color c, bool hit = false, string n = "img") { var i = Rt(n, p).gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = hit; if (s != null && s.border.sqrMagnitude > 0) i.type = Image.Type.Sliced; return i; }
        public static Image Ico(Transform p, string n, Color c, float x, float y, float s) { var i = Img(p, Icon(n), c); i.R().Pos(x, y, s, s); return i; }
        public static RawImage Raw(Transform p, Texture t) { var i = Rt("raw", p).gameObject.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false; return i; }
        public static Text Txt(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool bold = false) { var t = Rt("text", p).gameObject.AddComponent<Label>(); t.font = F; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false; t.supportRichText = true; if (bold) t.fontStyle = FontStyle.Bold; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; return t; }
        public static Text Txt(Transform p, string s, int size, Color c, float x, float y, float w, float h, TextAnchor a = TextAnchor.UpperLeft, bool bold = false) { var t = Txt(p, s, size, c, a, bold); t.R().Pos(x, y, w, h); return t; }
        public static RectTransform Panel(Transform p, string n, float alpha = 1) { var r = Rt(n, p); var i = Img(r, Fill, new Color(Bg.r, Bg.g, Bg.b, Bg.a * alpha), true, "bg"); i.R().Stretch(); var e = Img(r, Edge, Line, false, "edge"); e.R().Stretch(); return r; }
        public static Btn Button(Transform p, string label, Action click, int size = 16, string icon = null)
        {
            var r = Rt("btn", p); var b = r.gameObject.AddComponent<Btn>(); b.bg = Img(r, Fill, Bg2, true, "bg"); b.bg.R().Stretch(); b.edge = Img(r, Edge, Line, false, "edge"); b.edge.R().Stretch(); if (icon != null) { b.icon = Img(r, Icon(icon), Text); if (label == "") { b.icon.R().Stretch(7, 7, 7, 7); b.icon.preserveAspect = true; } else b.icon.R().Pin(0, 0.5f, 10, 0, size + 4, size + 4); } if (label != "") { b.label = Txt(r, label, size, Text, TextAnchor.MiddleCenter); b.label.R().Stretch(icon != null ? size + 14 : 4, 0, 4, 0); } b.Click = click; b.Paint(); return b;
        }
        public static Bar Meter(Transform p, float x, float y, float w, float h, Color c) { var b = new Bar(); var bg = Img(p, null, new Color(0, 0, 0, 0.55f)); bg.R().Pos(x, y, w, h); b.root = bg.R(); b.fill = Img(bg.transform, null, c); b.fill.R().anchorMin = Vector2.zero; b.fill.R().anchorMax = new Vector2(0, 1); b.fill.R().offsetMin = b.fill.R().offsetMax = Vector2.zero; return b; }
        public static RectTransform Scroll(Transform p, out RectTransform content) { var r = Rt("scroll", p); var im = r.gameObject.AddComponent<Image>(); im.color = new Color(0, 0, 0, 0.001f); r.gameObject.AddComponent<RectMask2D>(); content = Rt("content", r); content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0, 1); content.offsetMin = content.offsetMax = Vector2.zero; var s = r.gameObject.AddComponent<ScrollRect>(); s.content = content; s.viewport = r; s.horizontal = false; s.movementType = ScrollRect.MovementType.Clamped; s.scrollSensitivity = 34; return r; }
        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i); c.gameObject.SetActive(false); c.SetParent(null); UnityEngine.Object.Destroy(c.gameObject); } }
        public static Slider Slide(Transform p, float x, float y, float w, float v, Action<float> on)
        {
            var r = Rt("slider", p).Pos(x, y, w, 24); var hit = r.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0.001f); var bg = Img(r, null, new Color(0.1f, 0.17f, 0.25f)); bg.R().Stretch(0, 9, 0, 9); var fa = Rt("area", r).Stretch(0, 9, 0, 9); var fl = Img(fa, null, Acc); fl.R().Stretch(); var ha = Rt("ha", r).Stretch(8, 0, 8, 0); var hd = Img(ha, Fill, Text, true); hd.R().sizeDelta = new Vector2(16, 0); var s = r.gameObject.AddComponent<Slider>(); s.fillRect = fl.R(); s.handleRect = hd.R(); s.targetGraphic = hd; s.value = v; s.onValueChanged.AddListener(q => on(q)); return s;
        }
        public static string Num(float v) => v >= 100000 ? (v / 1000).ToString("0") + "k" : v >= 10000 ? (v / 1000).ToString("0.0") + "k" : Mathf.Floor(v).ToString("0"); public static string Rate(float v) => (v >= 0 ? "+" : "") + (Mathf.Abs(v) >= 10 ? v.ToString("0") : v.ToString("0.0")); public static string Ships(int n) => n == 1 ? "1 ship" : n + " ships"; public static string Clock(double s) => $"{(int)s / 60}:{(int)s % 60:00}";
        public static string Price(MLS.Sim.Purse c, MLS.Sim.Purse me = null, string between = "  ") { var l = new List<string>(); for (int g = 0; g < MLS.Sim.Goods.Count; g++) if (c[g] > 0) l.Add(me != null && me[g] < c[g] ? Col($"{c[g]:0} {MLS.Sim.Goods.Name[g]}", Bad) : $"{c[g]:0} {MLS.Sim.Goods.Name[g]}"); return l.Count == 0 ? "Free" : string.Join(between, l); }
        public static readonly Color[] GoodC = { new Color(0.78f, 0.83f, 0.88f), new Color(0.80f, 0.70f, 0.58f), new Color(1, 0.83f, 0.4f), new Color(0.6f, 0.8f, 1), new Color(0.70f, 0.93f, 1), new Color(1, 0.75f, 0.80f), new Color(0.55f, 0.95f, 0.75f), new Color(0.85f, 0.55f, 1), new Color(1, 0.90f, 0.58f), new Color(1, 0.62f, 0.22f) };
    }
    public class Bar { public RectTransform root; public Image fill; public void Set(float v) => fill.R().anchorMax = new Vector2(Mathf.Clamp01(v), 1); public void Set(float v, Color c) { Set(v); fill.color = c; } }

    public class Btn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Click, Right; public Func<string> Tip; public Image bg, edge, icon; public Text label; bool over, down, on, off; public string Sound = "click"; public Color? Tint; static Btn pressed; /// <summary>A finger is on a button. Panels wait with drawing themselves again, or the click would be lost.</summary>
        public static bool Busy => pressed != null;
        public bool On { set { if (on != value) { on = value; Paint(); } } get => on; } public bool Off { set { if (off != value) { off = value; Paint(); } } get => off; }
        public Btn T(string s) { Tip = () => s; return this; } public Btn T(Func<string> s) { Tip = s; return this; } public Btn At(float x, float y, float w, float h) { this.R().Pos(x, y, w, h); return this; }
        public void Paint() { var c = on ? new Color(0.10f, 0.32f, 0.50f, 0.96f) : Tint ?? Ui.Bg2; if (over && !off) c = Color.Lerp(c, new Color(0.25f, 0.60f, 0.85f, 1), 0.35f); if (down && !off) c = Color.Lerp(c, Color.black, 0.3f); if (off) c.a *= 0.55f; bg.color = c; edge.color = on ? Ui.Acc : over && !off ? new Color(0.45f, 0.8f, 1, 0.9f) : Ui.Line; var t = off ? new Color(0.45f, 0.53f, 0.62f, 0.8f) : Ui.Text; if (label != null) label.color = t; if (icon != null) icon.color = on ? Ui.Acc : t; }
        public void OnPointerEnter(PointerEventData e) { over = true; Paint(); if (Tip != null) Main.I.Hud.TipFor(this); if (!off) Main.I.Sfx.Ui("hover"); } public void OnPointerExit(PointerEventData e) { over = down = false; Paint(); Main.I.Hud.TipFor(null, this); } void OnDisable() { over = down = false; if (pressed == this) pressed = null; if (Main.I != null && Main.I.Hud != null) Main.I.Hud.TipFor(null, this); }
        public void OnPointerDown(PointerEventData e) { down = true; pressed = this; Paint(); } public void OnPointerUp(PointerEventData e) { down = false; pressed = null; Paint(); }
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Right) { if (Right != null) { Right(); Main.I.Sfx.Ui("back"); } return; } if (e.button != PointerEventData.InputButton.Left) return; if (off) { Main.I.Sfx.Ui("deny"); if (Tip != null) Main.I.Hud.Toast(Tip().Split('\n')[^1]); return; } if (Sound != "") Main.I.Sfx.Ui(Sound); Click?.Invoke(); }
    }
}
