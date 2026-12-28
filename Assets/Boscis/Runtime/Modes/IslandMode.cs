using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Open World: Banana Island and its jobs. Stand on a yellow sign for a moment and the job is yours. Everybody does their own,
    /// or helps somebody else: a piano is carried better by two.
    /// </summary>
    public partial class IslandMode : PartyMode
    {
        protected override int Fill => 9;
        protected override float CountdownTime => 3f;
        protected override float Length => 2700f;

        sealed class Task1
        {
            public Actor Who;
            public Job Job;
            public int Number, At;
            public float Left, Slow;
            public readonly List<NetThing> Things = new List<NetThing>();
            public readonly List<RunnerBot> Folk = new List<RunnerBot>();
            public readonly HashSet<int> Got = new HashSet<int>();
            public Vector3 Was;
        }
        readonly List<Task1> _now = new List<Task1>();
        readonly HashSet<int> _done = new HashSet<int>();
        readonly Dictionary<Actor, float> _stands = new Dictionary<Actor, float>();
        /// <summary>For the automatic playtest.</summary>
        public static int Finished, Taken;

        protected override void Setup()
        {
            Tell();
            Finished = Taken = 0;
            _bus = new BusLine(this, Map);
            foreach (var j in IslandMap.Jobs)
            {
                Vector3 at;
                if (j.Kind == JobKind.Carry && (!GameMap.NavPoint(j.To, 3f, out at) || new Vector2(at.x - j.To.x, at.z - j.To.z).magnitude > 2.2f)) Debug.LogError($"[Boscis] CUTOFF nobody can bring anything to {j.To} ({j.Name})");
            }
            foreach (var a in Actors) { a.Give(WeaponId.None, true); a.Hud($"BANANA ISLAND\nYour watch has a map: jobs, shops, and people\nyou shouldn't rob. X gives you a bag.", 7f); }
            foreach (var p in Map.Garage) Bring(p.Item, p.At.position, p.At.rotation.eulerAngles.y);
            Begins();
            TaleBegins();
            Show();
        }

        NetThing Bring(SpawnItem item, Vector3 at, float yaw)
        {
            var go = Props.Build(item, at + Vector3.up * 0.05f, yaw);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Prop, (byte)item);
            t.Body = go.GetComponent<Rigidbody>();
            return t;
        }

        void Tell() => Info.Goal = $"Jobs done: {_done.Count} / {IslandMap.Jobs.Count}";

        /// <summary>A few signs at a time, all over the islands. One done: another one turns up somewhere else.</summary>
        const int AtOnce = 7;
        bool Offered(int job)
        {
            if (_done.Contains(job) || _now.Any(t => t.Number == job)) return false;
            int seen = 0, all = IslandMap.Jobs.Count;
            for (int k = 0; k < all && seen < AtOnce; k++)
            {
                int i = all % 7 == 0 ? k : k * 7 % all;
                if (_done.Contains(i)) continue;
                if (i == job) return true;
                seen++;
            }
            return false;
        }

        void Show()
        {
            Info.Options.Clear();
            for (int i = 0; i < IslandMap.Jobs.Count; i++)
                if (Offered(i)) Info.Options.Add(Mark("job" + i, -1, IslandMap.Jobs[i].From));
            foreach (var t in _now)
            {
                var j = t.Job;
                int me = t.Who.Id;
                if (j.Kind == JobKind.Carry || j.Kind == JobKind.Reach) Info.Options.Add(Mark("goal", me, j.To));
                else if (j.Kind == JobKind.Rings && t.At < j.Way.Length) Info.Options.Add(Mark("hoop", me, j.Way[t.At]));
                else if (j.Kind == JobKind.Gather) { for (int i = 0; i < j.Way.Length; i++) if (!t.Got.Contains(i)) Info.Options.Add(Mark("nana", me, j.Way[i])); }
                else if (j.Kind == JobKind.Taxi) Info.Options.Add(Mark("goal", me, t.At == 0 && t.Folk.Count > 0 && t.Folk[0] != null ? t.Folk[0].transform.position : j.To));
                else if (j.Kind == JobKind.Bus) { var ride = Car.Of(t.Who); foreach (var s in Map.Stops) if (ride != null) Info.Options.Add(Mark("goal", me, s.Wait)); if (ride == null) Info.Options.Add(Mark("goal", me, j.To)); }
                else if (j.Kind == JobKind.Pins) Info.Options.Add(Mark("goal", me, j.To));
                else if (j.Kind == JobKind.Catch) foreach (var b in t.Folk) if (b != null && !t.Got.Contains(b.Actor.Id)) Info.Options.Add(Mark("prey", me, b.transform.position));
            }
            Life(Info.Options);
            TaleMarks(Info.Options);
            Dirty();
        }

        // ---------------------------------------------------------------- taking one, finishing one

        void Take(Actor a, int number)
        {
            var j = IslandMap.Jobs[number];
            var t = new Task1 { Who = a, Job = j, Number = number, Left = j.Seconds };
            Vector3 beside = j.From + (Map.Centre - j.From).normalized * 0.2f + Vector3.up * 0.15f;
            Vector3 p;
            if (GameMap.NavPoint(j.From + Vector3.right * 1.6f, 2f, out p)) beside = p + Vector3.up * 0.15f;
            switch (j.Kind)
            {
                case JobKind.Carry: t.Things.Add(Bring(j.Item, beside, 0f)); t.Was = beside; break;
                case JobKind.Taxi: t.Folk.Add(Passenger(beside)); break;
                case JobKind.Catch: for (int i = 0; i < j.Many; i++) { var b = Passenger(Round(j.To, 9f)); b.SpeedScale = 1.15f; t.Folk.Add(b); } break;
                case JobKind.Pins:
                    for (int row = 0; row < 4; row++) for (int k = 0; k <= row; k++) t.Things.Add(Bring(SpawnItem.Pin, j.To + new Vector3((k - row * 0.5f) * 0.42f, 0, -row * 0.38f), 0f));
                    Bring(SpawnItem.BowlingBall, beside, 0f);
                    break;
            }
            if (j.Kind == JobKind.Bus) { int had; _bus.Brought.TryGetValue(a, out had); t.At = had; }
            _now.Add(t);
            a.Team = (byte)(number + 1);
            a.Hud($"{j.Name}\n{j.Say}", 4.5f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(a.Body) });
            Taken++;
            Show();
        }

        RunnerBot Passenger(Vector3 at)
        {
            var b = SpawnBot(at);
            return b.Bot;
        }

        void Over(Task1 t, bool good, string why)
        {
            _now.Remove(t);
            t.Who.Team = 0;
            if (good)
            {
                _done.Add(t.Number);
                Finished++;
                t.Who.Score++;
                int extra = Mathf.RoundToInt(t.Job.Pay * 0.5f * Mathf.Clamp01(t.Left / t.Job.Seconds));
                t.Who.Pay(Underworld.Wages(t.Job.Pay), "");
                t.Who.Reward(t.Job.Pay + extra, $"{t.Job.Name}: done!\n+${Underworld.Wages(t.Job.Pay)}");
                foreach (var a in People) if (a != t.Who) a.Hud($"{t.Who.Name} did {t.Job.Name}", 1.8f);
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(t.Who.Body) });
            }
            else t.Who.Hud($"{t.Job.Name}\n{why}", 2.5f);
            var things = t.Things.ToList();
            var folk = t.Folk.ToList();
            StartCoroutine(Later(good ? 6f : 1f, () =>
            {
                foreach (var x in things) if (x != null) { if (x.HeldBy >= 0) continue; Destroy(x.gameObject); }
                foreach (var b in folk) if (b != null) { b.Threat = null; b.Goal = null; b.SpeedScale = 1f; }
            }));
            Tell();
            Show();
            if (_done.Count >= IslandMap.Jobs.Count) { _done.Clear(); foreach (var a in People) a.Reward(250, "EVERY JOB ON THE ISLANDS IS DONE!"); Tell(); Show(); }
        }

        BusLine _bus;
        public override void BroughtByBus(Actor who, int n)
        {
            foreach (var t in _now.ToList())
            {
                if (t.Who != who || t.Job.Kind != JobKind.Bus) continue;
                if (n - t.At >= t.Job.Many) Over(t, true, "");
                else who.Hud($"{n - t.At} / {t.Job.Many}", 1.5f);
                return;
            }
        }

        protected override void Tick(float dt)
        {
            _bus.Tick(dt, People);
            Living(dt);
            Story(dt);
            Guard(dt);
            Favour(dt);
            foreach (var a in People.ToList())
            {
                if (!a.Alive || _now.Any(t => t.Who == a)) { _stands[a] = 0f; continue; }
                int near = -1;
                for (int i = 0; i < IslandMap.Jobs.Count; i++)
                {
                    Vector3 d = a.Body - IslandMap.Jobs[i].From;
                    if (d.x * d.x + d.z * d.z < 1.3f && Mathf.Abs(d.y) < 2f && Offered(i)) near = i;
                }
                float s;
                _stands.TryGetValue(a, out s);
                _stands[a] = s = near >= 0 ? s + dt : 0f;
                if (s > 1f) { _stands[a] = 0f; Take(a, near); }
            }
            foreach (var t in _now.ToList())
            {
                if (t.Who.Gone) { Over(t, false, ""); continue; }
                t.Left -= dt;
                if (t.Left <= 0f) { Over(t, false, "Too slow!"); continue; }
                Do(t, dt);
                if (!Playing) return;
            }
            if (Now(dt, 0.6f)) { if (_now.Any(t => t.Job.Kind == JobKind.Taxi || t.Job.Kind == JobKind.Catch || t.Job.Kind == JobKind.Bus)) Show(); Info.Hazard = _now.Count > 0 ? _now[0].Left : 0f; }
        }

        void Do(Task1 t, float dt)
        {
            var j = t.Job;
            var a = t.Who;
            switch (j.Kind)
            {
                case JobKind.Carry:
                {
                    var x = t.Things[0];
                    if (x == null) { Over(t, false, "It's gone!"); return; }
                    Vector3 p = x.Centre, v = (p - t.Was) / Mathf.Max(0.001f, dt);
                    t.Was = p;
                    // Smoothed: how fast it was a moment ago, and it isn't any more.
                    float speed = Mathf.Min(30f, v.magnitude);
                    if (j.Fragile && x.HeldBy < 0 && t.Slow > 6.5f && speed < t.Slow * 0.35f) { Destroy(x.gameObject); t.Things.Clear(); Boom(null, p, 60, 5f); Over(t, false, "Told you not to drop it."); return; }
                    t.Slow = Mathf.Lerp(t.Slow, speed, 1f - Mathf.Exp(-14f * dt));
                    if (p.y < -2.5f) { Destroy(x.gameObject); t.Things.Clear(); Over(t, false, "It's at the bottom of the sea."); return; }
                    Vector3 d = p - j.To;
                    if (d.x * d.x + d.z * d.z < 6.3f && Mathf.Abs(d.y) < 3f && (x.HeldBy < 0 || (a.Body - j.To).sqrMagnitude < 9f)) Over(t, true, "");
                    return;
                }
                case JobKind.Rings:
                {
                    bool fly = j.Item == SpawnItem.Plane;
                    float r = fly ? 6.5f : 3.6f;
                    if ((a.Head - j.Way[t.At]).sqrMagnitude > r * r) return;
                    t.At++;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(a.Body) });
                    if (t.At >= j.Way.Length) { Over(t, true, ""); return; }
                    a.Hud($"{t.At} / {j.Way.Length}", 0.8f);
                    Show();
                    return;
                }
                case JobKind.Gather:
                    for (int i = 0; i < j.Way.Length; i++)
                    {
                        if (t.Got.Contains(i)) continue;
                        Vector3 w = j.Way[i];
                        if ((a.Body - w).sqrMagnitude > 1.1f && (a.LeftHand - w).sqrMagnitude > 0.2f && (a.RightHand - w).sqrMagnitude > 0.2f) continue;
                        t.Got.Add(i);
                        a.Hud($"{t.Got.Count} / {j.Way.Length}", 0.8f);
                        G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(w) });
                        if (t.Got.Count >= j.Way.Length) { Over(t, true, ""); return; }
                        Show();
                        return;
                    }
                    return;
                case JobKind.Taxi:
                {
                    var b = t.Folk[0];
                    if (b == null || !b.Actor.Alive) { Over(t, false, "Your passenger didn't make it."); return; }
                    if (t.At == 0)
                    {
                        b.Watch = a.Head;
                        var car = Car.Of(a);
                        if (car == null || (car.transform.position - b.transform.position).sqrMagnitude > 30f || car.Thing.Speed > 2.5f) return;
                        car.Sit(b.Actor, true, b.transform.position);
                        if (!car.Carries(b.Actor)) { if (t.Slow <= 0f) { t.Slow = 1f; a.Hud("There's no room in that!", 1.5f); } return; }
                        t.At = 1;
                        a.Hud("Go go go!", 1.5f);
                        Show();
                        return;
                    }
                    if (b.Riding == null) { t.At = 0; Show(); return; }
                    if ((b.transform.position - j.To).sqrMagnitude > 40f || b.Riding.Thing.Speed > 2.5f) return;
                    b.Riding.Sit(b.Actor, false, b.transform.position);
                    Over(t, true, "");
                    return;
                }
                case JobKind.Pins:
                {
                    int down = t.Things.Count(x => x == null || x.transform.up.y < 0.6f || x.transform.position.y < -0.4f);
                    if (down > t.At) { t.At = down; a.Hud($"{down} / {t.Things.Count}", 0.9f); }
                    if (down >= t.Things.Count) Over(t, true, "");
                    return;
                }
                case JobKind.Reach:
                    if ((a.Body - j.To).sqrMagnitude < 12f || a.Body.y > j.To.y - 0.9f && new Vector2(a.Body.x - j.To.x, a.Body.z - j.To.z).sqrMagnitude < 16f) Over(t, true, "");
                    return;
                case JobKind.Catch:
                    foreach (var b in t.Folk)
                    {
                        if (b == null) continue;
                        bool got = t.Got.Contains(b.Actor.Id);
                        b.Threat = got ? (Vector3?)null : a.Body;
                        if (got || !Touches(a, b.Actor)) continue;
                        t.Got.Add(b.Actor.Id);
                        b.Act = Gesture.Beg;
                        a.Hud($"Got one! {t.Got.Count} / {j.Many}", 1.2f);
                        var caught = b;
                        StartCoroutine(Later(3f, () => { if (caught != null) caught.Act = Gesture.None; }));
                        Show();
                    }
                    if (t.Got.Count >= Mathf.Min(j.Many, t.Folk.Count(b => b != null))) Over(t, true, "");
                    return;
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            foreach (var t in _now) t.Got.Remove(target.Id);
            if (Fell(by, target)) return;
            Return(target, target.IsBot ? 12f : 4f, () => target.IsBot ? Street(People.FirstOrDefault(p => p.Alive)) : Hospital(target), a => a.Give(WeaponId.None, true));
        }

        protected override void OnJoin(Actor a) { a.Give(WeaponId.None, true); Put(a, Map.Spawn.position); a.Hud("BANANA ISLAND\nStand on a yellow sign to take a job", 5f); }
        protected override void TimeUp() { var best = First; Finish($"{_done.Count} JOBS DONE. {best.Name} DID THE MOST!", a => a == best, 60, 40); }

        /// <summary>For the automatic playtest: finish job n the easy way.</summary>
        public void DevJob(int n)
        {
            foreach (var t in _now.ToList())
            {
                if (t.Number != n) continue;
                if (t.Things.Count == 0 || t.Things[0] == null || t.Job.Kind != JobKind.Carry) { Over(t, true, ""); continue; }
                // Where somebody who brings it would put it down.
                Vector3 to;
                var x = t.Things[0];
                if (!GameMap.NavPoint(t.Job.To, 3f, out to)) to = t.Job.To;
                to += Vector3.up * 0.4f;
                x.transform.position = to;
                if (x.Body != null) { x.Body.position = to; x.Body.linearVelocity = Vector3.zero; x.Body.angularVelocity = Vector3.zero; }
                Debug.Log($"[Boscis] job {n}: {x.name} put at {to}, wanted at {t.Job.To}, held by {x.HeldBy}");
            }
        }
    }
}
