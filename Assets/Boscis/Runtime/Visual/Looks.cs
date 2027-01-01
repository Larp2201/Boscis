using System.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Small copies of everything you can pick, with their middle at zero: for the locker and the spinning models in the menus.
    /// </summary>
    public static class Looks
    {
        public static GameObject Of(ShopItem i, float size)
        {
            if (i.Slot == Slot.Monster) return Monster((MonsterKind)i.Index, size);
            var go = new GameObject("Gear");
            Make.Model(i.Id == "Fins1" ? "Hand" : i.Id, go.transform);
            return Fit(go, size);
        }

        public static GameObject Monster(MonsterKind k, float size) => Fit(MonsterVisual.Create(null, k, (int)k).gameObject, size);
        public static GameObject Gun(WeaponId w, float size) => Fit(ToolBelt.BuildTool(w), size);

        /// <summary>A whole monkey, arms and all.</summary>
        public static GameObject Monkey(Color fur, float size)
        {
            var m = MonkeyAvatar.Create(null, false, Layers.Actor);
            m.SetLook(fur);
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
