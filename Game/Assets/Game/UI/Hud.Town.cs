using System.Collections.Generic;
using System.Linq;
using MLS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MLS
{
    /// <summary>The panel beside the city, the ships and the soldiers of another people, and the book of all peoples in the main menu.</summary>
    public partial class Hud
    {
        RectTransform townP; string townSig = ""; float bookAt; RectTransform bookC;
        void BuildTown() { townP = Ui.Rt("town", root).Stretch(); townP.SetSiblingIndex(overlay.GetSiblingIndex()); townP.gameObject.SetActive(false); }
        FactionDef KinDef(CultureDef c) => M.Db.factions.Find(d => d.key == c.id);
        string KinName(CultureDef c) => c.name != "" ? c.name : KinDef(c)?.name ?? c.id; string KinShort(CultureDef c) => c.@short != "" ? c.@short : KinDef(c)?.@short ?? KinName(c);
        /// <summary>The colour of a people, light enough to read.</summary>
        public Color KinColor(CultureDef c) { var q = c.color ?? KinDef(c)?.color; return q == null ? Color.white : Color.Lerp(new Color(q[0], q[1], q[2]), Color.white, 0.5f); } public string KinCity(CultureDef c) => KinShort(c);
        /// <summary>Everybody in the book, those near Earth first.</summary>
        public IEnumerable<CultureDef> Book => M.Db.peoples.cultures.Where(c => M.Db.aliens.ContainsKey(c.id)).OrderBy(c => c.gal).ThenBy(c => KinDef(c) == null ? 1 : 0);

        void TickTown()
        {
            var t = M.Town; if (t == null || t.Culture == null) return; string s = t.Race + t.Mode + t.Sel + M.Gallery + (int)root.rect.height; if (s == townSig) return; if (bookC != null) bookAt = bookC.anchoredPosition.y; townSig = s; Ui.Clear(townP); var c = t.Culture; var col = KinColor(c); if (M.Gallery) DrawBook(t);
            var a = M.Db.aliens[t.Race]; const float W = 404; var p = Ui.Panel(townP, "people"); Ui.Raw(p, Face(c)).R().Pos(14, 14, 96, 96); Ui.Img(p, Ui.Edge, col).R().Pos(14, 14, 96, 96); Ui.Txt(p, KinName(c), 22, col, 122, 14, W - 136, 56, TextAnchor.UpperLeft, true); Ui.Txt(p, t.World + ". " + (M.Gallery ? Level(c.level) : Game.Ahead[G.LevelOf(M.TownOf)]), 14, Ui.Dim, 122, 72, W - 136, 40);
            float y = 122; string[] m = { "city", "ships", "army" }, n = { "City", "Ships", "Army" }, ic = { "earth", "fleet", "attack" }; for (int i = 0; i < 3; i++) { string k = m[i]; var b = Ui.Button(p, n[i], () => { M.Town.Set(k); }, 16, ic[i]); b.At(14 + i * 127, y, 121, 42); b.On = t.Mode == k; } y += 56; void Row(int i, string pic, string name, string line, float h = 70) { var b = Ui.Button(p, "", () => { if (M.Town.Sel == i) M.Town.Home(); else M.Town.Focus(i); }); b.At(14, y, W - 28, h); b.On = t.Sel == i; Ui.Raw(b.transform, Thumbs.Get(pic)).R().Pos(6, (h - 58) / 2, 77, 58); Ui.Txt(b.transform, name, 16, Ui.Text, 92, 7, W - 130, 22, TextAnchor.UpperLeft, true); Ui.Txt(b.transform, line, 13, Ui.Dim, 92, 28, W - 126, h - 28); y += h + 6; }
            void Note(string x, Color q) { var l = Ui.Txt(p, x, 14, q, 16, y, W - 32, 80); y += l.preferredHeight + 12; }
            if (t.Mode == "city") { Note(c.about, Ui.Text); Row(0, t.Race + "_hall", c.town.hall, "Where they decide what everybody has to do."); Row(1, t.Race + "_tower", c.town.tower, TowerLine(c)); Row(2, t.Race + "_home", "Homes", PlanLine(c)); Row(3, t.Race + "_wild", c.town.wild, "Between the houses, and far beyond them."); }
            else if (t.Mode == "ships")
            {
                int lv = M.Gallery ? c.level : G.LevelOf(M.TownOf); if (lv < 2) Note("They can not fly yet. These are the ships they would build if somebody taught them.", Ui.Warm); else if (lv == 2) Note("So far they build nothing larger than a frigate. The two large ones are still drawings.", Ui.Warm); for (int i = 0; i < a.designs.Count; i++) { var d = a.designs[i]; var st = ShipStats.Of(M.Db, d.hull, d.parts, true); Row(i, "hull:" + t.Race + "_" + d.hull, d.name, $"{st.hull.name}, {st.hull.length:0} m\nStrength {st.strength:0}, hull {st.hp:0}" + (st.shield > 0 ? $", shield {st.shield:0}" : "")); }
            }
            else for (int i = 0; i < 3; i++) { var u = M.Db.Unit(t.Race + "_" + Database.Troops[i]); Row(i, u.id, u.name, $"{u.desc}\nHealth {u.hp:0}, {u.weapon.kind}, {u.weapon.dmg / Mathf.Max(0.05f, u.weapon.cooldown):0} damage a second", 88); }
            Note("Hold a mouse button to turn, use the wheel to come closer, W A S D to move. Space shows everything again.", Ui.Dim); var back = Ui.Button(p, M.Gallery ? "Main menu" : "Back", () => M.LeaveTown(), 16, "close"); back.At(14, y, W - 28, 44); y += 58; p.Pin(1, 1, -12, M.Gallery ? -20 : -64, W, y); float room = root.rect.height - (M.Gallery ? 40 : 84); p.localScale = Vector3.one * Mathf.Min(1, room / y);
        }
        static string Level(int l) => l < 2 ? "They have never left their world" : l == 2 ? "They fly to the nearest stars" : l == 3 ? "An old people of many stars" : l == 4 ? "Far ahead of everybody we know" : "Older than the rings";
        static string PlanLine(CultureDef c) { switch (c.town.plan) { case "ring": return "They stand in rings, everybody at the same distance."; case "grid": return "Straight streets. Nobody ever gets lost."; case "spiral": return "Three long arms wind around the hall."; case "star": return "Avenues run out from the hall like rays."; default: return "Small groups, each around a tower of its own."; } }
        static string TowerLine(CultureDef c) => c.level < 2 ? "The highest thing they know how to build." : c.level < 4 ? "Seen from far away, by day and by night." : "They stand in every wind, and nobody saw them being built.";
        /// <summary>The list on the left: every people there is.</summary>
        void DrawBook(TownView t)
        {
            var l = Book.ToList(); float hi = root.rect.height, seen = hi - 116, row = Mathf.Clamp((seen - 72) / l.Count, 34, 43); Ui.Img(townP, Ui.Fill, new Color(0.015f, 0.03f, 0.055f, 0.74f)).R().Pos(10, 10, 312, hi - 20); Ui.Txt(townP, "The peoples", 34, Color.white, 26, 18, 400, 46, TextAnchor.UpperLeft, true); Ui.Txt(townP, $"{l.Count} kinds of life, and what they build", 15, Ui.Text, 28, 62, 400, 24); var sc = Ui.Scroll(townP, out var list); sc.Pos(20, 94, 292, seen); bookC = list; float y = 0, sel = 0; string part = ""; foreach (var c0 in l) { var c = c0; string g = c.gal == 0 ? "Our galaxy" : c.gal == 1 ? "Behind the ring, first galaxy" : "Behind the ring, second galaxy"; if (g != part) { part = g; Ui.Txt(list, g, 13, Ui.Warm, 6, y + 3, 270, 20); y += 24; } var b = Ui.Button(list, "", () => M.OpenGallery(c.id)); b.name = "people " + c.id; b.At(0, y, 284, row - 3); b.On = c.id == t.Race; if (b.On) sel = y; Ui.Raw(b.transform, Face(c)).R().Pos(3, 3, row - 9, row - 9); Ui.Txt(b.transform, KinName(c), 15, KinColor(c), 46, 0, 234, row - 3, TextAnchor.MiddleLeft); y += row; }
            list.sizeDelta = new Vector2(0, y); list.anchoredPosition = new Vector2(0, Mathf.Clamp(Mathf.Clamp(bookAt, sel + row - seen, sel), 0, Mathf.Max(0, y - seen)));
        }
        /// <summary>The next people in the book, or the one before.</summary>
        public void Leaf(int step) { var l = Book.ToList(); int i = l.FindIndex(c => c.id == M.Town.Race); M.OpenGallery(l[(i + step + l.Count) % l.Count].id); }
    }
}
