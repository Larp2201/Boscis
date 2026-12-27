using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The trophy room: a cup for everything the game counts (it gets bigger and shinier the more you've done), you in gold,
    /// and the lab in the lab: everybody who's in the lab is in there too, just as small. Poke yourself.
    /// </summary>
    public sealed class Trophies : MonoBehaviour
    {
        static Game G => Game.Instance;
        struct Kind { public string Name; public QuestKind? What; public int Copper, Silver, Gold; }
        static readonly Kind[] Kinds =
        {
            new Kind { Name = "ROUNDS", What = QuestKind.PlayModes, Copper = 3, Silver = 25, Gold = 100 },
            new Kind { Name = "WINS", What = QuestKind.WinAnyMode, Copper = 1, Silver = 10, Gold = 50 },
            new Kind { Name = "PVP KILLS", What = QuestKind.KillInPvP, Copper = 5, Silver = 50, Gold = 250 },
            new Kind { Name = "SURVIVED", What = QuestKind.SurviveMonster, Copper = 1, Silver = 10, Gold = 50 },
            new Kind { Name = "CAUGHT", What = QuestKind.CatchMonkeys, Copper = 3, Silver = 30, Gold = 150 },
            new Kind { Name = "NOSES", What = QuestKind.RipNoses, Copper = 3, Silver = 25, Gold = 100 },
            new Kind { Name = "ORES", What = QuestKind.MineOre, Copper = 5, Silver = 60, Gold = 300 },
            new Kind { Name = "WAVES", What = QuestKind.BeatWaves, Copper = 3, Silver = 20, Gold = 80 },
            new Kind { Name = "ARCADE", What = null, Copper = 50, Silver = 300, Gold = 900 },
            new Kind { Name = "LEVEL", What = null, Copper = 2, Silver = 12, Gold = 35 },
        };
        readonly List<Transform> _cups = new List<Transform>();
        readonly List<TextMesh> _said = new List<TextMesh>();
        readonly int[] _shown = new int[10];
        MonkeyAvatar _gold;
        string _wears;
        float _look;
        Transform _tiny;
        readonly List<Transform> _folk = new List<Transform>();
        Vector3 _wasL, _wasR;
        float _poke;

        public static Trophies Create(Transform parent, List<Pose> cups, Vector3 tiny, Vector3 statue)
        {
            var go = new GameObject("Trophies");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Trophies>();
            for (int i = 0; i < Kinds.Length && i < cups.Count; i++)
            {
                var c = new GameObject("Cup " + Kinds[i].Name).transform;
                c.SetParent(go.transform, false);
                c.localPosition = cups[i].position;
                c.localRotation = cups[i].rotation;
                t._cups.Add(c);
                var text = Make.Text(go.transform, "", cups[i].position + cups[i].rotation * new Vector3(0, 0.98f, -0.56f), 0.17f, new Color(1f, 0.85f, 0.4f));
                text.transform.localRotation = cups[i].rotation * Quaternion.Euler(0, 180f, 0);
                t._said.Add(text);
                t._shown[i] = -1;
            }
            t._statue = statue;
            t.Small(tiny);
            return t;
        }

        static int Count(int i)
        {
            var d = Save.Data;
            if (Kinds[i].What.HasValue) return d.Tally[(int)Kinds[i].What.Value];
            if (Kinds[i].Name == "LEVEL") return Save.Profile.Level;
            int all = 0;
            foreach (int s in d.Arcade) all += s;
            return all;
        }

        void Show(int i, int n)
        {
            _shown[i] = n;
            var k = Kinds[i];
            var c = _cups[i];
            for (int j = c.childCount - 1; j >= 0; j--) Destroy(c.GetChild(j).gameObject);
            _said[i].text = k.Name + "\n" + n;
            if (n < k.Copper) { _said[i].color = new Color(0.6f, 0.55f, 0.5f); return; }
            int rank = n >= k.Gold ? 2 : n >= k.Silver ? 1 : 0;
            var metal = Palette.Mat(new[] { "Copper", "Silver", "Gold" }[rank]);
            _said[i].color = new[] { new Color(1f, 0.6f, 0.35f), new Color(0.85f, 0.92f, 1f), new Color(1f, 0.85f, 0.3f) }[rank];
            Make.Model("TrophyCup", c, new Dictionary<string, Material> { { "Gold", metal } });
            c.localScale = Vector3.one * (0.95f + rank * 0.28f);
            Layers.SetRecursive(c.gameObject, Layers.Actor);
        }

        // ---------------------------------------------------------------- you, in gold

        Vector3 _statue;
        void Golden()
        {
            var d = Save.Data;
            string now = d.Hat + "/" + d.Face + "/" + d.Jacket;
            if (now == _wears) return;
            _wears = now;
            if (_gold != null) Destroy(_gold.gameObject);
            var holder = transform.Find("You");
            if (holder == null)
            {
                holder = new GameObject("You").transform;
                holder.SetParent(transform, false);
                holder.localPosition = _statue;
                holder.localRotation = Quaternion.Euler(0, 90f, 0);
                holder.localScale = Vector3.one * 1.9f;
            }
            _gold = MonkeyAvatar.Create(holder, false, Layers.Actor);
            _gold.SetLook(new Color(1f, 0.76f, 0.2f), d.Hat, d.Face, false, d.Jacket);
            Vector3 head = holder.TransformPoint(0, 0.60f, 0);
            var q = holder.rotation;
            // One fist up, the other on its chest.
            _gold.Pose(head, q * Quaternion.Euler(-10f, 0, 0), holder.TransformPoint(-0.10f, 0.40f, 0.20f), q * Quaternion.Euler(-20f, 70f, 90f), holder.TransformPoint(0.27f, 1.0f, 0.08f), q * Quaternion.Euler(-85f, 0, 0), Curl.Fist, Curl.Fist);
            var gold = Palette.Mat("Gold");
            foreach (var r in _gold.GetComponentsInChildren<Renderer>(true))
            {
                if (r.GetComponent<TextMesh>() != null) { r.enabled = false; continue; }
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) m[i] = gold;
                r.sharedMaterials = m;
            }
            _still = 2;
        }
        int _still;

        // ---------------------------------------------------------------- the lab in the lab

        /// <summary>Everything where it is in the big one, 36 times smaller.</summary>
        void Small(Vector3 at)
        {
            _tiny = new GameObject("TinyLab").transform;
            _tiny.SetParent(transform, false);
            // The middle of the whole building over the middle of the table.
            const float midX = -17f, midZ = -2f;
            _tiny.localScale = Vector3.one * HubMap.Tiny;
            _tiny.localPosition = at - new Vector3(midX, -0.4f, midZ) * HubMap.Tiny;
            System.Action<float, float, float, float, float, float, string> box = (x0, y0, z0, x1, y1, z1, m) =>
            {
                Make.Box(_tiny, "Bit", new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m, 0f, false, 0f);
            };
            box(-16, -0.3f, -20, 16, 0, 16, "HubTile"); box(-37, -0.3f, -20, -16, 0, -5.7f, "ArcadeFloor"); box(-37, -0.3f, -5.7f, -16, 0, 6, "Sand"); box(-37, -0.3f, 6, -16, 0, 16, "Wood"); box(-50, -0.3f, -6.4f, -37, 0, 6.8f, "Limestone");
            const float low = 2.2f;
            System.Action<float, float, float, string> alongX = (z, x0, x1, m) => box(x0, 0, z - 0.2f, x1, low, z + 0.2f, m);
            System.Action<float, float, float, string> alongZ = (x, z0, z1, m) => box(x - 0.2f, 0, z0, x + 0.2f, low, z1, m);
            alongX(-20, -37, -2.3f, "LabPanel"); alongX(-20, 2.3f, 16, "LabPanel"); alongX(16, -37, 16, "LabPanel"); alongZ(16, -20, -9.2f, "LabPanel"); alongZ(16, -0.8f, 16, "LabPanel");
            alongZ(-16, -20, -13.7f, "LabPanel"); alongZ(-16, -10.3f, -5.3f, "LabPanel"); alongZ(-16, 0.3f, 11.2f, "LabPanel"); alongZ(-16, 14.6f, 16, "LabPanel");
            alongX(-5.7f, -37, -28.7f, "LabPanel"); alongX(-5.7f, -25.3f, -16, "LabPanel"); alongX(6, -37, -28.7f, "LabPanel"); alongX(6, -25.3f, -16, "LabPanel");
            alongZ(-37, -20, -1.5f, "LabPanel"); alongZ(-37, 1.9f, 16, "LabPanel"); alongX(-6.4f, -50, -37, "RoyalRed"); alongX(6.8f, -50, -37, "RoyalRed"); alongZ(-50, -6.4f, 6.8f, "RoyalRed");
            box(-25.2f, 0, -5.5f, -16.2f, 1.9f, 5.8f, "SeaGlass"); box(-36.8f, 0, -5.5f, -28.8f, 1.9f, -1.6f, "SeaGlass"); box(-36.8f, 0, 2f, -28.8f, 1.9f, 5.8f, "SeaGlass");
            box(-28.7f, 0, -5.7f, -25.3f, 0.06f, 6, "HullDark"); box(-37, 0, -1.5f, -28.7f, 0.06f, 1.9f, "HullDark");
            box(-36.8f, 0, 6.2f, -29.6f, 0.4f, 15.8f, "Plank"); box(-5, 1f, 15.6f, 5, 3.8f, 15.8f, "Screen"); box(-14.9f, 0, -6.2f, -8.3f, 0.05f, 1.2f, "Trim");
            foreach (var p in new[] { new Vector3(-14.7f, -2.5f, 90), new Vector3(-11.6f, -5.9f, 0), new Vector3(-11.6f, 0.9f, 180) }) Bit("LabSofa", new Vector3(p.x, 0, p.y), p.z, 1f);
            Bit("LabIsland", new Vector3(-9.5f, 0, -14.2f), 0, 1f); Bit("LabIsland", new Vector3(9.5f, 0, -14.2f), 0, 1f); Bit("PlayTree", new Vector3(7.4f, 0.2f, 5.4f), 0, 1f); Bit("DrumKit", new Vector3(-34.3f, 0.36f, 11f), 90, 1f);
            for (int i = 0; i < 4; i++) { Bit("ArcadeCab", new Vector3(-20.2f - i * 1.7f, 0, -19.4f), 0, 0.8f); Bit("ArcadeCab", new Vector3(-36.4f, 0, -18.2f + i * 1.7f), 90, 0.8f); }
            foreach (var p in new[] { new Vector3(0, 0.3f, 0), new Vector3(0, 4f, 0) }) Make.Shape(PrimitiveType.Cylinder, _tiny, "Bit", p, new Vector3(3f, 0.3f, 3f), "HullDark");
            Make.Shape(PrimitiveType.Cylinder, _tiny, "Bit", new Vector3(0, 2.1f, 0), new Vector3(0.9f, 1.8f, 0.9f), "Glow");
            // The table with an even smaller lab on it, and you in gold.
            box(-44.55f, 0, -0.42f, -42.45f, 0.6f, 0.82f, "PieceDark"); box(-44.4f, 0.6f, -0.3f, -42.6f, 0.66f, 0.7f, "LabPanel"); box(-49.5f, 0, -0.8f, -47.7f, 0.4f, 1.2f, "PieceDark"); box(-48.8f, 0.4f, 0, -48.4f, 2f, 0.4f, "Gold");
            Layers.SetRecursive(_tiny.gameObject, Layers.Small);
        }

        void Bit(string model, Vector3 at, float yaw, float size)
        {
            var t = new GameObject(model).transform;
            t.SetParent(_tiny, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.localScale = Vector3.one * size;
            Make.Model(model, t);
        }

        /// <summary>A monkey you can hold between two fingers. Bigger than it should be, or you wouldn't see it.</summary>
        Transform Folk(int i)
        {
            while (_folk.Count <= i)
            {
                var t = new GameObject("Folk").transform;
                t.SetParent(_tiny, false);
                Make.Shape(PrimitiveType.Sphere, t, "Body", new Vector3(0, 0.55f, 0), new Vector3(0.85f, 1.05f, 0.7f), "Fur");
                Make.Shape(PrimitiveType.Sphere, t, "Head", new Vector3(0, 1.3f, 0.05f), Vector3.one * 0.8f, "Fur");
                Make.Shape(PrimitiveType.Sphere, t, "Face", new Vector3(0, 1.28f, 0.25f), new Vector3(0.62f, 0.58f, 0.45f), "Face");
                Make.Shape(PrimitiveType.Sphere, t, "Nose", new Vector3(0, 1.14f, 0.52f), new Vector3(0.2f, 0.42f, 0.24f), "Nose");
                foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, t, "Eye", new Vector3(s * 0.14f, 1.42f, 0.44f), Vector3.one * 0.12f, "Black");
                Layers.SetRecursive(t.gameObject, Layers.Small);
                _folk.Add(t);
            }
            return _folk[i];
        }

        static bool Inside(Vector3 p) => p.x > -50f && p.x < 16f && p.z > -20f && p.z < 16f && p.y > -0.5f && p.y < 7f;

        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Net == null) return;
            var rig = G.Player;
            Vector3 me = rig.HeadPosition;
            bool here = me.x < -27f && Mathf.Abs(me.z) < 8f && me.y > -1f;
            if (_tiny.gameObject.activeSelf != here) _tiny.gameObject.SetActive(here);
            if (_still > 0 && _gold != null && --_still == 0) _gold.enabled = false;
            if (!here) return;
            _look -= Time.deltaTime;
            if (_look <= 0f)
            {
                _look = 1f;
                for (int i = 0; i < _cups.Count; i++) { int n = Count(i); if (n != _shown[i]) Show(i, n); }
                Golden();
            }
            int k = 0;
            Put(k++, me, rig.Camera.transform.eulerAngles.y, true);
            foreach (var r in G.Net.Remotes) if (r != null && r.Avatar != null) Put(k++, r.Avatar.Body.position, r.Avatar.Body.eulerAngles.y, false);
            foreach (var t in NetThing.All.Values) if (t != null && t.Kind == NetThing.Runner && t.Avatar != null && k < 14) Put(k++, t.Avatar.Body.position, t.Avatar.Body.eulerAngles.y, false);
            for (; k < _folk.Count; k++) if (_folk[k].gameObject.activeSelf) _folk[k].gameObject.SetActive(false);
            Poke(rig);
        }

        void Put(int i, Vector3 head, float yaw, bool you)
        {
            var t = Folk(i);
            bool on = Inside(head);
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            if (!on) return;
            t.localPosition = new Vector3(head.x, Mathf.Max(0f, head.y - 1f), head.z);
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.localScale = Vector3.one * (you ? 1.35f : 1.1f);
        }

        /// <summary>What happens to the small you happens to you.</summary>
        void Poke(PlayerRig rig)
        {
            _poke -= Time.deltaTime;
            foreach (bool left in new[] { true, false })
            {
                var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                if (hand == null) continue;
                Vector3 tip = rig.Dabs(left) ? rig.Fingertip(left, 0) : hand.position, was = left ? _wasL : _wasR;
                if (left) _wasL = tip; else _wasR = tip;
                if (_poke > 0f || rig.Dead || was == Vector3.zero || (tip - was).sqrMagnitude > 0.2f) continue;
                Vector3 you = _folk[0].TransformPoint(0, 0.8f, 0);
                if (!_folk[0].gameObject.activeSelf || (tip - you).sqrMagnitude > 0.045f * 0.045f) continue;
                Vector3 v = (tip - was) / Mathf.Max(0.004f, Time.deltaTime);
                v.y = 0;
                _poke = 1.2f;
                rig.Push(Vector3.ClampMagnitude(v * 6f, 5f) + Vector3.up * 3.5f);
                Sfx.Play(Sfx.Swish, me(rig), 0.9f);
                Sfx.Play(Sfx.Monkey, me(rig), 0.8f);
                XRInputs.Buzz(Digits.Node(left), 0.6f, 0.08f);
                Toys.Last = "Tiny me";
            }
        }
        static Vector3 me(PlayerRig rig) => rig.HeadPosition;
    }
}
