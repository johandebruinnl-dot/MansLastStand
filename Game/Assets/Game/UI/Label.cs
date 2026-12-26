using MLS.Sim;
using UnityEngine.UI;

namespace MLS
{
    /// <summary>All words on the screen. The texts of the game speak of Earth, the Moon and Sol; a label puts the names of this game in their place.</summary>
    public class Label : Text
    {
        /// <summary>Whose names we use now. Null: Earth.</summary>
        public static Homeland Here { get => here; set { if (here == value) return; here = value; turn++; foreach (var l in UnityEngine.Object.FindObjectsByType<Label>(UnityEngine.FindObjectsInactive.Include)) if (l.raw != null) { l.at = turn; l.Put(l.raw); } } }
        static Homeland here; static int turn; string raw; int at = -1;
        public override string text { get => base.text; set { if (at == turn && raw == value) return; raw = value; at = turn; Put(value); } }
        void Put(string s) { string t = Game.Local(s, here); base.text = t; if (AutoTest.Running && here != null && !here.Earth && Old.IsMatch(t ?? "")) Odd.Add(t); }
        /// <summary>For the tests: words of Earth that still show on another world.</summary>
        public static readonly System.Collections.Generic.HashSet<string> Odd = new System.Collections.Generic.HashSet<string>(); static readonly System.Text.RegularExpressions.Regex Old = new System.Text.RegularExpressions.Regex(@"\b(Earth|Moon|Mars|Sol|Solar|Venus|Jupiter|Saturn|Europa|Titan|Sirius|Procyon|Kapteyn|Centauri)\b");
        public static string Local(string t) => Game.Local(t, here);
    }
}
