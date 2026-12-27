using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Small copies of everything you can pick, with their middle at zero: for the shelves in the shop, the spinning models in the
    /// menus and the glass tubes in the secret room.
    /// </summary>
    public static class Looks
    {
        public static GameObject Of(ShopItem i, float size = 0f)
        {
            GameObject go;
            float s = 0.56f;
            switch (i.Slot)
            {
                case Slot.Hat:
                case Slot.Face: go = MonkeyAvatar.Clothing(i, null); s = 0.42f; break;
                case Slot.Jacket: go = MonkeyAvatar.Clothing(i, null); s = 0.6f; break;
                case Slot.Bundle:
                {
                    string hat = "", face = "", coat = "";
                    foreach (var x in i.Inside.Select(ShopCatalog.Get)) if (x.Slot == Slot.Hat) hat = x.Id; else if (x.Slot == Slot.Face) face = x.Id; else if (x.Slot == Slot.Jacket) coat = x.Id;
                    return Monkey(new Color(0.55f, 0.34f, 0.2f), size > 0f ? size : 0.86f, hat, face, coat);
                }
                case Slot.Gun: go = ToolBelt.BuildTool(ToolKind.Weapon, (WeaponId)i.Index, null); s = 0.74f; break;
                case Slot.Pickaxe: go = ToolBelt.BuildTool(ToolKind.Pickaxe, WeaponId.None, i); s = 0.62f; break;
                case Slot.Bag: go = Make.Model("OreBag", null); s = i.Index > 10 ? 0.5f : 0.36f; break;
                case Slot.Finisher: go = Film.Icon((Finisher)i.Index); s = 0.62f; break;
                case Slot.Monster: go = MonsterVisual.Create(null, (MonsterKind)i.Index, i.Index).gameObject; break;
                default: go = Ability((Ability)i.Index); break;
            }
            return Fit(go, size > 0f ? size : s);
        }

        public static GameObject Monster(MonsterKind k, float size) => Fit(MonsterVisual.Create(null, k, (int)k).gameObject, size);
        public static GameObject Skill(Ability a, float size) => Fit(Ability(a), size);

        /// <summary>What the spawn gun makes.</summary>
        public static GameObject Thing(SpawnItem i, float size)
        {
            if (i == SpawnItem.Monkey) return Monkey(new Color(0.6f, 0.35f, 0.18f), size);
            if (Props.IsAlive(i)) return Monster((MonsterKind)(i - SpawnItem.Brute), size);
            var go = Props.Picture(PocketKind.Prop, (ushort)i, 50f);
            return Fit(go, size);
        }

        public static GameObject Gun(WeaponId w, float size) => Fit(ToolBelt.BuildTool(ToolKind.Weapon, w, null), size);

        /// <summary>A whole monkey, arms and all.</summary>
        public static GameObject Monkey(Color fur, float size, string hat = "", string face = "", string jacket = "")
        {
            var m = MonkeyAvatar.Create(null, false, Layers.Actor);
            m.SetLook(fur, hat, face, false, jacket);
            Stand(m, Vector3.zero, Quaternion.identity);
            m.enabled = false;
            return Fit(m.gameObject, size);
        }

        /// <summary>Stand there with your knuckles on the ground.</summary>
        public static void Stand(MonkeyAvatar m, Vector3 feet, Quaternion turn)
        {
            Vector3 h = feet + Vector3.up * MonkeyAvatar.BodyLength;
            m.Pose(h, turn, h + turn * new Vector3(-0.28f, -0.5f, 0.12f), turn * Quaternion.Euler(20f, 0, 0), h + turn * new Vector3(0.28f, -0.5f, 0.12f), turn * Quaternion.Euler(20f, 0, 0), Curl.Fist, Curl.Fist);
        }

        /// <summary>This big at its biggest, middle at zero, and nothing on it that belongs in the real world.</summary>
        public static GameObject Fit(GameObject go, float size)
        {
            if (go == null) return null;
            var holder = new GameObject("Look");
            go.transform.SetParent(holder.transform, false);
            Tame(go);
            var look = go.GetComponent<MonsterVisual>();
            if (look != null) look.Animate(0f, false);
            var b = Make.RenderBounds(go.transform);
            float k = size / Mathf.Max(0.01f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            go.transform.localScale *= k;
            go.transform.localPosition = (go.transform.position - b.center) * k;
            return holder;
        }

        public static void Tame(GameObject go)
        {
            foreach (var s in go.GetComponentsInChildren<BlobShadow>(true)) UnityEngine.Object.DestroyImmediate(s.gameObject);
            foreach (var t in go.GetComponentsInChildren<TextMesh>(true)) UnityEngine.Object.DestroyImmediate(t.gameObject);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            foreach (var f in go.GetComponentsInChildren<FogBody>(true)) f.Tame = true;
            foreach (var w in go.GetComponentsInChildren<WyrmBody>(true)) w.Tame = true;
        }

        static MaterialPropertyBlock _lit;
        /// <summary>Menus are for reading, also in the dark: they shine a little by themselves.</summary>
        public static void Lit(GameObject go, float much = 0.45f)
        {
            if (_lit == null) _lit = new MaterialPropertyBlock();
            _lit.Clear();
            _lit.SetFloat("_Emission", much);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                if (r.GetComponent<TextMesh>() == null && !Holo.Is(r.sharedMaterial)) r.SetPropertyBlock(_lit);
        }

        static GameObject Ball(Transform p, Vector3 at, Vector3 size, string mat) => Make.Shape(PrimitiveType.Sphere, p, "Ball", at, size, mat);
        static GameObject Rod(Transform p, Vector3 at, Vector3 size, string mat, Quaternion turn)
        {
            var r = Make.Shape(PrimitiveType.Cylinder, p, "Rod", at, size, mat);
            r.transform.localRotation = turn;
            return r;
        }

        /// <summary>Something that says what an ability does.</summary>
        static GameObject Ability(Ability a)
        {
            if (a == Core.Ability.BananaGun) return ToolBelt.BuildTool(ToolKind.Weapon, WeaponId.BananaGun, null);
            var go = new GameObject("Ability");
            var t = go.transform;
            Quaternion flat = Quaternion.Euler(0, 0, 90f);
            switch (a)
            {
                case Core.Ability.Parry:
                    Ball(t, Vector3.zero, new Vector3(0.5f, 0.6f, 0.1f), "NeonBlue");
                    Ball(t, Vector3.forward * 0.03f, new Vector3(0.36f, 0.45f, 0.1f), "Hull");
                    Make.Box(t, "Bar", Vector3.forward * 0.07f, new Vector3(0.06f, 0.36f, 0.05f), "NeonBlue", 0f, false);
                    Make.Box(t, "Bar2", Vector3.forward * 0.07f, new Vector3(0.26f, 0.06f, 0.05f), "NeonBlue", 0f, false);
                    break;
                case Core.Ability.SuperSpeed:
                    for (int i = 0; i < 3; i++)
                        foreach (int s in new[] { -1, 1 })
                            Make.Box(t, "Arrow", new Vector3(i * 0.18f, s * 0.1f, 0), new Vector3(0.28f, 0.08f, 0.06f), "NeonGreen", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, -s * 45f);
                    break;
                case Core.Ability.SuperStrength:
                    Make.Box(t, "Bar", Vector3.zero, new Vector3(0.7f, 0.05f, 0.05f), "Metal", 0f, false);
                    foreach (int s in new[] { -1, 1 })
                        for (int i = 0; i < 2; i++) Rod(t, new Vector3(s * (0.22f + i * 0.08f), 0, 0), new Vector3(0.44f - i * 0.12f, 0.03f, 0.44f - i * 0.12f), i == 0 ? "Red" : "HullDark", flat);
                    break;
                case Core.Ability.Jet:
                    // The thruster, burning.
                    Rod(t, new Vector3(0, 0.14f, 0), new Vector3(0.24f, 0.16f, 0.24f), "Hull", Quaternion.identity);
                    Rod(t, new Vector3(0, -0.03f, 0), new Vector3(0.32f, 0.03f, 0.32f), "HullDark", Quaternion.identity);
                    Rod(t, new Vector3(0, 0.31f, 0), new Vector3(0.27f, 0.02f, 0.27f), "Red", Quaternion.identity);
                    for (int i = 0; i < 4; i++) Make.Box(t, "Fin", Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, 0.1f, 0.17f), new Vector3(0.025f, 0.2f, 0.14f), "Red", i * 90f, false);
                    Ball(t, new Vector3(0, -0.17f, 0), new Vector3(0.25f, 0.4f, 0.25f), "Flame");
                    Ball(t, new Vector3(0, -0.13f, 0), new Vector3(0.15f, 0.27f, 0.15f), "FlameCore");
                    break;
                case Core.Ability.Ghost:
                    Ball(t, new Vector3(0, 0.1f, 0), new Vector3(0.42f, 0.44f, 0.4f), "Ghost");
                    Rod(t, new Vector3(0, -0.08f, 0), new Vector3(0.42f, 0.16f, 0.4f), "Ghost", Quaternion.identity);
                    for (int i = 0; i < 5; i++) Ball(t, Quaternion.Euler(0, i * 72f, 0) * new Vector3(0, -0.24f, 0.14f), Vector3.one * 0.14f, "Ghost");
                    foreach (int s in new[] { -1, 1 }) Ball(t, new Vector3(s * 0.08f, 0.13f, 0.18f), new Vector3(0.07f, 0.11f, 0.05f), "Black");
                    break;
                case Core.Ability.Grapple:
                    Rod(t, new Vector3(-0.05f, 0, 0), new Vector3(0.05f, 0.3f, 0.05f), "Rope", Quaternion.Euler(0, 0, 60f));
                    for (int i = 0; i < 3; i++)
                    {
                        var claw = Quaternion.Euler(0, 0, 60f) * Quaternion.Euler(0, i * 120f, 0);
                        Rod(t, new Vector3(-0.31f, 0.15f, 0) + claw * new Vector3(0.07f, -0.02f, 0), new Vector3(0.035f, 0.1f, 0.035f), "Metal", claw * Quaternion.Euler(0, 0, 50f));
                    }
                    Ball(t, new Vector3(-0.31f, 0.15f, 0), Vector3.one * 0.1f, "HullDark");
                    break;
                case Core.Ability.Teleport:
                    for (int i = 0; i < 4; i++) Rod(t, new Vector3(0, -0.28f + i * 0.17f, 0), new Vector3(0.5f - i * 0.07f, 0.012f, 0.5f - i * 0.07f), i % 2 == 0 ? "NeonPurple" : "NeonPink", Quaternion.identity);
                    break;
                case Core.Ability.SlowTime:
                    Rod(t, Vector3.zero, new Vector3(0.6f, 0.03f, 0.6f), "Metal", Quaternion.Euler(90f, 0, 0));
                    Rod(t, Vector3.forward * 0.012f, new Vector3(0.53f, 0.03f, 0.53f), "White", Quaternion.Euler(90f, 0, 0));
                    for (int i = 0; i < 12; i++) Make.Box(t, "Hour", Quaternion.Euler(0, 0, i * 30f) * new Vector3(0, 0.22f, 0.045f), new Vector3(0.016f, i % 3 == 0 ? 0.06f : 0.03f, 0.01f), "Black", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, i * 30f);
                    Make.Box(t, "Hand", new Vector3(0, 0.07f, 0.05f), new Vector3(0.025f, 0.15f, 0.01f), "Black", 0f, false);
                    Make.Box(t, "Hand2", new Vector3(0.09f, 0, 0.05f), new Vector3(0.18f, 0.018f, 0.01f), "Red", 0f, false);
                    break;
                case Core.Ability.Clone:
                    for (int i = 0; i < 2; i++) { var m = Monkey(new Color(0.72f, 0.45f, 0.26f), 0.52f); m.transform.SetParent(t, false); m.transform.localPosition = new Vector3(i == 0 ? -0.17f : 0.17f, 0, i * -0.1f); }
                    break;
                case Core.Ability.ForceGrab:
                    var palm = Make.Model("Hand", t);
                    if (palm != null) { var pb = Make.RenderBounds(palm.transform); palm.transform.localScale *= 0.36f / Mathf.Max(0.01f, pb.size.magnitude); palm.transform.localPosition = new Vector3(0, -0.18f, 0); palm.transform.localRotation = Quaternion.Euler(-70f, 0, 0) * palm.transform.localRotation; }
                    for (int i = 0; i < 3; i++) Rod(t, new Vector3(0, 0.02f + i * 0.09f, 0), new Vector3(0.16f + i * 0.1f, 0.006f, 0.16f + i * 0.1f), "NeonPurple", Quaternion.identity);
                    Make.Box(t, "Thing", new Vector3(0, 0.3f, 0), Vector3.one * 0.13f, "Crate", 30f, false);
                    break;
                case Core.Ability.Giant: case Core.Ability.Tiny:
                {
                    bool big = a == Core.Ability.Giant;
                    var one = Monkey(new Color(0.72f, 0.45f, 0.26f), big ? 0.72f : 0.2f);
                    one.transform.SetParent(t, false);
                    one.transform.localPosition = new Vector3(big ? 0.08f : 0f, big ? 0 : -0.24f, 0);
                    Make.Box(t, "Floor", new Vector3(0, -0.37f, 0), new Vector3(0.7f, 0.02f, 0.4f), "NeonGreen", 0f, false);
                    if (big) for (int i = 0; i < 3; i++) Make.Box(t, "House", new Vector3(-0.28f + i * 0.09f, -0.31f + i % 2 * 0.02f, 0.13f), new Vector3(0.07f, 0.1f + i % 2 * 0.04f, 0.07f), i == 1 ? "Brick" : "White", 0f, false);
                    else Make.Model("Banana", t);
                    break;
                }
                case Core.Ability.Wings:
                    foreach (int s in new[] { -1, 1 })
                    {
                        var side = new GameObject("Side").transform;
                        side.SetParent(t, false);
                        side.localPosition = new Vector3(s * 0.03f, -0.05f, 0);
                        side.localScale = new Vector3(s * 0.55f, 0.55f, 0.55f);
                        side.localRotation = Quaternion.Euler(0, 0, s * 18f);
                        Make.Model("Wing", side);
                    }
                    break;
                case Core.Ability.Bubble:
                    Ball(t, Vector3.zero, Vector3.one * 0.72f, "ClearIce");
                    var inside = Monkey(new Color(0.72f, 0.45f, 0.26f), 0.46f);
                    inside.transform.SetParent(t, false);
                    break;
                case Core.Ability.Lightning:
                    Make.Box(t, "Bolt", new Vector3(0.05f, 0.2f, 0), new Vector3(0.13f, 0.34f, 0.06f), "Yellow", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, -24f);
                    Make.Box(t, "Bolt2", new Vector3(0, 0.03f, 0), new Vector3(0.28f, 0.09f, 0.06f), "Yellow", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, 12f);
                    Make.Box(t, "Bolt3", new Vector3(-0.03f, -0.17f, 0), new Vector3(0.09f, 0.36f, 0.06f), "Yellow", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, -24f);
                    break;
                case Core.Ability.IceFloor:
                    Rod(t, new Vector3(0, -0.2f, 0), new Vector3(0.72f, 0.03f, 0.72f), "ClearIce", Quaternion.identity);
                    for (int i = 0; i < 6; i++) Make.Box(t, "Flake", new Vector3(0, 0.1f, 0), new Vector3(0.022f, 0.4f, 0.022f), "White", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, i * 60f);
                    break;
                case Core.Ability.Magnet:
                    for (int i = 0; i < 9; i++) Ball(t, Quaternion.Euler(0, 0, i * 22.5f) * new Vector3(0.2f, 0, 0) + Vector3.up * -0.02f, new Vector3(0.13f, 0.13f, 0.1f), "Red");
                    foreach (int s in new[] { -1, 1 }) { Rod(t, new Vector3(s * 0.2f, -0.12f, 0), new Vector3(0.13f, 0.1f, 0.1f), "Red", Quaternion.identity); Rod(t, new Vector3(s * 0.2f, -0.25f, 0), new Vector3(0.13f, 0.045f, 0.1f), "Metal", Quaternion.identity); }
                    break;
                case Core.Ability.Getaway: Make.Model(Save.Data.RideScooter ? "Escooter" : "Ebike", t); break;
                case Core.Ability.Shockwave:
                    for (int i = 0; i < 3; i++) Rod(t, new Vector3(0, -0.2f + i * 0.012f, 0), new Vector3(0.7f - i * 0.2f, 0.008f, 0.7f - i * 0.2f), i == 1 ? "Orange" : "Yellow", Quaternion.identity);
                    var fist = Make.Model("Hand", t);
                    if (fist != null)
                    {
                        var b = Make.RenderBounds(fist.transform);
                        fist.transform.localScale *= 0.34f / Mathf.Max(0.01f, b.size.magnitude);
                        fist.transform.localRotation = Quaternion.Euler(90f, 0, 0) * fist.transform.localRotation;
                        fist.transform.localPosition = new Vector3(0, 0.08f, 0);
                    }
                    for (int i = 0; i < 6; i++) Make.Box(t, "Rubble", Quaternion.Euler(0, i * 60f + 20f, 0) * new Vector3(0, -0.12f + i % 2 * 0.06f, 0.27f), Vector3.one * (0.05f + i % 3 * 0.015f), "Rock", i * 31f, false);
                    break;
                default:
                    var suit = Suit(t);
                    suit.localPosition = Vector3.zero;
                    break;
            }
            return go;
        }

        /// <summary>The empty suit, standing up.</summary>
        public static Transform Suit(Transform parent)
        {
            var holder = new GameObject("Suit").transform;
            holder.SetParent(parent, false);
            var body = Make.Model("IronSuit", holder);
            if (body == null) return holder;
            foreach (int s in new[] { -1, 1 })
            {
                // The arms hang beside it.
                Rod(holder, new Vector3(s * 0.2f, -0.3f, 0), new Vector3(0.085f, 0.11f, 0.085f), "SuitRed", Quaternion.Euler(0, 0, s * 12f));
                Rod(holder, new Vector3(s * 0.235f, -0.5f, 0.02f), new Vector3(0.095f, 0.1f, 0.095f), "SuitGold", Quaternion.Euler(-8f, 0, s * 6f));
                Ball(holder, new Vector3(s * 0.245f, -0.62f, 0.035f), new Vector3(0.1f, 0.09f, 0.1f), "SuitRed");
                Ball(holder, new Vector3(s * 0.235f, -0.63f, 0.075f), new Vector3(0.05f, 0.05f, 0.03f), "Reactor");
            }
            return holder;
        }
    }

    /// <summary>
    /// The bit that opens beside a menu when you press something: a slowly spinning model of it, what it does, and SELECT.
    /// </summary>
    public class SidePanel : MonoBehaviour
    {
        Transform _model;
        MonsterVisual _alive;
        float _t;
        public string Shows { get; private set; }

        /// <summary>Opens it on the right of <paramref name="menu"/>, or changes what it shows.</summary>
        public static SidePanel Open(WorldBoard menu, SidePanel old, string title, string text, GameObject look, string button, string style, Action press)
        {
            const float wide = 1.75f;
            bool again = old != null;
            if (again) Destroy(old.gameObject);
            var m = menu.transform;
            var b = WorldBoard.Create(new Pose(m.TransformPoint(new Vector3(-(menu.Size.x + wide) * 0.5f - 0.03f, 0, 0.1f)), m.rotation * Quaternion.Euler(0, 13f, 0)), new Vector2(wide, menu.Size.y), "", false, m);
            var p = b.gameObject.AddComponent<SidePanel>();
            if (again) b.Light.Now();
            p.Shows = title;
            b.ContentLabel(title, new Vector2(0, menu.Size.y * 0.5f - 0.2f), 0.115f, new Color(1f, 0.85f, 0.3f));
            b.ContentLabel(Wrap(text, 30), new Vector2(0, -menu.Size.y * 0.5f + 0.68f), 0.062f, new Color(0.88f, 0.93f, 1f));
            if (button != null) b.AddButton(button, new Vector2(0, -menu.Size.y * 0.5f + 0.24f), new Vector2(wide - 0.3f, 0.3f), press).SetStyle(style);
            // It turns on rings of light.
            for (int i = 0; i < 3; i++) Make.Shape(PrimitiveType.Cylinder, b.Body, "Ring", new Vector3(0, -menu.Size.y * 0.5f + 0.95f + i * 0.02f, 0.42f), new Vector3(0.86f - i * 0.2f, 0.004f, 0.86f - i * 0.2f), "Glow");
            if (look != null)
            {
                p._model = new GameObject("Spin").transform;
                p._model.SetParent(b.Body, false);
                p._model.localPosition = new Vector3(0, 0.27f, 0.42f);
                look.transform.SetParent(p._model, false);
                p._alive = look.GetComponentInChildren<MonsterVisual>();
                p._model.localRotation = Quaternion.Euler(0, 25f, 0);
            }
            Layers.SetRecursive(b.gameObject, Layers.Actor);
            Holo.Ghost(b.gameObject);
            Looks.Lit(b.gameObject);
            p.Update();
            return p;
        }

        public static string Wrap(string text, int most)
        {
            var b = new System.Text.StringBuilder();
            int line = 0;
            foreach (var w in (text ?? "").Replace("\n", " \n ").Split(' '))
            {
                if (w == "\n") { b.Append('\n'); line = 0; continue; }
                if (w.Length == 0) continue;
                if (line > 0 && line + 1 + w.Length > most) { b.Append('\n'); line = 0; }
                else if (line > 0) { b.Append(' '); line++; }
                b.Append(w);
                line += w.Length;
            }
            return b.ToString();
        }

        void Update()
        {
            _t += Time.deltaTime;
            // The model is drawn from the feet up.
            if (_model != null) { float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / 0.35f)); _model.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, k), Mathf.Lerp(0.05f, 1f, k), Mathf.Lerp(0.55f, 1f, k)); }
            if (_model != null) _model.Rotate(0, 48f * Time.deltaTime, 0, Space.Self);
            if (_alive != null) _alive.Animate(0f, false);
        }
    }
}
