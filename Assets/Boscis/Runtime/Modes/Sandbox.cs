using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Sandbox: spawn things, weld anything to anything (props, ripped arms, monkeys), make parts spin, blow it all up.
    /// A long part that's welded to something and set spinning works as a helicopter rotor.
    /// </summary>
    public class SandboxMode : ModeController
    {
        const int Most = 90;
        protected override int Fill => G.People.Count + 4;
        protected override float CountdownTime => 0f;
        readonly List<NetThing> _made = new List<NetThing>();
        readonly Dictionary<Actor, NetThing> _first = new Dictionary<Actor, NetThing>();

        /// <summary>Guns work on everything here, friends too: you're back three seconds later.</summary>
        protected override bool CanHurt(Actor by, Actor target) => by != target;

        protected override bool Mortal => true;
        public override bool Breakable => true;

        BusLine _bus;
        protected override void Setup()
        {
            Info.Phase = RoundPhase.None;
            foreach (var a in People.ToList()) OnJoin(a);
            _bus = new BusLine(this, Map);
            // The parked cars are real ones here: get in and drive.
            int n = 0;
            var kinds = new[] { SpawnItem.Car, SpawnItem.Supercar, SpawnItem.Jeep };
            foreach (var spot in Map.Parking.OrderBy(p => (p.position - Map.Spawn.position).sqrMagnitude).Take(6))
            {
                var kind = kinds[n++ % 3];
                var go = Props.Build(kind, spot.position + Vector3.up * 0.05f, spot.rotation.eulerAngles.y);
                go.transform.SetParent(GameMap.Loose, true);
                NetThing.Host(go, NetThing.Prop, (byte)kind).Body = go.GetComponent<Rigidbody>();
            }
            foreach (var p in Map.Garage)
            {
                var go = Props.Build(p.Item, p.At.position + Vector3.up * 0.05f, p.At.rotation.eulerAngles.y);
                go.transform.SetParent(GameMap.Loose, true);
                NetThing.Host(go, NetThing.Prop, (byte)p.Item).Body = go.GetComponent<Rigidbody>();
            }
        }

        protected override void OnJoin(Actor a)
        {
            a.Give(WeaponId.None, true); // abilities work here too
            a.Teleport(Map.Spawn.position + new Vector3(Random.Range(-1.5f, 1.5f), 0, 0), 0f);
            a.Hud("SANDBOX\n" + "Menu: Y on your left hand.\nThings, monsters, tools and guns!", 5f);
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Spawn) Spawn(who, (SpawnItem)a.A, Num.U(a.P), a.F);
            else if (a.Kind == ActKind.Tool && a.A == (int)SandTool.BeMonster) Become(who, Core.Monsters.Clamp(a.B));
            else if (a.Kind == ActKind.Tool) Tool(who, (SandTool)a.A, NetThing.Get(a.B), Num.U(a.P));
            else if (a.Kind == ActKind.Perk && Perks.IsMonster(who)) UsePerk(who, (MonsterKind)(who.Look - 1), Num.U(a.Q), a.A == 1);
        }

        void Spawn(Actor who, SpawnItem item, Vector3 at, float yaw)
        {
            if (!System.Enum.IsDefined(typeof(SpawnItem), item) || item == SpawnItem.AirBomb || !Map.Planes && Rides.Is(item) && Rides.Get(item).Kind == RideKind.Plane) return;
            _made.RemoveAll(t => t == null);
            while (_made.Count >= Most) { Remove(_made[0]); _made.RemoveAt(0); }
            NetThing made;
            if (item == SpawnItem.Monkey) made = SpawnBot(at).Bot.Thing;
            else if (Props.IsAlive(item)) made = SpawnMonster((MonsterKind)(item - SpawnItem.Brute), at, Touched, knowsAll: false).Thing;
            else
            {
                // Ten pins stand in a triangle, dominoes in a row.
                Vector3 side = Quaternion.Euler(0, yaw, 0) * Vector3.right, on = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                if (item == SpawnItem.Pin) for (int i = 1; i < 10; i++) { int row = i < 3 ? 1 : i < 6 ? 2 : 3; _made.Add(Loose(item, at + on * row * 0.36f + side * (i - row * (row + 1) / 2 - row * 0.5f) * 0.42f, yaw)); }
                if (item == SpawnItem.Domino) for (int i = 1; i < 8; i++) _made.Add(Loose(item, at + on * i * 0.62f, yaw));
                if (item == SpawnItem.DiscoBall) at += Vector3.up * 2f;
                made = Loose(item, at, yaw);
                var go = made.gameObject;
                if (item == SpawnItem.Balloon) go.AddComponent<Lifter>();
            }
            _made.Add(made);
            who.Quest(QuestKind.SpawnThings);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 0, P = Num.N(at) });
        }

        NetThing Loose(SpawnItem item, Vector3 at, float yaw)
        {
            var go = Props.Build(item, at, yaw);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Prop, (byte)item);
            t.Body = go.GetComponent<Rigidbody>();
            return t;
        }

        protected override void Hatch(Actor who) { Burst(who); Become(who, MonsterKind.Hollow); who.Hud("THE HOLLOW IS OUT!\nHold the ability button to be a bunny again", 3.5f); }
        protected override bool FoldUp(Actor who) { Burst(who); Become(who, MonsterKind.BunBun); who.PerkAt = Time.time + 1.5f; return true; }

        void Touched(MonsterBot m, Actor a)
        {
            if (a.IsBot) { Maul(m, a); return; }
            a.Push((a.Body - m.transform.position).normalized * 7f + Vector3.up * 4f);
            a.Ouch();
        }

        const float Lies = 40f; // how long a dead bot stays there before it's back, as good as new
        protected override void OnKill(Actor by, Actor target)
        {
            if (by != null && Perks.IsMonster(by)) by.Quest(QuestKind.CatchMonkeys);
            StartCoroutine(Later(target.IsBot ? Lies : 3f, () =>
            {
                if (target.Gone || target.Alive || Info.Phase == RoundPhase.Over) return;
                target.Revive();
                target.Teleport(target.IsBot && Map.RunnerSpawns.Count > 0 ? Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)] : Map.Spawn.position, 0f);
            }));
        }

        /// <summary>Anything can be built with, even a monkey (it goes floppy).</summary>
        static Rigidbody BodyOf(NetThing t)
        {
            if (t == null) return null;
            var bot = t.GetComponent<RunnerBot>();
            if (bot != null) return bot.Ragdoll();
            return t.GetComponent<MonsterBot>() != null ? null : t.Body;
        }

        static void Wake(Rigidbody b) { b.isKinematic = false; b.WakeUp(); }

        /// <summary>Somebody who turned into a monster: monkeys run from them. Catch one and tear it apart.</summary>
        protected override void Tick(float dt)
        {
            _bus.Tick(dt, People);
            foreach (var m in People.ToList())
            {
                if (m.Look == 0 || !m.Alive) continue;
                foreach (var a in Actors.ToList())
                {
                    if (a == m || !a.Alive || a.Look != 0 || a.Unseen) continue;
                    if (a.IsBot && m.Look != 1 + (int)MonsterKind.BunBun && (a.Body - m.Body).sqrMagnitude < 81f) ((BotActor)a).Bot.Threat = m.Body;
                }
            }
        }

        void Become(Actor who, MonsterKind kind)
        {
            who.Look = (byte)(1 + (int)kind);
            who.PerkAt = 0f;
            who.Speed(PaceOf(kind));
            who.Fly(kind == MonsterKind.Swarm);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(who.Body) });
            who.Hud($"You're the {Core.Monsters.Get(kind).Name}!\n{Core.Monsters.Get(kind).Perk} (ability button): {Core.Monsters.Get(kind).PerkTip}" + (kind == MonsterKind.BunBun ? "" : "\nGrab somebody with one hand, pull with the other"), 4f);
            Dirty();
        }

        void Tool(Actor who, SandTool tool, NetThing t, Vector3 at)
        {
            switch (tool)
            {
                case SandTool.BeMonkey:
                    who.Look = 0;
                    who.Speed(1f);
                    who.Fly(false);
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(who.Body) });
                    Dirty();
                    return;
                case SandTool.Clear:
                    foreach (var x in NetThing.All.Values.ToList()) if (x != null) Remove(x);
                    _made.Clear();
                    who.Hud("All clear", 1.5f);
                    return;
            }
            if (t == null) { if (tool == SandTool.Explode) Boom(who, at, 60, 4f); return; }
            if (tool == SandTool.Remove) { Remove(t); return; }
            if (tool == SandTool.Explode)
            {
                Boom(who, t.Centre, 80, 4f);
                var bot = t.GetComponent<RunnerBot>();
                if (bot != null) { if (bot.Actor.Alive) Kill(who, bot.Actor); }
                else if (t.GetComponent<MonsterBot>() == null) Remove(t);
                return;
            }
            var body = BodyOf(t);
            if (body == null) { who.Hud("That one won't hold still for that", 1.5f); return; }
            switch (tool)
            {
                case SandTool.Freeze:
                    body.isKinematic = !body.isKinematic;
                    who.Hud(body.isKinematic ? "Frozen" : "Unfrozen", 1f);
                    break;
                case SandTool.Weld:
                    NetThing first;
                    if (!_first.TryGetValue(who, out first) || first == null || first == t)
                    {
                        _first[who] = t;
                        who.Hud("Now shoot what to weld it to", 2f);
                        return;
                    }
                    _first.Remove(who);
                    var other = BodyOf(first);
                    if (other == null) return;
                    // The first one jumps to where you clicked, then sticks.
                    if (other.GetComponents<Joint>().Length == 0) { other.position = at + (other.position - body.position).normalized * 0.08f; other.transform.position = other.position; Physics.SyncTransforms(); }
                    var weld = other.gameObject.AddComponent<FixedJoint>();
                    weld.connectedBody = body;
                    weld.enableCollision = false;
                    Wake(other);
                    Wake(body);
                    who.Hud("Welded!", 1f);
                    break;
                case SandTool.Lift:
                    var go = Props.Build(SpawnItem.Balloon, t.Centre + Vector3.up * 1.1f, 0f);
                    go.transform.SetParent(GameMap.Loose, true);
                    var balloon = NetThing.Host(go, NetThing.Prop, (byte)SpawnItem.Balloon);
                    balloon.Body = go.GetComponent<Rigidbody>();
                    go.AddComponent<Lifter>().Carry = body;
                    var rope = go.AddComponent<SpringJoint>();
                    rope.connectedBody = body;
                    rope.autoConfigureConnectedAnchor = false;
                    rope.anchor = Vector3.zero;
                    rope.connectedAnchor = Vector3.zero;
                    rope.maxDistance = 1.2f;
                    rope.spring = 400f * Mathf.Max(1f, body.mass * 0.1f);
                    rope.damper = 12f;
                    Wake(body);
                    _made.Add(balloon);
                    break;
                case SandTool.Spin:
                    var motor = body.GetComponent<Motor>();
                    if (motor != null) { Destroy(motor); who.Hud("Stopped", 1f); break; }
                    Wake(body);
                    body.gameObject.AddComponent<Motor>();
                    who.Hud(body.GetComponent<FixedJoint>() != null ? "It's a rotor!" : "Wheee", 1f);
                    break;
            }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 0, P = Num.N(at) });
        }

        void Remove(NetThing t)
        {
            if (t == null) return;
            foreach (var j in FindObjectsByType<Joint>(FindObjectsSortMode.None)) if (j.connectedBody != null && j.connectedBody.gameObject == t.gameObject) Destroy(j);
            var bot = t.GetComponent<RunnerBot>();
            if (bot != null) Actors.Remove(bot.Actor);
            Destroy(t.gameObject);
        }
    }

    /// <summary>Balloons go up, and take what's tied to them along.</summary>
    public class Lifter : MonoBehaviour
    {
        public Rigidbody Carry;
        void FixedUpdate()
        {
            var b = GetComponent<Rigidbody>();
            if (b == null || b.isKinematic) return;
            float mass = b.mass + (Carry != null ? Carry.mass : 0f);
            float high = Mathf.Clamp01((45f - transform.position.y) / 10f); // they stop climbing near the sky
            b.AddForce(-Physics.gravity * mass * (0.95f + 0.25f * high) - b.linearVelocity * mass * 0.8f);
        }
    }

    /// <summary>
    /// The Spin tool. A loose thing just spins. A thing welded to something else becomes a rotor: the weld turns into an
    /// axle, and the faster it goes the harder it lifts whatever it's on. Rip off an arm, weld it to a monkey, spin: helicopter.
    /// </summary>
    public class Motor : MonoBehaviour
    {
        Rigidbody _body, _on;
        HingeJoint _axle;
        float _speed;

        void Start()
        {
            _body = GetComponent<Rigidbody>();
            _body.maxAngularVelocity = 40f;
            var weld = GetComponent<FixedJoint>();
            if (weld == null || weld.connectedBody == null) return;
            _on = weld.connectedBody;
            DestroyImmediate(weld);
            // Lay it flat on top, like a propeller.
            var b = GetComponentInChildren<Collider>();
            Vector3 size = b != null ? b.bounds.size : Vector3.one;
            Vector3 along = transform.up; // ripped arms run along their up axis
            if (Mathf.Abs(Vector3.Dot(along, Vector3.up)) > 0.5f && size.y > Mathf.Max(size.x, size.z)) transform.rotation = Quaternion.FromToRotation(along, _on.transform.right) * transform.rotation;
            Vector3 top = _on.worldCenterOfMass;
            var bot = _on.GetComponent<RunnerBot>();
            top = bot != null ? _on.transform.TransformPoint(new Vector3(0, 0.86f, 0)) : top + Vector3.up * TopOf(_on);
            transform.position += top + Vector3.up * 0.06f - (b != null ? b.bounds.center : transform.position);
            Physics.SyncTransforms();
            _axle = gameObject.AddComponent<HingeJoint>();
            _axle.connectedBody = _on;
            _axle.anchor = transform.InverseTransformPoint(top);
            _axle.axis = transform.InverseTransformDirection(_on.transform.up);
            _axle.enableCollision = false;
            _axle.useMotor = true;
            _axle.motor = new JointMotor { targetVelocity = 1500f, force = 60f, freeSpin = false };
            foreach (var c in GetComponentsInChildren<Collider>()) foreach (var d in _on.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, d);
        }

        static float TopOf(Rigidbody b)
        {
            float top = 0.2f;
            foreach (var c in b.GetComponentsInChildren<Collider>()) if (!c.isTrigger) top = Mathf.Max(top, c.bounds.max.y - b.worldCenterOfMass.y);
            return top;
        }

        void FixedUpdate()
        {
            if (_body == null) { Destroy(this); return; }
            _speed = Mathf.MoveTowards(_speed, 1f, Time.fixedDeltaTime * 0.5f);
            if (_on == null || _axle == null) { _body.angularVelocity = Vector3.up * 22f * _speed; return; }
            float mass = _body.mass + _on.mass;
            Vector3 up = _on.transform.up;
            float high = Mathf.Clamp01((30f - _on.position.y) / 6f);
            _on.AddForceAtPosition((Vector3.Lerp(up, Vector3.up, 0.5f) * 9.81f * (0.9f + 0.4f * high) - _on.linearVelocity * 0.5f) * mass * _speed, transform.position);
            _on.AddForce(Quaternion.Euler(0, Time.time * 25f, 0) * Vector3.forward * mass * 1.2f * _speed); // wanders about
            _on.AddTorque(Vector3.Cross(up, Vector3.up) * mass * 9f - _on.angularVelocity * mass * 0.5f);
        }

        void OnDestroy()
        {
            if (_axle == null || _on == null) return;
            _axle.useMotor = false;
        }
    }
}
