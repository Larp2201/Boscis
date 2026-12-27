using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What you see of a war: three flags that go up and down, the ring round each, uniforms, and the board to pick what you are.</summary>
    public class WarView : MonoBehaviour
    {
        /// <summary>The colours of the two sides.</summary>
        public static readonly Color[] Sides = { WarMap.Dye(-1), WarMap.Dye(1) };
        static readonly Color Nobody = new Color(0.72f, 0.70f, 0.64f);
        const float Pole = 6.4f;

        sealed class Flag { public Transform Cloth; public Mesh Mesh; public Renderer Skin, Ring; public float Up = 0.35f; public int Own = 9; public TextMesh Letter; }
        readonly List<Flag> _flags = new List<Flag>();
        readonly float[] _state = new float[War.Flags];
        readonly float[] _left = { War.Tickets, War.Tickets };
        RoundInfo _info;
        WorldBoard _pick;
        float _open = -1f, _flap;
        bool _wasDead, _asked;
        Game G => Game.Instance;
        static readonly Vector3[] Cloth = new Vector3[2 * 9];

        public static MonkeyAvatar.Uniform Wears(string map, byte team)
        {
            var c = War.Get(map, War.ClassOf(team));
            return new MonkeyAvatar.Uniform { Hat = c.Hat, Coat = c.Coat, Shield = c.Shield, Banner = c.Banner, Dye = Sides[War.SideOf(team)] };
        }

        void Start()
        {
            var map = G.Map;
            for (int i = 0; i < War.Flags && i < map.HillSpots.Count; i++) _flags.Add(Raise(map.HillSpots[i], "ABC"[i]));
            Horde.Begin(transform);
        }

        Flag Raise(Vector3 at, char letter)
        {
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            var root = new GameObject("Flag " + letter).transform;
            root.SetParent(transform, false);
            root.position = at;
            var f = new Flag();
            var pole = Make.Shape(PrimitiveType.Cylinder, root, "Pole", new Vector3(0, Pole * 0.5f, 0), new Vector3(0.09f, Pole * 0.5f, 0.09f), "Wood", false);
            Make.Shape(PrimitiveType.Sphere, root, "Knob", new Vector3(0, Pole + 0.08f, 0), Vector3.one * 0.2f, "Gold", false);
            var c = pole.AddComponent<CapsuleCollider>(); // hold on to it, climb it
            c.radius = 0.6f; c.height = 2f;
            // The cloth: two rows of points that wave.
            var go = new GameObject("Cloth");
            go.transform.SetParent(root, false);
            f.Cloth = go.transform;
            f.Mesh = new Mesh { name = "Flag" };
            f.Mesh.MarkDynamic();
            var tri = new List<int>();
            for (int k = 0; k < 8; k++) { int a = k * 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3, a, a + 2, a + 1, a + 2, a + 3, a + 1 }); }
            Wave(f, 0f);
            f.Mesh.triangles = tri.ToArray();
            var up = new Vector3[18]; for (int k = 0; k < 18; k++) up[k] = (Vector3.back + Vector3.up).normalized;
            f.Mesh.normals = up;
            go.AddComponent<MeshFilter>().sharedMesh = f.Mesh;
            f.Skin = go.AddComponent<MeshRenderer>();
            f.Skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Little stones round it: this is how close you have to be.
            var ring = new Bulk();
            for (int k = 0; k < 40; k++)
            {
                float w = k * Mathf.PI * 2f / 40f;
                Vector3 p = at + new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * War.FlagSize;
                RaycastHit g;
                if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out g, 9f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                ring.Cone(g.point - at + Vector3.down * 0.03f, 0.13f, 0.3f, 4, new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), k * 0.2f);
            }
            var stones = ring.Done(root, "Ring");
            if (stones != null) { stones.transform.localPosition = Vector3.zero; f.Ring = stones.GetComponent<Renderer>(); f.Ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var t = Make.Text(root, letter.ToString(), new Vector3(0, Pole + 1.1f, 0), 1.3f, Color.white);
            f.Letter = t;
            return f;
        }

        static void Wave(Flag f, float t)
        {
            for (int k = 0; k <= 8; k++)
            {
                float x = k / 8f, z = Mathf.Sin(t * 5f - x * 6.5f) * 0.16f * x, sag = x * x * 0.14f;
                Cloth[k * 2] = new Vector3(0.05f + x * 1.75f, -sag, z);
                Cloth[k * 2 + 1] = new Vector3(0.05f + x * 1.7f, -1.15f - sag, z * 1.2f + 0.04f * x);
            }
            f.Mesh.vertices = Cloth;
            f.Mesh.bounds = new Bounds(new Vector3(0.9f, -0.6f, 0), new Vector3(2.2f, 1.8f, 1f));
        }

        public void Hear(RoundInfo r)
        {
            _info = r;
            var b = Battle.Read(r.Votes);
            for (int i = 0; i < War.Flags; i++) _state[i] = b[i];
            if (r.Extra > 0) { _left[0] = r.Extra / 1000; _left[1] = r.Extra % 1000; }
        }

        ActorInfo? Me => G.InfoOf(G.MyId);
        int MySide => Me.HasValue ? War.SideOf(Me.Value.Team) : 0;

        /// <summary>The corner of your eye: tickets, and who has which flag.</summary>
        public void Say(StringBuilder sb)
        {
            int us = MySide, them = 1 - us;
            sb.Append("US ").Append(Mathf.CeilToInt(_left[us])).Append("   THEM ").Append(Mathf.CeilToInt(_left[them])).Append('\n');
            for (int i = 0; i < War.Flags; i++)
            {
                float s = us == 1 ? _state[i] : -_state[i];
                sb.Append("ABC"[i]).Append(s >= 60f ? ": ours   " : s <= -60f ? ": theirs   " : s > 0f ? ": taking   " : s < 0f ? ": losing   " : ": free   ");
            }
            sb.Append('\n');
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _flap += dt;
            Vector3 eye = G.Player.HeadPosition;
            for (int i = 0; i < _flags.Count; i++)
            {
                var f = _flags[i];
                float s = _state[i];
                int own = s <= -60f ? 0 : s >= 60f ? 1 : -1;
                f.Up = Mathf.MoveTowards(f.Up, 0.3f + 0.7f * Mathf.Abs(s) / 100f, dt * 0.35f);
                f.Cloth.localPosition = new Vector3(0, Mathf.Lerp(1.6f, Pole - 0.05f, f.Up), 0);
                int show = s < -4f ? 0 : s > 4f ? 1 : 2;
                if (show != f.Own)
                {
                    f.Own = show;
                    var c = show == 2 ? Nobody : Sides[show];
                    f.Skin.sharedMaterial = MonkeyAvatar.Dye(c);
                    if (f.Ring != null) f.Ring.sharedMaterial = MonkeyAvatar.Dye(Color.Lerp(c, Color.white, 0.25f));
                    f.Letter.color = Color.Lerp(c, Color.white, 0.35f);
                }
                Vector3 d = f.Letter.transform.position - eye;
                if (d.sqrMagnitude > 1f) f.Letter.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
                if ((f.Cloth.position - eye).sqrMagnitude < 8000f && (i + Time.frameCount) % 2 == 0) Wave(f, _flap + i * 2.3f + (own >= 0 ? 0f : 1f));
            }
            Pick();
        }

        // ---------------------------------------------------------------- what do you want to be?

        void Pick()
        {
            var me = Me;
            if (_info == null || !me.HasValue) return;
            bool dead = (me.Value.Flags & ActorFlags.Dead) != 0, before = _info.Phase == RoundPhase.Countdown;
            if (_wasDead && !dead && _info.Phase == RoundPhase.Playing) _open = 7f; // back at the camp: something else, maybe?
            _wasDead = dead;
            _open -= Time.deltaTime;
            bool want = !dead && !G.Player.Watching && (before && !_asked || _info.Phase == RoundPhase.Playing && _open > 0f);
            if (want && _pick != null && (_pick.transform.position - G.Player.HeadPosition).sqrMagnitude > 5f) { want = false; _open = 0f; }
            if (!want) { if (_pick != null) { _pick.Shut(); _pick = null; } return; }
            if (_pick != null) return;
            var all = War.Of(G.World.Map);
            _pick = GetComponent<ModeView>().Close("WHAT ARE YOU?", new Vector2(3.1f, 2.5f));
            for (int i = 0; i < all.Count; i++)
            {
                int k = i;
                _pick.AddButton(all[i].Name.ToUpperInvariant() + "\n" + all[i].Blurb, new Vector2(0, 0.72f - i * 0.42f), new Vector2(2.8f, 0.37f), () =>
                {
                    G.Do(new NetAct { Kind = ActKind.Disguise, A = k });
                    _asked = true;
                    _open = 0f;
                });
            }
        }
    }
}
