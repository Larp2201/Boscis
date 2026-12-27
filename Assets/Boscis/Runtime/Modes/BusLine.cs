using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Monkeys wait at the bus stops. Pull up next to them in the double-decker and stop: they get on. Stop at any other bus stop and they get
    /// off again and pay. Only the host runs this; Sandbox and Open World have one each.
    /// </summary>
    public sealed class BusLine
    {
        sealed class Rider { public RunnerBot Bot; public int From, Seat; public float Left; public bool On, Done; }

        const int Most = 6;
        readonly ModeController _mode;
        readonly List<GameMap.Stop> _stops;
        readonly List<Rider> _all = new List<Rider>();
        /// <summary>Who has brought how many people somewhere.</summary>
        public readonly Dictionary<Actor, int> Brought = new Dictionary<Actor, int>();
        float _wait, _say;
        /// <summary>For the automatic playtest.</summary>
        public static int Waiting, Aboard, Brung;

        public BusLine(ModeController mode, GameMap map) { _mode = mode; _stops = map.Stops; Waiting = Aboard = Brung = 0; }

        /// <summary>The stop this bus stands at, or -1.</summary>
        int At(Car bus)
        {
            for (int i = 0; i < _stops.Count; i++)
            {
                Vector3 d = bus.transform.InverseTransformPoint(_stops[i].Wait);
                if (Mathf.Abs(d.x) < 5.2f && Mathf.Abs(d.z) < 8.5f && Mathf.Abs(d.y) < 3f) return i;
            }
            return -1;
        }

        public void Tick(float dt, IEnumerable<Actor> people)
        {
            if (_stops.Count < 2) return;
            _wait -= dt; _say -= dt;
            if (_wait > 0f) return;
            _wait = 0.4f;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var r = _all[i];
                if (r.Bot == null || r.Bot.Actor.Gone || !r.Bot.Actor.Alive) { _all.RemoveAt(i); if (r.Bot != null) _mode.Dismiss(r.Bot, 6f); continue; }
                if (r.Done) { r.Left -= 0.4f; if (r.Left <= 0f) { _all.RemoveAt(i); _mode.Dismiss(r.Bot, 0f); } }
                else if (r.On && r.Bot.Riding == null) { r.On = false; r.Done = true; r.Left = 12f; r.Bot.Goal = null; } // thrown out on the way
            }
            var list = people.Where(p => !p.Gone && p.Alive).ToList();
            // Two at every stop that somebody is near enough to see, the nearest one first. Right next to you they don't pop up: they come walking.
            foreach (int s in Enumerable.Range(0, _stops.Count).OrderBy(i => list.Count == 0 ? 0f : list.Min(p => (p.Body - _stops[i].Wait).sqrMagnitude)))
            {
                Vector3 w = _stops[s].Wait;
                if (_all.Count(r => !r.On && !r.Done && r.From == s) >= 2) continue;
                float near = list.Count == 0 ? 1e6f : list.Min(p => (p.Body - w).sqrMagnitude);
                if (near > 90f * 90f) break;
                if (_all.Count >= Most)
                {
                    // Full? Then somebody at a stop further away has given up waiting.
                    var bored = _all.Where(r => !r.On && !r.Done && r.From != s && list.Min(p => (p.Body - r.Bot.transform.position).sqrMagnitude) > near + 900f).OrderByDescending(r => (r.Bot.transform.position - w).sqrMagnitude).FirstOrDefault();
                    if (bored == null) break;
                    _all.Remove(bored);
                    _mode.Dismiss(bored.Bot, 0f);
                }
                Vector2 round = Random.insideUnitCircle.normalized * (near < 12f * 12f ? 9f : 1f);
                Vector3 at;
                if (!GameMap.NavPoint(w + new Vector3(round.x, 0, round.y), 2.5f, out at) || !Walkable.Joined(at, w)) continue;
                var b = _mode.Extra(at + Vector3.up * 0.1f);
                b.Goal = w;
                _all.Add(new Rider { Bot = b, From = s });
                break;
            }
            // Those who wait and nobody's near any more go home, so there's room at the next stop.
            if (_all.Count >= Most)
            {
                var far = _all.FirstOrDefault(r => !r.On && !r.Done && list.All(p => (p.Body - r.Bot.transform.position).sqrMagnitude > 110f * 110f));
                if (far != null) { _all.Remove(far); _mode.Dismiss(far.Bot, 0f); }
            }
            foreach (var driver in list)
            {
                var bus = Car.Of(driver);
                if (bus == null || bus.Seats < 10 || !bus.Drives(driver) || bus.Thing.Speed > 1.6f) continue;
                int here = At(bus);
                if (here < 0) continue;
                Vector3 stand = _stops[here].Wait;
                // Off first, one after the other, then on: like at home.
                var off = _all.FirstOrDefault(r => r.On && r.From != here && bus.Carries(r.Bot.Actor));
                if (off != null)
                {
                    bus.Sit(off.Bot.Actor, false, stand);
                    off.On = false; off.Done = true; off.Left = 14f;
                    off.Bot.Goal = stand; off.Bot.Watch = driver.Head; off.Bot.Act = Gesture.Wave;
                    int n;
                    Brought.TryGetValue(driver, out n);
                    Brought[driver] = n + 1;
                    Brung++;
                    int pay = 8 + Mathf.Min(17, Mathf.RoundToInt(Vector3.Distance(_stops[off.From].Wait, stand) / 12f));
                    driver.Reward(pay, "Bus fare");
                    driver.Quest(QuestKind.DriveBus);
                    _mode.BroughtByBus(driver, n + 1);
                    break;
                }
                var on = _all.FirstOrDefault(r => !r.On && !r.Done && r.From == here && (r.Bot.transform.position - bus.transform.position).sqrMagnitude < 90f);
                if (on == null) continue;
                bus.Sit(on.Bot.Actor, true, on.Bot.transform.position);
                if (!bus.Carries(on.Bot.Actor)) continue;
                on.On = true; on.Bot.Goal = null; on.Bot.Watch = null;
                if (_say <= 0f) { _say = 20f; driver.Hud("Now to another bus stop", 2.5f); }
                break;
            }
            // They look at a bus that's coming.
            foreach (var r in _all) if (!r.On && !r.Done && list.Count > 0) r.Bot.Watch = list.OrderBy(p => (p.Head - r.Bot.transform.position).sqrMagnitude).First().Head;
            Waiting = _all.Count(r => !r.On && !r.Done);
            Aboard = _all.Count(r => r.On);
        }
    }
}
