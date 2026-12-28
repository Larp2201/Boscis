using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The General: a war on a table (rules: Core/Realm.cs). You press a land with your army and then one next to it. Where two armies meet
    /// you choose: go there and fight (the War mode, with these armies), or let them get on with it. The war is remembered.
    /// </summary>
    public class GeneralMode : ModeController
    {
        protected override int Fill => 1;
        protected override float CountdownTime => 1f;
        protected override float Length => 36000f;
        protected override bool AskEnd => false;

        Realm _r;
        int _picked = -1;
        float _next;
        bool _leaving;

        protected override void Setup()
        {
            _r = Realm.Read(Save.Profile.Data.Realm) ?? Realm.Fresh();
            if (_r.Winner >= 0) _r = Realm.Fresh();
            Tell(_r.Fighting ? "A battle is waiting" : _r.Turn == 1 ? "Press one of your lands, then the one you want" : "Your orders?");
        }

        void Tell(string what)
        {
            Info.Goal = what;
            Info.Votes = _r.ToString();
            Info.Extra = _picked + 1;
            Save.Profile.Data.Realm = Info.Votes;
            Save.Flush();
            Dirty();
        }
        void Noise(byte sound, int land) => G.Emit(new NetAct { Kind = ActKind.Sound, A = sound, P = Num.N(GeneralView.At(land)) });

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Vote || _leaving || string.IsNullOrEmpty(a.S)) return;
            var p = a.S.Split(' ');
            int n = 0;
            if (p.Length > 1) int.TryParse(p[1], out n);
            if (p[0] == "new") { _r = Realm.Fresh(); _picked = -1; Tell("A new war"); return; }
            if (_r.Winner >= 0) return;
            if (_r.Fighting)
            {
                if (p[0] == "fight") { _leaving = true; Tell("TO " + Realm.Lands[_r.To].Name.ToUpperInvariant()); G.ToBattle(Realm.Lands[_r.To].Map); }
                else if (p[0] == "auto") Settle();
                return;
            }
            if (_r.Side != Realm.Red) return;
            if (p[0] == "end") { _picked = -1; _r.EndTurn(); _next = 1.2f; Tell("The blues are thinking"); Noise(33, Realm.BlueHome); }
            else if (p[0] == "buy" && _picked >= 0) { if (_r.Recruit(_picked, (Troop)Mathf.Clamp(n, 0, 2))) { Noise(28, _picked); Tell("Five more for " + Realm.Lands[_picked].Name); } else Tell("Not enough gold, or no room"); }
            else if (p[0] == "land" && n >= 0 && n < Realm.Count) Land_(n);
        }

        void Land_(int n)
        {
            if (_picked < 0 || _picked == n) { bool mine = _r.Owner[n] == Realm.Red && _picked != n; _picked = mine ? n : -1; Tell(mine ? Realm.Lands[n].Name + (_r.Tired[n] ? ": they marched already" : ": where to?") : "Your orders?"); return; }
            int from = _picked;
            var did = _r.Move(from, n);
            if (did == MoveIs.No)
            {
                // Somewhere else of yours: then you meant that one.
                if (_r.Owner[n] == Realm.Red) { _picked = n; Tell(Realm.Lands[n].Name + ": where to?"); }
                else Tell(!Realm.Borders(from, n) ? "That's not next door" : _r.Tired[from] ? "They marched already this turn" : "Nobody there to send");
                return;
            }
            _picked = -1;
            Noise(did == MoveIs.Battle ? (byte)33 : (byte)5, n);
            Tell(did == MoveIs.Battle ? "BATTLE FOR " + Realm.Lands[n].Name.ToUpperInvariant() : did == MoveIs.Took ? Realm.Lands[n].Name + " is yours" : "They're there");
        }

        void Settle()
        {
            int from = _r.From, to = _r.To, side = _r.Owner[from];
            bool won = _r.Auto(Rng);
            Noise(8, to);
            Tell((side == Realm.Red) == won ? "You won at " + Realm.Lands[to].Name : side == Realm.Red ? "You lost at " + Realm.Lands[to].Name : Realm.Lands[to].Name + " is lost");
            _next = 1.6f;
        }

        protected override void Tick(float dt)
        {
            if (_leaving) return;
            if (_r.Winner >= 0)
            {
                _leaving = true;
                bool us = _r.Winner == Realm.Red;
                if (us) Save.Profile.Data.Realms++;
                Save.Profile.Data.Realm = "";
                Save.Flush();
                Finish(us ? "THE WAR IS WON" : "THE KEEP HAS FALLEN", a => us, 400, 60);
                return;
            }
            if (_r.Side != Realm.Blue) return;
            _next -= dt;
            if (_next > 0f) return;
            _next = 1.1f;
            if (_r.Fighting) { if (_r.Owner[_r.To] != Realm.Red) Settle(); return; }
            int from, to;
            if (!_r.Think(Rng, out from, out to)) { _r.EndTurn(); Tell("Your orders?"); foreach (var p in People) p.Hud($"TURN {_r.Turn}\n+{_r.Income(Realm.Red)} gold", 2.2f); return; }
            Noise(_r.Fighting ? (byte)33 : (byte)5, to);
            Tell(_r.Fighting && _r.Owner[to] == Realm.Red ? "THEY ATTACK " + Realm.Lands[to].Name.ToUpperInvariant() : "The blues are thinking");
        }

        /// <summary>For the automatic playtest: 'gold', 'win', or anything a button says.</summary>
        public string Dev => $"{_r.Turn},{_r.Side},{_picked},{(_r.Fighting ? 1 : 0)},{_r.Holds(0)},{_r.Holds(1)},{_r.Gold[0]}";
        public void DevGeneral(string what)
        {
            if (what == "gold") { _r.Gold[0] = 900; Tell("Gold"); }
            else if (what == "win") { _r.Owner[Realm.BlueHome] = Realm.Red; Tell(""); }
            else Request(People.First(), new NetAct { Kind = ActKind.Vote, S = what });
        }
    }

    /// <summary>The lands on the table, the tin armies on them, and the board with the orders.</summary>
    public class GeneralView : MonoBehaviour
    {
        const float Top = 0.22f, High = 0.07f;
        static readonly Color Grey = new Color(0.62f, 0.58f, 0.48f);
        Game G => Game.Instance;
        readonly Transform[] _camps = new Transform[Realm.Count];
        readonly PokeButton[] _names = new PokeButton[Realm.Count];
        readonly Renderer[] _rims = new Renderer[Realm.Count];
        readonly string[] _was = new string[Realm.Count];
        WorldBoard _board;
        string _shown;

        public static Vector3 At(int land) => land < 0 || land >= Realm.Count ? new Vector3(0, 1f, 0) : new Vector3(Realm.Lands[land].X, Top + High, Realm.Lands[land].Z);
        static Color Of(int owner) => owner == Realm.Nobody ? Grey : WarView.Sides[owner];
        static string Ground(string map) => map == "war_japan" ? "Snow" : map == "war_desert" || map == "war_beach" ? "Sand" : map == "war_trench" ? "Dirt" : "Grass";

        void Start()
        {
            for (int i = 0; i < Realm.Count; i++)
            {
                var shape = Outline(i);
                Slab("Land", shape, 0.985f, Top, Top + High, Ground(Realm.Lands[i].Map), At(i));
                _rims[i] = Slab("Border", shape, 1.04f, Top, Top + High * 0.6f, "Grey", At(i));
                _camps[i] = new GameObject("Army").transform;
                _camps[i].SetParent(transform, false);
                _camps[i].position = At(i) + new Vector3(0, 0.003f, 0.12f);
                // The name lies on the land: press it.
                int k = i;
                var b = WorldBoard.Create(new Pose(At(i) + new Vector3(0, -0.055f, -0.27f), Quaternion.LookRotation(Vector3.up, Vector3.forward)), new Vector2(0.7f, 0.2f), "", false, transform, false);
                _names[i] = b.AddButton(Realm.Lands[i].Name, Vector2.zero, new Vector2(0.68f, 0.2f), () => Ask("land " + k));
            }
            _board = WorldBoard.Create(WarRoomMap.Board, new Vector2(3.6f, 1.9f), "THE GENERAL", false, transform);
            _board.transform.localScale *= 1.45f; // read from the other side of the table
            ModeView.Reads = _board;
        }

        void Ask(string what) => G.Do(new NetAct { Kind = ActKind.Vote, S = what });

        /// <summary>Everything closer to this land than to another one, with a ragged coast.</summary>
        static List<Vector2> Outline(int i)
        {
            var me = new Vector2(Realm.Lands[i].X, Realm.Lands[i].Z);
            var poly = new List<Vector2>();
            for (int k = 0; k < 44; k++)
            {
                float a = k * Mathf.PI * 2f / 44f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float r = 0.80f + 0.30f * Mathf.PerlinNoise(d.x * 1.9f + me.x * 3f + 40f, d.y * 1.9f + me.y * 3f + 40f);
                for (int j = 0; j < Realm.Count; j++)
                {
                    if (j == i) continue;
                    Vector2 to = new Vector2(Realm.Lands[j].X, Realm.Lands[j].Z) - me;
                    float along = Vector2.Dot(d, to.normalized);
                    if (along > 0.01f) r = Mathf.Min(r, (to.magnitude * 0.5f - 0.02f) / along);
                }
                if (Mathf.Abs(d.x) > 0.01f) r = Mathf.Min(r, (3.42f - Mathf.Sign(d.x) * me.x) / Mathf.Abs(d.x));
                if (Mathf.Abs(d.y) > 0.01f) r = Mathf.Min(r, (2.30f - Mathf.Sign(d.y) * me.y) / Mathf.Abs(d.y));
                poly.Add(d * r);
            }
            return poly;
        }

        Renderer Slab(string name, List<Vector2> shape, float scale, float y0, float y1, string mat, Vector3 at)
        {
            int n = shape.Count;
            var v = new List<Vector3> { new Vector3(0, y1, 0) };
            var uv = new List<Vector2> { Vector2.zero };
            var tri = new List<int>();
            for (int ring = 0; ring < 3; ring++) foreach (var p in shape) { v.Add(new Vector3(p.x * scale, ring < 2 ? y1 : y0, p.y * scale)); uv.Add(p); }
            for (int k = 0; k < n; k++)
            {
                int q = (k + 1) % n;
                tri.AddRange(new[] { 0, 1 + q, 1 + k });
                int a = 1 + n + k, b = 1 + n + q, c = a + n, d = b + n;
                tri.AddRange(new[] { a, b, c, b, d, c });
            }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var white = new Color[v.Count]; for (int w = 0; w < white.Length; w++) white[w] = Color.white; m.colors = white;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, 0, at.z);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            return r;
        }

        void OnDestroy() { foreach (var f in GetComponentsInChildren<MeshFilter>(true)) if (f.name == "Land" || f.name == "Border") Destroy(f.sharedMesh); }

        public void Hear(RoundInfo info)
        {
            string all = info.Votes + "|" + info.Extra + "|" + info.Goal + "|" + info.Phase;
            if (all == _shown || _board == null) return;
            var r = Realm.Read(info.Votes);
            if (r == null) return;
            _shown = all;
            int picked = info.Extra - 1;
            for (int i = 0; i < Realm.Count; i++)
            {
                bool next = picked >= 0 && Realm.Borders(picked, i) && !r.Tired[picked], fight = r.From == i || r.To == i;
                _rims[i].sharedMaterial = MonkeyAvatar.Dye(i == picked || fight ? new Color(1f, 0.84f, 0.3f) : next ? Color.Lerp(Of(r.Owner[i]), Color.white, 0.55f) : Of(r.Owner[i]));
                _names[i].SetLabel(Realm.Lands[i].Name + "\n" + r.Size(i) + (r.Owner[i] == Realm.Red && r.Tired[i] ? " zz" : ""));
                Army(i, r);
            }
            Orders(r, picked, info);
        }

        /// <summary>One tin monkey for every five soldiers of a kind.</summary>
        void Army(int i, Realm r)
        {
            string now = r.Owner[i] + "," + r.Men[i, 0] + "," + r.Men[i, 1] + "," + r.Men[i, 2];
            if (_was[i] == now) return;
            _was[i] = now;
            foreach (Transform t in _camps[i]) Destroy(t.gameObject);
            var dye = new Dictionary<string, Material> { { "Paint", MonkeyAvatar.Dye(Of(r.Owner[i])) } };
            int at = 0;
            for (int k = 2; k >= 0; k--)
                for (int n = r.Men[i, k]; n > 0 && at < 10; n -= 5, at++)
                {
                    var g = Make.Model(k == 0 ? "TinFoot" : k == 1 ? "TinBows" : "TinHorse", _camps[i], dye);
                    g.transform.localPosition = new Vector3((at % 5 - 2) * 0.15f, 0, 0.14f - at / 5 * 0.2f);
                    g.transform.localRotation = Quaternion.Euler(0, r.Owner[i] == Realm.Blue ? 215f : 35f, 0);
                    g.transform.localScale = Vector3.one * 1.25f;
                }
        }

        void Orders(Realm r, int picked, RoundInfo info)
        {
            _board.Clear();
            var ink = new Color(0.92f, 0.95f, 1f);
            _board.ContentLabel($"TURN {r.Turn}     GOLD {r.Gold[0]}  (+{r.Income(0)})     LANDS {r.Holds(0)} : {r.Holds(1)}", new Vector2(0, 0.56f), 0.085f, ink);
            _board.ContentLabel(info.Goal, new Vector2(0, 0.32f), 0.10f, new Color(1f, 0.85f, 0.3f));
            if (info.Phase != RoundPhase.Playing) return;
            if (r.Fighting)
            {
                bool ours = r.Owner[r.From] == Realm.Red;
                if (!ours && r.Owner[r.To] != Realm.Red) return;
                double odds = r.Odds(r.From, r.To);
                string whose = ours ? "Your" : "Their", other = ours ? "their" : "your";
                int win = (int)((ours ? odds : 1 - odds) * 100);
                _board.ContentLabel($"{whose} {r.Size(r.From)} against {other} {r.Size(r.To)}.  Without you: {win} %", new Vector2(0, 0.10f), 0.075f, ink);
                _board.AddButton("FIGHT IT YOURSELF", new Vector2(-0.86f, -0.38f), new Vector2(1.6f, 0.5f), () => Ask("fight"));
                _board.AddButton("LET THEM GET ON WITH IT", new Vector2(0.86f, -0.38f), new Vector2(1.6f, 0.5f), () => Ask("auto"));
                return;
            }
            if (r.Side != Realm.Red) return;
            if (picked >= 0)
            {
                _board.ContentLabel($"{Realm.Lands[picked].Name}: {r.Men[picked, 0]} foot, {r.Men[picked, 1]} bows, {r.Men[picked, 2]} horse", new Vector2(0, 0.10f), 0.075f, ink);
                for (int k = 0; k < 3; k++) { int t = k; _board.AddButton("+5 " + ((Troop)k).ToString().ToUpperInvariant() + "\n" + Realm.Price((Troop)k) + " gold", new Vector2(-1.14f + k * 1.14f, -0.22f), new Vector2(1.06f, 0.36f), () => Ask("buy " + t)); }
            }
            _board.AddButton("END TURN", new Vector2(0.4f, -0.68f), new Vector2(1.9f, 0.32f), () => Ask("end"));
            _board.AddButton("NEW WAR", new Vector2(-1.2f, -0.68f), new Vector2(0.95f, 0.32f), () => Ask("new"));
        }
    }
}
