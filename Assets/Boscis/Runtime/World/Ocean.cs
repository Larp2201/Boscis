using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;
using Rng = System.Random;

namespace Boscis
{
    /// <summary>
    /// What lies and lives in the water round the submarine, for the host: yellow packages on the bottom, sharks that circle you at the edge of your light before they
    /// come, and a whale that comes by every few minutes with its mouth open. Near the hatch under the submarine nothing follows you.
    /// </summary>
    public sealed class Ocean
    {
        const int Lying = 16, Sharks = 3;
        const float Home = 7f;          // this close to the hatch you're safe
        const float Bite = 1.5f, Calm = 1.9f, Hunt = 3.4f, Charge = 8.2f;

        readonly FreeRoam _mode;
        readonly SubMap _sub;
        readonly Rng _rng;
        readonly List<NetThing> _packs = new List<NetThing>();
        readonly Dictionary<int, List<Vector2>> _nets = new Dictionary<int, List<Vector2>>(); // (size, how deep) of everything somebody carries
        readonly List<Hunter> _sharks = new List<Hunter>();
        Hunter _whale;
        Vector3 _whaleTo;
        float _whaleAt = 50f, _fill, _look;

        enum Mind { Roam, Stalk, Charge, Leave }
        sealed class Hunter
        {
            public NetThing It;
            public Vector3 Go, Way = Vector3.forward;
            public Mind Mind;
            public Actor Prey;
            public float Left, Turn;
        }

        public Ocean(FreeRoam mode, SubMap sub, Rng rng)
        {
            _mode = mode; _sub = sub; _rng = rng;
            for (int i = 0; i < Lying; i++) Lay();
            for (int i = 0; i < Sharks; i++)
            {
                Vector3 at = Around(34f + i * 10f);
                var h = new Hunter { It = Make_(SpawnItem.Shark, at), Go = Around(40f) };
                _sharks.Add(h);
            }
        }

        static NetThing Make_(SpawnItem what, Vector3 at)
        {
            var go = Props.Build(what, at, Random.Range(0f, 360f));
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Prop, (ushort)what);
            t.Body = go.GetComponent<Rigidbody>();
            return t;
        }

        float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        /// <summary>Somewhere in the water, so far from the submarine.</summary>
        Vector3 Around(float far)
        {
            float a = R(0f, Mathf.PI * 2f);
            Vector3 p = new Vector3(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far);
            p.y = Mathf.Min(SubMap.Top - 6f, SubMap.Bed(p.x, p.z) + R(2.5f, 9f));
            return p;
        }

        // ------------------------------------------------------------ packages

        void Lay()
        {
            // The further out the deeper, and the deeper the better.
            for (int k = 0; k < 20; k++)
            {
                float a = R(0f, Mathf.PI * 2f), far = R(13f, SubMap.Far_ - 6f);
                Vector3 p = new Vector3(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far);
                RaycastHit hit;
                if (!Physics.Raycast(new Vector3(p.x, SubMap.Bed(p.x, p.z) + 9f, p.z), Vector3.down, out hit, 20f, Layers.WorldMask) || hit.normal.y < 0.6f) continue;
                if (_packs.Any(t => t != null && (t.transform.position - hit.point).sqrMagnitude < 36f)) continue;
                var size = Packages.Roll(_rng, -hit.point.y);
                var it = Make_(SpawnItem.Small + (byte)size, hit.point + Vector3.up * 0.25f);
                if (it.Body != null) { it.Body.useGravity = false; it.Body.linearDamping = 2.2f; it.Body.angularDamping = 2f; }
                _packs.Add(it);
                return;
            }
        }

        List<Vector2> Net(Actor a)
        {
            List<Vector2> l;
            if (!_nets.TryGetValue(a.Id, out l)) _nets[a.Id] = l = new List<Vector2>();
            return l;
        }

        /// <summary>Somebody puts a package into their net (-1: they've run out of air).</summary>
        public void Take(Actor who, NetAct a)
        {
            if (a.A < 0) { Lose(who); _mode.Taken(who, who.Body + Vector3.down); return; }
            var t = NetThing.Get(a.A);
            var net = Net(who);
            if (t == null || !_packs.Contains(t) || !who.Alive || net.Count >= Mathf.Min(a.B, 7) || (t.transform.position - who.Body).sqrMagnitude > 9f) return;
            net.Add(new Vector2(t.Variant - (int)SpawnItem.Small, -t.transform.position.y));
            _packs.Remove(t);
            Object.Destroy(t.gameObject);
            Tell(who, 0, 0f);
        }

