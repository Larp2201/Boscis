using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A loose piece of a monster: the very limb it had, with a torn end, solid in its own shape. Arms and legs start at the tear and point up
    /// (that end goes in your hand), everything else stands the way it stood on the monster.
    /// </summary>
    public static class MonsterPiece
    {
        /// <summary>You hold it by the torn end, like a club.</summary>
        public static bool Long(ushort variant) { var l = Limbs.PieceLimb(variant); return l != Limb.Head && l != Limb.Body && Limbs.PieceKind(variant) != MonsterKind.Statue; }

        /// <summary>Far too big for a hand: when it comes off, it stays where it was.</summary>
        public static bool Big(MonsterKind kind, Limb l) => kind == MonsterKind.Statue || (kind == MonsterKind.OreGolem || kind == MonsterKind.Cinder || kind == MonsterKind.Warden) && l == Limb.Body;

        /// <summary>Small enough for a slot: a heart, a bug, half a rabbit.</summary>
        public static bool Pocket(ushort variant)
        {
            var k = Limbs.PieceKind(variant);
            return k == MonsterKind.Swarm || k == MonsterKind.BunBun || Limbs.PieceLimb(variant) == Limb.Body && !Limbs.Stony(k);
        }

        public static string Label(ushort variant)
        {
            var k = Limbs.PieceKind(variant);
            var l = Limbs.PieceLimb(variant);
            if (k == MonsterKind.Swarm) return "Dead bug";
            if (l == Limb.Body && !Limbs.Stony(k) && k != MonsterKind.BunBun) return "Heart";
            return Monsters.Get(k).Name + (l == Limb.Head ? " head" : l == Limb.Body ? " chunk" : l == Limb.ArmL || l == Limb.ArmR ? " arm" : " leg");
        }

        /// <summary>From the monster standing still to the piece.</summary>
        static void Turned(MonsterKind kind, Limb limb, out Vector3 middle, out Quaternion turn)
        {
            var c = Anatomy.Of(kind, limb);
            turn = Quaternion.identity;
            middle = Vector3.up;
            if (kind == MonsterKind.Statue) middle = new Vector3(0, limb == Limb.Head ? 2.02f : limb == Limb.LegL ? 0.5f : 1.42f, 0);
            else if (kind == MonsterKind.BunBun) middle = new Vector3(0, limb == Limb.Head ? 0.36f : 0.12f, 0);
            else if (c == null) middle = new Vector3(0, 1.4f, 0);
            else if (limb == Limb.Head) middle = Vector3.Lerp(c.PieceAt, c.Tip, 0.4f);
            else { middle = c.PieceAt; turn = Quaternion.FromToRotation(c.Tip - c.PieceAt, Vector3.up); }
        }

        /// <summary>Where the piece has to be to take the place of the limb that's still on it. Off it: how that limb is turned and where its tear is.</summary>
        public static void Place(MonsterKind kind, Limb limb, MonsterVisual on, out Vector3 at, out Quaternion rot)
        {
            Vector3 way, middle;
            Quaternion turn, q;
            on.Where(limb, out at, out way, out turn);
            Turned(kind, limb, out middle, out q);
            var c = Anatomy.Of(kind, limb);
            rot = turn * Quaternion.Inverse(q);
            at += turn * (middle - (c != null ? c.PieceAt : middle));
        }

        public static GameObject Build(ushort variant, out float mass)
        {
            var kind = Limbs.PieceKind(variant);
            var limb = Limbs.PieceLimb(variant);
            var go = new GameObject("RippedPart");
            var inside = Anatomy.Of(kind);
            mass = 3f;
            if (kind == MonsterKind.Swarm)
            {
                var bug = Make.Model("SwarmBug", go.transform);
                if (bug != null) bug.transform.localRotation = Quaternion.Euler(0, 0, 160f);
                Shapes.Fit(go, "SwarmBug");
                mass = 0.2f;
                return go;
            }
            if (limb == Limb.Body && !Limbs.Stony(kind) && kind != MonsterKind.BunBun)
            {
                // Its heart, bigger than yours.
                if (inside == Inside.Stuffing) Make.Shape(PrimitiveType.Sphere, go.transform, "Stuffing", Vector3.zero, new Vector3(0.16f, 0.14f, 0.15f), "White");
                else
                {
                    Gore.Bit(go.transform, "Heart", Vector3.zero, Quaternion.identity, 1.35f, inside);
                    var wet = new GameObject("Wet").transform;
                    wet.SetParent(go.transform, false);
                    wet.gameObject.AddComponent<Dripper>();
                    go.AddComponent<Beating>();
                }
                go.AddComponent<SphereCollider>().radius = 0.075f;
                mass = 0.5f;
                return go;
            }

            var model = Make.Model(kind.ToString(), go.transform);
            if (model == null) return go;
            Vector3 middle;
            Quaternion q;
            Turned(kind, limb, out middle, out q);
            var root = model.transform;
            root.localRotation = q;
            root.localPosition = -(q * middle);
            var cut = Anatomy.Of(kind, limb);
            var skin = Anatomy.Skin(kind);
            bool lump = kind == MonsterKind.Statue || kind == MonsterKind.BunBun;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (lump) { if (!Slab(kind, limb, f, root)) Object.DestroyImmediate(f.gameObject); continue; }
                if (Limbs.Of(kind, f.name) != limb) { Object.DestroyImmediate(f.gameObject); continue; }
                if (cut != null && System.Array.IndexOf(cut.Through, f.name) >= 0)
                    f.sharedMesh = Slicer.Cut(f.sharedMesh, Slicer.KeyOf(f.sharedMesh) + "|piece", root.worldToLocalMatrix * f.transform.localToWorldMatrix, cut.PieceAt, cut.PieceOut);
            }
            if (lump)
            {
                foreach (var l in Limbs.Has(kind).Count > 0 ? Limbs.Has(kind) : new[] { Limb.Head })
                {
                    // Every plane this slice ends at.
                    var c = Anatomy.Of(kind, l);
                    if (c == null || limb != l && limb != Limb.Body) continue;
                    Gore.Torn(root, "Stump", c.At, Anatomy.Facing(limb == l ? -c.Out : c.Out), c.Wide, inside, skin);
                }
            }
            else if (cut != null)
            {
                Vector3 back = -cut.PieceOut;
                Gore.Torn(root, "Stump", cut.PieceAt, Anatomy.Facing(back), cut.PieceWide, inside, skin);
                if (inside == Inside.Flesh)
                {
                    var wet = new GameObject("Wet").transform;
                    wet.SetParent(root, false);
                    wet.localPosition = cut.PieceAt;
                    wet.localRotation = Anatomy.Facing(back);
                    Gore.Nerves(wet, (cut.PieceWide.x + cut.PieceWide.y) * 0.5f, (int)limb + 1);
                    wet.gameObject.AddComponent<Dripper>();
                }
            }
            var solid = new GameObject("Solid");
            solid.transform.SetParent(root, false);
            if (!Shapes.Fit(solid, kind + "|" + limb)) solid.AddComponent<SphereCollider>().radius = 0.2f;
            mass = kind == MonsterKind.OreGolem || kind == MonsterKind.Statue || kind == MonsterKind.Cinder || kind == MonsterKind.Warden ? (limb == Limb.Body ? 40f : 14f) : kind == MonsterKind.Brute ? 6f : kind == MonsterKind.BunBun ? 0.5f : 3f;
            return go;
        }

        /// <summary>The Statue and Bun-Bun are one lump each: a piece of those is everything between two heights.</summary>
        static bool Slab(MonsterKind kind, Limb limb, MeshFilter f, Transform root)
        {
            var neck = Anatomy.Of(kind, Limb.Head).At;
            bool statue = kind == MonsterKind.Statue;
            string n = f.name;
            if (statue ? n.StartsWith("Black_") : n.StartsWith("Eye_") || n.StartsWith("Pink_") || n == "White_Glint") return limb == Limb.Head;
            if (n == "Statue_Base") return limb == Limb.LegL;
            if (n == "Red_Seam" || n == "White_Tail") return limb == Limb.Body;
            var to = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
            string key = Slicer.KeyOf(f.sharedMesh) + "|";
            if (limb == Limb.Head) { f.sharedMesh = Slicer.Cut(f.sharedMesh, key + "head", to, neck, Vector3.up); return true; }
            var hips = statue ? Anatomy.Of(kind, Limb.LegL).At : Vector3.zero;
            if (limb == Limb.LegL) { f.sharedMesh = Slicer.Cut(f.sharedMesh, key + "legs", to, hips, Vector3.down); return true; }
            var m = Slicer.Cut(f.sharedMesh, key + "below", to, neck, Vector3.down);
            f.sharedMesh = statue ? Slicer.Cut(m, key + "middle", to, hips, Vector3.up) : m;
            return true;
        }
    }

    /// <summary>A heart that hasn't noticed yet. It gets slower and slower.</summary>
    public class Beating : MonoBehaviour
    {
        Transform _heart;
        float _t, _age;
        void Start() => _heart = transform.Find("Heart");
        void Update()
        {
            if (_heart == null || _age > 40f) { Destroy(this); return; }
            _age += Time.deltaTime;
            float before = _t;
            _t += Time.deltaTime * Mathf.Lerp(1.7f, 0.35f, _age / 40f);
            float k = _t % 1f, beat = Mathf.Exp(-k * 9f) + 0.6f * Mathf.Exp(-Mathf.Abs(k - 0.22f) * 16f);
            _heart.localScale = Vector3.one * (1.35f + beat * 0.13f * Mathf.Lerp(1f, 0.4f, _age / 40f));
            if (Mathf.Floor(_t) != Mathf.Floor(before)) Sfx.Play(Sfx.Heart, transform.position, 0.35f);
        }
    }
}
