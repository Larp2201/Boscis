// Just enough of Unity to run the code that builds a map, without Unity: positions, turns, meshes and a tree of objects.
// Everything that does nothing for the look is an empty shell. See view.sh.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public struct Vector2
    { public static Vector2 ClampMagnitude(Vector2 v, float m) => v;
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1);
        public float magnitude => (float)Math.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m < 1e-6f ? zero : this / m; } }
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float f) => new Vector2(a.x * f, a.y * f);
        public static Vector2 operator *(float f, Vector2 a) => a * f;
        public static Vector2 operator /(Vector2 a, float f) => new Vector2(a.x / f, a.y / f);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 && (Vector2)o == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y; public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
    }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y); }
    public struct Vector4 { public static Vector4 zero => new Vector4(); public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0f) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0); public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1);
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m < 1e-6f ? zero : this / m; } }
        public void Normalize() { this = normalized; }
        public static Vector3 Normalize(Vector3 v) => v.normalized;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f);
        public static Vector3 operator *(float f, Vector3 a) => a * f;
        public static Vector3 operator /(Vector3 a, float f) => new Vector3(a.x / f, a.y / f, a.z / f);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 && (Vector3)o == this; public override int GetHashCode() => x.GetHashCode() ^ (y.GetHashCode() << 2) ^ (z.GetHashCode() >> 2);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        public static float Angle(Vector3 a, Vector3 b) => (float)Math.Acos(Mathf.Clamp(Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
        public static float SignedAngle(Vector3 a, Vector3 b, Vector3 axis) => Angle(a, b) * Math.Sign(Dot(axis, Cross(a, b)));
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - n * (Dot(v, n) / n.sqrMagnitude);
        public static Vector3 ClampMagnitude(Vector3 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { var v = b - a; return v.magnitude <= d ? b : a + v.normalized * d; }
        public override string ToString() => "(" + x + ", " + y + ", " + z + ")";
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float deg, Vector3 a) { a = a.normalized; double h = deg * Math.PI / 360.0; float s = (float)Math.Sin(h); return new Quaternion(a.x * s, a.y * s, a.z * s, (float)Math.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 v) => Euler(v.x, v.y, v.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); return u * (2f * Vector3.Dot(u, v)) + v * (q.w * q.w - u.sqrMagnitude) + Vector3.Cross(u, v) * (2f * q.w); }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized; if (f.sqrMagnitude < 0.5f) return identity;
            var r = Vector3.Cross(up, f); if (r.sqrMagnitude < 1e-8f) r = Vector3.Cross(Math.Abs(f.y) > 0.9f ? Vector3.back * Math.Sign(f.y) : Vector3.up, f); r = r.normalized; var u = Vector3.Cross(f, r);
            float t = r.x + u.y + f.z;
            if (t > 0) { float s = (float)Math.Sqrt(t + 1) * 2; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4); }
            if (r.x > u.y && r.x > f.z) { float s = (float)Math.Sqrt(1 + r.x - u.y - f.z) * 2; return new Quaternion(s / 4, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            if (u.y > f.z) { float s = (float)Math.Sqrt(1 + u.y - r.x - f.z) * 2; return new Quaternion((u.x + r.y) / s, s / 4, (f.y + u.z) / s, (f.x - r.z) / s); }
            { float s = (float)Math.Sqrt(1 + f.z - r.x - u.y) * 2; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, s / 4, (r.y - u.x) / s); }
        }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b) { a = a.normalized; b = b.normalized; var c = Vector3.Cross(a, b); if (c.sqrMagnitude < 1e-10f) return Vector3.Dot(a, b) > 0 ? identity : AngleAxis(180f, Math.Abs(a.x) < 0.9f ? Vector3.Cross(a, Vector3.right) : Vector3.Cross(a, Vector3.up)); return AngleAxis(Vector3.Angle(a, b), c); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; float k = d < 0 ? -t : t; var q = new Quaternion(a.x * (1 - t) + b.x * k, a.y * (1 - t) + b.y * k, a.z * (1 - t) + b.z * k, a.w * (1 - t) + b.w * k); float m = (float)Math.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m); }
        public Vector3 eulerAngles { get { var f = this * Vector3.forward; var u = this * Vector3.up; float p = (float)Math.Asin(Mathf.Clamp(-f.y, -1f, 1f)), yy = (float)Math.Atan2(f.x, f.z); var q = Inverse(Euler(p * Mathf.Rad2Deg, yy * Mathf.Rad2Deg, 0)) * this; var r = q * Vector3.right; float zz = (float)Math.Atan2(r.y, r.x); return new Vector3(Mathf.Repeat(p * Mathf.Rad2Deg, 360f), Mathf.Repeat(yy * Mathf.Rad2Deg, 360f), Mathf.Repeat(zz * Mathf.Rad2Deg, 360f)); } }
    }
    public struct Pose { public Vector3 position; public Quaternion rotation; public Pose(Vector3 p, Quaternion r) { position = p; rotation = r; } public Vector3 forward => rotation * Vector3.forward; }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color red => new Color(1, 0, 0); public static Color green => new Color(0, 1, 0); public static Color blue => new Color(0, 0, 1); public static Color yellow => new Color(1, 0.92f, 0.016f); public static Color gray => new Color(.5f, .5f, .5f); public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f); public static Color operator *(Color c, Color f) => new Color(c.r * f.r, c.g * f.g, c.b * f.b, c.a * f.a);
        public static Color HSVToRGB(float h, float s, float v) { float i = (float)Math.Floor(h * 6), f = h * 6 - i, p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s); switch ((int)i % 6) { case 0: return new Color(v, t, p); case 1: return new Color(q, v, p); case 2: return new Color(p, v, t); case 3: return new Color(p, q, v); case 4: return new Color(t, p, v); default: return new Color(v, p, q); } }
        public float grayscale => 0.299f * r + 0.587f * g + 0.114f * b;
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "RGBA({0:F3}, {1:F3}, {2:F3}, {3:F3})", r, g, b, a);
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color32(Color c) => new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(c.a) * 255)); public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
    public static class ColorUtility { public static bool TryParseHtmlString(string s, out Color c) { s = s.TrimStart('#'); c = new Color(Convert.ToInt32(s.Substring(0, 2), 16) / 255f, Convert.ToInt32(s.Substring(2, 2), 16) / 255f, Convert.ToInt32(s.Substring(4, 2), 16) / 255f); return true; } }
    public static class Mathf
    {
        public const float PI = 3.14159274f, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = 1e-7f, Infinity = float.PositiveInfinity;
        public static float Sin(float a) => (float)Math.Sin(a); public static float Cos(float a) => (float)Math.Cos(a); public static float Tan(float a) => (float)Math.Tan(a); public static float Asin(float a) => (float)Math.Asin(a); public static float Acos(float a) => (float)Math.Acos(a); public static float Atan(float a) => (float)Math.Atan(a); public static float Atan2(float a, float b) => (float)Math.Atan2(a, b);
        public static float Sqrt(float a) => (float)Math.Sqrt(a); public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Exp(float a) => (float)Math.Exp(a); public static float Log(float a) => (float)Math.Log(a); public static float Abs(float a) => Math.Abs(a); public static int Abs(int a) => Math.Abs(a); public static float Sign(float a) => a >= 0 ? 1 : -1;
        public static float Min(float a, float b) => Math.Min(a, b); public static float Max(float a, float b) => Math.Max(a, b); public static int Min(int a, int b) => Math.Min(a, b); public static int Max(int a, int b) => Math.Max(a, b); public static float Min(params float[] a) => a.Min(); public static float Max(params float[] a) => a.Max();
        public static float Clamp(float a, float l, float h) => a < l ? l : a > h ? h : a; public static int Clamp(int a, int l, int h) => a < l ? l : a > h ? h : a; public static float Clamp01(float a) => Clamp(a, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t; public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a)); public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t); public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float Repeat(float t, float l) => Clamp(t - (float)Math.Floor(t / l) * l, 0, l); public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Math.Abs(t - l); } public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
        public static float Floor(float a) => (float)Math.Floor(a); public static float Ceil(float a) => (float)Math.Ceiling(a); public static float Round(float a) => (float)Math.Round(a); public static int FloorToInt(float a) => (int)Math.Floor(a); public static int CeilToInt(float a) => (int)Math.Ceiling(a); public static int RoundToInt(float a) => (int)Math.Round(a);
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < 1e-5f;
        static readonly int[] P = Perm(); static int[] Perm() { var r = new System.Random(7); var p = Enumerable.Range(0, 256).OrderBy(_ => r.Next()).ToArray(); return p.Concat(p).ToArray(); }
        static float G(int h, float x, float y) { switch (h & 7) { case 0: return x + y; case 1: return -x + y; case 2: return x - y; case 3: return -x - y; case 4: return x; case 5: return -x; case 6: return y; default: return -y; } }
        public static float PerlinNoise(float x, float y) { int X = FloorToInt(x), Y = FloorToInt(y); x -= X; y -= Y; X &= 255; Y &= 255; float u = x * x * x * (x * (x * 6 - 15) + 10), v = y * y * y * (y * (y * 6 - 15) + 10); int A = P[X] + Y, B = P[X + 1] + Y; float a = G(P[A], x, y) * (1 - u) + G(P[B], x - 1, y) * u, b = G(P[A + 1], x, y - 1) * (1 - u) + G(P[B + 1], x - 1, y - 1) * u; return Clamp01((a * (1 - v) + b * v) * 0.7f + 0.5f); }
    }
    public struct Bounds { public Vector3 min, max; public Bounds(Vector3 c, Vector3 s) { min = c - s * .5f; max = c + s * .5f; } public Vector3 center => (min + max) * .5f; public Vector3 size => max - min; public Vector3 extents => size * .5f; public void Encapsulate(Vector3 p) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); } public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); } public bool Contains(Vector3 p) => p.x >= min.x && p.y >= min.y && p.z >= min.z && p.x <= max.x && p.y <= max.y && p.z <= max.z; public void Expand(float f) { min -= Vector3.one * f * .5f; max += Vector3.one * f * .5f; } }

    public class Object { public string name; public static void Destroy(Object o, float t = 0) { } public static void DestroyImmediate(Object o) { } public static implicit operator bool(Object o) => !ReferenceEquals(o, null); public static T Instantiate<T>(T t) where T : Object => t; }
    public class Component : Object { public GameObject gameObject; public Transform transform => gameObject.transform; public T GetComponent<T>() where T : class => gameObject.GetComponent<T>(); public T[] GetComponentsInChildren<T>(bool all = false) where T : class => gameObject.GetComponentsInChildren<T>(all); public T AddComponent<T>() where T : Component, new() => gameObject.AddComponent<T>(); }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { public object StartCoroutine(System.Collections.IEnumerator e) => null; }
    public class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>();
        public readonly List<Component> Parts = new List<Component>(); public int layer; public Transform transform; public bool activeSelf = true; public bool isStatic; public string tag;
        public GameObject(string n = "") { name = n; All.Add(this); transform = new Transform { gameObject = this }; Parts.Add(transform); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; Parts.Add(c); return c; }
        public T GetComponent<T>() where T : class => Parts.OfType<T>().FirstOrDefault();
        public T GetComponentInChildren<T>() where T : class => GetComponentsInChildren<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class { var l = new List<T>(); Walk(this, g => l.AddRange(g.Parts.OfType<T>())); return l.ToArray(); }
        static void Walk(GameObject g, Action<GameObject> f) { f(g); foreach (var k in g.transform.Kids) Walk(k.gameObject, f); }
        public void SetActive(bool on) { activeSelf = on; }
        public bool activeInHierarchy { get { for (var t = transform; t != null; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
    }
    public class Transform : Component, System.Collections.IEnumerable
    {
        public readonly List<Transform> Kids = new List<Transform>(); public Transform parent; public Vector3 localPosition, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity;
        public System.Collections.IEnumerator GetEnumerator() => Kids.GetEnumerator(); public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i];
        public void SetParent(Transform p, bool stay = true) { var w = position; var r = rotation; if (parent != null) parent.Kids.Remove(this); parent = p; if (p != null) p.Kids.Add(this); if (stay) { position = w; rotation = r; } }
        public Vector3 TransformPoint(Vector3 v) { v = localPosition + localRotation * Vector3.Scale(v, localScale); return parent != null ? parent.TransformPoint(v) : v; }
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public Vector3 InverseTransformPoint(Vector3 v) { if (parent != null) v = parent.InverseTransformPoint(v); v = Quaternion.Inverse(localRotation) * (v - localPosition); return new Vector3(v.x / localScale.x, v.y / localScale.y, v.z / localScale.z); }
        public Vector3 TransformDirection(Vector3 v) => rotation * v;
        public Vector3 position { get => TransformPoint(Vector3.zero); set { localPosition = parent != null ? parent.InverseTransformPoint(value) : value; } }
        public Quaternion rotation { get => parent != null ? parent.rotation * localRotation : localRotation; set { localRotation = parent != null ? Quaternion.Inverse(parent.rotation) * value : value; } }
        public Vector3 localEulerAngles { get => localRotation.eulerAngles; set => localRotation = Quaternion.Euler(value); } public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); }
        public Vector3 lossyScale => parent != null ? Vector3.Scale(parent.lossyScale, localScale) : localScale;
        public Vector3 forward { get => rotation * Vector3.forward; set => rotation = Quaternion.LookRotation(value); } public Vector3 up => rotation * Vector3.up; public Vector3 right => rotation * Vector3.right;
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; } public void SetLocalPositionAndRotation(Vector3 p, Quaternion r) { localPosition = p; localRotation = r; }
        public void LookAt(Vector3 p) { rotation = Quaternion.LookRotation(p - position); } public void Rotate(float x, float y, float z) { localRotation = localRotation * Quaternion.Euler(x, y, z); } public Transform Find(string n) => Kids.FirstOrDefault(k => k.gameObject.name == n);
    }
    public class Material : Object { public Color color = Color.white; public bool Tint; public Texture mainTexture; public Material() { } public Material(Shader s) { } public Material(Material m) { name = m.name; color = m.color; Tint = m.Tint; } public void SetFloat(string n, float f) { } public void SetColor(string n, Color c) { } public void SetTexture(string n, Texture t) { } public int renderQueue; }
    public class Shader : Object {
        public static void SetGlobalVector(string n, Vector4 v) { } public static Shader Find(string s) => new Shader(); public static void SetGlobalFloat(string s, float f) { } public static void SetGlobalColor(string s, Color c) { } }
    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; } public class Texture2D : Texture { public Texture2D(int w, int h, TextureFormat f = 0, bool m = true) { } public void SetPixels32(Color32[] p) { } public void SetPixels(Color[] p) { } public void SetPixel(int x, int y, Color c) { } public void Apply(bool a = true, bool b = false) { } }
    public enum TextureWrapMode { Repeat, Clamp } public enum FilterMode { Point, Bilinear, Trilinear } public enum TextureFormat { RGBA32 = 4, RGB24, R8, Alpha8 }
    public class Mesh : Object
    {
        public List<Vector3> V = new List<Vector3>(); public List<Color32> C = new List<Color32>(); public List<int> T = new List<int>(); public Rendering.IndexFormat indexFormat; public Bounds bounds; public int vertexCount => V.Count;
        public void SetVertices(List<Vector3> v) { V = new List<Vector3>(v); } public void SetVertices(Vector3[] v) { V = v.ToList(); } public void SetNormals(List<Vector3> v) { } public void SetColors(List<Color32> c) { C = new List<Color32>(c); } public void SetColors(List<Color> c) { C = c.Select(x => (Color32)x).ToList(); } public void SetUVs(int i, List<Vector2> v) { } public void SetTriangles(List<int> t, int s) { T.AddRange(t); } public void SetTriangles(int[] t, int s) { T.AddRange(t); }
        public int[] triangles { get => T.ToArray(); set => T = value.ToList(); } public Vector3[] vertices { get => V.ToArray(); set => V = value.ToList(); } public Color32[] colors32 { get => C.ToArray(); set => C = value.ToList(); } public Color[] colors { set => C = value.Select(x => (Color32)x).ToList(); } public Vector2[] uv { get; set; } Vector3[] _n; public Vector3[] normals { get => _n ?? new Vector3[V.Count]; set => _n = value; }
        public void RecalculateNormals() { } public void RecalculateBounds() { } public void RecalculateTangents() { } public void UploadMeshData(bool b) { } public void MarkDynamic() { }
    }
    namespace Rendering { public enum IndexFormat { UInt16, UInt32 } public enum ShadowCastingMode { Off, On } }
    public class MeshFilter : Component { public Mesh sharedMesh; public Mesh mesh { get => sharedMesh; set => sharedMesh = value; } }
    public class Renderer : Component { public Material sharedMaterial; public Material material { get => sharedMaterial; set => sharedMaterial = value; } public Material[] sharedMaterials { get => new[] { sharedMaterial }; set => sharedMaterial = value[0]; } public Rendering.ShadowCastingMode shadowCastingMode; public bool receiveShadows, enabled = true; public Bounds bounds { get { var f = GetComponent<MeshFilter>(); var b = new Bounds(transform.position, Vector3.zero); if (f != null && f.sharedMesh != null) foreach (var v in f.sharedMesh.V) b.Encapsulate(transform.TransformPoint(v)); return b; } } }
    public class MeshRenderer : Renderer { }
    public class Collider : Component { public bool isTrigger, enabled = true; public Material material; public PhysicsMaterial sharedMaterial; } public class PhysicsMaterial : Object { } public class BoxCollider : Collider { public Vector3 size, center; } public class SphereCollider : Collider { public float radius; public Vector3 center; } public class CapsuleCollider : Collider { public float radius, height; public Vector3 center; public int direction; } public class MeshCollider : Collider { public Mesh sharedMesh; public bool convex; }
    public class Rigidbody : Component { public bool isKinematic, useGravity; public float mass; }
    public class Light : Behaviour { public LightType type; public float range, intensity, spotAngle, innerSpotAngle; public Color color; public LightShadows shadows; public int cullingMask; } public enum LightType { Spot, Directional, Point } public enum LightShadows { None, Hard, Soft }
    public class TextMesh : Component { public string text; public float characterSize; public int fontSize; public Color color; public TextAnchor anchor; public TextAlignment alignment; public float lineSpacing; public float Size; } public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight } public enum TextAlignment { Left, Center, Right }
    public class AudioSource : Behaviour { public float volume, pitch, minDistance, maxDistance, spatialBlend; public void Play() { } public void Stop() { } }
    public class Camera : Behaviour { }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public static class Time { public static float time = 0, timeSinceLevelLoad = 0, deltaTime = 0.01f; public static int frameCount = 0; }
    public static class Debug { public static void Log(object o) => Console.Error.WriteLine(o); public static void LogWarning(object o) => Console.Error.WriteLine(o); public static void LogError(object o) => Console.Error.WriteLine(o); }
    public static class Random { static readonly System.Random R = new System.Random(5); public static float value => (float)R.NextDouble(); public static float Range(float a, float b) => a + (b - a) * value; public static int Range(int a, int b) => R.Next(a, b); public static Vector3 onUnitSphere => new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)).normalized; public static Vector3 insideUnitSphere => onUnitSphere * value; public static Vector2 insideUnitCircle => new Vector2(Range(-.7f, .7f), Range(-.7f, .7f)); }
    public static class Resources { public static T Load<T>(string s) where T : class => null; }
}
namespace UnityEngine.AI { }
namespace Unity.AI.Navigation { public class NavMeshModifier : UnityEngine.MonoBehaviour { public bool overrideArea, ignoreFromBuild; public int area; } }
namespace UnityEngine.XR { }
