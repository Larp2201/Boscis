// Can you get everywhere on a map? The same question Runtime/World/Walkable.cs asks Unity, answered without Unity the way its navigation does it:
// everything solid is cut into columns, places too steep, too low or too close to an edge fall away, and what's left is filled from the start.
// The hitboxes of models (Prop) aren't in it: only what the map's own code lays.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Boscis
{
    public static class Walk
    {
        const float Cell = 0.1667f, Step = Cell / 2, Radius = 0.333f, Tall = 1.3f, Climb = 0.42f;
        sealed class Span { public float Lo, Hi; public bool Flat; public int Near, Group; }
        static Vector3 _lo; static int _w, _h; static List<Span>[] _at;

        public static int Check(GameMap map, string id, string picture)
        {
            var tri = new List<Vector3>();
            foreach (var o in GameObject.All)
            {
                if (!o.activeInHierarchy) continue;
                bool skip = false;
                for (var t = o.transform; t != null; t = t.parent) { var n = t.gameObject.GetComponent<Unity.AI.Navigation.NavMeshModifier>(); if (n != null && n.ignoreFromBuild) skip = true; }
                var c = o.GetComponent<Collider>();
                if (skip || c == null || c.isTrigger || o.layer != 0) continue;
                var mc = o.GetComponent<MeshCollider>(); var mf = o.GetComponent<MeshFilter>();
                var m = mc != null && mc.sharedMesh != null ? mc.sharedMesh : mf != null ? mf.sharedMesh : null;
                if (m == null) continue;
                foreach (int i in m.T) tri.Add(o.transform.TransformPoint(m.V[i]));
            }
            _lo = tri[0]; var hi = _lo;
            foreach (var v in tri) { _lo = Vector3.Min(_lo, v); hi = Vector3.Max(hi, v); }
            _w = (int)((hi.x - _lo.x) / Cell) + 2; _h = (int)((hi.z - _lo.z) / Cell) + 2;
            _at = new List<Span>[_w * _h];
            float flat = (float)Math.Cos(46 * Math.PI / 180);
            for (int i = 0; i < tri.Count; i += 3)
            {
                Vector3 a = tri[i], b = tri[i + 1], c = tri[i + 2], n = Vector3.Cross(b - a, c - a);
                float len = n.magnitude; if (len < 1e-7f) continue;
                Raster(new List<Vector3> { a, b, c }, n.y / len > flat);
            }
            foreach (var l in _at)
            {
                if (l == null) continue;
                for (int i = 1; i < l.Count; i++) if (!l[i].Flat && l[i - 1].Flat && l[i].Hi - l[i - 1].Hi <= Climb) l[i].Flat = true;
                for (int i = 0; i + 1 < l.Count; i++) if (l[i + 1].Lo - l[i].Hi < Tall) l[i].Flat = false;
            }
            // Too near to a wall or an edge.
            for (int rounds = 0; rounds < 2; rounds++)
            {
                var off = new List<Span>();
                Each((x, z, s) => { for (int d = 0; d < 4; d++) if (Side(x, z, d, s) == null) { off.Add(s); return; } });
                foreach (var s in off) s.Flat = false;
            }
            var lists = new[] { map.RunnerSpawns, map.MonsterSpawns, map.HillSpots }; var names = new[] { "runner", "monster", "hill" };
            int group = 0;
            var todo = new Stack<KeyValuePair<Vector2Int, Span>>();
            var size = new List<int> { 0 };
            Each((x0, z0, s0) =>
            {
                if (s0.Group != 0) return;
                s0.Group = ++group; size.Add(0); todo.Push(new KeyValuePair<Vector2Int, Span>(new Vector2Int(x0, z0), s0));
                while (todo.Count > 0)
                {
                    var k = todo.Pop(); size[group]++;
                    for (int d = 0; d < 4; d++)
                    {
                        var s = Side(k.Key.x, k.Key.y, d, k.Value);
                        if (s == null || s.Group != 0) continue;
                        s.Group = group; todo.Push(new KeyValuePair<Vector2Int, Span>(new Vector2Int(k.Key.x + Dx[d], k.Key.y + Dz[d]), s));
                    }
                }
            });
            var start = Close(map.Spawn.position);
            int g0 = start != null ? start.Group : -1, bad = 0;
            Console.WriteLine("walk " + id + ": start " + map.Spawn.position + (start == null ? " NOWHERE" : " joined to " + (size[g0] * Cell * Cell).ToString("0") + " m2"));
            for (int k = 0; k < 3; k++) foreach (var p0 in lists[k])
            {
                var p = Down(p0); var s = Close(p);
                if (s != null && s.Group == g0) continue;
                bad++; Console.WriteLine("CUTOFF " + id + " " + names[k] + " spot " + p0 + " floor " + p.y.ToString("0.00") + (s == null ? ": no floor there" : ": an island of " + (size[s.Group] * Cell * Cell).ToString("0.0") + " m2 at height " + s.Hi.ToString("0.00")));
            }
            // WALK_AT=x,y,z: the floor round there as letters (# = joined up, letters = islands, . = floor you can't stand on)
            var near = Environment.GetEnvironmentVariable("WALK_AT");
            if (!string.IsNullOrEmpty(near))
            {
                var q = near.Split(','); float px = float.Parse(q[0]), py = float.Parse(q[1]), pz = float.Parse(q[2]);
                for (float z = pz + 6f; z > pz - 6f; z -= Cell)
                {
                    var line = new System.Text.StringBuilder(z.ToString("0.0").PadLeft(7) + " ");
                    for (float x = px - 8f; x < px + 8f; x += Cell)
                    {
                        int cx = (int)((x - _lo.x) / Cell), cz = (int)((z - _lo.z) / Cell); char c = ' ';
                        if (cx >= 0 && cz >= 0 && cx < _w && cz < _h && _at[cz * _w + cx] != null) foreach (var s in _at[cz * _w + cx]) if (Math.Abs(s.Hi - py) < 1.1f) c = s.Flat ? s.Group == g0 ? '#' : (char)('a' + s.Group % 26) : '.';
                        line.Append(c);
                    }
                    Console.WriteLine(line);
                }
            }
            using (var f = new FileStream(picture, FileMode.Create))
            {
                var head = System.Text.Encoding.ASCII.GetBytes("P6 " + _w + " " + _h + " 255\n"); f.Write(head, 0, head.Length);
                for (int z = _h - 1; z >= 0; z--) for (int x = 0; x < _w; x++)
                {
                    byte r = 20, g = 20, b = 26; var l = _at[z * _w + x];
                    if (l != null) foreach (var s in l) if (s.Flat) { byte v = (byte)(90 + (int)(s.Hi * 24) % 150); if (s.Group == g0) { r = 30; g = v; b = 60; } else { r = v; g = 40; b = 40; } }
                    f.WriteByte(r); f.WriteByte(g); f.WriteByte(b);
                }
            }
            return bad;
        }

        static readonly int[] Dx = { 1, 0, -1, 0 }, Dz = { 0, 1, 0, -1 };
        static void Each(Action<int, int, Span> f) { for (int z = 0; z < _h; z++) for (int x = 0; x < _w; x++) { var l = _at[z * _w + x]; if (l != null) foreach (var s in l) if (s.Flat) f(x, z, s); } }
        static float Top(List<Span> l, Span s) { int i = l.IndexOf(s); return i + 1 < l.Count ? l[i + 1].Lo : 1e9f; }
        static Span Side(int x, int z, int d, Span s)
        {
            float top = Top(_at[z * _w + x], s); x += Dx[d]; z += Dz[d];
            if (x < 0 || z < 0 || x >= _w || z >= _h) return null;
            var l = _at[z * _w + x]; if (l == null) return null;
            foreach (var o in l) if (o.Flat && Math.Abs(o.Hi - s.Hi) <= Climb && Math.Min(top, Top(l, o)) - Math.Max(o.Hi, s.Hi) >= Tall) return o;
            return null;
        }
        static Vector3 Down(Vector3 p)
        {
            int x = (int)((p.x - _lo.x) / Cell), z = (int)((p.z - _lo.z) / Cell);
            if (x < 0 || z < 0 || x >= _w || z >= _h || _at[z * _w + x] == null) return p;
            float best = -1e9f;
            foreach (var s in _at[z * _w + x]) if (s.Hi <= p.y + 1.2f && s.Hi > best && s.Hi > p.y - 2.8f) best = s.Hi;
            return best > -1e8f ? new Vector3(p.x, best, p.z) : p;
        }
        static Span Close(Vector3 p)
        {
            Span best = null; float far = 4f; int cx = (int)((p.x - _lo.x) / Cell), cz = (int)((p.z - _lo.z) / Cell);
            for (int z = cz - 12; z <= cz + 12; z++) for (int x = cx - 12; x <= cx + 12; x++)
            {
                if (x < 0 || z < 0 || x >= _w || z >= _h || _at[z * _w + x] == null) continue;
                foreach (var s in _at[z * _w + x]) if (s.Flat) { float q = (new Vector3(_lo.x + (x + .5f) * Cell, s.Hi, _lo.z + (z + .5f) * Cell) - p).sqrMagnitude; if (q < far) { far = q; best = s; } }
            }
            return best;
        }
        static List<Vector3> Cut(List<Vector3> p, bool alongX, float at, bool keepLess)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 a = p[i], b = p[(i + 1) % p.Count]; float da = (alongX ? a.x : a.z) - at, db = (alongX ? b.x : b.z) - at;
                if (keepLess) { da = -da; db = -db; }
                if (da >= 0) o.Add(a);
                if (da >= 0 != db >= 0) o.Add(a + (b - a) * (da / (da - db)));
            }
            return o;
        }
        static void Raster(List<Vector3> t, bool flat)
        {
            float z0 = Math.Min(t[0].z, Math.Min(t[1].z, t[2].z)), z1 = Math.Max(t[0].z, Math.Max(t[1].z, t[2].z));
            for (int z = (int)((z0 - _lo.z) / Cell); z <= (int)((z1 - _lo.z) / Cell); z++)
            {
                var row = Cut(Cut(t, false, _lo.z + z * Cell, false), false, _lo.z + (z + 1) * Cell, true); if (row.Count < 3) continue;
                float x0 = 1e9f, x1 = -1e9f; foreach (var v in row) { x0 = Math.Min(x0, v.x); x1 = Math.Max(x1, v.x); }
                for (int x = (int)((x0 - _lo.x) / Cell); x <= (int)((x1 - _lo.x) / Cell); x++)
                {
                    var p = Cut(Cut(row, true, _lo.x + x * Cell, false), true, _lo.x + (x + 1) * Cell, true); if (p.Count < 3) continue;
                    float lo = 1e9f, hi = -1e9f; foreach (var v in p) { lo = Math.Min(lo, v.y); hi = Math.Max(hi, v.y); }
                    lo = (float)Math.Floor((lo - _lo.y) / Step) * Step + _lo.y; hi = Math.Max((float)Math.Ceiling((hi - _lo.y) / Step) * Step + _lo.y, lo + Step);
                    Put(z * _w + x, new Span { Lo = lo, Hi = hi, Flat = flat });
                }
            }
        }
        static void Put(int i, Span s)
        {
            var l = _at[i] ?? (_at[i] = new List<Span>(2));
            for (int k = 0; k < l.Count;)
            {
                var o = l[k];
                if (o.Lo > s.Hi || o.Hi < s.Lo) { k++; continue; }
                if (Math.Abs(o.Hi - s.Hi) <= Climb) s.Flat |= o.Flat; else if (o.Hi > s.Hi) s.Flat = o.Flat;
                s.Lo = Math.Min(s.Lo, o.Lo); s.Hi = Math.Max(s.Hi, o.Hi); l.RemoveAt(k);
            }
            int at = 0; while (at < l.Count && l[at].Lo < s.Lo) at++;
            l.Insert(at, s);
        }
    }
}