        void Tell(Actor who, int sold, float deep) => who.Command(new NetAct { Kind = ActKind.Haul, A = Net(who).Count, B = sold, F = deep });

        void Lose(Actor who)
        {
            var net = Net(who);
            if (net.Count == 0) return;
            net.Clear();
            Tell(who, 0, 0f);
        }

        void Sell(Actor who, List<Vector2> what)
        {
            int coins = 0;
            float deep = 0f;
            foreach (var w in what) { coins += Packages.Worth((Packages.Size)(int)w.x, w.y); deep = Mathf.Max(deep, w.y); }
            int n = what.Count;
            what.Clear();
            Tell(who, n, deep);
            who.Reward(coins);
        }

        // ------------------------------------------------------------ every frame

        public void Tick(float dt)
        {
            foreach (var t in _packs)
                if (t != null && t.Body != null && t.HeldBy < 0) { bool dry = _sub.Dry(t.transform.position); t.Body.useGravity = dry; if (!dry) t.Body.AddForce(Vector3.down * 1.1f, ForceMode.Acceleration); }
            _look -= dt;
            if (_look <= 0f) { _look = 0.25f; Home_(); }
            _fill -= dt;
            if (_fill <= 0f) { _fill = 14f; _packs.RemoveAll(t => t == null); if (_packs.Count < Lying) Lay(); }
            foreach (var s in _sharks) if (s.It != null) Shark(s, dt);
            Whale(dt);
        }

        /// <summary>Back in the submarine: what's in the net turns into coins, and so does what you carry in with your hands.</summary>
        void Home_()
        {
            foreach (var a in _mode.People)
            {
                if (!a.Alive) { Lose(a); continue; }
                if (!_sub.Dry(a.Body)) continue;
                var net = Net(a);
                if (net.Count > 0) Sell(a, net);
            }
            for (int i = _packs.Count - 1; i >= 0; i--)
            {
                var t = _packs[i];
                if (t == null || t.HeldBy < 0 || !_sub.Dry(t.transform.position)) continue;
                var a = _mode.People.FirstOrDefault(x => x.Id == t.HeldBy);
                if (a == null || !_sub.Dry(a.Body)) continue;
                _packs.RemoveAt(i);
                var one = new List<Vector2> { new Vector2(t.Variant - (int)SpawnItem.Small, 15f) };
                Object.Destroy(t.gameObject);
                Sell(a, one);
            }
        }

        bool Swims(Actor a) => a != null && !a.Gone && a.Alive && !a.IsBot && !_sub.Dry(a.Body) && (a.Body - SubMap.Hatch).magnitude > Home;

