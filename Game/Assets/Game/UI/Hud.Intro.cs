using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MLS
{
    /// <summary>What lies over the opening film: black bars, the words, the list of what to do, and the title.</summary>
    public partial class Hud
    {
        RectTransform introP; Image iBlack, iSide; Text iSub, iHead, iMan, iStand, iHint; Image iLine; readonly List<Text> iPoints = new List<Text>(), iNums = new List<Text>();
        public void IntroOpen()
        {
            if (introP != null) Object.Destroy(introP.gameObject); introP = Ui.Rt("intro", root).Stretch(); introP.SetSiblingIndex(top_.GetSiblingIndex()); play.gameObject.SetActive(false); menuP.gameObject.SetActive(false); iPoints.Clear(); iNums.Clear(); Text Shade(Text t, float d = 2) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, 0.9f); s.effectDistance = new Vector2(d, -d); return t; }
            iSide = Ui.Img(introP, null, Color.black); var gr = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 64; i++) gr.SetPixel(i, 0, new Color(1, 1, 1, 0.94f * Mathf.Pow(1 - i / 63f, 0.9f))); gr.Apply(); iSide.sprite = Sprite.Create(gr, new Rect(0, 0, 64, 1), Vector2.zero); iSide.R().anchorMin = Vector2.zero; iSide.R().anchorMax = new Vector2(0.6f, 1); iSide.R().offsetMin = iSide.R().offsetMax = Vector2.zero; iBlack = Ui.Img(introP, null, Color.black); iBlack.R().Stretch(); foreach (bool top in new[] { true, false }) { var b = Ui.Img(introP, null, Color.black); b.R().anchorMin = new Vector2(0, top ? 0.89f : 0); b.R().anchorMax = new Vector2(1, top ? 1 : 0.11f); b.R().offsetMin = b.R().offsetMax = Vector2.zero; }
            iSub = Shade(Ui.Txt(introP, "", 32, Color.white, TextAnchor.LowerCenter)); iSub.R().anchorMin = new Vector2(0.08f, 0.135f); iSub.R().anchorMax = new Vector2(0.92f, 0.32f); iSub.R().offsetMin = iSub.R().offsetMax = Vector2.zero; iHead = Shade(Ui.Txt(introP, "", 38, Ui.Warm, TextAnchor.LowerLeft, true)); iHead.R().Pin(0, 0.5f, 120, 104, 900, 54); for (int i = 0; i < 4; i++) { var t = Shade(Ui.Txt(introP, "", 27, Color.white, TextAnchor.MiddleLeft)); t.R().Pin(0, 0.5f, 164, 40 - i * 52, 900, 44); iPoints.Add(t); var u = Shade(Ui.Txt(introP, (i + 1) + "", 29, Ui.Acc, TextAnchor.MiddleLeft, true)); u.R().Pin(0, 0.5f, 120, 40 - i * 52, 40, 44); iNums.Add(u); A0(u); }
            iMan = Shade(Ui.Txt(introP, "MAN'S", 76, new Color(0.75f, 0.88f, 1), TextAnchor.LowerCenter, true), 3); iMan.R().Pin(0.5f, 0.5f, 0, 132, 1500, 100); iStand = Shade(Ui.Txt(introP, "LAST STAND", 150, Color.white, TextAnchor.MiddleCenter, true), 4); iStand.R().Pin(0.5f, 0.5f, 0, 6, 1700, 180); iLine = Ui.Img(introP, null, Ui.Warm); iLine.R().Pin(0.5f, 0.5f, 0, -92, 160, 4); iHint = Ui.Txt(introP, "Space: skip", 17, new Color(0.7f, 0.78f, 0.86f, 0.55f), TextAnchor.MiddleRight); iHint.R().Pin(1, 0, -36, 24, 300, 30); IntroTick(null);
        }
        static void A0(Graphic g) { g.enabled = false; }
        public void IntroClose() { if (introP != null) Object.Destroy(introP.gameObject); introP = null; }
        static float Ease(float t, float len, float a, float b) => Mathf.Clamp01(Mathf.Min(t / a, (len - t) / b));
        public void IntroTick(IntroView v)
        {
            if (introP == null) return; void A(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; g.enabled = a > 0.002f; } if (v?.Now == null) { A(iBlack, 1); foreach (var t in new Graphic[] { iSide, iSub, iHead, iMan, iStand, iLine }) A(t, 0); return; }
            var s = v.Now; float q = v.T - s.at, dark = 0; if (s.fadeIn > 0) dark = 1 - Mathf.Clamp01(q / s.fadeIn); if (s.fadeOut > 0) dark = Mathf.Max(dark, 1 - Mathf.Clamp01((s.len - q) / s.fadeOut)); A(iBlack, dark); A(iHint, 0.55f * Mathf.Clamp01(v.T - 1)); float sub = 0, head = 0, title = 0, tt = 0; int n = 0;
            foreach (var shot in v.film.shots) foreach (var l in shot.lines)
                {
                    float t = v.T - shot.at - l.at; bool on = t >= 0 && t < l.len; switch (l.style)
                    {
                        case "point": if (n < iPoints.Count) { var p = iPoints[n++]; float a = on ? Ease(t, l.len, 0.5f, 0.3f) : 0; if (on && p.text == "") p.text = l.text; A(p, a); A(iNums[n - 1], a); p.R().anchoredPosition = new Vector2(164 - 30 * (1 - Mathf.Clamp01(t / 0.5f)), 40 - (n - 1) * 52); } break;
                        case "head": if (on) { iHead.text = l.text; } head = Mathf.Max(head, on ? Ease(t, l.len, 0.4f, 0.3f) : 0); break;
                        case "title": if (on) { title = Ease(t, l.len, 0.5f, 3f); tt = t; } break;
                        default: if (on) { iSub.text = l.text; sub = Ease(t, l.len, 0.5f, 0.5f); } break;
                    }
                }
            A(iSide, head); A(iSub, sub); A(iHead, head); A(iMan, title); A(iStand, title); A(iLine, title); float z = 1 + 0.004f * tt; iMan.transform.localScale = iStand.transform.localScale = Vector3.one * z; iLine.R().sizeDelta = new Vector2(Mathf.Lerp(0, 220, Mathf.Clamp01(tt / 1.2f)), 4);
        }
    }
}
