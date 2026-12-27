using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The same number always gives the same monkey, so everybody online sees the same bot.</summary>
    public static class BotLook
    {
        /// <summary>What somebody would tell you about this one over the phone.</summary>
        public static string Describe(int look)
        {
            var rng = new System.Random(look * 31 + 7);
            var fur = Color.HSVToRGB(0.02f + (float)rng.NextDouble() * 0.1f, 0.45f + (float)rng.NextDouble() * 0.35f, 0.42f + (float)rng.NextDouble() * 0.42f);
            bool odd = rng.Next(6) == 0;
            if (odd) fur = Color.HSVToRGB((float)rng.NextDouble(), 0.55f, 0.75f);
            string hat = Hats[rng.Next(Hats.Length)];
            bool glasses = rng.Next(5) == 0;
            float h, s, v;
            Color.RGBToHSV(fur, out h, out s, out v);
            string colour = !odd ? v > 0.7f ? "Light brown" : v < 0.52f ? "Dark brown" : "Brown" : h < 0.05f || h > 0.93f ? "Red" : h < 0.12f ? "Orange" : h < 0.2f ? "Yellow" : h < 0.45f ? "Green" : h < 0.7f ? "Blue" : h < 0.82f ? "Purple" : "Pink";
            return colour + " fur, " + (hat == "" ? "no hat" : hat.Substring(3).ToLowerInvariant() + " hat") + (glasses ? ", glasses" : "");
        }
        /// <summary>From here: police, soldiers, dock rats, smugglers and pirates, twenty of each.</summary>
        public const int Police = 700;
        static readonly string[] Hats = { "", "", "CapRed", "BucketGreen", "HatBanana", "HatCone", "HatDuck", "HatFez", "HatParty", "HatBeanie", "HatCowboy", "HatPropeller", "HatSanta" };

        public static void Dress(MonkeyAvatar a, int look)
        {
            var rng = new System.Random(look * 31 + 7);
            if (look >= Police && look < Police + 100)
            {
                int side = (look - Police) / 20;
                string[] who = { "POLICE", "SOLDIER", "DOCK RAT", "SMUGGLER", "PIRATE" };
                a.SetLook(Color.HSVToRGB(0.02f + (float)rng.NextDouble() * 0.08f, 0.5f, 0.35f + (float)rng.NextDouble() * 0.35f), "", side == 2 ? "MaskSkull" : side == 3 ? "FaceBeard" : side == 4 ? rng.Next(2) == 0 ? "FacePatch" : "FaceBeard" : rng.Next(3) == 0 ? "FaceMoustache" : "", false);
                a.Issue(side == 0 ? new MonkeyAvatar.Uniform { Hat = "HatPolice", Coat = "FieldVest", Dye = new Color(0.05f, 0.08f, 0.2f) } : side == 1 ? new MonkeyAvatar.Uniform { Hat = "FieldHelmet", Coat = "FieldVest", Dye = new Color(0.25f, 0.29f, 0.12f) }
                    : side == 2 ? new MonkeyAvatar.Uniform { Hat = "HatBeanie", Coat = "HiVis", Dye = new Color(0.1f, 0.1f, 0.12f) }
                    : side == 4 ? new MonkeyAvatar.Uniform { Hat = "HatPirate", Coat = "PirateCoat", Dye = Color.HSVToRGB((float)rng.NextDouble(), 0.35f, 0.16f) } : new MonkeyAvatar.Uniform { Hat = "HatFedora", Coat = "Suit", Dye = new Color(0.1f, 0.1f, 0.12f) });
                a.SetName(who[side], side == 0 ? new Color(0.5f, 0.7f, 1f) : side == 1 ? new Color(0.75f, 0.85f, 0.5f) : new Color(1f, 0.6f, 0.5f));
                return;
            }
            if (Nightlife.IsRoadman(look))
            {
                string[] caps = { "GoggleBlack", "GoggleGrey", "GoggleWhite", "", "GoggleBlack" }, coats = { "PufferBlack", "PufferBlack", "PufferBlack", "PufferGreen", "PufferBlue" };
                string cap = caps[look % 5];
                a.SetLook(Color.HSVToRGB(0.03f + (float)rng.NextDouble() * 0.06f, 0.5f, 0.3f + (float)rng.NextDouble() * 0.35f), cap, cap == "" || rng.Next(2) == 0 ? "Balaclava" : "", false, coats[rng.Next(coats.Length)]);
                a.SetName(BotNames.Road(look), new Color(0.75f, 0.78f, 0.85f));
                return;
            }
            var fur = Color.HSVToRGB(0.02f + (float)rng.NextDouble() * 0.1f, 0.45f + (float)rng.NextDouble() * 0.35f, 0.42f + (float)rng.NextDouble() * 0.42f);
            if (rng.Next(6) == 0) fur = Color.HSVToRGB((float)rng.NextDouble(), 0.55f, 0.75f);
            a.SetLook(fur, Hats[rng.Next(Hats.Length)], rng.Next(5) == 0 ? "Glasses" : "", false);
            a.SetName(BotNames.Pick(look), new Color(0.85f, 0.88f, 0.95f));
        }
    }

    /// <summary>
    /// A bot monkey's brain (host only; how it looks and walks is NetThing's job). It wanders, runs from threats,
    /// goes places, chases, or fights, depending on what the mode sets.
    /// </summary>
    public partial class RunnerBot : MonoBehaviour
    {
        public NetThing Thing { get; private set; }
        public BotActor Actor { get; private set; }
        public string BotName { get; private set; }
        public bool Frozen { get; set; }
        public WeaponId Weapon;
        public float SpeedScale = 1f;
        float _boost = 1f, _boostLeft;
        /// <summary>Faster, slower or (0) stuck for a while.</summary>
        public void Boost(float scale, float seconds) { _boost = scale; _boostLeft = seconds; }
        /// <summary>One arm: half as fast. No arms: going nowhere.</summary>
        float ArmSpeed => Actor.Avatar == null ? 1f : Actor.Avatar.Arms == 2 ? 1f : Actor.Avatar.Arms == 1 ? 0.5f : 0f;
        /// <summary>Its gun, as long as it still has a hand to hold it.</summary>
        Weapon Armed => Actor.Avatar != null && !Actor.Avatar.Has(BodyPart.RightHand) || Weapons.Get(Weapon) == null || Weapons.Get(Weapon).Show || Weapons.Get(Weapon).Shines ? null : Weapons.Get(Weapon);

        /// <summary>Run away from here.</summary>
        public Vector3? Threat;
        /// <summary>Go here and stay near it.</summary>
        public Vector3? Goal;
        /// <summary>Run there, now, and keep looking where that is (football).</summary>
        public Vector3? Dash;
        /// <summary>Something else moves it (skis): no walking.</summary>
        public bool Sliding { get; private set; }
        public void Slide(bool on)
        {
            if (on == Sliding) return;
            Sliding = on;
            if (on && _bit != Bit.None) Quit();
            _agent.enabled = !on;
            Thing.Speed = 0f;
        }
        /// <summary>Run after this one (infected, seekers, brawlers).</summary>
        public Actor Prey;
        /// <summary>Shoot at this one.</summary>
        public Actor Foe;
        /// <summary>What it does with its hands while it isn't going anywhere, and what it looks at.</summary>
        public Gesture Act;
        public Vector3? Watch;
        public bool Limp => _ragdoll != null;
        /// <summary>It sits on a horse (War): faster, and higher up.</summary>
        public bool Horse;
        static Gesture Swings(WeaponId w) => w == WeaponId.Spear || w == WeaponId.Knife ? Gesture.Thrust : w == WeaponId.Sword || w == WeaponId.Cleaver || w == WeaponId.Katana || w == WeaponId.Bat ? Gesture.Slash : Gesture.Punch;
        /// <summary>How steady its hand is: 1 = a decent player. Everyone's a bit different.</summary>
        public float Skill = 1f;
        float _seen, _lost = 9f, _burst;
        int _shots;
        Vector2 _off, _wander;
        Actor _eyed;

        NavMeshAgent _agent;
        Rigidbody _ragdoll;
        float _repath, _panic, _shoot, _strafe, _knock, _grow;
        Vector3 _knockV;
        Vector3 _hopFrom, _hopTo;
        float _hop = -1f, _hopTime;

        public static RunnerBot Spawn(Vector3 at, int look)
        {
            var go = new GameObject("Bot");
            Vector3 p;
            GameMap.NavPoint(at, 5f, out p);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            go.transform.SetParent(GameMap.Loose, true);
            var bot = go.AddComponent<RunnerBot>();
            bot.Build(look);
            return bot;
        }

        void Build(int look)
        {
            BotName = Nightlife.IsRoadman(look) ? BotNames.Road(look) : BotNames.Pick(look);
            var avatar = MonkeyAvatar.Create(transform, false, Layers.Actor);
            BotLook.Dress(avatar, look);
            Thing = NetThing.Host(gameObject, NetThing.Runner, (ushort)look);
            Thing.Avatar = avatar;
            avatar.MakeTarget(Thing.Id);
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.radius = 0.3f;
            _agent.height = 1.1f;
            _agent.acceleration = 16f;
            _agent.angularSpeed = 720f;
            _agent.stoppingDistance = 0.2f;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            Actor = new BotActor(this);
            _repath = Random.value;
            Skill = Random.Range(0.55f, 1.15f);
        }

        bool Ready => _agent != null && _agent.enabled && _agent.isOnNavMesh;
        float _tide, _float;

        /// <summary>Nobody's anywhere near and it isn't after anybody: it only thinks every fourth picture. (Its feet go on by themselves.)</summary>
        bool Lonely()
        {
            if (Foe != null || _ragdoll != null || _riding || _hop >= 0f || Thing.HeldBy >= 0 || (Time.frameCount + Thing.Id) % 4 == 0) return false;
            if (Time.time > _lonelyCheck)
            {
                _lonelyCheck = Time.time + 0.7f;
                var g = Game.Instance;
                _lonely = g != null && g.Player != null && (g.Player.HeadPosition - transform.position).sqrMagnitude > 4900f;
                if (_lonely) foreach (var r in g.Net.Remotes) if (r != null && r.Avatar != null && (r.Avatar.Body.position - transform.position).sqrMagnitude < 4900f) _lonely = false;
            }
            return _lonely;
        }
        bool _lonely;
        float _lonelyCheck;

        void Update()
        {
            if (Lonely()) return;
            Thing.Anim = _ragdoll != null ? NetThing.Mood.Limp | (_seized && Thing.HeldBy >= 0 ? NetThing.Mood.Angry : 0) : Weapon != WeaponId.None ? Thing.WithWeapon(Weapon) : NetThing.Mood.None;
            bool begs = _ragdoll == null && Temper(Time.deltaTime);
            Thing.Mounted = Horse && _ragdoll == null;
            Thing.Act = _ragdoll != null ? Gesture.None : Thing.Swinging ? Swings(Weapon) : begs ? Gesture.Beg : Act != Gesture.None ? Act : _own;
            Thing.Mind = _ragdoll != null ? Feeling.Calm : _rage ? Feeling.Angry : begs ? Feeling.Sad : _panic > 0f || Threat.HasValue && (Threat.Value - transform.position).sqrMagnitude < 100f ? Feeling.Scared : Foe != null || Prey != null ? Feeling.Angry : Feeling.Calm;
            if (_ragdoll != null) { if (_bit != Bit.None) Quit(); Thing.Speed = 0; if (_seized) Struggle(); return; }
            if (Riding != null || _riding) { Ride(); return; }
            if (Sliding) { Thing.Speed = 0f; return; }
            var look = Watch ?? _face;
            if (look.HasValue && !Hopping && Thing.Speed < 0.3f)
            {
                Vector3 to = look.Value - transform.position;
                to.y = 0;
                if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-5f * Time.deltaTime));
            }
            _panic -= Time.deltaTime;
            _repath -= Time.deltaTime;
            if (Flood.On && Ready)
            {
                // Swimming about: up and down as they like, but to the same height as whoever they're after.
                _tide -= Time.deltaTime;
                if (_tide <= 0f) { _tide = Random.Range(2f, 6f); _float = Random.value < 0.25f ? 0f : Random.Range(0.3f, 3.4f); }
                Vector3 floor = transform.position - Vector3.up * _agent.baseOffset;
                _agent.baseOffset = Flood.Rise(floor, _agent.baseOffset, Foe != null && Foe.Alive ? Foe.Body.y - floor.y - 0.6f : _float, 1.1f, Time.deltaTime);
            }
            _shoot -= Time.deltaTime;
            if (_knock > 0f)
            {
                _knock -= Time.deltaTime;
                if (Ready) _agent.Move(_knockV * Time.deltaTime);
                _knockV *= Mathf.Exp(-4f * Time.deltaTime);
            }
            if (begs) { if (Ready) _agent.isStopped = true; Thing.Speed = 0f; return; }
            bool busy = !Dash.HasValue && Idle(Time.deltaTime);
            if (_hop >= 0f) { Hop(); if (_hop >= 1f && !Frozen && Foe != null && Foe.Alive) Fight(); return; }
            if (!Ready) { Thing.Speed = 0; return; }
            _boostLeft -= Time.deltaTime;
            float pace = ArmSpeed * (_boostLeft > 0f ? _boost : 1f);
            bool stuck = Frozen || pace <= 0.01f;
            _agent.isStopped = stuck;
            if (stuck) { Thing.Speed = 0; return; }

            if (busy) { _agent.updateRotation = true; _agent.speed = 2.6f * SpeedScale * pace; Thing.Speed = _agent.velocity.magnitude; return; }
            bool scared = Threat.HasValue && (Threat.Value - transform.position).sqrMagnitude < 12f * 12f;
            _agent.speed = (Dash.HasValue ? 5.2f : _panic > 0 ? 4.8f : Prey != null ? 4.0f : 3.5f) * SpeedScale * pace;
            if (Foe != null && Foe.Alive) Fight();
            else _agent.updateRotation = true;
            if (Foe != null && Foe.Alive) { }
            else if (_repath <= 0f)
            {
                Vector3 to;
                bool ok;
                if (Dash.HasValue) { _repath = 0.13f; ok = GameMap.NavPoint(Dash.Value, 2.5f, out to); }
                else if (scared) { _repath = 0.4f; ok = FleePoint(Threat.Value, out to); }
                else if (Prey != null && Prey.Alive) { _repath = 0.25f; ok = GameMap.NavPoint(Prey.Feet, 2.5f, out to); }
                else if (Goal.HasValue)
                {
                    _repath = Random.Range(0.6f, 1.4f);
                    bool there = (transform.position - Goal.Value).sqrMagnitude < 4f;
                    ok = GameMap.NavPoint(Goal.Value + (there ? Random.insideUnitSphere * 1.8f : Vector3.zero), 2.5f, out to);
                }
                else { _repath = Random.Range(1.5f, 4f); ok = GameMap.NavPoint(transform.position + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(3f, 9f), 2f, out to); }
                if (ok) _agent.SetDestination(to);
            }
            Thing.Speed = _agent.velocity.magnitude;
        }

        void Fight()
        {
            Vector3 d = Foe.Body - transform.position;
            float dist = d.magnitude;
            d.y = 0;
            bool see = !Foe.Unseen && !Physics.Linecast(Actor.Head, Foe.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            var w = Armed;
            bool war = Game.Instance.Playing == GameMode.War;
            float want = w == null || w.Melee ? w != null && w.Id == WeaponId.Spear ? 1.7f : 0.9f : w.Id == WeaponId.Shotgun ? 4f : w.Id == WeaponId.Sniper ? war ? 32f : 14f
                : w.Id == WeaponId.Bow ? 17f : w.Id == WeaponId.BoltRifle ? 22f : war && w.Id != WeaponId.Shuriken ? 13f : 7f;
            if (_repath <= 0f && Ready)
            {
                _repath = Random.Range(0.35f, 0.8f);
                Vector3 to;
                Vector3 goal = !see || dist > want * 1.3f ? Foe.Feet
                    : transform.position + (dist < want * 0.5f && w != null ? -d.normalized * 3f : Vector3.zero) + Vector3.Cross(Vector3.up, d.normalized) * (Random.value < 0.5f ? 2.5f : -2.5f);
                if (GameMap.NavPoint(goal, 3f, out to)) _agent.SetDestination(to);
            }
            if (Ready) _agent.updateRotation = !see;
            if (see && d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-9f * Time.deltaTime));
            Aim(see, dist);
            if (_shoot > 0f || !see) return;
            if (w == null)
            {
                if (dist > 1.5f) return;
                _shoot = Random.Range(1f, 1.5f);
                Fist();
                return;
            }
            if (w.Melee)
            {
                if (dist > (w.Id == WeaponId.Spear ? 2.7f : 1.7f)) return;
                _shoot = Random.Range(0.8f, 1.4f);
                Thing.Swing();
                _landed++;
                Game.Instance.Mode.Hit(Actor, Foe.Id, w.Damage / 2, Foe.Body, w.Id);
                return;
            }
            if (dist > w.Range || _seen < 0f) return;
            // A few shots, then a breather.
            if (--_shots <= 0) { _shots = w.Auto ? Random.Range(7, 16) : Random.Range(2, 5); _burst = Random.Range(0.9f, 2f); }
            _shoot = Mathf.Max(w.Delay * 1.5f, w.Auto ? 0.15f : 0.55f) * Random.Range(1f, 1.6f) + _burst;
            _burst = 0f;
            Fire(w, dist);
        }

        /// <summary>
        /// Aiming like somebody holding a gun, not like a machine. It takes a moment before it has noticed you; then its hand wanders
        /// around you, less and less the longer it can follow you, and more when you (or it) are moving.
        /// </summary>
        void Aim(bool see, float dist)
        {
            float dt = Time.deltaTime;
            if (Foe != _eyed) { _eyed = Foe; _lost = 9f; }
            if (!see)
            {
                _lost += dt;
                return;
            }
            if (_lost > 1.2f)
            {
                // There you are. Longer when you're behind it or far away.
                bool facing = Vector3.Dot(transform.forward, (Foe.Body - transform.position).normalized) > 0.4f;
                _seen = -(Random.Range(0.45f, 0.95f) + (facing ? 0f : 0.5f) + dist * 0.012f) / Mathf.Max(0.5f, Skill);
                _off = Random.insideUnitCircle.normalized * Random.Range(9f, 16f);
            }
            _lost = 0f;
            _seen += dt;
            Vector3 v = (Foe.Body - _foeAt) / Mathf.Max(0.001f, dt);
            _foeAt = Foe.Body;
            _foeV = Vector3.Lerp(_foeV, Vector3.ClampMagnitude(v, 14f), 1f - Mathf.Exp(-5f * dt));
            Vector3 across = _foeV - Vector3.Project(_foeV, Foe.Body - Actor.Head);
            // How many degrees off: tired hands, a target that dodges, its own legs.
            float sway = (1.9f + across.magnitude * 9f / Mathf.Max(4f, dist) * 1.5f + Thing.Speed * 0.5f + (Foe.Is(PlayerFlags.Speed) ? 5f : 0f)) / Skill;
            _repick -= dt;
            if (_repick <= 0f) { _repick = Random.Range(0.25f, 0.6f); _wander = Random.insideUnitCircle * Mathf.Min(13f, sway); }
            _off = Vector2.Lerp(_off, _wander, 1f - Mathf.Exp(-3.2f * Skill * dt));
        }
        Vector3 _foeAt, _foeV;
        float _repick;

        /// <summary>The bullet goes where the gun points. If that's where you are, bad luck.</summary>
        void Fire(Weapon w, float dist)
        {
            Vector3 muzzle = Actor.RightHand + transform.forward * 0.25f + Vector3.up * 0.06f, want = Foe.Body + Vector3.down * 0.06f - muzzle, end = Vector3.zero;
            var aim = Quaternion.LookRotation(want) * Quaternion.Euler(_off.x, _off.y, 0);
            int hits = 0;
            Vector3 where = Foe.Body, top = Foe.Head + Vector3.up * 0.08f, bottom = Foe.Head + Vector3.down * 0.62f;
            for (int i = 0; i < Mathf.Max(1, w.Pellets); i++)
            {
                Vector2 c = Random.insideUnitCircle * w.Spread;
                Vector3 dir = aim * Quaternion.Euler(c.x, c.y, 0) * Vector3.forward, a, b;
                RaycastHit wall;
                float reach = Physics.Raycast(muzzle, dir, out wall, w.Range, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? wall.distance : w.Range;
                if (i == 0) end = muzzle + dir * Mathf.Min(reach, w.Range);
                if (i == 0 && reach < w.Range && WoodWall.All.Count > 0) WoodWall.Hit(end, 0.14f);
                Closest(muzzle, muzzle + dir * reach, top, bottom, out a, out b);
                if ((a - b).sqrMagnitude > 0.19f * 0.19f) continue;
                if (hits++ == 0) { where = a; if (i == 0) end = a; }
            }
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Actor.Id, P = Num.N(muzzle), Q = Num.N(end) });
            if (w.Splash > 0f) Game.Instance.Mode.Explode(Actor, end, w, Vector3.Distance(muzzle, end) / 38f);
            else if (hits > 0 && w.Flies > 0f) Game.Instance.Mode.Lands(Actor, Foe, w, where, dist / w.Flies);
            else if (hits > 0) Game.Instance.Mode.Hit(Actor, Foe.Id, w.Damage * hits, where, w.Id, -1, Holes.Aim(Foe.Id, muzzle, where - muzzle, w.Id));
        }

        /// <summary>Where two lines come closest to each other.</summary>
        static void Closest(Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1, out Vector3 a, out Vector3 b)
        {
            Vector3 u = a1 - a0, v = b1 - b0, w = a0 - b0;
            float uu = Mathf.Max(1e-6f, u.sqrMagnitude), uv = Vector3.Dot(u, v), vv = Mathf.Max(1e-6f, v.sqrMagnitude), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), d = uu * vv - uv * uv;
            float s = d < 1e-6f ? 0f : Mathf.Clamp01((uv * vw - vv * uw) / d), t = Mathf.Clamp01((uv * s + vw) / vv);
            s = Mathf.Clamp01((uv * t - uw) / uu);
            a = a0 + u * s;
            b = b0 + v * t;
        }

        /// <summary>Shoot at a monster (waves).</summary>
        public void Shoot(MonsterBot at)
        {
            var w = Armed;
            if (at == null || w == null || _ragdoll != null || Frozen || _shoot > 0f) return;
            Vector3 c = at.transform.position + Vector3.up * 0.9f, d = c - Actor.Head;
            if (d.magnitude > w.Range || Physics.Linecast(Actor.Head, c, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            _shoot = Mathf.Max(w.Delay * 1.8f, 0.3f) * Random.Range(1f, 1.7f);
            if (!Threat.HasValue) transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0.001f, d.z));
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Actor.Id, P = Num.N(Actor.RightHand + transform.forward * 0.25f), Q = Num.N(c + Random.insideUnitSphere * 0.25f) });
            if (Random.value < 0.6f) Game.Instance.Mode.Hit(Actor, at.Thing.Id, w.Damage * Mathf.Max(1, w.Pellets / 2), c, w.Id);
        }

        bool FleePoint(Vector3 threat, out Vector3 best)
        {
            best = transform.position;
            float bestScore = float.MinValue;
            Vector3 away = transform.position - threat;
            away.y = 0;
            for (int i = 0; i < 10; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 36f, 0) * Vector3.forward, p;
                if (!GameMap.NavPoint(transform.position + dir * 7f, 1.5f, out p) || Mathf.Abs(p.y - transform.position.y) > 2.5f) continue;
                float score = (p - threat).magnitude + Vector3.Dot(dir, away.normalized) * 3f + Random.value;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return bestScore > float.MinValue;
        }

        public void Scare() => _panic = 8f;

        public void Knock(Vector3 v)
        {
            if (_ragdoll != null) { _ragdoll.linearVelocity += v; return; }
            _knockV = new Vector3(v.x, 0, v.z);
            _knock = 0.5f;
        }

        public void Warp(Vector3 to, float yaw)
        {
            _hop = -1f;
            if (_bit != Bit.None) Quit();
            if (_ragdoll != null) GetUp();
            Vector3 p;
            GameMap.NavPoint(to, 4f, out p);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (_agent.enabled && _agent.isOnNavMesh) _agent.Warp(p);
            else { transform.position = p; _agent.enabled = true; }
        }

        /// <summary>The kart (or whatever) this bot sits in.</summary>
        public Car Riding { get; private set; }
        bool _riding;
        int _seat;

        public void Mount(Car car, int seat)
        {
            if (car == null || _ragdoll != null) return;
            if (_bit != Bit.None) Quit();
            Riding = car;
            _riding = true;
            _seat = seat;
            _agent.enabled = false;
            foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in car.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b, true);
        }

        public void Dismount(Vector3 way)
        {
            if (!_riding) return;
            var car = Riding;
            Riding = null;
            _riding = false;
            if (car != null) foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in car.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b, false);
            Warp(car != null ? car.Beside(_seat) : transform.position, transform.eulerAngles.y);
            if (way.sqrMagnitude > 1f) Knock(way);
        }

        /// <summary>Sitting in it: the eyes go where the seat's eyes are.</summary>
        void Ride()
        {
            if (Riding == null) { Dismount(Vector3.zero); return; }
            Thing.Speed = 0f;
            transform.SetPositionAndRotation(Riding.Eye(_seat) - Riding.transform.up * 0.62f, Riding.transform.rotation);
        }

        /// <summary>Jump in an arc to a spot that isn't on the walking grid (climbing, chess squares).</summary>
        public void HopTo(Vector3 to, float seconds = 0.8f)
        {
            if (_ragdoll != null || ArmSpeed <= 0f) return;
            _agent.enabled = false;
            _hopFrom = transform.position;
            _hopTo = to;
            _hop = 0f;
            _hopTime = seconds;
            Vector3 d = to - _hopFrom;
            d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }
        public bool Hopping => _hop >= 0f && _hop < 1f;

        void Hop()
        {
            if (_hop >= 1f) { Thing.Speed = 0f; return; }
            _hop = Mathf.Min(1f, _hop + Time.deltaTime / _hopTime);
            float up = Mathf.Max(0.5f, (_hopTo.y - _hopFrom.y) * 0.35f);
            transform.position = Vector3.Lerp(_hopFrom, _hopTo, _hop) + Vector3.up * Mathf.Sin(_hop * Mathf.PI) * up;
            Thing.Speed = 3f;
        }

        /// <summary>Go floppy: physics takes over (knocked out, or welded to things in the sandbox).</summary>
        public Rigidbody Ragdoll()
        {
            if (_ragdoll != null) return _ragdoll;
            _agent.enabled = false;
            _hop = -1f;
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.42f, 0);
            col.height = 0.78f;
            col.radius = 0.19f;
            gameObject.layer = Layers.Actor; // floppy monkeys don't get in anyone's way
            _ragdoll = Grabbable.Physical(gameObject, 10f);
            Thing.Body = _ragdoll;
            return _ragdoll;
        }

        bool _seized;
        float _loose, _yell;

        /// <summary>A monster has it in its fist. It hangs there, kicking, until it's let go or torn apart.</summary>
        public void Seized()
        {
            Ragdoll();
            _seized = true;
            _loose = 0f;
            _yell = 0.35f;
            Scare();
        }

        void Struggle()
        {
            if (!Actor.Alive) { _seized = false; return; }
            if (Thing.HeldBy >= 0)
            {
                _loose = 0f;
                _yell -= Time.deltaTime;
                if (_yell > 0f) return;
                _yell = Random.Range(2.2f, 3.6f);
                Say(Line.Held, true);
                Wriggle();
                return;
            }
            // Dropped alive: up and away. Without arms it isn't going anywhere, except out of blood.
            _loose += Time.deltaTime;
            if (Actor.Avatar.Arms == 0) { if (_loose > 6f) Game.Instance.Mode.BledOut(Actor); return; }
            if (_loose < 1.5f) return;
            GetUp(false);
            Scare();
        }

        /// <summary>How often it has been floored.</summary>
        public int Falls { get; private set; }
        public void Fall(Vector3 from)
        {
            Falls++;
            var body = Ragdoll();
            Vector3 push = Thing.Centre - from;
            push.y = 0;
            if (body.isKinematic) return; // it's in somebody's hand, and stays there
            body.linearVelocity = (push.sqrMagnitude > 0.01f ? push.normalized : Random.onUnitSphere) * 4f + Vector3.up * 3f;
            body.angularVelocity = Random.insideUnitSphere * 6f;
        }

        public void GetUp() => GetUp(true);
        /// <summary><paramref name="whole"/>: with everything it has lost back on.</summary>
        public void GetUp(bool whole)
        {
            _seized = false;
            if (_ragdoll == null) return;
            foreach (var j in GetComponents<Joint>()) Destroy(j);
            // The body is only gone at the end of the frame: until then it may not pull us back to where we were lying.
            _ragdoll.interpolation = RigidbodyInterpolation.None;
            _ragdoll.isKinematic = true;
            Destroy(_ragdoll);
            Destroy(GetComponent<CapsuleCollider>());
            _ragdoll = null;
            Thing.Body = null;
            Thing.HeldBy = -1;
            if (whole) Thing.Avatar.Heal();
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            Vector3 p;
            GameMap.NavPoint(transform.position, 6f, out p);
            transform.position = p;
            _agent.enabled = true;
        }
    }

    /// <summary>
    /// A monster's brain (host only): patrols, chases what it sees or hears, searches where it last saw you.
    /// Each kind has its own trick; see the switch in <see cref="Special"/>.
    /// </summary>
    public class MonsterBot : MonoBehaviour
    {
        public enum State { Patrol, Chase, Search }

        public MonsterKind Kind { get; private set; }
        public NetThing Thing { get; private set; }
        public int Hp { get; private set; }
        public bool Frozen { get; set; }
        public bool Dead { get; private set; }
        public State Mind { get; private set; } = State.Patrol;
        /// <summary>Who it's after. The mode keeps this list up to date.</summary>
        public List<Actor> Targets = new List<Actor>();
        /// <summary>Knows where everyone is (monster rounds). Off: it has to see or hear you (story).</summary>
        public bool KnowsAll;
        /// <summary>How fast compared to what it could: 1 = as fast as it goes.</summary>
        public float Pace = 1f;
        public System.Action<MonsterBot, Actor> OnTouch;
        public System.Action<MonsterBot, Actor> OnDeath;
        public Vector3 ReachPoint => transform.position + Vector3.up * _reachHeight + transform.forward * 0.3f;
        public Actor Prey { get; private set; }
        /// <summary>There's more where this one came from: when it dies, another one turns up after a while.</summary>
        public bool Undying;
        public int FullHp => _info.Hp;
        /// <summary>What it has lost so far (Limbs.Bit).</summary>
        public int Lost => Limbs.LostOf(Thing.Variant);
        /// <summary>Hurt enough (or twitching): now its head comes off too.</summary>
        public bool Weak => Stunned || Hp <= _info.Hp * 0.6f || !Thing.Look.Has(Limb.ArmL) && !Thing.Look.Has(Limb.ArmR);
        readonly int[] _shot = new int[10];
        /// <summary>The places it walks between when nothing's going on, and the only people it cares about (nobody outside its cave).
        /// One with a route of its own comes looking for you every now and then: standing still in its cave isn't safe for long.</summary>
        public Vector3[] Route;
        public System.Func<Actor, bool> Cares;
        /// <summary>Lost interest for a while: it wanders off.</summary>
        /// <summary>Somewhere else, from one moment to the next.</summary>
        public void Place(Vector3 at)
        {
            Vector3 p;
            if (!GameMap.NavPoint(at, 3f, out p)) p = at;
            if (_agent.enabled && _agent.isOnNavMesh) _agent.Warp(p); else transform.position = p;
            Mind = State.Patrol;
            _home = p;
        }
        public void Rest(float seconds) { _rest = seconds; Prey = null; Mind = State.Patrol; if (_agent.enabled && _agent.isOnNavMesh) _agent.ResetPath(); }
        float _rest;
        const float Ears = 4.5f, Comes = 18f, Smells = 45f;
        float _prowl = Comes;

        /// <summary>How far it can see.</summary>
        public float Sight = 24f;
        float _stun, _immune, _boost = 1f, _boostLeft, _unseen, _leap;
        Vector3 _leapV;

        /// <summary>Stuck and twitching. For a moment afterwards it can't be stunned again.</summary>
        public void Stun(float seconds)
        {
            if (Dead || _immune > 0f || Kind == MonsterKind.BunBun) return;
            _stun = seconds;
            _immune = seconds + 2.5f;
            Perks.Shaking(Thing.Id, seconds);
        }
        public bool Stunned => _stun > 0f;
        public void Boost(float scale, float seconds) { _boost = scale; _boostLeft = seconds; }

        /// <summary>The Crawler jumps at you.</summary>
        public void Leap(Vector3 v) { if (_agent.enabled && _agent.isOnNavMesh) { _leapV = new Vector3(v.x, 0, v.z); _leap = 0.55f; } }

        NavMeshAgent _agent;
        MonsterInfo _info;
        BunBunTimer _bun;
        float _reachHeight, _repath, _searchLeft, _growl, _trick, _pull, _touchWait, _air;
        Vector3 _lastSeen, _home;
        Actor _pulled;
        bool _asleep, _flying;

        public static MonsterBot Spawn(MonsterKind kind, Vector3 at)
        {
            Vector3 p;
            GameMap.NavPoint(at, 6f, out p);
            var thing = Shell(kind, p, Quaternion.identity);
            var m = thing.gameObject.AddComponent<MonsterBot>();
            m.Thing = thing;
            m._home = p;
            m.Build(kind);
            return m;
        }

        /// <summary>Host: a monster without a brain. One is put in it (<see cref="Spawn"/>), or it's dead already.</summary>
        public static NetThing Shell(MonsterKind kind, Vector3 at, Quaternion turn)
        {
            var go = new GameObject("Monster_" + kind);
            go.transform.SetPositionAndRotation(at, turn);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Monster, Limbs.Pack(kind, 0));
            t.Look = MonsterVisual.Create(go.transform, kind, t.Id);
            t.Look.Loud = true;
            t.Look.MakeTarget(t.Id);
            Steady(go);
            return t;
        }

        /// <summary>It's moved by hand (or by the walking grid), and its limbs are solid all the way: the physics has to know that.</summary>
        public static void Steady(GameObject go)
        {
            var body = go.GetComponent<Rigidbody>();
            if (body == null) body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
        }

        void Build(MonsterKind kind)
        {
            Kind = kind;
            _info = Monsters.Get(kind);
            Hp = _info.Hp;
            _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.updateRotation = false; // we turn the body ourselves so it always faces where it's going
            float radius, height;
            Size(kind, out radius, out height, out _reachHeight);
            _agent.radius = Mathf.Min(radius, 0.45f); // or big ones get stuck in doors
            _agent.height = height;
            _agent.speed = _info.Speed;
            _agent.acceleration = kind == MonsterKind.Crawler ? 24f : 13f;
            _agent.angularSpeed = 0f;
            _agent.stoppingDistance = 0.2f;
            _agent.autoBraking = false;
            _asleep = kind == MonsterKind.OreGolem;
            _trick = Random.Range(2f, 5f);
            if (kind == MonsterKind.BunBun)
            {
                _bun = new BunBunTimer(new System.Random(Random.Range(0, 1 << 30)), 18f, 60f);
                var body = gameObject.GetComponent<Rigidbody>();
                body.constraints = RigidbodyConstraints.FreezeRotation;
                Thing.Body = body;
                var c = gameObject.AddComponent<SphereCollider>();
                c.center = Vector3.up * 0.2f;
                c.radius = 0.2f;
                gameObject.layer = Layers.Actor;
            }
        }

        static void Size(MonsterKind k, out float radius, out float height, out float reach)
        {
            switch (k)
            {
                case MonsterKind.Brute: radius = 0.6f; height = 2.3f; reach = 1.2f; break;
                case MonsterKind.Crawler: radius = 0.6f; height = 0.9f; reach = 0.5f; break;
                case MonsterKind.OreGolem: radius = 0.8f; height = 2.3f; reach = 1.1f; break;
                case MonsterKind.Hollow: radius = 0.45f; height = 3.0f; reach = 1.2f; break;
                case MonsterKind.Sporeback: radius = 0.6f; height = 1.9f; reach = 1.0f; break;
                case MonsterKind.Shard: radius = 0.45f; height = 2.4f; reach = 1.1f; break;
                case MonsterKind.Cinder: radius = 0.7f; height = 2.4f; reach = 1.2f; break;
                case MonsterKind.Stitches: radius = 0.5f; height = 2.1f; reach = 1.1f; break;
                case MonsterKind.Longneck: radius = 0.45f; height = 2.6f; reach = 1.2f; break;
                case MonsterKind.Clown: radius = 0.55f; height = 2.1f; reach = 1.1f; break;
                case MonsterKind.Diver: radius = 0.55f; height = 2.1f; reach = 1.1f; break;
                case MonsterKind.Conductor: radius = 0.45f; height = 2.4f; reach = 1.2f; break;
                case MonsterKind.Bacteria: radius = 0.45f; height = 2.6f; reach = 1.3f; break;
                case MonsterKind.Partygoer: radius = 0.5f; height = 2.1f; reach = 1.1f; break;
                case MonsterKind.Wyrm: radius = 0.6f; height = 1.6f; reach = 0.9f; break;
                case MonsterKind.Lurch: radius = 0.5f; height = 2.1f; reach = 1.1f; break;
                case MonsterKind.Krampus: radius = 0.6f; height = 2.4f; reach = 1.2f; break;
                case MonsterKind.Wendigo: radius = 0.5f; height = 2.4f; reach = 1.2f; break;
                case MonsterKind.Warden: radius = 0.8f; height = 3.0f; reach = 1.4f; break;
                case MonsterKind.BunBun: radius = 0.22f; height = 0.45f; reach = 0.3f; break;
                case MonsterKind.Mimic: radius = 0.25f; height = 1.1f; reach = 0.6f; break;
                case MonsterKind.Swarm: radius = 0.5f; height = 1.5f; reach = 1.0f; break;
                case MonsterKind.Wilt: radius = 0.45f; height = 2.0f; reach = 1.1f; break;
                case MonsterKind.Gnash: radius = 0.45f; height = 1.9f; reach = 1.0f; break;
                case MonsterKind.Umbra: radius = 0.7f; height = 2.1f; reach = 1.0f; break;
                default: radius = 0.35f; height = 2.1f; reach = 1.1f; break;
            }
        }

        /// <summary>Gnash and the Ore Golem hear you mining.</summary>
        public void Wake(Vector3 noise)
        {
            if (_rest > 0f) return;
            if ((noise - transform.position).sqrMagnitude > (Route != null ? 32f * 32f : 18f * 18f)) return;
            if (_asleep || Route != null && Mind == State.Patrol) { _asleep = false; Growl(); }
            _lastSeen = noise;
            if (Mind != State.Chase) Mind = State.Search;
            _searchLeft = 12f;
        }

        /// <summary>It heard something over there.</summary>
        public void Investigate(Vector3 where)
        {
            _asleep = false;
            _lastSeen = where;
            _searchLeft = 14f;
            if (Mind != State.Chase) Mind = State.Search;
            Growl();
        }

        void Growl()
        {
            if (_growl > 0f) return;
            _growl = 7f;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = Kind == MonsterKind.Hollow ? 12 : Kind == MonsterKind.Swarm ? 11 : Kind == MonsterKind.Umbra ? 20 : Kind == MonsterKind.Gnash ? 18 : Kind == MonsterKind.Shard ? 31 : 3, P = Num.N(transform.position) });
        }

        /// <summary>
        /// It got hit. <paramref name="limb"/>: where. Hit the same one often enough and it comes off; the last hit always takes what it hit.
        /// <paramref name="push"/>: which way, and how hard.
        /// </summary>
        public void Hurt(int damage, Actor by, int limb = -1, Vector3 push = default(Vector3))
        {
            if (Dead || damage <= 0 || Kind == MonsterKind.BunBun) return;
            _asleep = false;
            Hp -= damage;
            if (by != null) { _lastSeen = by.Body; if (Mind == State.Patrol) { Mind = State.Search; _searchLeft = 6f; } }
            if (Kind == MonsterKind.Swarm)
            {
                int dead = Limbs.DeadBugs(Hp, _info.Hp);
                if (dead > Lost && Hp > 0) { Thing.Change(Limbs.Pack(Kind, dead)); Thing.Look.SetLost(dead, true); }
            }
            else if (Game.Instance.Mode.Breakable && limb >= 0 && limb < _shot.Length && Thing.Look.Has((Limb)limb))
            {
                _shot[limb] += damage;
                if (Hp <= 0 || limb != (int)Limb.Body && _shot[limb] >= Limbs.Share(Kind, (Limb)limb) * _info.Hp) Lose((Limb)limb, by, null, push + Vector3.up);
            }
            if (Hp <= 0) Die(by, push);
        }

        /// <summary>A sword goes through it. False: not something you can cut like that.</summary>
        public bool Sliced(int limb, int damage, Actor by, Vector3 push)
        {
            if (Dead || limb < 0 || limb >= _shot.Length || Kind == MonsterKind.Swarm || Kind == MonsterKind.BunBun || !Thing.Look.Has((Limb)limb)) return false;
            if (limb == (int)Limb.Body && Hp > damage * 2) return false; // through the middle only when it's nearly done for
            _asleep = false;
            if (by != null) _lastSeen = by.Body;
            Hp -= limb == (int)Limb.Body ? Hp : Mathf.CeilToInt(Limbs.Share(Kind, (Limb)limb) * _info.Hp);
            Lose((Limb)limb, by, null, push + Vector3.up);
            if (Hp <= 0) Die(by, push);
            return true;
        }

        /// <summary>Somebody tears this limb off it with their bare hands.</summary>
        public void Torn(Limb l, Actor by, Vector3 hand, Vector3 push)
        {
            if (Dead || !Thing.Look.Has(l)) return;
            _asleep = false;
            Hp -= Mathf.CeilToInt(Limbs.Share(Kind, l) * _info.Hp);
            if (by != null) _lastSeen = by.Body;
            Lose(l, by, hand, push);
            if (Hp <= 0) Die(by, -push);
        }

        void Lose(Limb l, Actor by, Vector3? hand, Vector3 push)
        {
            Game.Instance.Mode.Sever(Thing, l, hand, push);
            if (Limbs.Deadly(Kind, l)) { Hp = 0; return; }
            // That hurt. It needs a moment.
            _stun = Mathf.Max(_stun, 1.1f);
            _growl = 0f;
            Growl();
            if (by != null && Mind == State.Patrol) { Mind = State.Search; _searchLeft = 8f; }
        }

        void Die(Actor by, Vector3 push)
        {
            if (Dead) return;
            Dead = true;
            Hp = 0;
            _growl = 0f;
            Growl();
            OnDeath?.Invoke(this, by);
            if (Undying) Game.Instance.Mode.Again(this);
            Brainless(push);
        }

        /// <summary>The body stays, whatever was thinking in it is gone.</summary>
        void Brainless(Vector3 push)
        {
            Dead = true;
            if (_agent != null) { _agent.enabled = false; Destroy(_agent); }
            Destroy(this);
            Carcass.Drop(Thing, push);
        }

        /// <summary>Somebody else of the same kind who wants the same.</summary>
        public void TakeOver(MonsterBot from)
        {
            Targets = from.Targets;
            OnTouch = from.OnTouch;
            OnDeath = from.OnDeath;
            KnowsAll = from.KnowsAll;
            Undying = from.Undying;
            Sight = from.Sight;
            Route = from.Route;
            Cares = from.Cares;
            Hatched = from.Hatched;
        }

        bool SeenByAnyone()
        {
            Vector3 c = transform.position + Vector3.up * 1.4f;
            foreach (var a in Game.Instance.People)
            {
                if (a.Gone || !a.Alive) continue;
                Vector3 to = c - a.Head;
                if (to.magnitude < 40f && Vector3.Dot(a.Forward, to.normalized) > 0.6f && !Physics.Linecast(a.Head, c, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        /// <summary>A Partygoer never looks under the table.</summary>
        bool Hidden(Actor t) => Kind == MonsterKind.Partygoer && UnderSomething(t);
        public static bool UnderSomething(Actor t) => Physics.Raycast(t.Body, Vector3.up, 0.85f, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        /// <summary>From how far away the Wyrm hears somebody right now. Creeping is quiet, running isn't, talking is the worst.</summary>
        float Noise(Actor t)
        {
            Vector3 at = t.Body, was;
            float pace = _heardAt.TryGetValue(t.Id, out was) ? (at - was).magnitude / 0.2f : 0f;
            _heardAt[t.Id] = at;
            if (pace > 14f) pace = 0f; // teleported
            float loud = pace < 1.6f ? 1.4f : pace < 3f ? 4.5f : pace < 5f ? 11f : 17f;
            return Mathf.Max(loud, t.Is(PlayerFlags.Talking) ? 32f : 0f);
        }
        readonly System.Collections.Generic.Dictionary<int, Vector3> _heardAt = new System.Collections.Generic.Dictionary<int, Vector3>();

        /// <summary>A shot, a bang: the Wyrm comes to see what that was.</summary>
        public void Racket(Vector3 where, float reach)
        {
            if (Dead || Kind != MonsterKind.Wyrm || (where - transform.position).magnitude > reach) return;
            if (Mind != State.Chase) Investigate(where);
        }

        void Look()
        {
            Actor best = null;
            float bestD = float.MaxValue;
            Vector3 eye = transform.position + Vector3.up * Mathf.Max(0.6f, _reachHeight + 0.4f);
            Actor near = null;
            float nearD = float.MaxValue;
            foreach (var t in Targets)
            {
                if (_rest > 0f) break;
                if (t == null || !t.Alive || t.Unseen || (Mods.Invincible && t is LocalActor) || Cares != null && !Cares(t) || Hidden(t)) continue;
                float d = (t.Body - transform.position).magnitude, ears = Ears;
                if (d < nearD) { nearD = d; near = t; }
                if (!KnowsAll)
                {
                    if (Kind == MonsterKind.Wyrm)
                    {
                        // It's blind. It hears you talk, and it hears you hurry.
                        if (d > Noise(t)) continue;
                        if (d < bestD) { bestD = d; best = t; }
                        continue;
                    }
                    bool hear = d < ears;
                    bool see = d < Sight && Vector3.Dot(transform.forward, (t.Body - eye).normalized) > -0.15f && !Physics.Linecast(eye, t.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                    if (!hear && !see) continue;
                }
                if (d < bestD) { bestD = d; best = t; }
            }
            if (best != null)
            {
                if (Mind != State.Chase && bestD < 14f) Growl();
                Mind = State.Chase;
                Prey = best;
                _lastSeen = best.Body;
                _searchLeft = Kind == MonsterKind.Lurch ? 18f : 7f; // this one doesn't give up
            }
            else
            {
                Prey = null;
                if (Mind == State.Chase) Mind = State.Search;
                if (Route == null || Mind != State.Patrol || near == null || nearD > Smells) return;
                // Somebody's in its cave. It comes and has a look, roughly your way.
                _prowl -= 0.2f;
                if (_prowl > 0f) return;
                _prowl = Comes;
                _lastSeen = near.Body + Random.insideUnitSphere * 5f;
                _searchLeft = 16f;
                Mind = State.Search;
                Growl();
            }
        }

        void Update()
        {
            if (Dead) return;
            float dt = Time.deltaTime;
            _growl -= dt;
            _trick -= dt;
            _touchWait -= dt;
            Thing.Speed = 0f;
            Thing.Anim = _asleep ? NetThing.Mood.Asleep : NetThing.Mood.None;
            if (_bun != null && BunUpdate(dt)) return;
            _stun -= dt;
            _immune -= dt;
            _rest -= dt;
            _boostLeft -= dt;
            bool watched = Kind == MonsterKind.Statue && SeenByAnyone();
            _unseen = watched ? 0f : _unseen + dt;
            bool stopped = Frozen || _asleep || _stun > 0f || watched;
            if (_leap > 0f)
            {
                _leap -= dt;
                if (_agent.enabled && _agent.isOnNavMesh && !stopped) _agent.Move(_leapV * dt);
            }
            if (_asleep && !Frozen)
                foreach (var t in Targets) if (t != null && t.Alive && (t.Body - transform.position).sqrMagnitude < 3.5f * 3.5f) { _asleep = false; Growl(); }
            if (_agent.enabled && _agent.isOnNavMesh) _agent.isStopped = stopped;
            if (stopped) return;

            _repath -= dt;
            if (_repath <= 0f) { _repath = 0.2f; Look(); Steer(); }
            float dist = Prey != null ? (Prey.Body - transform.position).magnitude : 99f;
            float speed = Pace * _info.Speed * Limbs.Speed(Kind, Lost) * (Mind == State.Chase ? (dist < 3f ? 1.5f : 1.2f) : Kind == MonsterKind.Lurch && Mind == State.Search || Kind == MonsterKind.Wyrm && Mind == State.Search ? 1.1f : Kind == MonsterKind.Wyrm ? 0.8f : 0.6f) * (_boostLeft > 0f ? _boost : 1f);
            if (Kind == MonsterKind.Statue) speed = _info.Speed * 0.72f * StatueRules.Speed(_unseen); // the longer nobody looks...
            Vector3 v;
            if (Kind == MonsterKind.Swarm && Fly(speed, dt, out v)) { }
            else if (_agent.enabled && _agent.isOnNavMesh) { _agent.speed = speed; v = _agent.velocity; }
            else v = Vector3.zero;
            v.y = 0;
            if (v.sqrMagnitude > 0.05f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v.normalized), 1f - Mathf.Exp(-9f * dt));
            Thing.Speed = v.magnitude;
            // The Mimic keeps its friendly face on until it's nearly on you.
            if (Mind == State.Chase && (Kind != MonsterKind.Mimic || dist < 4.5f)) Thing.Anim |= NetThing.Mood.Angry;
            if (Flood.On && Kind != MonsterKind.Swarm && _agent.enabled && _agent.isOnNavMesh)
            {
                Vector3 floor = transform.position - Vector3.up * _agent.baseOffset;
                _agent.baseOffset = Flood.Rise(floor, _agent.baseOffset, Prey != null && Prey.Alive ? Prey.Body.y - floor.y - _agent.height * 0.6f : 0.4f + 0.4f * Mathf.Sin(Time.time * 0.6f), _agent.height, dt);
            }
            Special(dist, dt);
            Touch();
        }

        void Steer()
        {
            if (!_agent.enabled || !_agent.isOnNavMesh) return;
            Vector3 np;
            if (Mind == State.Patrol)
            {
                if (_agent.hasPath && _agent.remainingDistance > 1f) return;
                if (Route != null) { if (GameMap.NavPoint(Route[Random.Range(0, Route.Length)], 4f, out np)) _agent.SetDestination(np); return; }
                if (GameMap.NavPoint(_home + Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward * Random.Range(4f, 22f), 3f, out np)) _agent.SetDestination(np);
                return;
            }
            if (Mind == State.Search)
            {
                _searchLeft -= 0.2f;
                if (_searchLeft <= 0f || (transform.position - _lastSeen).sqrMagnitude < 2f) { Mind = State.Patrol; _home = transform.position; return; }
            }
            Vector3 goal = Game.Instance.Map.Nearest(transform.position, Prey != null ? Prey.Feet : _lastSeen);
            if (GameMap.NavPoint(goal, 2.5f, out np) || GameMap.NavPoint(goal, 8f, out np)) _agent.SetDestination(np);
        }

        /// <summary>The Swarm flies straight at you whenever nothing is in the way.</summary>
        bool Fly(float speed, float dt, out Vector3 v)
        {
            v = Vector3.zero;
            Vector3 centre = transform.position + Vector3.up;
            bool clear = Prey != null && Prey.Alive && !Physics.SphereCast(centre, 0.25f, (Prey.Body - centre).normalized, out _, Mathf.Max(0.1f, (Prey.Body - centre).magnitude - 0.4f), Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (clear)
            {
                if (_agent.enabled) _agent.enabled = false;
                _flying = true;
                Vector3 d = Prey.Body - Vector3.up - transform.position;
                v = d.normalized * speed;
                transform.position += Vector3.ClampMagnitude(v * dt, d.magnitude);
                return true;
            }
            if (!_flying) return false;
            // Lost sight: drift down to the floor and walk the corridors like everyone else.
            Vector3 np;
            if (GameMap.NavPoint(transform.position, 12f, out np))
            {
                transform.position = Vector3.MoveTowards(transform.position, np, speed * dt);
                if ((transform.position - np).sqrMagnitude < 0.05f) { _flying = false; _agent.enabled = true; }
            }
            return true;
        }

        void Special(float dist, float dt)
        {
            if (_pulled != null)
            {
                _pull -= dt;
                if (_pull <= 0f || !_pulled.Alive) _pulled = null;
            }
            if (_trick > 0f || Prey == null) return;
            var mode = Game.Instance.Mode;
            var me = Perks.User.Of(this);
            Vector3 aim = (Prey.Body - me.Eye).normalized;
            bool clear = !Physics.Linecast(me.Eye, Prey.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            switch (Kind)
            {
                case MonsterKind.Wilt:
                    if (dist < 3f || dist > 10f || Physics.Linecast(transform.position + Vector3.up * 1.2f, Prey.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { _trick = 0.5f; break; }
                    _trick = 6f;
                    Vine(this.Thing.Id, transform.position, Prey);
                    _pulled = Prey;
                    _pull = 1f;
                    break;
                case MonsterKind.Mimic:
                    _trick = Random.Range(7f, 14f);
                    if (dist > 6f && Random.value < 0.6f) Perks.Use(mode, me, Kind, aim); // now it looks like you
                    Game.Instance.Emit(new NetAct { Kind = ActKind.MimicSpeak, A = Random.Range(0, 1000), P = Num.N(transform.position + Vector3.up) });
                    break;
                case MonsterKind.Brute: Trick(mode, me, aim, dist > 2.2f && dist < 5f, 9f); break;
                case MonsterKind.Crawler: Trick(mode, me, aim, clear && dist > 3f && dist < 8f, 6f); break;
                case MonsterKind.OreGolem: Trick(mode, me, aim, clear && dist > 5f && dist < 20f, 6f); break;
                case MonsterKind.Swarm: Trick(mode, me, aim, clear && dist > 4f && dist < 14f, 10f); break;
                case MonsterKind.Hollow: Trick(mode, me, aim, dist < 13f, 14f); break;
                case MonsterKind.Sporeback: Trick(mode, me, aim, dist < 4.5f, 8f); break;
                case MonsterKind.Shard: Trick(mode, me, aim, clear && dist > 3f && dist < 16f, 6f); break;
                case MonsterKind.Cinder: Trick(mode, me, aim, clear && dist < 5.5f, 7f); break;
                case MonsterKind.Umbra: Trick(mode, me, aim, dist < 18f, 16f); break;
                case MonsterKind.Stitches: Trick(mode, me, aim, clear && dist > 3f && dist < 12f, 9f); break;
                case MonsterKind.Longneck: Trick(mode, me, aim, clear && dist > 2.5f && dist < 7.5f, 6f); break;
                case MonsterKind.Clown: Trick(mode, me, aim, clear && dist > 4f && dist < 16f, 6f); break;
                case MonsterKind.Diver: Trick(mode, me, aim, dist > 3f && dist < 9f, 10f); break;
                case MonsterKind.Conductor: Trick(mode, me, aim, clear && dist > 3f && dist < 18f, 11f); break;
                case MonsterKind.Bacteria: Trick(mode, me, aim, dist > 3f && dist < 13f, 8f); break;
                case MonsterKind.Partygoer: Trick(mode, me, aim, dist < 7f, 12f); break;
                case MonsterKind.Wyrm: Trick(mode, me, aim, dist < 16f, 16f); break;
                case MonsterKind.Lurch: Trick(mode, me, aim, dist > 6f, 11f); break;
                case MonsterKind.Krampus: Trick(mode, me, aim, clear && dist > 2.5f && dist < 9f, 7f); break;
                case MonsterKind.Wendigo: Trick(mode, me, aim, dist < 14f, 13f); break;
                case MonsterKind.Warden: Trick(mode, me, aim, dist < 22f, 7f); break;
                default: _trick = 5f; break;
            }
        }

        void Trick(ModeController mode, Perks.User me, Vector3 aim, bool now, float wait) { _trick = now && Perks.Use(mode, me, Kind, aim) ? wait * Random.Range(0.9f, 1.3f) : 0.5f; }

        /// <summary>Lash a vine at somebody and yank them closer.</summary>
        public static void Vine(int from, Vector3 at, Actor victim)
        {
            Game.Instance.Emit(new NetAct { Kind = ActKind.Attach, A = from, B = victim.Id, P = Num.N(victim.Body), F = 0.9f });
            Vector3 pull = at - victim.Feet;
            victim.Push(pull.normalized * Mathf.Clamp(pull.magnitude * 1.1f, 3f, 9f) + Vector3.up * 2.5f);
        }

        void Touch()
        {
            if (_info.Reach <= 0f || OnTouch == null || _touchWait > 0f) return;
            float r2 = _info.Reach * Limbs.Reach(Kind, Lost);
            r2 *= r2;
            if (_rest > 0f) return;
            foreach (var t in Targets)
            {
                if (t == null || !t.Alive || t.Unseen || (Mods.Invincible && t is LocalActor) || Cares != null && !Cares(t) || Hidden(t)) continue;
                if ((t.Body - ReachPoint).sqrMagnitude > r2 && (t.Head - ReachPoint).sqrMagnitude > r2 * 0.8f) continue;
                _touchWait = 0.8f;
                OnTouch(this, t);
                return;
            }
        }

        /// <summary>Bun-Bun follows you, you can throw it away, and at some point... Returns true while it's being carried or flying.</summary>
        bool BunUpdate(float dt)
        {
            if (!Frozen && _bun.Tick(dt))
            {
                // It tears open from the inside.
                Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 3, P = Num.N(transform.position + Vector3.up * 0.3f) });
                Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(transform.position) });
                var h = Spawn(MonsterKind.Hollow, transform.position);
                h.TakeOver(this);
                h.KnowsAll = true;
                h.Prey = Prey;
                Hatched?.Invoke(h);
                Brainless(Vector3.up);
                return true;
            }
            var body = Thing.Body;
            if (Thing.HeldBy >= 0) { _agent.enabled = false; _air = 0.8f; return true; }
            if (_agent.enabled) return false;
            _air -= dt;
            if (_air > 0f || body.linearVelocity.sqrMagnitude > 1f && _air > -4f) return true;
            body.isKinematic = true;
            Vector3 p;
            if (!GameMap.NavPoint(transform.position, 10f, out p)) p = _home;
            transform.SetPositionAndRotation(p, Quaternion.identity);
            _agent.enabled = true;
            return false;
        }
        public System.Action<MonsterBot> Hatched;
    }
}
