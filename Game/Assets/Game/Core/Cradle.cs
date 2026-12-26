using System.Threading.Tasks;
using MLS.Sim;
using UnityEngine;

namespace MLS
{
    /// <summary>The world where the next new game will begin. It is thought up beside the game, so the menu never stops.</summary>
    public class Cradle
    {
        public readonly int seed; public readonly bool earth; public Homeland home; public string shape = ""; public Color32[] sketch; readonly Task work; public const int N = 200;
        public bool Ready => work.IsCompleted && home != null; public void Wait() { try { work.Wait(); } catch (System.Exception e) { Debug.LogException(e); } }

        public Cradle(Database db, int seed, bool earth)
        {
            this.seed = seed; this.earth = earth; work = Task.Run(() => { var h = Game.HomeOf(db, seed, earth); var m = WorldMap.Of(h.land); shape = m.shape; sketch = Sketch(m, Climate.Of(h.climate)); if (!h.Earth) Globe.Of(h.land, h.climate); home = h; });
        }
        /// <summary>The land as somebody would draw it by hand: coasts, hills and lakes, and nothing about who lives there.</summary>
        static Color32[] Sketch(WorldMap m, Climate c)
        {
            var h = new float[N * N]; Parallel.For(0, N, j => { for (int i = 0; i < N; i++) { var p = WorldMap.Center(i, j); h[j * N + i] = m.Height(p.x, p.y); } }); var px = new Color32[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                float a = h[j * N + i], l = h[j * N + Mathf.Max(0, i - 1)], d = h[Mathf.Min(N - 1, j + 1) * N + i]; Color q; if (a < 0.6f) { q = Color.Lerp(new Color(0.07f, 0.20f, 0.28f), new Color(0.025f, 0.075f, 0.13f), -a / 7); } else { q = a < 1.8f ? Color.Lerp(c.mapLow, new Color(0.60f, 0.55f, 0.42f), 0.6f) : Color.Lerp(c.mapLow, c.mapHigh, Mathf.InverseLerp(8, 38, a)); if (a > c.snowTo) q = new Color(0.82f, 0.85f, 0.88f); q *= Mathf.Clamp(1.25f + (l - a) * -0.05f + (d - a) * -0.05f, 0.55f, 1.8f); }
                float edge = Mathf.Min(Mathf.Min(i, j), Mathf.Min(N - 1 - i, N - 1 - j)); q.a = Mathf.Clamp01(edge / 7); px[j * N + i] = q;
            }
            return px;
        }
    }
}
