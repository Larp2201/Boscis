using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Duke Street, what only the game itself does: the lettering over the shops, and who works in them.</summary>
    public partial class GlasgowMap
    {
        static Dictionary<string, Rect> _signs;
        static Material _signMat;
        partial void Drawn(Mason m, Shop s, Vector3 at, float wide, float high, ref bool done)
        {
            if (_signs == null)
            {
                _signs = new Dictionary<string, Rect>();
                var list = Resources.Load<TextAsset>("Textures/Signs");
                if (list != null)
                    foreach (var line in list.text.Split('\n'))
                    {
                        var q = line.Split('\t');
                        if (q.Length < 5) continue;
                        var c = System.Globalization.CultureInfo.InvariantCulture;
                        _signs[q[0]] = new Rect(float.Parse(q[1], c), float.Parse(q[2], c), float.Parse(q[3], c), float.Parse(q[4], c));
                    }
            }
            Rect r;
            var pic = Resources.Load<Texture2D>("Textures/Signs");
            if (pic == null || !_signs.TryGetValue(s.Font + s.Name, out r)) return;
            done = true;
            if (_signMat == null) _signMat = new Material(Make.TextMaterial) { name = "Signs", mainTexture = pic };
            float h = Mathf.Min(high, wide / (r.width / r.height)), w = h * r.width / r.height;
            var go = new GameObject("Lettering " + s.Name);
            go.transform.SetParent(Geo, false);
            go.transform.localPosition = On(m, at);
            go.transform.localRotation = Quaternion.Euler(0, Faces(m) + 180f, 0); // like every text: readable from behind its back
            var mesh = new Mesh { name = "Lettering" };
            mesh.vertices = new[] { V(-w * 0.5f, -h * 0.5f, 0), V(-w * 0.5f, h * 0.5f, 0), V(w * 0.5f, h * 0.5f, 0), V(w * 0.5f, -h * 0.5f, 0) };
            mesh.uv = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin) };
            mesh.colors = new[] { s.Ink, s.Ink, s.Ink, s.Ink };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = _signMat;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        protected override void AfterBuild()
        {
            string[] hats = { "", "HatBeanie", "", "GoggleGrey", "HatCowboy" }, faces = { "", "Glasses", "" }, coats = { "", "PufferBlack", "", "" };
            for (int i = 0; i < Staff.Count; i++) Keeper.Create(Dynamic, new Pose(Geo.TransformPoint(Staff[i].position), Staff[i].rotation), 40 + i * 7, hats[i % 5], faces[i % 3], coats[(i + 1) % 4]);
            foreach (var p in Pints) Pint.Put(Dynamic, Geo.TransformPoint(p.position));
        }
    }

    /// <summary>A pint on the bar (or an ice cream in its rack): reach for it, hold it, drink it. Let go and it's back on the bar.</summary>
    public class Pint : MonoBehaviour
    {
        static readonly List<Pint> All = new List<Pint>();
        public static int Count => All.Count;
        /// <summary>For the automatic playtest.</summary>
        public static Vector3? Nearest(Vector3 to)
        {
            Vector3? best = null;
            foreach (var p in All) if (!best.HasValue || (p.transform.position - to).sqrMagnitude < (best.Value - to).sqrMagnitude) best = p.transform.position;
            return best;
        }
        GameObject _glass;
        bool _mine;
        static Game G => Game.Instance;

        WeaponId _what = WeaponId.Beer;

        public static void Put(Transform parent, Vector3 at, WeaponId what = WeaponId.Beer)
        {
            var go = new GameObject("Pint");
            go.transform.SetParent(parent, false);
            go.transform.position = at + Vector3.up * (what == WeaponId.Beer ? 0.09f : 0.08f);
            var pint = go.AddComponent<Pint>();
            pint._what = what;
            var g = pint._glass = ToolBelt.BuildTool(ToolKind.Weapon, what, null);
            if (g != null) g.transform.SetParent(go.transform, false);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>The pint next to this hand, or null.</summary>
        public static Pint Near(Vector3 hand)
        {
            Pint best = null;
            float near = 0.2f * 0.2f;
            foreach (var p in All) if (!p._mine && (p.transform.position - hand).sqrMagnitude < near) { best = p; near = (p.transform.position - hand).sqrMagnitude; }
            return best;
        }

        public void Take(bool left)
        {
            if (G.Player.Tools.Loan != WeaponId.None || G.Player.Stunned) return;
            G.Player.Tools.Lend(_what, left);
            _mine = true;
        }

        void Update()
        {
            if (_glass == null) return;
            if (!_mine)
            {
                // Feeling for it in a rack: your hand doesn't push you off the table meanwhile.
                var rig = G != null ? G.Player : null;
                if (rig == null || !rig.InVR || rig.Tools == null || (rig.HeadPosition - transform.position).sqrMagnitude > 2.2f) return;
                foreach (bool left in new[] { true, false }) { var h = left ? rig.LeftHandVisual : rig.RightHandVisual; if (h != null && (h.position - transform.position).sqrMagnitude < 0.05f && !rig.Tools.HandBusy(Digits.Node(left))) rig.Mover.LetBe(left); }
                return;
            }
            bool gone = G.Player.Tools.Loan == _what;
            if (_glass.activeSelf == gone) _glass.SetActive(!gone);
            if (!gone) _mine = false;
        }

        void OnDestroy() { if (_mine && G != null && G.Player != null && G.Player.Tools.Loan == _what) G.Player.Tools.Lend(WeaponId.None, false); }
    }
}
