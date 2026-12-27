using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Race: everybody in a go-kart, three laps. Bots drive too, some better than others.</summary>
    public class RaceMode : ModeController
    {
        public const int Laps = 3;
        protected override int Fill => 7;
        protected override float CountdownTime => 7f;
        protected override float Length => 300f;

        sealed class Driver
        {
            public Actor Who;
            public Car Kart;
            public int At, Lap, Place;      // where on the road, how many times over the line, 1 = first
            public bool Half;               // been round the back: only then the line counts
            public float Done = -1f, Stuck, Skill, Side, Slip, Off;
            public float Way(Track t) => Lap * t.Length + t.Along[At];
        }
        readonly List<Driver> _all = new List<Driver>();
        int _finished;
        float _began, _sort;

        protected override void Setup()
        {
            Info.Goal = $"{Laps} laps. Green arrows make you faster!";
            int i = 0;
            // Players start in the middle of the field.
            var order = Bots.Select(b => (Actor)b.Actor).Take(2).Concat(People).Concat(Bots.Skip(2).Select(b => (Actor)b.Actor)).ToList();
            foreach (var a in order) Line(a, i++);
            foreach (var a in People) a.Hud($"RACE\n{Laps} laps. Right trigger: go!", 5f);
        }

        void Line(Actor a, int i)
        {
            var spot = RacewayMap.Grid(i);
            var go = Props.Build(SpawnItem.GoKart, spot.position, spot.rotation.eulerAngles.y);
            go.transform.SetParent(GameMap.Loose, true);
            NetThing.Host(go, NetThing.Prop, (byte)SpawnItem.GoKart).Body = go.GetComponent<Rigidbody>();
            var kart = go.GetComponent<Car>();
            var d = new Driver { Who = a, Kart = kart, At = RacewayMap.Road.Nearest(spot.position), Skill = 0.8f + (float)Rng.NextDouble() * 0.2f, Side = (float)Rng.NextDouble() * 4f - 2f, Lap = -1, Half = true };
            _all.Add(d);
            kart.Held = true;
            Put(a, spot.position + Vector3.back * 1.2f);
            StartCoroutine(Later(0.6f, () => In(d)));
        }

        void In(Driver d) { if (!d.Who.Gone && d.Kart != null && !d.Kart.Carries(d.Who)) d.Kart.Sit(d.Who, true, d.Kart.transform.position); }

        protected override void Think()
        {
            foreach (var d in _all)
            {
                if (d.Who.Gone || d.Kart == null || Info.Phase != RoundPhase.Countdown) continue;
                d.Stuck += Time.deltaTime;
                if (d.Stuck > 1.5f) { d.Stuck = 0f; In(d); } // nobody walks this race
            }
        }

        protected override void OnStart()
        {
            _began = Time.time;
            foreach (var d in _all) { d.Stuck = 0f; if (d.Kart != null) d.Kart.Held = false; d.Who.Hud("GO!", 1.2f); }
        }

        protected override void OnJoin(Actor a) { Line(a, _all.Count); _all.Last().Kart.Held = false; }
        protected override void OnLeave(Actor a)
        {
            var d = _all.FirstOrDefault(x => x.Who == a);
            if (d == null) return;
            _all.Remove(d);
            if (d.Kart != null) Destroy(d.Kart.gameObject);
        }

        protected override void Tick(float dt)
        {
            var road = RacewayMap.Road;
            if (!Playing || road == null) return;
            foreach (var d in _all.ToList())
            {
                if (d.Who.Gone || d.Kart == null) continue;
                Vector3 p = d.Kart.transform.position;
                int was = d.At;
                d.At = road.Nearest(p, was, 10);
                float part = road.Along[d.At] / road.Length, before = road.Along[was] / road.Length;
                Vector3 lineAt = road.P[d.At];
                d.Off = (new Vector3(p.x - lineAt.x, 0, p.z - lineAt.z)).magnitude;
                float line = Finish1 / road.Length;
                if (part > 0.45f && part < 0.65f) d.Half = true;
                // Over the line: the road starts a bit before it.
                if (d.Half && before < line && part >= line && part < line + 0.2f) { d.Half = false; Over(d); }
                if (!d.Kart.Carries(d.Who)) { d.Stuck += dt; if (d.Stuck > 4f) { d.Stuck = 0f; if (d.Who.Alive) { Put(d.Who, p + Vector3.up * 0.3f); In(d); } } continue; }
                // Off in the grass or upside down for a while: back on the road.
                bool lost = d.Off > 16f || d.Kart.transform.up.y < 0.2f || d.Kart.Thing.Speed < 0.6f && d.Who.IsBot;
                d.Stuck = lost ? d.Stuck + dt : 0f;
                if (d.Stuck > 2.5f) { d.Stuck = 0f; d.Kart.Place(road.P[d.At] + Vector3.up * 0.5f, Quaternion.LookRotation(road.Way(d.At)).eulerAngles.y); }
                if (d.Who.IsBot) Drive(d, road, dt);
            }
            _sort -= dt;
            if (_sort > 0f) return;
            _sort = 0.25f;
            int n = 0;
            foreach (var d in _all.OrderBy(x => x.Done >= 0f ? x.Done : 1e6f).ThenByDescending(x => x.Way(road)))
            {
                n++;
                if (d.Place != n && d.Place > 0 && d.Done < 0f && !d.Who.IsBot && Time.time - _began > 4f) d.Who.Hud(Nth(n), 1.2f);
                d.Place = n;
                d.Who.Score = Mathf.Clamp(d.Lap + 1, 1, Laps) * 100 + (99 - n);
            }
            Info.Extra = _all.Where(x => !x.Who.IsBot).Select(x => Mathf.Clamp(x.Lap + 1, 1, Laps)).DefaultIfEmpty(1).Max();
        }

        /// <summary>How far along the road the chequered line is.</summary>
        static float Finish1 { get { var r = RacewayMap.Road; return r.Along[r.Nearest(new Vector3(-6f, 0, -44f))]; } }

        public static string Nth(int n) => n + (n == 1 ? "st" : n == 2 ? "nd" : n == 3 ? "rd" : "th");

        void Over(Driver d)
        {
            d.Lap++;
            if (d.Lap == 0) return; // just started
            if (d.Lap < Laps) { d.Who.Hud(d.Lap == Laps - 1 ? "LAST LAP!" : "LAP " + (d.Lap + 1) + " / " + Laps, 1.8f); return; }
            if (d.Done >= 0f) return;
            d.Done = Time.time - _began;
            _finished++;
            d.Place = _finished;
            d.Who.Hud($"FINISHED {Nth(_finished)}!", 4f);
            if (_finished == 1) Info.Time = Mathf.Min(Info.Time, 30f);
            if (_all.All(x => x.Who.IsBot || x.Done >= 0f)) Finish(Result(), a => Best == a, 60, 20);
        }

        Actor Best => _all.OrderBy(x => x.Done >= 0f ? x.Done : 1e6f).ThenByDescending(x => x.Way(RacewayMap.Road)).Select(x => x.Who).FirstOrDefault();
        string Result() => (Best != null ? Best.Name : "Nobody") + " WINS THE RACE!";
        protected override void TimeUp() => Finish(Result(), a => Best == a, 60, 20);

        /// <summary>Look down the road, steer there, and brake for what's coming.</summary>
        void Drive(Driver d, Track road, float dt)
        {
            Transform k = d.Kart.transform;
            float speed = d.Kart.Thing.Speed;
            d.Slip -= dt;
            if (d.Slip <= 0f) { d.Slip = Random.Range(2f, 5f); d.Side = Random.Range(-2.6f, 2.6f); }
            Vector3 to = road.Ahead(d.At, 4.5f + speed * 0.42f), aim = to;
            int there = road.Nearest(to, d.At, 24);
            aim += road.Right(there) * d.Side * (d.Off > 3.6f ? 0.2f : 1f);
            Vector3 local = Quaternion.Euler(0, -d.Kart.Yaw, 0) * (aim - k.position);
            float turn = Mathf.Atan2(local.x, Mathf.Max(0.5f, local.z)) * Mathf.Rad2Deg;
            float bend = 0f;
            for (int i = 2; i < 14; i++) bend = Mathf.Max(bend, Mathf.Abs(road.Bend(d.At + i)));
            float fast = Mathf.Clamp(Mathf.Sqrt(15f * (0.35f + 0.65f * Map.Slippery) * d.Skill / Mathf.Max(0.02f, bend * Mathf.Deg2Rad)), 7f, 23f * d.Skill);
            // Somebody right in front: go round.
            foreach (var o in _all)
            {
                if (o == d || o.Kart == null) continue;
                Vector3 r = Quaternion.Euler(0, -d.Kart.Yaw, 0) * (o.Kart.transform.position - k.position);
                if (r.z > 0.5f && r.z < 5f && Mathf.Abs(r.x) < 1.1f) turn += r.x > 0f ? -9f : 9f;
            }
            // The one who's leading a player by a lot takes it easy.
            var me = _all.FirstOrDefault(x => !x.Who.IsBot);
            if (me != null) { float lead = d.Way(road) - me.Way(road); fast *= lead > 45f ? 0.82f : lead < -60f ? 1.08f : 1f; }
            d.Kart.Control(d.Who, Mathf.Clamp(turn / 16f, -1f, 1f), speed < fast ? 1f : 0f, speed > fast + 2.5f ? 0.8f : 0f, 0f, 0);
        }
    }
}
