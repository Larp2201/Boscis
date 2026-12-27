using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// Real blades of grass, only round you: patches of 1.4 m on whatever ground is made of grass (it feels for it with rays), all drawn in a few calls.
    /// They sway, get smaller towards the edge and give way to your hands (the shader does that). How many: Pace.
    /// </summary>
    public sealed class Meadow : MonoBehaviour
    {
        const float Cell = 1.25f;
        static readonly float[] Reach = { 16f, 9.5f, 6.5f, 0f };
        static readonly int Push = Shader.PropertyToID("_BoscisPush");

        struct Patch { public bool Grass; public Vector3 At, Up; public byte Kind, Turn; }
        sealed class Look { public Mesh Mesh; public Material Mat; public Matrix4x4 In; public readonly List<Matrix4x4> Now = new List<Matrix4x4>(); public byte Kind; }

        readonly Dictionary<long, Patch> _known = new Dictionary<long, Patch>();
        readonly List<Look> _looks = new List<Look>();
        readonly Vector4[] _push = new Vector4[3];
        GameMap _map;
        Vector3 _seen;
        float _high, _again;
        int _level = -1;
        bool _busy = true;
        Matrix4x4[] _some = new Matrix4x4[256];

        /// <summary>How many patches stand there now (for the playtest).</summary>
        public static int Standing { get; private set; }

        public static void Create(GameMap map, float high)
        {
            var m = new GameObject("Meadow").AddComponent<Meadow>();
            m.transform.SetParent(map.transform, false);
            m._map = map;
            m._high = high;
        }

        void OnDestroy() { Standing = 0; foreach (var l in _looks) if (l.Mat != null) Destroy(l.Mat); }

        void Load(bool low)
        {
            foreach (var l in _looks) if (l.Mat != null) Destroy(l.Mat);
            _looks.Clear();
            for (byte k = 0; k < 2; k++)
            {
                bool crop = !string.IsNullOrEmpty(_map.Crop);
                var prefab = Resources.Load<GameObject>("Models/" + (crop ? _map.Crop + (low ? "Low" : "") : low ? "MeadowLow" : k == 0 ? "MeadowA" : "MeadowB"));
                if (prefab == null) return;
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>())
                {
                    var mat = new Material(Palette.Mat(crop ? "WheatStalk" : f.name.StartsWith("GrassBlade") ? _map.Lush ? "DreamBlade" : "GrassBlade" : "White")) { enableInstancing = true };
                    mat.SetFloat("_Tri", 0f);
                    mat.SetTexture("_BaseMap", null);
                    mat.SetFloat("_Gain", 1f);
                    mat.SetFloat("_Bump", 0f);
                    mat.SetFloat("_Rim", 0f);
                    mat.SetFloat("_Sway", crop ? 0.13f : 0.05f);
                    _looks.Add(new Look { Mesh = f.sharedMesh, Mat = mat, In = f.transform.localToWorldMatrix, Kind = k });
                }
            }
        }

        void Update()
        {
            var me = Game.Instance != null ? Game.Instance.Player : null;
            int level = 3 - Mathf.Clamp(Pace.Look.Grass, 0, 3);
            float reach = Reach[level];
            if (me == null || reach <= 0f || _map.InCave(me.HeadPosition)) { Standing = 0; return; }
            if (level != _level) { if (_looks.Count == 0 || (level >= 2) != (_level >= 2)) Load(level >= 2); _level = level; _busy = true; }
            Vector3 head = me.HeadPosition;
            _again -= Time.deltaTime;
            if (_busy || (head - _seen).sqrMagnitude > 0.35f || _again <= 0f) Lay(head, reach);
            if (Standing == 0) return;
            Vector3 l = me.LeftHandVisual.position, r = me.RightHandVisual.position;
            _push[0] = new Vector4(head.x, head.y - 0.6f, head.z, 1.1f);
            _push[1] = new Vector4(l.x, l.y, l.z, 3f);
            _push[2] = new Vector4(r.x, r.y, r.z, 3f);
            Shader.SetGlobalVectorArray(Push, _push);
            foreach (var look in _looks)
            {
                int n = look.Now.Count;
                if (n == 0 || look.Mesh == null) continue;
                if (_some.Length < n) _some = new Matrix4x4[n * 2];
                look.Now.CopyTo(_some);
                Graphics.DrawMeshInstanced(look.Mesh, 0, look.Mat, _some, Mathf.Min(n, 1023), null, UnityEngine.Rendering.ShadowCastingMode.Off, true, Layers.StillSmall);
            }
        }

        /// <summary>Which patches stand where now. New places are felt out a few at a time.</summary>
        void Lay(Vector3 head, float reach)
        {
            _seen = head;
            _again = 0.6f;
            _busy = false;
            if (_known.Count > 6000) _known.Clear();
            foreach (var l in _looks) l.Now.Clear();
            int rays = 28, n = Mathf.CeilToInt(reach / Cell), cx = Mathf.RoundToInt(head.x / Cell), cz = Mathf.RoundToInt(head.z / Cell), stand = 0;
            for (int ring = 0; ring <= n; ring++)
                for (int dx = -ring; dx <= ring; dx++)
                    for (int dz = -ring; dz <= ring; dz += Mathf.Abs(dx) == ring ? 1 : ring * 2)
                    {
                        int x = cx + dx, z = cz + dz;
                        float far = new Vector2(x * Cell - head.x, z * Cell - head.z).magnitude;
                        if (far > reach) { if (ring == 0) break; continue; }
                        long key = ((long)x << 32) ^ (uint)z;
                        Patch p;
                        if (!_known.TryGetValue(key, out p))
                        {
                            if (rays-- <= 0) { _busy = true; if (ring == 0) break; continue; }
                            p = Feel(x, z, head.y);
                            _known[key] = p;
                        }
                        if (p.Grass && Mathf.Abs(p.At.y - head.y) < 14f)
                        {
                            stand++;
                            float k = Mathf.Clamp01((reach - far) / (reach * 0.4f)), tall = _high * (0.25f + 0.75f * k) * (0.8f + (p.Turn & 7) * 0.055f);
                            var at = Matrix4x4.TRS(p.At, Quaternion.FromToRotation(Vector3.up, p.Up) * Quaternion.Euler(0, p.Turn * 47f, 0), new Vector3(1f, Mathf.Max(0.05f, tall), 1f));
                            foreach (var l in _looks) if (l.Kind == p.Kind) l.Now.Add(at * l.In);
                        }
                        if (ring == 0) break;
                    }
            Standing = stand;
        }

        static readonly Vector2[] Corners = { new Vector2(0.55f, 0.5f), new Vector2(-0.55f, 0.5f), new Vector2(0.5f, -0.55f), new Vector2(-0.5f, -0.55f) };

        Patch Feel(int x, int z, float from)
        {
            uint h = unchecked((uint)(x * 374761393 + z * 668265263));
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            var p = new Patch { Turn = (byte)(h >> 8), Kind = (byte)((h >> 20) % 5 == 0 ? 1 : 0) };
            Vector3 at = new Vector3(x * Cell, from + 0.6f, z * Cell);
            RaycastHit hit, side;
            if (!Physics.Raycast(at, Vector3.down, out hit, 30f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && !Physics.Raycast(at + Vector3.up * 25f, Vector3.down, out hit, 26f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return p;
            if (hit.normal.y < 0.72f || hit.collider.attachedRigidbody != null || !Palette.Grassy(hit.collider)) return p;
            // The whole patch has to be on grass: none of it comes up through a road or a floor.
            foreach (var c in Corners)
                if (!Physics.Raycast(hit.point + new Vector3(c.x, 1.2f, c.y), Vector3.down, out side, 2.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || side.collider != hit.collider && !Palette.Grassy(side.collider)) return p;
            p.Grass = true;
            p.At = hit.point;
            p.Up = hit.normal;
            return p;
        }
    }
}