        static bool Sees(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        void Shark(Hunter h, float dt)
        {
            Vector3 at = h.It.transform.position;
            h.Left -= dt;
            float pace = Calm;
            if (h.Mind != Mind.Roam && h.Mind != Mind.Leave && !Swims(h.Prey)) { h.Mind = Mind.Leave; h.Left = 6f; h.Go = Around(50f); }
            switch (h.Mind)
            {
                case Mind.Roam:
                    if ((h.Go - at).sqrMagnitude < 16f || h.Left < -30f) { h.Go = Around(R(18f, SubMap.Far_)); h.Left = 0f; }
                    foreach (var a in _mode.People)
                    {
                        if (!Swims(a)) continue;
                        // A full net smells, and a lamp shines a long way down here.
                        float from = 17f + Net(a).Count * 2.2f + ((a.Does & Doing.Torch) != 0 ? 5f : 0f);
                        if ((a.Body - at).sqrMagnitude > from * from || _sharks.Any(s => s != h && s.Prey == a && s.Mind != Mind.Leave) || !Sees(at, a.Body)) continue;
                        h.Prey = a; h.Mind = Mind.Stalk; h.Left = R(6f, 11f); h.Turn = _rng.Next(2) * 2 - 1;
                        break;
                    }
                    break;
                case Mind.Stalk:
                {
                    // Round and round you, where your light just doesn't reach any more, and closer every time.
                    Vector3 off = at - h.Prey.Body;
                    float ring = Mathf.Lerp(6.5f, 13f, Mathf.Clamp01(h.Left / 9f));
                    off.y *= 0.4f;
                    Vector3 round = Quaternion.Euler(0, h.Turn * 42f, 0) * off.normalized * ring;
                    h.Go = h.Prey.Body + round;
                    pace = Hunt;
                    if (h.Left > 0f) break;
                    h.Mind = Mind.Charge; h.Left = 4.5f;
                    Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 30, B = h.Prey.Id, P = Num.N(at) });
                    break;
                }
                case Mind.Charge:
                    h.Go = h.Prey.Body;
                    pace = Charge;
                    if ((at + h.It.transform.forward * 1.9f - h.Prey.Body).sqrMagnitude < Bite * Bite) { Eat(h); break; }
                    if (h.Left <= 0f) { h.Mind = Mind.Leave; h.Left = R(6f, 10f); h.Go = Around(45f); }
                    break;
                case Mind.Leave:
                    pace = Hunt;
                    if (h.Left <= 0f) { h.Mind = Mind.Roam; h.Prey = null; h.Left = 0f; }
                    break;
            }
            h.It.Anim = h.Mind == Mind.Charge ? NetThing.Mood.Angry : NetThing.Mood.None;
            Steer(h, pace, h.Mind == Mind.Charge ? 2.1f : 1.1f, 1.6f, dt);
        }

        void Eat(Hunter h)
        {
            var a = h.Prey;
            Lose(a);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 31, B = a.Id, F = h == _whale ? 1f : 0f, P = Num.N(a.Body) });
            _mode.Taken(a, h.It.transform.position);
            h.Mind = Mind.Leave; h.Left = 16f; h.Go = Around(55f);
        }

        /// <summary>Big things turn slowly, and go over what's in their way.</summary>
        static void Steer(Hunter h, float pace, float agile, float girth, float dt)
        {
            var t = h.It.transform;
            Vector3 want = (h.Go - t.position).normalized;
            RaycastHit hit;
            if (Physics.SphereCast(t.position, girth * 0.5f, h.Way, out hit, 3f + pace * 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) want = (want + hit.normal * 1.6f + Vector3.up * 0.4f).normalized;
            float low = SubMap.Bed(t.position.x, t.position.z) + girth;
            if (t.position.y < low) want = (want + Vector3.up * 0.9f).normalized;
            h.Way = Vector3.RotateTowards(h.Way, want, agile * dt, 0f).normalized;
            t.SetPositionAndRotation(t.position + h.Way * pace * dt, Quaternion.Slerp(t.rotation, Quaternion.LookRotation(h.Way), 1f - Mathf.Exp(-5f * dt)));
            h.It.Speed = pace;
        }

        void Whale(float dt)
        {
            if (_whale == null)
            {
                _whaleAt -= dt;
                if (_whaleAt > 0f) return;
                // Out of the dark on one side, past the window, into the dark on the other.
                float a = R(0f, Mathf.PI * 2f);
                Vector3 side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), across = new Vector3(-side.z, 0, side.x) * (18f + R(0f, 10f));
                Vector3 from = side * (SubMap.Far_ + 25f) + across + Vector3.up * R(-12f, -2f);
                _whaleTo = -side * (SubMap.Far_ + 30f) + across + Vector3.up * R(-12f, -2f);
                _whale = new Hunter { It = Make_(SpawnItem.Whale, from), Go = _whaleTo, Way = (_whaleTo - from).normalized };
                _whale.It.transform.rotation = Quaternion.LookRotation(_whale.Way);
                Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 32, P = Num.N(from * 0.5f) });
                return;
            }
            if (_whale.It == null) { _whale = null; _whaleAt = R(70f, 140f); return; }
            Vector3 at = _whale.It.transform.position, mouth = at + _whale.It.transform.forward * 10f;
            Actor prey = null;
            float near = 24f * 24f;
            foreach (var p in _mode.People)
            {
                if (!Swims(p)) continue;
                float d = (p.Body - mouth).sqrMagnitude;
                if (d < near && Vector3.Dot((p.Body - at).normalized, _whale.It.transform.forward) > 0.35f) { near = d; prey = p; }
            }
            _whale.Prey = prey;
            _whale.Go = prey != null ? prey.Body : _whaleTo;
            _whale.It.Anim = prey != null ? NetThing.Mood.Angry : NetThing.Mood.None;
            Steer(_whale, prey != null ? 5.2f : 3.6f, prey != null ? 0.5f : 0.25f, 5f, dt);
            if (prey != null && (mouth - prey.Body).sqrMagnitude < 3.2f * 3.2f) Eat(_whale);
            if ((at - _whaleTo).sqrMagnitude > 20f * 20f) return;
            Object.Destroy(_whale.It.gameObject);
            _whale = null;
            _whaleAt = R(80f, 160f);
        }

        /// <summary>For the playtest: where the nearest package is, and where the first shark is.</summary>
        public string Dev(Vector3 from)
        {
            var p = _packs.Where(t => t != null).OrderBy(t => (t.transform.position - from).sqrMagnitude).FirstOrDefault();
            string s = p == null ? "none" : $"{p.transform.position.x:0.0},{p.transform.position.y:0.0},{p.transform.position.z:0.0}";
            return s + "|" + string.Join(",", _sharks.Select(x => x.Mind.ToString()).ToArray()) + "|" + (_whale != null ? "whale" : "");
        }
    }

    /// <summary>A shark or the whale on everybody's screen: the tail that drives it, and the mouth.</summary>
    public sealed class SeaBeast : MonoBehaviour
    {
        NetThing _it;
        Transform _jaw, _tail, _fluke;
        float _open, _phase;
        bool _big;

        public static void On(GameObject go, bool big)
        {
            var b = go.AddComponent<SeaBeast>();
            b._big = big;
            foreach (var t in go.GetComponentsInChildren<Transform>())
            {
                if (t.name.EndsWith("_Jaw")) b._jaw = t;
                if (t.name.EndsWith("_Tail")) b._tail = t;
                if (t.name.EndsWith("_Fluke")) b._fluke = t;
            }
        }

        void Update()
        {
            if (_it == null) _it = GetComponent<NetThing>();
            if (_it == null) return;
            bool angry = (_it.Anim & NetThing.Mood.Angry) != 0;
            _phase += Time.deltaTime * (_big ? 1.1f : 2.2f + _it.Speed * 0.85f);
            _open = Mathf.MoveTowards(_open, angry ? 1f : _big ? 0.05f : 0.12f + 0.06f * Mathf.Sin(_phase * 0.4f), Time.deltaTime * (_big ? 0.7f : 2.4f));
            // Sharks swing their tail from side to side, whales up and down.
            float s = Mathf.Sin(_phase), c = Mathf.Sin(_phase - 1.1f);
            if (_tail != null) _tail.localRotation = _big ? Quaternion.Euler(s * 11f, 0, 0) : Quaternion.Euler(0, s * 14f, 0);
            if (_fluke != null) _fluke.localRotation = _big ? Quaternion.Euler(c * 18f, 0, 0) : Quaternion.Euler(0, c * 24f, 0);
            if (_jaw != null) _jaw.localRotation = Quaternion.Euler(_open * (_big ? 34f : 38f), 0, 0);
        }
    }
}

