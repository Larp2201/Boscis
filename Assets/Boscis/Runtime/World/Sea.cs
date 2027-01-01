using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// You, out in the water round the submarine: your air, your breath in bubbles, the dark, and the packages in your net. Everybody looks after their own;
    /// what lies and lives out there is the host's (<see cref="Ocean"/>). Swimming itself: PlayerRig.Swim.
    /// </summary>
    public sealed class Sea : MonoBehaviour
    {
        static Sea _now;
        SubMap _sub;
        static readonly int FloodId = Shader.PropertyToID("_BoscisFlood");

        /// <summary>Your head is under water.</summary>
        public static bool Wet { get; private set; }
        /// <summary>Seconds of air left.</summary>
        public static float Air { get; private set; }
        /// <summary>Packages in your net.</summary>
        public static int Carried { get; private set; }
        /// <summary>How far one stroke takes you.</summary>
        public static float Stroke => Save.Profile.Stroke * Packages.Drag(Carried);

        float _bubble, _beat, _groan = 25f;
        int _told = 999;
        bool _asked;
        AudioSource _hum;
        NetThing _had;
        #if !UNITY_WEBGL
        AudioLowPassFilter _deaf;
        #endif
        static Game G => Game.Instance;

        public static void Fill(SubMap sub)
        {
            _now = new GameObject("Sea").AddComponent<Sea>();
            _now.transform.SetParent(sub.transform, false);
            _now._sub = sub;
            Carried = 0;
            Air = Save.Profile.Air;
        }

        void Start()
        {
            _hum = Sfx.Looped(gameObject, Sfx.Drone, 0f, true);
            #if !UNITY_WEBGL
            var ears = FindFirstObjectByType<AudioListener>();
            if (ears != null) { _deaf = ears.gameObject.AddComponent<AudioLowPassFilter>(); _deaf.cutoffFrequency = 1100f; _deaf.enabled = false; }
            #endif
        }

        void OnDestroy()
        {
            #if !UNITY_WEBGL
            if (_deaf != null) Destroy(_deaf);
            #endif
            if (_now != this) return;
            _now = null;
            Wet = false;
            Carried = 0;
            Shader.SetGlobalFloat(FloodId, 0f);
        }

        /// <summary>The current: it brings you back when you go too far out or too high up.</summary>
        public static Vector3 Pull(Vector3 head)
        {
            if (_now == null) return Vector3.zero;
            Vector3 flat = new Vector3(head.x, 0, head.z), back = Vector3.zero;
            float out_ = flat.magnitude - SubMap.Far_;
            if (out_ > 0f) back -= flat.normalized * out_ * 1.6f;
            if (head.y > SubMap.Top) back.y -= (head.y - SubMap.Top) * 1.6f;
            return Vector3.ClampMagnitude(back, 10f);
        }

        /// <summary>From the host: so many are in your net now. Sold: how many of them just went into the basket.</summary>
        public static void Haul(int carried, int sold, float deep)
        {
            bool more = carried > Carried;
            Carried = carried;
            var d = Save.Data;
            if (sold > 0) { d.Packages += sold; if (deep > d.Deepest) d.Deepest = (int)deep; Save.Profile.Touch(); }
            else if (more) { Sfx.Play(Sfx.Squeak, G.Player.HeadPosition, 0.4f); G.Player.Buzz(0.5f, 0.1f); G.ShowHud($"{carried}/{Save.Profile.Room}", 1.6f); }
        }

        void LateUpdate()
        {
            if (G == null || G.Player == null || _sub == null) return;
            var p = G.Player;
            float dt = Time.deltaTime;
            Vector3 head = p.Camera.transform.position;
            bool wet = !_sub.Dry(head);
            if (wet != Wet)
            {
                Wet = wet;
                Sfx.Play(Sfx.Splash, head, wet ? 0.8f : 0.5f);
                Shader.SetGlobalFloat(FloodId, wet ? 1f : 0f);
                #if !UNITY_WEBGL
                if (_deaf != null) _deaf.enabled = wet;
                #endif
                if (wet && !p.Torch.On) p.Torch.Toggle();
                if (!wet) { _told = 999; _asked = false; }
            }
            // From inside you look out a bit further than you can see when you're in it.
            RenderSettings.fogStartDistance = Wet ? 1.5f : 12f;
            RenderSettings.fogEndDistance = Wet ? Mathf.Lerp(20f, 34f, Mathf.InverseLerp(9f, 16f, Save.Profile.Light)) : 48f;
            _hum.volume = Mathf.MoveTowards(_hum.volume, Wet ? 0.45f : 0.12f, dt * 0.3f);
            Nets(p);
            Breathe(p, head, dt);
            _groan -= dt;
            if (_groan > 0f) return;
            // Steel under pressure, or something a long way off.
            _groan = Random.Range(28f, 70f);
            Vector3 way = Random.onUnitSphere;
            Sfx.Play(Random.value < 0.5f ? Sfx.Creak : Sfx.Rumble, head + new Vector3(way.x, 0.2f, way.z) * 9f, 0.55f);
        }

        void Breathe(PlayerRig p, Vector3 head, float dt)
        {
            float most = Save.Profile.Air;
            if (!Wet || p.Dead) { Air = Mathf.Min(most, Air + dt * most * 0.5f); return; }
            Air = Mathf.Max(0f, Air - dt);
            _bubble -= dt;
            if (_bubble <= 0f)
            {
                _bubble = Air < 15f ? 1.3f : 3.4f;
                Vector3 mouth = head + p.Camera.transform.forward * 0.2f + Vector3.down * 0.13f;
                for (int i = 0; i < 6; i++)
                    Gore.Bubble(mouth + Random.insideUnitSphere * 0.03f, Vector3.up * Random.Range(0.4f, 0.9f) + Random.insideUnitSphere * 0.12f, Random.Range(0.008f, 0.02f), 2.4f);
                Sfx.Play(Sfx.Bubbles, mouth, 0.25f);
            }
            if (Air < 20f)
            {
                _beat -= dt;
                if (_beat <= 0f) { _beat = Mathf.Lerp(0.45f, 1.1f, Air / 20f); Sfx.Play(Sfx.Heart, head, 0.9f); p.Buzz(0.35f, 0.05f); }
            }
            int left = Mathf.CeilToInt(Air);
            if (left != _told && (left == 30 || left == 20 || left <= 10)) { _told = left; G.ShowHud(left.ToString(), 0.9f); }
            if (Air > 0f || _asked) return;
            _asked = true;
            G.Do(new NetAct { Kind = ActKind.Package, A = -1 });
        }

        /// <summary>Let go of a package against your body and it goes into your net.</summary>
        void Nets(PlayerRig p)
        {
            NetThing l = p.LeftGrab.HeldThing, r = p.RightGrab.HeldThing, now = Is(l) ? l : Is(r) ? r : null;
            if (_had != null && now == null && Wet && !p.Dead)
            {
                Vector3 chest = p.HeadPosition + Vector3.down * 0.35f, d = _had.transform.position - chest;
                if (d.sqrMagnitude < 0.75f * 0.75f)
                {
                    if (Carried >= Save.Profile.Room) G.ShowHud("Your net is full", 1.6f);
                    else G.Do(new NetAct { Kind = ActKind.Package, A = _had.Id, B = Save.Profile.Room });
                }
            }
            _had = now;
        }

        static bool Is(NetThing t) => t != null && t.Kind == NetThing.Prop && Props.IsPackage((SpawnItem)t.Variant);

        /// <summary>For the playtest.</summary>
        public static string Dev => $"{(Wet ? 1 : 0)},{Air:0},{Carried},{Save.Data.Packages}";
    }
}
