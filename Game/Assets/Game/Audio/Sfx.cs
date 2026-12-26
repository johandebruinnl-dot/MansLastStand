using System.Collections.Generic;
using UnityEngine;

namespace MLS
{
    /// <summary>Plays our own sounds and music. Missing files are silent, never an error.</summary>
    public class Sfx
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly List<AudioSource> pool = new List<AudioSource>(); readonly AudioSource ui, amb; readonly AudioSource[] mus = new AudioSource[2]; int cur; string track = "", ambient = ""; readonly Dictionary<string, float> last = new Dictionary<string, float>(); float vAll, vMus, vSfx, duck = 1; public float World = 1;
        public Sfx(Transform root)
        {
            AudioSource S(string n) { var g = new GameObject(n); g.transform.SetParent(root); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.dopplerLevel = 0; return s; } for (int i = 0; i < 26; i++) { var s = S("s" + i); s.spatialBlend = 0.85f; s.rolloffMode = AudioRolloffMode.Linear; pool.Add(s); } ui = S("ui"); ui.spatialBlend = 0; amb = S("amb"); amb.loop = true; amb.spatialBlend = 0; for (int i = 0; i < 2; i++) { mus[i] = S("music" + i); mus[i].loop = true; mus[i].spatialBlend = 0; mus[i].volume = 0; mus[i].priority = 0; } Volumes();
        }
        public void Volumes() { vAll = PlayerPrefs.GetFloat("vol", 0.9f); vMus = PlayerPrefs.GetFloat("music", 0.6f); vSfx = PlayerPrefs.GetFloat("sfx", 0.8f); AudioListener.volume = vAll; }
        AudioClip Clip(string n) { if (clips.TryGetValue(n, out var c)) return c; c = Resources.Load<AudioClip>("Audio/" + n); if (c == null) Debug.LogWarning("No sound " + n); return clips[n] = c; }
        bool Soon(string n, float gap) { float t = Time.unscaledTime; if (last.TryGetValue(n, out var l) && t - l < gap) return true; last[n] = t; return false; }
        public void Ui(string n) { if (Soon("ui_" + n, n == "hover" ? 0.05f : 0.03f)) return; var c = Clip("ui_" + n); if (c != null) ui.PlayOneShot(c, vSfx * (n == "hover" ? 0.25f : 0.7f)); }
        public void At(string n, Vector3 p, float vol, float far = 330)
        {
            if (Soon(n, 0.045f)) return; var c = Clip(n); if (c == null) return; float d = (p - Look.Cam.transform.position).magnitude; if (d > far) return; AudioSource best = null; foreach (var s in pool) if (!s.isPlaying) { best = s; break; } if (best == null) { float w = 1e9f; foreach (var s in pool) { float q = s.volume * (1 - s.time / Mathf.Max(0.1f, s.clip != null ? s.clip.length : 1)); if (q < w) { w = q; best = s; } } } best.transform.position = p; best.clip = c; best.minDistance = far * 0.14f; best.maxDistance = far; best.pitch = Random.Range(0.92f, 1.08f); best.volume = vol * vSfx * World; best.Play();
        }
        public void Music(string n) { if (track == n) return; track = n; var c = n == "" ? null : Clip("music_" + n); cur = 1 - cur; mus[cur].clip = c; mus[cur].loop = n != "intro"; if (c != null) mus[cur].Play(); mus[cur].volume = n == "intro" ? vMus * 0.8f : 0; } public void Ambient(string n) { if (ambient == n) return; ambient = n; amb.Stop(); amb.clip = n == "" ? null : Clip("amb_" + n); if (amb.clip != null) amb.Play(); amb.volume = 0; }
        /// <summary>What is playing, for the tests: name, place in the piece and loudness; and what is left of the piece before it.</summary>
        public (string name, float at, float volume, float old) Now() { var m = mus[cur]; var o = mus[1 - cur]; return (m.isPlaying && m.clip != null ? m.clip.name : "silence", m.time, m.volume, o.isPlaying ? o.volume : 0); }
        public void Tick() { float d = Time.unscaledDeltaTime; for (int i = 0; i < 2; i++) { mus[i].volume = Mathf.MoveTowards(mus[i].volume, i == cur ? vMus * 0.8f * duck : 0, d * 0.45f); if (i != cur && mus[i].volume <= 0 && mus[i].isPlaying) mus[i].Stop(); } amb.volume = Mathf.MoveTowards(amb.volume, vSfx * 0.35f, d * 0.4f); }
    }
}
