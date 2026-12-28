// The bits of the game a map talks to while it's built, and the writer: everything you'd see goes to a text file for draw.py.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Boscis
{
    public class Turning : UnityEngine.MonoBehaviour { }
    public class Rolling : UnityEngine.MonoBehaviour { public float Speed, Half; }
    public class BigTurn : UnityEngine.MonoBehaviour { public UnityEngine.Vector3 Axis; public float Speed; public bool Upright; }
    public static class GorillaMover { public static UnityEngine.PhysicsMaterial Ice; }
    public static class Make
    {
        public static readonly List<KeyValuePair<Transform, string>> Models = new List<KeyValuePair<Transform, string>>();
        public static readonly Dictionary<Transform, KeyValuePair<string, Color>> Paint = new Dictionary<Transform, KeyValuePair<string, Color>>();
        static readonly Mesh Cube = Block(), Can = Tube(), Ball = Globe();
        static Mesh Block()
        {
            var m = new Mesh(); var v = m.V;
            foreach (int y in new[] { 0, 1 }) foreach (var p in new[] { new Vector2(-.5f, -.5f), new Vector2(.5f, -.5f), new Vector2(.5f, .5f), new Vector2(-.5f, .5f) }) v.Add(new Vector3(p.x, y - .5f, p.y));
            m.T.AddRange(new[] { 0, 1, 2, 0, 2, 3, 4, 7, 6, 4, 6, 5, 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0 });
            return m;
        }
        static Mesh Tube() { var m = new Mesh(); const int n = 20; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; m.V.Add(new Vector3(Mathf.Cos(a) * .5f, -1, Mathf.Sin(a) * .5f)); m.V.Add(new Vector3(Mathf.Cos(a) * .5f, 1, Mathf.Sin(a) * .5f)); } for (int i = 0; i < n; i++) { int a = i * 2, b = (i + 1) % n * 2; m.T.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b }); if (i > 0 && i < n - 1) m.T.AddRange(new[] { 0, a, b, 1, b + 1, a + 1 }); } return m; }
        static Mesh Globe() { var m = new Mesh(); const int n = 14, k = 8; for (int j = 0; j <= k; j++) for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI / k; m.V.Add(new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)) * .5f); } for (int j = 0; j < k; j++) for (int i = 0; i < n; i++) { int a = j * (n + 1) + i, b = a + n + 1; m.T.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b }); } return m; }
        static GameObject Thing(Transform p, string name, Mesh mesh, Vector3 at, Vector3 size, string mat, bool collider)
        {
            var g = new GameObject(name); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat(mat);
            if (collider) g.AddComponent<BoxCollider>();
            return g;
        }
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, string mat, float yaw = 0f, bool collider = true, float round = 0.02f) { var g = Thing(parent, name, Cube, center, size, mat, collider); g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g; }
        public static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, string mat, bool collider = false) => Thing(parent, name, type == PrimitiveType.Cylinder ? Can : type == PrimitiveType.Cube ? Cube : Ball, pos, scale, mat, collider);
        public static TextMesh Text(Transform parent, string text, Vector3 localPos, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter) { var g = new GameObject("Text"); g.transform.SetParent(parent, false); g.transform.localPosition = localPos; var t = g.AddComponent<TextMesh>(); t.text = text; t.Size = size; t.color = color; t.anchor = anchor; return t; }
        public static readonly Dictionary<Transform, string> Swap = new Dictionary<Transform, string>();
        public static GameObject Model(string resource, Transform parent, Dictionary<string, Material> overrides = null)
        {
            var g = new GameObject("model " + resource); g.transform.SetParent(parent, false); Models.Add(new KeyValuePair<Transform, string>(g.transform, resource));
            if (overrides != null) foreach (var kv in overrides) if (kv.Value.Tint) Paint[g.transform] = new KeyValuePair<string, Color>(kv.Key, kv.Value.color); else Swap[g.transform] = kv.Key + ">" + kv.Value.name;
            return g;
        }
        public static Transform Find(Transform root, string name) => root.gameObject.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.gameObject.name.Contains(name));
        public static Bounds RenderBounds(Transform root) => new Bounds(root.position, Vector3.one);
    }
    public static class NetSession { public const int MaxPlayers = 10; }
    public static class Palette
    {
        public struct Entry { public Color Color; }
        public static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry> { { "PieceDark", new Entry { Color = new Color(0.12f, 0.1f, 0.1f) } }, { "PieceLight", new Entry { Color = new Color(0.8f, 0.74f, 0.6f) } } };
        static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();
        public static Material Mat(string n) { Material m; if (!M.TryGetValue(n, out m)) M[n] = m = new Material { name = n }; return m; }
        public static Material ModelMat(string n) => Mat(n);
        public static Material Tinted(string n, Color c) => new Material { name = n, color = c, Tint = true };
    }
    public static class Layers { public const int World = 0, Actor = 1, Player = 2, MirrorOnly = 3, HudOnly = 5, Small = 6, Still = 7, StillSmall = 8; public static void SetRecursive(GameObject g, int l) { } }
    public static class Shapes
    {
        static readonly Dictionary<string, Mesh> Known = new Dictionary<string, Mesh>();
        /// <summary>The model's own shape, if tools/mapview/shells.py has written it down: furniture is in the way.</summary>
        public static Mesh Shell(string model, Transform t)
        {
            Mesh m;
            if (Known.TryGetValue(model, out m)) return m;
            var file = "tools/.out/shells/" + model + ".txt";
            if (System.IO.File.Exists(file))
            {
                m = new Mesh();
                foreach (var line in System.IO.File.ReadLines(file))
                {
                    var p = line.Split(' ');
                    if (p[0] == "v") m.V.Add(new Vector3(float.Parse(p[1]), float.Parse(p[2]), float.Parse(p[3])));
                    else if (p[0] == "t") { m.T.Add(int.Parse(p[1])); m.T.Add(int.Parse(p[2])); m.T.Add(int.Parse(p[3])); }
                }
                if (m.T.Count == 0) m = null;
            }
            return Known[model] = m;
        }
        public static void Fit(GameObject g, string m) { } }
    public class Rail : MonoBehaviour { public Vector3 A, B; }
    public class Ivory : MonoBehaviour { }
    public class MapLights : MonoBehaviour { public readonly List<Light> L = new List<Light>(); public void Add(Light l) => L.Add(l); public bool Cycle; public System.Collections.Generic.List<Stills.Lamp> Painted() => null; public void Flicker(params object[] a) { } }
    public class Mirror : MonoBehaviour { public static void Create(params object[] a) { } }
    public class Spring : MonoBehaviour { public static Spring Add(params object[] a) => null; public static Spring Create(params object[] a) => null; public float Power; }
    public static class Sfx { public const string Roar = "", CrowdHum = "", Motor = "", Crowd = "", Click = "", Bell = ""; public static AudioSource Looped(params object[] a) => new AudioSource(); public static void Play(params object[] a) { } }
    public class Nightlife : MonoBehaviour { public void Init(Vector3[] corners, System.Func<Vector2Int, Vector3> cross, int side) { } }
    public class Weather : MonoBehaviour { public enum Kind { Snow, Rain, Ash } public Kind What; public float Much; public bool Shells; public Vector3[] Fires; }
    public class TubeShow : MonoBehaviour { public TubeSpec Tube; public Vector3[] Lamps; }
    public static class Pint { public static void Put(Transform parent, Vector3 at, Boscis.Core.WeaponId what) { } }
    public static class CaptureMode { public static readonly Color[] Coats = { new Color(0.85f, 0.13f, 0.1f), new Color(0.12f, 0.32f, 0.9f) }; }
    public static class Touchy { public static void On(GameObject o, string model) { } }
    public static class HomePc
    {
        public enum Kind { Office, Black, Dirty, Gaming }
        public static void Create(Transform parent, Pose at, Kind kind)
        {
            foreach (var n in kind == Kind.Gaming ? new[] { "CurvedMonitor", "GlowKeyboard" } : new[] { kind + "Pc" }) { var g = Make.Model(n, parent); if (g == null) continue; g.transform.position = at.position; g.transform.rotation = at.rotation; }
        }
    }
    public class RgbGlow : MonoBehaviour { public static RgbGlow On(params object[] a) => null; }
    public class SwingDoor : MonoBehaviour
    {
        public static SwingDoor Add(params object[] a) => null;
        /// <summary>DOORS=open shows them open.</summary>
        public static GameObject Hang(Transform parent, string model, Vector3 hinge, float shutTo, float degrees, float wide = 1f, float high = 1f, string recolor = null, Color? color = null)
        {
            var h = new GameObject(model); h.transform.SetParent(parent, false);
            GameMap.Unseen(h);
            h.transform.localPosition = hinge; h.transform.localScale = new Vector3(wide, high, 1f);
            h.transform.localRotation = Quaternion.Euler(0, shutTo + 90f + (System.Environment.GetEnvironmentVariable("DOORS") == "open" ? degrees : 0f), 0);
            Make.Model(model, h.transform, recolor != null && color.HasValue ? new Dictionary<string, Material> { { recolor, GameMap.Shared(recolor, color.Value) } } : null);
            return h;
        }
    }
    public sealed class Walkable { public void Remove() { } }
    public static class Stills { public static float Shine = 1f; public struct Lamp { } public static void Merge(Transform geo, System.Collections.Generic.List<Lamp> lamps, bool more = false) { } }
    public sealed class Lift : MonoBehaviour
    {
        public const float Half = 1.6f, High = 2.7f;
        public static Lift Create(Transform parent, Transform geo, params KeyValuePair<string, Pose>[] floors) { foreach (var f in floors) { var g = new GameObject("Lift"); g.transform.SetParent(geo, false); g.transform.localPosition = f.Value.position; g.transform.localRotation = f.Value.rotation; Make.Box(g.transform, "Cabin", new Vector3(0, High / 2, 0), new Vector3(Half * 2, High, Half * 2), "Gunmetal"); } return new Lift(); }
    }
    public sealed class Game { public static Game Instance = null; public GameMap Map; public Core.GameMode? Playing; public World_ World = new World_(); public class World_ { public int Mode = -1, Seed = 5; } public Me Player; public void ApplyMood() { } public class Me { public Vector3 HeadPosition; } }

    public static class View
    {
        static string F(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###}", v.x, v.y, v.z);
        static string C(Color c) => string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###}", c.r, c.g, c.b);
        public static int Main(string[] a)
        {
            var type = typeof(View).Assembly.GetTypes().First(t => t.Name == a[0]);
            var g = new GameObject("Map");
            var map = (GameMap)typeof(GameObject).GetMethod("AddComponent").MakeGenericMethod(type).Invoke(g, null);
            map.Start0();
            if (a.Length > 2) return Walk.Check(map, a[0], a[2]) > 0 ? 1 : 0;
            int tris = 0, solids = 0;
            using (var w = new StreamWriter(a[1]))
            {
                w.WriteLine("mood " + map.Mood());
                foreach (var o in GameObject.All)
                {
                    if (!o.activeInHierarchy) continue;
                    var mf = o.GetComponent<MeshFilter>(); var r = o.GetComponent<Renderer>();
                    if (mf != null && r != null && r.enabled && mf.sharedMesh != null && r.sharedMaterial != null)
                    {
                        var m = mf.sharedMesh; tris += m.T.Count / 3;
                        w.WriteLine("mesh " + r.sharedMaterial.name + " " + (r.sharedMaterial.Tint ? C(r.sharedMaterial.color) : "-") + "|" + m.V.Count + " " + m.T.Count / 3 + " " + (m.C.Count == m.V.Count ? 1 : 0));
                        for (int i = 0; i < m.V.Count; i++) w.WriteLine(F(o.transform.TransformPoint(m.V[i])) + (m.C.Count == m.V.Count ? " " + m.C[i].r + " " + m.C[i].g + " " + m.C[i].b : ""));
                        for (int i = 0; i < m.T.Count; i += 3) w.WriteLine(m.T[i] + " " + m.T[i + 1] + " " + m.T[i + 2]);
                    }
                    var l = o.GetComponent<Light>(); if (l != null) w.WriteLine("light " + F(o.transform.position) + " " + C(l.color) + " " + l.range.ToString(CultureInfo.InvariantCulture) + " " + l.intensity.ToString(CultureInfo.InvariantCulture));
                    var x = o.GetComponent<TextMesh>(); if (x != null) w.WriteLine("text " + F(o.transform.position) + " " + F(o.transform.rotation * Vector3.forward) + " " + C(x.color) + " " + x.Size.ToString(CultureInfo.InvariantCulture) + " " + x.text.Replace("\n", "\\n"));
                    if (o.GetComponent<MeshCollider>() != null || o.GetComponent<BoxCollider>() != null) solids++;
                }
                foreach (var kv in Make.Models)
                {
                    KeyValuePair<string, Color> p; bool tint = Make.Paint.TryGetValue(kv.Key, out p);
                    w.WriteLine("model " + kv.Value + " " + F(kv.Key.position) + " " + F(kv.Key.rotation * Vector3.forward) + " " + F(kv.Key.rotation * Vector3.up) + " " + F(kv.Key.lossyScale) + " " + (tint ? p.Key + " " + C(p.Value) : Make.Swap.ContainsKey(kv.Key) ? Make.Swap[kv.Key] : "-"));
                }
                w.WriteLine("spawn " + F(map.Spawn.position) + " " + F(map.Spawn.rotation * Vector3.forward));
            }
            Console.WriteLine(a[0] + ": " + tris + " triangles laid, " + Make.Models.Count + " models, " + solids + " solids");
            return 0;
        }
    }
}
