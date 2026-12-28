using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The picture on the old computer's monitor: 320 by 240 dots you can draw on, shown on bulging glass with scan lines
    /// (Resources/Shaders/Crt). (0,0) is the top left dot.
    /// </summary>
    public class Crt : MonoBehaviour
    {
        public const int W = 320, H = 240;
        Color32[] _dots;
        /// <summary>How many dots wide this one is: a wide screen has more.</summary>
        public int Across { get; private set; }
        Texture2D _tex;
        Material _mat;
        Mesh _mesh;
        Renderer _r;
        float _on;
        public bool On = true;
        public bool Seen => _r != null && _r.isVisible;

        /// <summary>Bend = how far the middle comes towards you (a tube), below zero: how far the edges do.</summary>
        public static Crt Create(Transform parent, Vector3 at, Vector2 size, int across = W, float bend = 0.03f)
        {
            var go = new GameObject("Crt") { layer = Layers.Actor };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var c = go.AddComponent<Crt>();
            c.Across = across;
            c._dots = new Color32[across * H];
            c._tex = new Texture2D(across, H, TextureFormat.RGBA32, true) { name = "Crt", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            c._mat = new Material(Resources.Load<Shader>("Shaders/Crt")) { name = "Crt", mainTexture = c._tex };
            go.AddComponent<MeshFilter>().sharedMesh = c._mesh = Glass(size, bend);
            c._r = go.AddComponent<MeshRenderer>();
            c._r.sharedMaterial = c._mat;
            c._r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return c;
        }

        /// <summary>A pane that bulges towards you.</summary>
        static Mesh Glass(Vector2 size, float bend)
        {
            const int N = 12;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float x = i / (float)N * 2f - 1f, y = j / (float)N * 2f - 1f;
                    v.Add(new Vector3(-x * size.x * 0.5f, y * size.y * 0.5f, bend < 0f ? -x * x * bend * size.x : (1f - (x * x + y * y) * 0.5f) * size.x * bend));
                    n.Add(new Vector3(-x * 0.12f, y * 0.12f, 1f).normalized);
                    uv.Add(new Vector2(i / (float)N, j / (float)N));
                }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int a = j * (N + 1) + i, b = a + N + 1;
                    // Clockwise for who stands in front of it, or it's only there from behind.
                    t.Add(a); t.Add(b + 1); t.Add(a + 1); t.Add(a); t.Add(b); t.Add(b + 1);
                }
            var m = new Mesh { name = "Crt" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Puts what you've drawn on the glass.</summary>
        public void Show() { _tex.SetPixels32(_dots); _tex.Apply(true); }

        void Update()
        {
            _on = Mathf.MoveTowards(_on, On ? 1f : 0f, Time.deltaTime * 3.5f);
            _mat.SetFloat("_On", _on);
        }

        void OnDestroy() { Destroy(_tex); Destroy(_mat); Destroy(_mesh); }

        // ------------------------------------------------------------ drawing

        public void Dot(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < Across && y < H) _dots[(H - 1 - y) * Across + x] = c; }

        public void Fill(int x, int y, int w, int h, Color32 c)
        {
            int x1 = Mathf.Min(Across, x + w), y1 = Mathf.Min(H, y + h);
            x = Mathf.Max(0, x);
            for (int j = Mathf.Max(0, y); j < y1; j++) { int row = (H - 1 - j) * Across; for (int i = x; i < x1; i++) _dots[row + i] = c; }
        }

        /// <summary>From one colour to another, left to right.</summary>
        public void Fade(int x, int y, int w, int h, Color32 a, Color32 b) { for (int i = 0; i < w; i++) Fill(x + i, y, 1, h, Color32.Lerp(a, b, i / (float)w)); }

        public static readonly Color32 Grey = new Color32(192, 192, 192, 255), White = new Color32(255, 255, 255, 255), Black = new Color32(0, 0, 0, 255), Dark = new Color32(128, 128, 128, 255),
            Navy = new Color32(0, 0, 128, 255), Sky = new Color32(16, 132, 208, 255), Teal = new Color32(0, 118, 122, 255);

        /// <summary>A grey block that sticks out, or a hole that goes in.</summary>
        public void Block(int x, int y, int w, int h, bool up, Color32 fill)
        {
            Fill(x, y, w, h, fill);
            Color32 a = up ? White : Dark, b = up ? Dark : White;
            Fill(x, y, w, 1, a); Fill(x, y, 1, h, a);
            Fill(x, y + h - 1, w, 1, b); Fill(x + w - 1, y, 1, h, b);
            if (up) { Fill(x, y + h, w + 1, 1, Black); Fill(x + w, y, 1, h, Black); } else { Fill(x + 1, y + 1, w - 2, 1, Black); Fill(x + 1, y + 1, 1, h - 2, Black); }
        }

        /// <summary>A little picture out of letters: each letter a colour, a dot is nothing.</summary>
        public void Icon(int x, int y, string[] rows, Dictionary<char, Color32> ink, int big = 1)
        {
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++) { Color32 c; if (ink.TryGetValue(rows[j][i], out c)) Fill(x + i * big, y + j * big, big, big, c); }
        }

        public static int Wide(string s, int big = 1) => s.Length * 6 * big - big;

        public void Text(int x, int y, string s, Color32 c, int big = 1, bool bold = false)
        {
            foreach (char ch in s)
            {
                int k = (ch < 32 || ch > 126 ? '?' : ch) - 32;
                for (int i = 0; i < 5; i++)
                {
                    int col = System.Convert.ToInt32(Letters.Substring((k * 5 + i) * 2, 2), 16);
                    for (int j = 0; j < 8; j++) if ((col >> j & 1) != 0) Fill(x + i * big, y + j * big, big + (bold ? 1 : 0), big, c);
                }
                x += 6 * big;
            }
        }

        // Space to ~, five columns each, lowest bit on top.
        const string Letters =
            "0000000000" + "00005F0000" + "0007000700" + "147F147F14" + "242A7F2A12" + "2313086462" + "3649552250" + "0005030000" + "001C224100" + "0041221C00" + "14083E0814" + "08083E0808" + "0050300000" + "0808080808" + "0060600000" + "2010080402" +
            "3E5149453E" + "00427F4000" + "4261514946" + "2141454B31" + "1814127F10" + "2745454539" + "3C4A494930" + "0171090503" + "3649494936" + "064949291E" + "0036360000" + "0056360000" + "0814224100" + "1414141414" + "0041221408" + "0201510906" +
            "324979413E" + "7E1111117E" + "7F49494936" + "3E41414122" + "7F4141221C" + "7F49494941" + "7F09090901" + "3E4149497A" + "7F0808087F" + "00417F4100" + "2040413F01" + "7F08142241" + "7F40404040" + "7F020C027F" + "7F0408107F" + "3E4141413E" +
            "7F09090906" + "3E4151215E" + "7F09192946" + "4649494931" + "01017F0101" + "3F4040403F" + "1F2040201F" + "3F4038403F" + "6314081463" + "0708700807" + "6151494543" + "007F414100" + "0204081020" + "0041417F00" + "0402010204" + "4040404040" +
            "0001020400" + "2054545478" + "7F48444438" + "3844444420" + "384444487F" + "3854545418" + "087E090102" + "18A4A4A47C" + "7F08040478" + "00447D4000" + "2040443D00" + "7F10284400" + "00417F4000" + "7C04180478" + "7C08040478" + "3844444438" +
            "FC24242418" + "18242418FC" + "7C08040408" + "4854545420" + "043F444020" + "3C4040207C" + "1C2040201C" + "3C4030403C" + "4428102844" + "1CA0A0A07C" + "4464544C44" + "0008364100" + "00007F0000" + "0041360800" + "1008081008";
    }
}
