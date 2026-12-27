using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The cabin's day and night, its fire, what's on the shelves, and the stags in the wood.</summary>
    public class CabinView : MonoBehaviour
    {
        static Game G => Game.Instance;
        static CabinView _me;
        sealed class Stag { public Transform Root, Head; public readonly Transform[] Legs = new Transform[4]; public Vector3 At; public float Yaw, Pace, Phase, Gone; public bool Seen; public int Id; }
        readonly Dictionary<int, Stag> _stags = new Dictionary<int, Stag>();
        Hour _now = (Hour)9;
        bool _burns = true;
        Light _fire;
        Transform _flames;
        AudioSource _wind, _crackle;
        float _howl = 12f;

        void Awake() { _me = this; }
        void OnDestroy() { if (_me == this) _me = null; }
        void Start()
        {
            _fire = new GameObject("StoveLight").AddComponent<Light>();
            _fire.transform.SetParent(transform, false);
            _fire.transform.position = CabinMap.Stove + new Vector3(0.75f, 0.55f, 0);
            _fire.type = LightType.Point; _fire.range = 7f; _fire.color = new Color(1f, 0.5f, 0.18f); _fire.intensity = 2f;
            _flames = new GameObject("Flames").transform;
            _flames.SetParent(transform, false);
        }

        static float N(string[] p, int i) { float f; return i < p.Length && float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0f; }

        public void Hear(RoundInfo r)
        {
            foreach (var s in _stags.Values) s.Seen = false;
            foreach (var o in r.Options)
            {
                if (o.StartsWith("stat-winter"))
                {
                    var p = o.Split(' ');
                    var now = (Hour)(int)N(p, 1);
                    _burns = now != Hour.Night || N(p, 7) > 0.5f;
                    if (CabinMap.Now != null) CabinMap.Now.Stock((int)N(p, 4), (int)N(p, 5), (int)N(p, 6));
                    if (now != _now)
                    {
                        _now = now;
                        bool night = now == Hour.Night;
                        G.Map.Lights.Set(night ? 0.10f : now == Hour.Dusk ? 0.55f : 1f, night ? 1f : 0.8f, night, night);
                        if (night) Sfx.Play(Sfx.Bell, CabinMap.Town + Vector3.up * 12f, 1f);
                    }
                }
                else if (o.StartsWith("stat-stag"))
                {
                    var p = o.Split(' ');
                    int id = (int)N(p, 1);
                    Stag s;
                    if (!_stags.TryGetValue(id, out s))
                    {
                        s = new Stag { Id = id, Root = new GameObject("Stag").transform };
                        s.Root.SetParent(transform, false);
                        var m = Make.Model("Deer", s.Root);
                        Layers.SetRecursive(s.Root.gameObject, Layers.Actor);
                        if (m != null) { s.Head = Make.Find(m.transform, "HayFur_Head"); int i = 0; foreach (var n in new[] { "FL", "FR", "BL", "BR" }) s.Legs[i++] = Make.Find(m.transform, "HayFur_Leg" + n); }
                        s.Root.SetPositionAndRotation(new Vector3(N(p, 2), N(p, 3), N(p, 4)), Quaternion.Euler(0, N(p, 5), 0));
                        _stags[id] = s;
                    }
                    s.Seen = true;
                    s.At = new Vector3(N(p, 2), N(p, 3), N(p, 4)); s.Yaw = N(p, 5); s.Pace = N(p, 6);
                }
            }
        }

        /// <summary>Did your shot go through one of them?</summary>
        public static void Hit(Vector3 from, Vector3 to, int by, WeaponId with)
        {
            var w = Weapons.Get(with);
            if (_me == null || by != G.MyId || w == null || w.Melee) return;
            Vector3 way = (to - from).normalized;
            foreach (var s in _me._stags.Values)
            {
                if (s.Gone > 0f) continue;
                Vector3 c = s.Root.position + Vector3.up * 1.05f, d = c - from;
                float along = Vector3.Dot(d, way);
                if (along < 0f || along > (to - from).magnitude + 1.5f || (d - way * along).magnitude > 0.62f) continue;
                Gore.Splash(c);
                G.Do(new NetAct { Kind = ActKind.Perk, A = CabinMode.Shot, B = s.Id });
                return;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            List<int> gone = null;
            foreach (var e in _stags)
            {
                var s = e.Value;
                if (!s.Seen)
                {
                    s.Gone += dt;
                    s.Root.rotation = Quaternion.Euler(0, s.Yaw, 86f * Mathf.Clamp01(s.Gone * 2.4f)); // over it goes
                    s.Root.position = s.At + Vector3.up * 0.16f * Mathf.Clamp01(s.Gone * 2.4f);
                    if (s.Gone > 3f) (gone ?? (gone = new List<int>())).Add(e.Key);
                    continue;
                }
                float k = 1f - Mathf.Exp(-9f * dt);
                s.Root.SetPositionAndRotation(Vector3.Lerp(s.Root.position, s.At, k), Quaternion.Slerp(s.Root.rotation, Quaternion.Euler(0, s.Yaw, 0), k));
                bool runs = s.Pace > 5f;
                s.Phase += dt * (runs ? 13f : 5.5f) * (s.Pace > 0.1f ? 1f : 0f);
                float swing = s.Pace < 0.1f ? 0f : runs ? 38f : 17f;
                for (int i = 0; i < 4; i++) if (s.Legs[i] != null) s.Legs[i].localRotation = Quaternion.Euler(Mathf.Sin(s.Phase + (runs ? (i < 2 ? 0f : 2.4f) + (i % 2) * 0.5f : i == 0 || i == 3 ? 0f : Mathf.PI)) * swing, 0, 0);
                if (runs) s.Root.position += Vector3.up * Mathf.Abs(Mathf.Sin(s.Phase * 0.5f)) * 0.25f;
                if (s.Head != null) s.Head.localRotation = Quaternion.Euler(s.Pace < 0.1f && Mathf.Sin(Time.time * 0.23f + s.Id) > 0.1f ? 58f : 0f, Mathf.Sin(Time.time * 0.6f + s.Id) * 9f, 0); // grazing
            }
            if (gone != null) foreach (int g in gone) { Destroy(_stags[g].Root.gameObject); _stags.Remove(g); }

            float want = _burns ? 1.7f + Mathf.PerlinNoise(Time.time * 6f, 0) * 0.9f : 0f;
            _fire.intensity = Mathf.MoveTowards(_fire.intensity, want, dt * 7f);
            _fire.enabled = _fire.intensity > 0.02f;
            if (_burns && Random.value < dt * 9f) Gore.Flame(CabinMap.Stove + new Vector3(0.27f, 0.45f, Random.Range(-0.14f, 0.14f)), Vector3.up * 0.35f, 0.35f, 0.05f);
            if (_now != Hour.Night) return;
            _howl -= dt;
            if (_howl < 0f) { _howl = Random.Range(14f, 32f); Sfx.Play(Random.value < 0.5f ? Sfx.Whisper : Sfx.Creak, G.Player.HeadPosition + Random.onUnitSphere * 9f, 0.6f); }
        }
    }
}
