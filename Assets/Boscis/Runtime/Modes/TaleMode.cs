using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The story of the open world, for whoever's the host: one mission at a time (Core/Tale.cs), everybody in the room helps. Go to the gang to start the next one.
    /// Also the small favours in the street, which are worth some respect.
    /// </summary>
    public partial class IslandMode
    {
        /// <summary>For the automatic playtest: missions done, the mission and the step you're on.</summary>
        public static int TaleDone, TaleAt, TaleStep;
        public static bool TaleOn => (Game.Instance.Mode as IslandMode)?._on ?? false;
        int _step, _hits;
        bool _on, _failed, _rerun;
        int _endWas;
        float _left, _still, _beatFor, _again;
        string _film = "";
        int _films;
        Vector3 _spot;
        readonly List<Vector3> _bits = new List<Vector3>();
        readonly List<RunnerBot> _foes = new List<RunnerBot>();
        RunnerBot _runs;
        List<Vector3> _planted;
        static SaveData Kept => Save.Data;
        Scene Now1 { get { var s = Tale.Of(TaleAt, (byte)Kept.TaleEnd); return _on && _step < s.Length ? s[_step] : null; } }

        void TaleBegins() { TaleDone = Mathf.Clamp(Kept.Tale, 0, Tale.Gold); TaleAt = Tale.Next(TaleDone); TaleStep = 0; _on = _rerun = false; _film = ""; _films = 0; }

        static Vector3 Place(string name) { Vector3 p; return IslandMap.Spots.TryGetValue(name, out p) ? p : IslandMap.Spots["town"]; }
        /// <summary>Where the next mission starts: with the gang.</summary>
        static Vector3 Desk(int mission) => Place(mission == 1 ? "town" : mission == 2 ? "bureau" : Tale.Home(mission));

        void TaleMarks(List<string> to)
        {
            if (IslandMap.Spots.Count == 0) return;
            var s = Now1;
            to.Add(Mark("way-tale", TaleAt, new Vector3(_on ? _step + 1 : 0, Kept.TaleEnd, Mathf.Round(_left))));
            if (_rerun) to.Add(Mark("way-again", 1, Vector3.zero));
            if (_film != "") to.Add(Mark("way-film" + _film, _films, Vector3.zero));
            if (TaleAt == 0) return;
            if (!_on) { to.Add(Mark("talestart", -1, Desk(TaleAt))); return; }
            if (s == null) return;
            if (s.Do == Deed.Choose) { to.Add(Mark("taleblue", -1, _spot + Vector3.left * 5f)); to.Add(Mark("talered", -1, _spot + Vector3.right * 5f)); return; }
            if (s.Do == Deed.Chase && _runs != null) { to.Add(Mark("talego", -1, _runs.transform.position)); return; }
            if (s.Do == Deed.Take || s.Do == Deed.Plant) foreach (var b in _bits) to.Add(Mark(s.Do == Deed.Take ? Thing(s.At) : "talebomb", -1, b));
            if (s.Do != Deed.Lose) to.Add(Mark("talego", -1, _spot));
        }

        static string Thing(string at) => at.StartsWith("bank") ? "lootgold" : at.StartsWith("junkyard") ? "lootblue" : at == "bureauin" || at == "southroad" || at == "lastshop" ? "lootcash" : "talebox";

        IEnumerable<Actor> Alive => People.Where(a => a.Alive);
        void Tell1(string text, float seconds = 4f) { foreach (var a in People) a.Hud(text, seconds); }

        void Start1(int mission)
        {
            var c = Tale.Get(mission);
            if (c == null) return;
            TaleAt = mission; _on = true; _step = -1; _failed = false;
            Tell1(c.Name + "\n" + c.Say, 6f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(Desk(mission)) });
            // A new part of the story: a look at where it happens.
            int part = mission == 1 ? 1 : mission == 9 ? 2 : mission == 17 ? 3 : mission == 25 ? 4 : 0;
            if (part > 0 && !_rerun) { _film = "arc" + part; _films++; }
            // These begin somewhere else than where you were.
            if (mission == 1) Bring1("boat3"); else if (mission == 17) Bring1("washup");
            Step();
        }

        void Bring1(string where) { int i = 0; foreach (var a in Alive.ToList()) { Vector3 p, w = Place(where) + Quaternion.Euler(0, i++ * 70f, 0) * Vector3.forward * 1.6f; Put(a, GameMap.NavPoint(w, 4f, out p) ? p + Vector3.up * 0.1f : w); } }

        void Clean()
        {
            foreach (var b in _foes) if (b != null) Dismiss(b, b.Actor.Alive ? 1f : 10f);
            _foes.Clear(); _bits.Clear(); _planted = null;
            if (_runs != null) Dismiss(_runs, 4f);
            _runs = null;
        }

        void Step() { _step++; Again(); }

        /// <summary>This step from the start.</summary>
        void Again()
        {
            Clean();
            TaleStep = _step; _hits = 0; _still = _beatFor = 0f; _failed = false;
            var s = Now1;
            if (s == null) { Done(); return; }
            _left = s.Seconds;
            _spot = s.Do == Deed.Lose ? (Alive.FirstOrDefault() ?? First).Body : Place(s.At);
            if (s.Do == Deed.Take || s.Do == Deed.Plant)
                for (int i = 0; i < s.Many; i++)
                {
                    float r = s.At.EndsWith("in") || s.Many < 3 ? 1.7f : 4.2f;
                    Vector3 p = _spot + Quaternion.Euler(0, i * 360f / s.Many + 20f, 0) * Vector3.forward * (r + i % 2 * r * 0.35f), q;
                    _bits.Add(GameMap.NavPoint(p, 1.6f, out q) ? q : _spot + Quaternion.Euler(0, i * 77f, 0) * Vector3.forward * 0.8f);
                }
            if (s.Do == Deed.Lose) foreach (var a in Alive.ToList()) Wanted(a, s.Many, s.Say);
            else Tell1(s.Say, 4f);
            Show();
        }

        void Fail(string why)
        {
            if (_failed) return;
            _failed = true; _again = 3f;
            Tell1(why + "\nOnce more", 2.8f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 3, P = Num.N(_spot) });
        }

        void Done()
        {
            var c = Tale.Get(TaleAt);
            int was = TaleAt;
            if (_rerun)
            {
                EndRerun();
                Tell1(c.Name + ": done again!", 3.5f);
                return;
            }
            _on = false; TaleStep = 0;
            TaleDone = Mathf.Max(TaleDone, was);
            Kept.Tale = TaleDone; Save.Flush();
            foreach (var a in People) { if (c.Pay > 0) { a.Pay(c.Pay, ""); a.Reward(60 + c.Arc * 20, c.Name + ": done!\n+$" + c.Pay); } if (c.Broke) { a.Command(new NetAct { Kind = ActKind.Cash, A = -Underworld.MostCash * 2 }); a.Pay(Tale.LeftOver, ""); a.Give(WeaponId.Pistol, true); } }
            if (c.Prize != "") { SpawnItem item; if (System.Enum.TryParse(c.Prize, out item)) { var ride = Bring(item, Place(Tale.Home(was)) + new Vector3(3f, 0.2f, 1.5f), 0f); var car = Car.Of(ride); _bought.Add(ride); if (car != null) Debug.Log("[Boscis] prize " + item); } }
            string film = was == Tale.Last ? Kept.TaleEnd == Tale.Alone ? "alone" : "gang" : c.Film;
            if (film != "") { _film = film; _films++; }
            TaleAt = Tale.Next(TaleDone);
            Show();
            // Washed up: no way back to the start of that one.
            if (was == 16) StartCoroutine(Later(9.5f, () => { if (!_on && Playing) Start1(17); }));
            if (was == 1) StartCoroutine(Later(7f, () => { if (Playing) Bring1("bureau"); }));
        }

        /// <summary>From a computer in a hideout: do a mission you've done again. No money, and nothing in the story changes. 0 = stop it.</summary>
        void Rerun(Actor who, int mission)
        {
            if (mission == 0) { if (_rerun) { EndRerun(); Tell1("Stopped", 2f); } return; }
            if (_on) { who.Hud("Finish this one first", 2.5f); return; }
            if (mission < 1 || mission > TaleDone) { who.Hud("This room's host hasn't done that one yet", 3f); return; }
            _rerun = true; _endWas = Kept.TaleEnd;
            Start1(mission);
        }

        void EndRerun()
        {
            Clean();
            _on = _rerun = false; TaleStep = 0; _step = 0;
            Kept.TaleEnd = (byte)_endWas; Save.Flush();
            TaleAt = Tale.Next(TaleDone);
            Show();
        }

        // ---------------------------------------------------------------- the third island

        /// <summary>The third island is private until you've been through the whole story. While a mission happens there (or starts there) it's open.</summary>
        bool Welcome
        {
            get
            {
                if (TaleDone >= Tale.Last || TaleAt == 0) return true;
                if (!_on) return IslandMap.Paradise(Desk(TaleAt));
                foreach (var s in Tale.Of(TaleAt, (byte)Kept.TaleEnd)) if (s.At != "" && IslandMap.Paradise(Place(s.At))) return true;
                return false;
            }
        }
        public static int Turned;
        float _guard;

        void Guard(float dt)
        {
            if (IslandMap.Spots.Count == 0 || (_guard -= dt) > 0f) return;
            _guard = 1f;
            if (Welcome) return;
            foreach (var a in Alive.ToList())
            {
                if (a.IsBot || !IslandMap.Paradise(a.Body)) continue;
                var ride = Car.Of(a);
                if (ride != null) ride.Sit(a, false, Vector3.zero);
                Vector3 p, w = Place("harbour");
                Put(a, GameMap.NavPoint(w, 5f, out p) ? p + Vector3.up * 0.1f : w);
                a.Hud("PRIVATE ISLAND\nIt opens when you've beaten the story", 4.5f);
                Turned++;
            }
        }

        RunnerBot Foe(Scene s, Vector3 at, int i)
        {
            WeaponId[] arms = s.Foes >= 3 ? new[] { WeaponId.Pistol, WeaponId.Smg, WeaponId.Rifle } : new[] { WeaponId.Knife, WeaponId.Pistol, WeaponId.Bat, WeaponId.Pistol };
            Vector3 p;
            if (!GameMap.NavPoint(at, 4f, out p)) p = _spot;
            var b = SpawnAs(p + Vector3.up * 0.1f, s.Foes == 0 ? Nightlife.Looks + Rng.Next(100) : BotLook.Police + (s.Foes == 3 ? 20 : s.Foes == 1 ? 40 : s.Foes == 2 ? 60 : 0) + Rng.Next(20), arms[i % arms.Length]);
            b.Skill = s.Foes >= 3 ? 0.5f : 0.4f;
            b.Goal = p;
            _foes.Add(b);
            return b;
        }

        void Story(float dt)
        {
            if (IslandMap.Spots.Count == 0 || TaleAt == 0) return;
            if (!_on)
            {
                Vector3 desk = Desk(TaleAt);
                _still = Alive.Any(a => (a.Body - desk).sqrMagnitude < 6f && !_now.Any(t => t.Who == a)) ? _still + dt : 0f;
                if (_still > 1.2f) { _still = 0f; Start1(TaleAt); }
                return;
            }
            if (_failed) { _again -= dt; if (_again <= 0f) Again(); return; }
            var s = Now1;
            if (s == null) return;
            var near = Alive.OrderBy(a => (a.Body - _spot).sqrMagnitude).FirstOrDefault();
            if (near == null) return;
            float far = (near.Body - _spot).magnitude, flat = new Vector2(near.Body.x - _spot.x, near.Body.z - _spot.z).magnitude;
            if (_left > 0f && s.Do != Deed.Hold) { float was = _left; _left -= dt; if (_left <= 0f) { Fail("Too slow!"); return; } if ((int)was != (int)_left && ((int)_left % 10 == 0 || _left < 5f)) _changed = true; }
            foreach (var b in _foes) if (b != null && b.Actor.Alive && s.Do != Deed.Sneak) { var t = Nearest(b.transform.position, x => !x.IsBot); b.Foe = t != null && (t.Body - b.transform.position).sqrMagnitude < 45f * 45f ? t : null; }
            switch (s.Do)
            {
                case Deed.Go: if (far < 5f) Step(); return;
                case Deed.Drive: { var c = Car.Of(near); if (flat < 10f && c != null && c.Kind != RideKind.Boat) Step(); else if (flat < 6f && c == null && Every(6f)) near.Hud("In something with wheels!", 2f); return; }
                case Deed.Sail: { var c = Alive.FirstOrDefault(a => { var r = Car.Of(a); return r != null && r.Kind == RideKind.Boat && (a.Body - _spot).sqrMagnitude < 60f * 60f; }); if (c != null) Step(); return; }
                case Deed.Fly: if (flat < 45f) Step(); return;
                case Deed.Take:
                    for (int i = _bits.Count - 1; i >= 0; i--)
                    {
                        Vector3 b = _bits[i];
                        if (!Alive.Any(a => (a.Body - b).sqrMagnitude < 1.5f || (a.LeftHand - b).sqrMagnitude < 0.3f || (a.RightHand - b).sqrMagnitude < 0.3f)) continue;
                        _bits.RemoveAt(i);
                        G.Emit(new NetAct { Kind = ActKind.Sound, A = 28, P = Num.N(b) });
                        _changed = true;
                    }
                    if (_bits.Count == 0) Step();
                    return;
                case Deed.Fight:
                    if (_foes.Count == 0) { if (far < 55f) for (int i = 0; i < s.Many; i++) Foe(s, _spot + Quaternion.Euler(0, i * 360f / s.Many, 0) * Vector3.forward * (3f + i % 3 * 2f), i); return; }
                    if (_foes.All(b => b == null || !b.Actor.Alive)) Step();
                    return;
                case Deed.Hold:
                    if (far > 30f) return;
                    if (_foes.Count(b => b != null && b.Actor.Alive) < s.Many && _foes.Count < 24 && (_beatFor -= dt) <= 0f) { _beatFor = 2.5f; Foe(s, _spot + Quaternion.Euler(0, Rng.Next(360), 0) * Vector3.forward * 20f, _foes.Count); }
                    { float was = _left; _left -= dt; if ((int)was != (int)_left && (int)_left % 5 == 0) _changed = true; if (_left <= 0f) Step(); }
                    return;
                case Deed.Lose: _beatFor += dt; if (_beatFor > 4f && People.All(a => Of(a).Heat.Stars == 0)) Step(); return;
                case Deed.Plant:
                    if (_planted != null)
                    {
                        if (far < 15f && _bits.Count == 0) { if (Every(5f)) Tell1("Get away from it!", 2f); return; }
                        foreach (var b in _planted) Boom(null, b + Vector3.up * 0.4f, 90, 6f);
                        _planted = null; Step();
                        return;
                    }
                    if (_bits.Count == 0) { _planted = new List<Vector3>(); for (int i = 0; i < s.Many; i++) _planted.Add(_spot + Quaternion.Euler(0, i * 360f / s.Many, 0) * Vector3.forward * 2f); return; }
                    {
                        int k = _bits.FindIndex(b => Alive.Any(a => (a.Body - b).sqrMagnitude < 2.2f));
                        _still = k >= 0 ? _still + dt : 0f;
                        if (_still < 1.6f) return;
                        _still = 0f; G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(_bits[k]) }); _bits.RemoveAt(k); _changed = true;
                        if (_bits.Count == 0) Tell1("Now run!", 2.5f);
                    }
                    return;
                case Deed.Sneak:
                    if (_foes.Count == 0) { if (far < 60f && far > 14f) for (int i = 0; i < s.Many; i++) Foe(s, _spot + Quaternion.Euler(0, i * 360f / s.Many + 45f, 0) * Vector3.forward * (7f + i % 2 * 4f), i); else if (far < 4f) Step(); return; }
                    foreach (var b in _foes)
                    {
                        if (b == null || !b.Actor.Alive) continue;
                        if (Rng.NextDouble() < dt * 0.25f) b.Goal = _spot + Quaternion.Euler(0, Rng.Next(360), 0) * Vector3.forward * (5f + Rng.Next(7));
                        foreach (var a in Alive)
                        {
                            Vector3 d = a.Body - b.Actor.Head; float m = d.magnitude;
                            if (m > 11f || a.Unseen || m > 2.2f && Vector3.Dot(b.transform.forward, d / m) < 0.35f || !Sees(b, a)) continue;
                            _hits++; if (_hits < 12) continue;      // a moment, not a glimpse
                            foreach (var o in _foes) if (o != null) o.Foe = a;
                            Fail("They saw you!");
                            return;
                        }
                    }
                    if (far < 4f) Step();
                    return;
                case Deed.Chase:
                    if (_runs == null) { if (_hits > 0) { Step(); return; } if (far < 45f) { _hits = 1; _runs = Passenger(Round(_spot, 5f)); _runs.SpeedScale = 1.2f; } return; }
                    _runs.Threat = near.Body;
                    if (Every(0.7f)) _changed = true;
                    if (!_runs.Actor.Alive || Alive.Any(a => Touches(a, _runs.Actor))) { _runs.Threat = null; _runs.Act = Gesture.Beg; Step(); }
                    return;
                case Deed.Choose:
                    if ((near.Body - _spot - Vector3.left * 5f).sqrMagnitude < 5f) Pick(Tale.Alone); else if ((near.Body - _spot - Vector3.right * 5f).sqrMagnitude < 5f) Pick(Tale.Gang);
                    return;
            }
        }

        void Pick(byte end) { Kept.TaleEnd = end; Tell1(end == Tale.Alone ? "\"Good. Don't tell anybody.\"" : "Splash. Nobody's calling you now.", 4f); Step(); }

        float _every;
        bool Every(float seconds) { if (Time.time < _every) return false; _every = Time.time + seconds; return true; }

        /// <summary>For the automatic playtest: 'at 5' (mission 5 is next), 'start', 'step', 'spot' (you go there), 'end 1', 'film alone', 'favour'.</summary>
        public void DevTale(string what)
        {
            var w = what.Split(' ');
            if (w[0] == "at") { Clean(); _on = false; TaleDone = int.Parse(w[1]) - 1; Kept.Tale = TaleDone; TaleAt = Tale.Next(TaleDone); Show(); }
            if (w[0] == "start") Start1(TaleAt);
            if (w[0] == "step" && _on) { foreach (var a in People) Of(a).Heat.Clear(); Step(); }
            if (w[0] == "end") { Kept.TaleEnd = int.Parse(w[1]); Show(); }
            if (w[0] == "film") { _film = w[1]; _films++; Show(); }
            if (w[0] == "spot") foreach (var a in Alive.ToList()) Put(a, _on ? _spot + Vector3.up * 0.2f : Desk(TaleAt) + Vector3.up * 0.2f);
            if (w[0] == "favour") { _favourIn = 0f; }
        }

        // ---------------------------------------------------------------- a favour

        static readonly string[] Wishes = { "Got a sandwich?\nTake me to a food shop and buy me something", "You got a vape, mate?\nTake me to a food shop, they've got them", "Haven't eaten since yesterday.\nBuy me something?" };
        RunnerBot _asks;
        Actor _friend;
        float _favourIn = 50f, _patience;
        public static int Favours;

        /// <summary>Now and then somebody in the street walks up to you and asks for something. Walk on and they give up.</summary>
        void Favour(float dt)
        {
            if (_asks == null)
            {
                if ((_favourIn -= dt) > 0f || _on) return;
                _favourIn = 15f;
                foreach (var a in Alive)
                {
                    if (Of(a).Heat.Stars > 0 || Car.Of(a) != null || _now.Any(t => t.Who == a)) continue;
                    var b = _folk.FirstOrDefault(x => x != null && x.Actor.Alive && x.Riding == null && !x.Limp && x.Threat == null && !_now.Any(t => t.Folk.Contains(x)) && (x.transform.position - a.Body).sqrMagnitude < 40f * 40f);
                    if (b == null) continue;
                    _asks = b; _friend = a; _patience = 90f; _hello = false;
                    return;
                }
                return;
            }
            _patience -= dt;
            float far = _friend == null || _friend.Gone ? 999f : (_friend.Body - _asks.transform.position).magnitude;
            if (_patience <= 0f || far > 55f || !_asks.Actor.Alive || !_friend.Alive || Of(_friend).Heat.Stars > 0) { NoFavour(far < 55f && _hello ? "\"Never mind then\"" : ""); return; }
            _asks.Goal = far > 2.2f ? _friend.Body : (Vector3?)null;
            _asks.Watch = _friend.Head;
            if (!_hello && far < 3f) { _hello = true; _patience = 150f; _asks.Act = Gesture.Wave; _friend.Hud("\"" + Wishes[Rng.Next(Wishes.Length)] + "\"", 6f); var one = _asks; StartCoroutine(Later(2f, () => { if (one != null) one.Act = Gesture.None; })); }
        }
        bool _hello;
        void NoFavour(string say) { if (say != "" && _friend != null) _friend.Hud(say, 2f); if (_asks != null) { _asks.Goal = null; _asks.Act = Gesture.None; } _asks = null; _friend = null; _favourIn = 100f + Rng.Next(80); }

        /// <summary>You bought something to eat: if somebody's waiting for it next to you, it's theirs.</summary>
        bool Treat(Actor who)
        {
            if (_asks == null || who != _friend || !_hello || (_asks.transform.position - who.Body).sqrMagnitude > 144f) return false;
            Favours++;
            _asks.Act = Gesture.Eat;
            var one = _asks; StartCoroutine(Later(4f, () => { if (one != null) one.Act = Gesture.None; }));
            who.Command(new NetAct { Kind = ActKind.Cash, B = Respect.Favour, S = "\"You're a legend!\"" });
            _asks.Goal = null; _asks = null; _friend = null; _favourIn = 120f;
            return true;
        }
    }
}
