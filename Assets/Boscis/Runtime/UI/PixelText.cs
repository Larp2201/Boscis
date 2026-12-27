using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Letters made of square dots, each one drawn as a little quad. Our own letters: five dots wide, seven high, and one row for tails.</summary>
    public class PixelText : MonoBehaviour
    {
        // Every letter is eight rows from the top down; a row is a number from 0 to 31 written as one digit (0-9, A-V), the left dot is 16.
        static readonly string[] Letters =
        {
            " 00000000", "!44444040", "\"AA000000", "#AAVAVAA0", "$4FKE5U40", "%OP248J30", "&CIKCLID0", "'44000000", "(24888420", ")84222480", "*04LEL400", "+044V4400",
            ",00000C48", "-000V0000", ".00000CC0", "/01248G00", ":0CC0CC00", ";0CC0C480", "<248G8420", "=00V0V000", ">84212480", "?EH124040", "@EH1DLLE0", "[E88888E0", "\\0G842100", "]E22222E0",
            "^4AH00000", "_0000000V", "`84200000", "{24484420", "|44444440", "}84424480", "~008L2000", "£698S88V0", "·000CC000", "•00EEE000", "→042V2400",
            "0EHJLPHE0", "14C4444E0", "2EH1248V0", "3V2421HE0", "426AIV220", "5VGU11HE0", "668GUHHE0", "7V1248880", "8EHHEHHE0", "9EHHF12C0",
            "AEHHVHHH0", "BUHHUHHU0", "CEHGGGHE0", "DUHHHHHU0", "EVGGUGGV0", "FVGGUGGG0", "GEHGNHHF0", "HHHHVHHH0", "IE44444E0", "J72222IC0", "KHIKOKIH0", "LGGGGGGV0", "MHRLLHHH0", "NHPPLJJH0", "OEHHHHHE0", "PUHHUGGG0",
            "QEHHHLID0", "RUHHUKIH0", "SFGGE11U0", "TV4444440", "UHHHHHHE0", "VHHHHHA40", "WHHHLLLA0", "XHHA4AHH0", "YHHHA4440", "ZV1248GV0",
            "a00E1FHF0", "bGGUHHHU0", "c00EHGHE0", "d11FHHHF0", "e00EHVGE0", "f698S8880", "g00FHHF1E", "hGGMPHHH0", "i40C444E0", "j206222IC", "kGGIKOKI0", "lC44444E0", "m00QLLHH0", "n00MPHHH0", "o00EHHHE0", "p00UHHUGG",
            "q00FHHF11", "r00MPGGG0", "s00FGE1U0", "t88S88960", "u00HHHJD0", "v00HHHA40", "w00HHLLA0", "x00HA4AH0", "y00HHHF1E", "z00V248V0"
        };
        static Dictionary<char, int[]> _all;

        static int[] Rows(char c)
        {
            if (_all == null)
            {
                _all = new Dictionary<char, int[]>();
                foreach (var l in Letters)
                {
                    var r = new int[8];
                    for (int i = 0; i < 8; i++) { char d = l[i + 1]; r[i] = d <= '9' ? d - '0' : d - 'A' + 10; }
                    _all[l[0]] = r;
                }
            }
            int[] rows;
            return _all.TryGetValue(c, out rows) ? rows : _all[c == '\u2019' ? '\'' : c == '\u2013' || c == '\u2014' ? '-' : '?'];
        }

        /// <summary>How big one dot is, in metres.</summary>
        public float Dot = 0.004f;
        public Color Ink = Color.white;
        /// <summary>A darker copy one dot down and right.</summary>
        public bool Shadow = true;
        /// <summary>Every dot by itself with a gap round it, like the lamps of a sign; every letter as wide as the others.</summary>
        public bool Lamps;
        public Vector2 Size { get; private set; }
        string _text;
        Mesh _mesh;

        public static PixelText On(Transform parent, string name, float dot, Color ink, bool onTop, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<PixelText>();
            t.Dot = dot;
            t.Ink = ink;
            t._mesh = new Mesh { name = name };
            go.AddComponent<MeshFilter>().sharedMesh = t._mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = onTop ? Top : Flat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        static Material _top, _flat;
        static Material Top { get { if (_top == null) { _top = new Material(Make.TextMaterial) { name = "PixelTop", renderQueue = 4000, mainTexture = Texture2D.whiteTexture }; _top.SetFloat("_ZTest", 8f); } return _top; } }
        static Material Flat { get { if (_flat == null) _flat = new Material(Make.TextMaterial) { name = "PixelText", mainTexture = Texture2D.whiteTexture }; return _flat; } }

        public string Text
        {
            get { return _text ?? ""; }
            set { if (_text == value) return; _text = value; Draw(); }
        }

        static void Span(int[] rows, out int from, out int to)
        {
            int all = 0;
            foreach (int r in rows) all |= r;
            from = 0; to = 4;
            if (all == 0) { to = 2; return; }
            while ((all & 16 >> from) == 0) from++;
            while ((all & 16 >> to) == 0) to--;
        }

        static readonly List<Vector3> V = new List<Vector3>();
        static readonly List<Color> C = new List<Color>();
        static readonly List<int> T = new List<int>();

        void Quad(float x, float y, float w, float h, float z, Color c)
        {
            int i = V.Count;
            V.Add(new Vector3(x, y, z)); V.Add(new Vector3(x, y + h, z)); V.Add(new Vector3(x + w, y + h, z)); V.Add(new Vector3(x + w, y, z));
            for (int k = 0; k < 4; k++) C.Add(c);
            T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
        }

        void Draw()
        {
            V.Clear(); C.Clear(); T.Clear();
            var lines = Text.Split('\n');
            float widest = 0f, high = lines.Length * 10f - 2f;
            var dark = new Color(Ink.r * 0.25f, Ink.g * 0.25f, Ink.b * 0.25f, Ink.a);
            for (int pass = Shadow ? 0 : 1; pass < 2; pass++)
                for (int l = 0; l < lines.Length; l++)
                {
                    float wide = -1f;
                    int from, to;
                    foreach (char c in lines[l]) { Span(Rows(c), out from, out to); wide += Lamps ? 6 : to - from + 2; }
                    widest = Mathf.Max(widest, wide);
                    float x = Mathf.Round(-wide * 0.5f), top = Mathf.Round(high * 0.5f) - l * 10f;
                    if (pass == 0) { x += 1f; top -= 1f; }
                    foreach (char c in lines[l])
                    {
                        var rows = Rows(c);
                        Span(rows, out from, out to);
                        if (Lamps) { from = 0; to = 4; }
                        for (int r = 0; r < 8; r++)
                            for (int k = from; k <= to; k++)
                            {
                                if ((rows[r] & 16 >> k) == 0) continue;
                                int n = 1;
                                if (!Lamps) while (k + n <= to && (rows[r] & 16 >> k + n) != 0) n++;
                                float gap = Lamps ? 0.09f : 0f;
                                Quad((x + k - from + gap) * Dot, (top - r - 1 + gap) * Dot, (n - gap * 2f) * Dot, (1f - gap * 2f) * Dot, pass == 0 ? 0.0004f : 0f, pass == 0 ? dark : Ink);
                                k += n - 1;
                            }
                        x += to - from + 2;
                    }
                }
            Size = new Vector2(Mathf.Max(0f, widest), high) * Dot;
            _mesh.Clear();
            if (V.Count > 65000) _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.SetVertices(V);
            var uv = new Vector2[V.Count];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(0.5f, 0.5f);
            _mesh.uv = uv;
            _mesh.SetColors(C);
            _mesh.SetTriangles(T, 0);
            _mesh.RecalculateBounds();
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