namespace Boscis
{
    /// <summary>The last thing you see out there: the mouth, open, and then shut.</summary>
    public sealed class Swallow : MonoBehaviour
    {
        const float Long = 1.1f;
        Transform _it, _jaw, _dark;
        float _t;
        bool _big, _shut;

        public static void Show(int who, Vector3 at, bool big)
        {
            var g = Game.Instance;
            for (int i = 0; i < 24; i++) Gore.Bubble(at + Random.insideUnitSphere * 0.6f, Vector3.up * Random.Range(0.5f, 1.6f) + Random.insideUnitSphere, Random.Range(0.02f, 0.06f), 2.5f);
            Sfx.Play(Sfx.Bubbles, at, 1f);
            if (who != g.MyId) { Sfx.Play(Sfx.Scream, at, 0.7f); return; }
            var go = new GameObject("Swallow");
            go.transform.SetParent(g.Player.Camera.transform, false);
            var s = go.AddComponent<Swallow>();
            s._big = big;
            s._it = new GameObject("It").transform;
            s._it.SetParent(go.transform, false);
            Make.Model(big ? "DeepWhale" : "KillerShark", s._it);
            foreach (var t in s._it.GetComponentsInChildren<Transform>()) if (t.name.EndsWith("_Jaw")) s._jaw = t;
            s._it.localRotation = Quaternion.Euler(0, 180f, 0);
            Layers.SetRecursive(go, Layers.HudOnly);
            s.Update();
            Sfx.Play(Sfx.Jump, g.Player.HeadPosition, 1f);
            g.Player.Buzz(1f, 0.9f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / 0.55f), come = k * k;
            float nose = _big ? 12f : 2.6f;
            _it.localPosition = new Vector3(Mathf.Sin(_t * 31f) * 0.03f, _big ? -1.2f : -0.15f, Mathf.Lerp(nose * 2.4f, nose * 0.82f, come));
            if (_jaw != null) _jaw.localRotation = Quaternion.Euler(_t < 0.62f ? 40f * Mathf.Min(1f, _t * 4f) : Mathf.Lerp(40f, 0f, (_t - 0.62f) * 9f), 0, 0);
            if (_t > 0.68f && !_shut) { _shut = true; Sfx.Play(Sfx.Rip, transform.position, 1f); }
            if (_t > Long) Destroy(gameObject);
        }
    }
}
