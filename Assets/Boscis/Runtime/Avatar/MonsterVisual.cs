using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What a monster looks like, how it walks and how it comes apart. No thinking in here: bots, players and network copies all use it.
    /// Every limb hangs on a joint of its own (<see cref="Anatomy"/> has the numbers), with a hit box in the shape of that limb.
    /// </summary>
    public class MonsterVisual : MonoBehaviour
    {
        sealed class Piece
        {
            public Limb Limb;
            public Anatomy.Cut Cut;
            public Transform Joint;
            public readonly List<MeshFilter> Meshes = new List<MeshFilter>();
            public GameObject Box, Wound;
            /// <summary>Knee and ankle, or elbow and wrist. Null: it doesn't bend.</summary>
            public Joints Bones;
            public float Lift;
            /// <summary>From the joint to its far end when it stands still.</summary>
            public Vector3 Rest;
            // Nothing holds it up any more: it swings.
            public Vector3 Tip, Speed;
            public bool Loose;
            public float Still;
            // Somebody has got hold of it.
            public Vector3 Grip, Toward;
            public float PulledAt = -9f, Give;
            public bool Slid;
        }

        public MonsterKind Kind { get; private set; }
        /// <summary>What it has lost so far (Limbs.Bit of everything that's gone; for the Swarm how many are dead).</summary>
        public int Lost { get; private set; }
        /// <summary>The model itself: it bobs, leans and lies down inside the thing it belongs to.</summary>
        public Transform Model => _model;

        Transform _model;
        readonly List<Piece> _pieces = new List<Piece>();
        readonly Piece[] _by = new Piece[10];
        readonly List<Transform> _bugs = new List<Transform>();
        MeshFilter _neck;
        Mesh _neckWhole;
        BlobShadow _shadow;
        MonkeyAvatar _monkey;
        Acting _acting;
        /// <summary>The Mimic pretends to be one of you: what its hands are up to.</summary>
        public Gesture Act;
        FogBody _fog;
        WyrmBody _wyrm;
        LineRenderer _long;
        Vector3 _biteAt;
        float _biteLeft, _biteFor;
        /// <summary>The Mimic's monkey.</summary>
        public MonkeyAvatar Monkey => _monkey;
        LineRenderer _vine;
        Vector3 _vineTo;
        float _phase, _vineLeft, _wake = 1f, _down, _lean, _sag;

        public static MonsterVisual Create(Transform parent, MonsterKind kind, int seed = 0)
        {
            var go = new GameObject("Look_" + kind);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<MonsterVisual>();
            v.Build(kind, seed);
            return v;
        }

        void Build(MonsterKind kind, int seed)
        {
            Kind = kind;
            _phase = seed * 1.7f;
            switch (kind)
            {
                case MonsterKind.Mimic:
                    // Looks exactly like a player... until it's close.
                    _monkey = MonkeyAvatar.Create(transform, false, Layers.Actor);
                    _acting = new Acting(seed);
                    var rng = new System.Random(seed + 5);
                    string[] hats = { "", "HatParty", "HatBeanie", "HatCowboy" };
                    _monkey.SetLook(Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.75f), hats[rng.Next(hats.Length)], "", false);
                    _monkey.SetName(BotNames.Pick(rng.Next(100)), Color.white);
                    break;
                case MonsterKind.Umbra:
                    _fog = FogBody.Create(transform, seed);
                    break;
                case MonsterKind.Wyrm:
                    _wyrm = WyrmBody.Create(transform, seed);
                    break;
                case MonsterKind.Swarm:
                    for (int i = 0; i < Limbs.Bugs; i++)
                    {
                        var b = Make.Model("SwarmBug", transform);
                        if (b == null) break;
                        b.transform.localScale = Vector3.one * (0.8f + (i % 4) * 0.12f);
                        _bugs.Add(b.transform);
                    }
                    break;
                default:
                    var m = Make.Model(kind.ToString(), transform);
                    if (m == null) return;
                    _model = m.transform;
                    Sort(m);
                    break;
            }
            Layers.SetRecursive(gameObject, Layers.Actor);
            if (kind != MonsterKind.Mimic && kind != MonsterKind.Umbra) _shadow = Make.Shadow(transform, kind == MonsterKind.BunBun ? 0.22f : kind == MonsterKind.Crawler ? 0.8f : 0.6f);
        }

        /// <summary>Which mesh goes with which limb: eyes, teeth and jaws ride on the head, claws on the arms and legs.</summary>
        void Sort(GameObject model)
        {
            var parts = model.GetComponentsInChildren<MeshFilter>(true);
            foreach (var l in Limbs.Has(Kind))
            {
                var p = new Piece { Limb = l, Cut = Anatomy.Of(Kind, l) };
                _pieces.Add(p);
                _by[(int)l] = p;
                if (l == Limb.Body || p.Cut == null) continue;
                foreach (var f in parts) if (Limbs.Of(Kind, f.name) == l) p.Meshes.Add(f);
                foreach (var f in parts) if (p.Cut.Neck != null && f.name == p.Cut.Neck) { _neck = f; _neckWhole = f.sharedMesh; }
                if (p.Meshes.Count == 0) continue; // the Statue is one solid lump
                p.Joint = new GameObject("Joint_" + l).transform;
                p.Joint.SetParent(_model, false);
                p.Joint.localPosition = p.Cut.Joint;
                foreach (var f in p.Meshes) f.transform.SetParent(p.Joint, true);
                p.Rest = p.Cut.Tip - p.Cut.Joint;
                p.Bones = Joints.Make(Kind, l, _model, p.Joint, p.Cut.Joint, p.Meshes);
            }
        }

        // ---------------------------------------------------------------- hit boxes

        /// <summary>Makes it something you can hit and take hold of, exactly where you see it. <paramref name="rip"/>: its limbs come off when you pull.</summary>
        public void MakeTarget(int id, bool rip = true)
        {
            switch (Kind)
            {
                case MonsterKind.Mimic: _monkey.MakeTarget(id, true); return;
                case MonsterKind.Umbra:
                {
                    var cap = Box(transform, "Fog", Limb.Body, id, false).AddComponent<CapsuleCollider>();
                    cap.isTrigger = true;
                    cap.center = new Vector3(0, 1.05f, 0);
                    cap.height = 2.1f;
                    cap.radius = 0.55f;
                    return;
                }
                case MonsterKind.Wyrm:
                    foreach (var b in _wyrm.Pieces)
                    {
                        var c = Box(b, "Ring", Limb.Body, id, false).AddComponent<SphereCollider>();
                        c.isTrigger = true;
                        c.radius = b == _wyrm.Pieces[0] ? 0.3f : 0.42f;
                    }
                    return;
                case MonsterKind.Swarm:
                    foreach (var b in _bugs)
                    {
                        var c = Box(b, "Bug", Limb.Body, id, rip).AddComponent<SphereCollider>();
                        c.isTrigger = true;
                        c.radius = 0.17f;
                    }
                    return;
            }
            if (_model == null) return;
            foreach (var p in _pieces) Fit(p, p.Limb, id, rip);
            if (_by[(int)Limb.Body] == null) Fit(null, Limb.Body, id, false);
        }

        void Fit(Piece p, Limb limb, int id, bool rip)
        {
            string key = Kind + "|" + limb;
            if (!Shapes.Has(key)) return;
            bool jointed = p != null && p.Joint != null;
            var box = Box(jointed ? p.Joint : _model, "Hit_" + limb, limb, id, rip);
            if (jointed) box.transform.localPosition = -p.Cut.Joint; // the shapes are in the model's space
            Shapes.Fit(box, key, 1f, true);
            if (p != null) p.Box = box;
        }

        static GameObject Box(Transform on, string name, Limb limb, int id, bool rip)
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(on, false);
            var h = go.AddComponent<Hitbox>();
            h.TargetId = id;
            h.Limb = (int)limb;
            if (rip) Spot(go, limb, id);
            return go;
        }

        static void Spot(GameObject on, Limb limb, int id)
        {
            var r = on.AddComponent<RipSpot>();
            r.TargetId = id;
            r.Part = LimbPart.Of(limb);
        }

        // ---------------------------------------------------------------- coming apart

        /// <summary>Is this one still on it?</summary>
        public bool Has(Limb l)
        {
            if ((Lost & Limbs.Bit(l)) != 0) return false;
            var all = Limbs.Has(Kind);
            for (int i = 0; i < all.Count; i++) if (all[i] == l) return true;
            return false;
        }

        /// <summary>What it has lost. <paramref name="fresh"/>: only just, so it's still bleeding.</summary>
        public void SetLost(int lost, bool fresh = false)
        {
            if (lost == Lost) return;
            int was = Lost;
            Lost = lost;
            if (Kind == MonsterKind.Swarm)
            {
                for (int i = 0; i < _bugs.Count; i++)
                {
                    bool there = i >= lost;
                    if (fresh && !there && _bugs[i].gameObject.activeSelf) Lump.Toss(Object.Instantiate(_bugs[i].gameObject, _bugs[i].position, _bugs[i].rotation), Random.insideUnitSphere * 1.5f, Inside.Plant);
                    _bugs[i].gameObject.SetActive(there);
                }
                return;
            }
            if (_monkey != null)
            {
                if ((was & ~lost) != 0) { _monkey.Heal(); was = 0; }
                foreach (var l in Limbs.Has(Kind)) if ((lost & ~was & Limbs.Bit(l)) != 0) _monkey.LosePart(LimbPart.Monkey(l), 99999f, !fresh);
                return;
            }
            foreach (var p in _pieces)
            {
                bool gone = (lost & Limbs.Bit(p.Limb)) != 0;
                if (gone == ((was & Limbs.Bit(p.Limb)) != 0)) continue;
                if (gone) Take(p, fresh); else GiveBack(p);
            }
        }

        void Take(Piece p, bool fresh)
        {
            var inside = Anatomy.Of(Kind);
            var skin = Anatomy.Skin(Kind);
            p.Wound = new GameObject("Torn_" + p.Limb);
            var root = p.Wound.transform;
            root.SetParent(_model, false);
            Vector3 at, way;
            float size;
            if (p.Limb == Limb.Body)
            {
                Anatomy.Belly(Kind, out at, out way, out size);
                Gore.Torn(root, "Stump", at - way * size * 0.3f, Anatomy.Facing(way), new Vector2(size, size * 1.15f), inside, skin, false);
                if (inside == Inside.Flesh || inside == Inside.Plant)
                {
                    // What was in there hangs out.
                    var turn = Anatomy.Facing(way);
                    Gore.Bit(root, "Guts", at + turn * new Vector3(0.1f, -0.35f, 0.35f) * size, turn * Quaternion.Euler(12f, 0, 8f), size * 4.2f, inside);
                    Gore.Bit(root, "Guts", at + turn * new Vector3(-0.35f, -1.5f, 0.3f) * size, turn * Quaternion.Euler(-10f, 0, -84f), size * 3.6f, inside);
                }
                if (p.Box != null) { var spot = p.Box.GetComponent<RipSpot>(); if (spot != null) Destroy(spot); }
            }
            else
            {
                var c = p.Cut;
                at = c.At;
                way = c.Out;
                size = (c.Wide.x + c.Wide.y) * 0.5f;
                if (p.Joint != null)
                {
                    foreach (var f in p.Meshes)
                    {
                        if (f.name != c.Stub) continue;
                        float near = 1.8f * Mathf.Max(c.Wide.x, c.Wide.y) + (c.Joint - c.At).magnitude;
                        var stub = new GameObject("Stub");
                        stub.transform.SetParent(root, false);
                        stub.AddComponent<MeshFilter>().sharedMesh = Slicer.Cut(f.sharedMesh, Slicer.KeyOf(f.sharedMesh) + "|stub", ToModel(p, f.transform), c.At, -c.Out, true, near);
                        stub.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials;
                    }
                    p.Joint.gameObject.SetActive(false);
                }
                if (c.Neck != null && _neck != null) _neck.sharedMesh = Slicer.Cut(_neckWhole, Slicer.KeyOf(_neckWhole) + "|neck", ToModel(null, _neck.transform), c.At, -c.Out);
                Gore.Torn(root, "Stump", at, Anatomy.Facing(way), c.Wide, inside, skin);
            }
            if (inside == Inside.Flesh)
            {
                var wet = new GameObject("Wet").transform;
                wet.SetParent(root, false);
                wet.localPosition = at;
                wet.localRotation = Anatomy.Facing(way);
                Gore.Nerves(wet, size, (int)p.Limb);
                if (fresh) wet.gameObject.AddComponent<Dripper>();
            }
            Layers.SetRecursive(p.Wound, _model.gameObject.layer);
        }

        void GiveBack(Piece p)
        {
            if (p.Wound != null) Destroy(p.Wound);
            p.Wound = null;
            p.Loose = false;
            if (p.Joint != null) p.Joint.gameObject.SetActive(true);
            if (p.Cut != null && p.Cut.Neck != null && _neck != null) _neck.sharedMesh = _neckWhole;
            if (p.Limb == Limb.Body && p.Box != null && p.Box.GetComponent<RipSpot>() == null) Spot(p.Box, Limb.Body, p.Box.GetComponent<Hitbox>().TargetId);
        }

        /// <summary>From one of its parts to the model standing still, however the limb happens to be turned.</summary>
        Matrix4x4 ToModel(Piece p, Transform part) => p == null ? _model.worldToLocalMatrix * part.localToWorldMatrix : Matrix4x4.Translate(p.Cut.Joint) * p.Joint.worldToLocalMatrix * part.localToWorldMatrix;

        /// <summary>Where a limb's torn end is right now, which way it looks (out of the body), and how the whole limb is turned.</summary>
        public bool Where(Limb l, out Vector3 at, out Vector3 way, out Quaternion turn)
        {
            at = transform.position + Vector3.up;
            way = Vector3.up;
            turn = transform.rotation;
            var p = _by[(int)l];
            if (_monkey != null) { at = _monkey.PartPosition(LimbPart.Monkey(l)); turn = _monkey.Body.rotation; return true; }
            if (_model == null) return false;
            if (p == null || p.Cut == null)
            {
                float size;
                Anatomy.Belly(Kind, out at, out way, out size);
                at = _model.TransformPoint(at);
                way = _model.TransformDirection(way);
                turn = _model.rotation;
                return true;
            }
            var on = p.Joint != null ? p.Joint : _model;
            Vector3 off = p.Joint != null ? p.Cut.Joint : Vector3.zero;
            at = on.TransformPoint(p.Cut.PieceAt - off);
            way = on.TransformDirection(p.Cut.PieceOut);
            turn = on.rotation;
            return true;
        }

        /// <summary>
        /// A hand has got hold of this limb and pulls: the limb follows it. <paramref name="grip"/>: where the hand took it, in the model's space
        /// standing still. Gives back how far the hand is past what the limb can stretch to.
        /// </summary>
        public float Pull(Limb l, Vector3 grip, Vector3 hand)
        {
            var p = _by[(int)l];
            if (_model == null) return 0f;
            Vector3 local = _model.InverseTransformPoint(hand);
            if (p == null || p.Joint == null) return (local - grip).magnitude;
            p.Grip = grip - p.Cut.Joint;
            p.Toward = hand;
            p.PulledAt = Time.time;
            return (local - p.Cut.Joint - Reached(p, local)).magnitude;
        }

        /// <summary>Where the spot the hand holds ends up, seen from the joint.</summary>
        static Vector3 Reached(Piece p, Vector3 hand)
        {
            Vector3 d = hand - p.Cut.Joint;
            float stretch = Mathf.Clamp(d.magnitude - p.Grip.magnitude, 0f, Slide);
            return Bend(p, d) * p.Grip.normalized * (p.Grip.magnitude + stretch);
        }

        const float Slide = 0.07f;
        static Quaternion Bend(Piece p, Vector3 d)
        {
            if (p.Grip.sqrMagnitude < 1e-4f || d.sqrMagnitude < 1e-4f) return Quaternion.identity;
            var q = Quaternion.FromToRotation(p.Grip, d);
            float angle = Quaternion.Angle(Quaternion.identity, q), most = p.Limb == Limb.Head ? 38f : 125f;
            return angle > most ? Quaternion.Slerp(Quaternion.identity, q, most / angle) : q;
        }

        void LateUpdate()
        {
            foreach (var p in _pieces)
            {
                if (p.Joint == null) continue;
                bool held = Time.time - p.PulledAt < 0.12f;
                if (!held && p.Give <= 0f) continue;
                p.Give = Mathf.MoveTowards(p.Give, held ? 1f : 0f, Time.deltaTime * (held ? 9f : 4f));
                Vector3 local = _model.InverseTransformPoint(p.Toward), d = local - p.Cut.Joint;
                var bend = Bend(p, d);
                p.Joint.localRotation = Quaternion.Slerp(p.Joint.localRotation, bend, p.Give);
                p.Joint.localPosition = p.Cut.Joint + bend * p.Grip.normalized * Mathf.Clamp(d.magnitude - p.Grip.magnitude, 0f, Slide) * p.Give;
                if (p.Give <= 0f) p.Joint.localPosition = p.Cut.Joint;
                if (p.Bones != null) p.Bones.Ease(0f, 0f, p.Give);
            }
        }

        // ---------------------------------------------------------------- dead

        /// <summary>Nothing holds it up any more: the limbs hang and swing from the body, wherever that goes.</summary>
        public void Flop()
        {
            float dt = Mathf.Min(0.033f, Time.deltaTime);
            if (_shadow != null) { Destroy(_shadow.gameObject); _shadow = null; }
            if (_vine != null) _vine.enabled = false;
            if (_fog != null) { _fog.Fade(); return; }
            if (_wyrm != null) { _wyrm.Fall(); return; }
            if (_monkey != null)
            {
                Vector3 down = Vector3.down * 0.42f;
                Vector3 l = transform.TransformPoint(new Vector3(-0.28f, 0.42f, 0)) + down, r = transform.TransformPoint(new Vector3(0.28f, 0.42f, 0)) + down;
                l.y = Mathf.Max(l.y, transform.position.y - 0.12f);
                r.y = Mathf.Max(r.y, transform.position.y - 0.12f);
                _monkey.PoseLimp(transform.TransformPoint(new Vector3(0, 0.62f, 0)), transform.rotation, l, r);
                return;
            }
            if (_model == null) return;
            float k = 1f - Mathf.Exp(-10f * dt);
            _model.localPosition = Vector3.Lerp(_model.localPosition, Vector3.zero, k);
            _model.localRotation = Quaternion.Slerp(_model.localRotation, Quaternion.identity, k);
            _model.localScale = Vector3.Lerp(_model.localScale, Vector3.one, k);
            foreach (var p in _pieces)
            {
                if (p.Joint == null || !p.Joint.gameObject.activeSelf) continue;
                float length = p.Rest.magnitude, most = p.Limb == Limb.Head ? 50f : p.Limb == Limb.ArmL || p.Limb == Limb.ArmR ? 140f : 75f;
                Vector3 joint = _model.TransformPoint(p.Cut.Joint), straight = _model.TransformDirection(p.Rest) / length;
                if (!p.Loose)
                {
                    p.Loose = true;
                    p.Tip = joint + p.Joint.rotation * p.Rest;
                    p.Speed = Vector3.zero;
                    p.Still = 0f;
                }
                if (p.Give > 0f) p.Still = 0f;
                if (p.Bones != null) p.Bones.Ease(16f + (int)p.Limb * 4f, 10f, 1f - Mathf.Exp(-5f * dt));
                // Lying still costs nothing until the body moves again.
                Vector3 off = p.Tip - joint;
                if (p.Still > 0.8f && Mathf.Abs(off.magnitude - length) < 0.02f) { p.Joint.rotation = Quaternion.FromToRotation(straight, off.normalized) * _model.rotation; continue; }
                p.Speed = (p.Speed + Physics.gravity * dt) * Mathf.Exp(-1.8f * dt);
                Vector3 next = p.Tip + p.Speed * dt;
                RaycastHit hit;
                Vector3 way = next - joint;
                bool lies = Physics.Raycast(joint, way, out hit, way.magnitude + 0.05f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                if (lies) next = hit.point + hit.normal * 0.06f;
                Vector3 dir = (next - joint).normalized;
                dir = Vector3.RotateTowards(straight, dir.sqrMagnitude > 0.5f ? dir : straight, most * Mathf.Deg2Rad, 0f);
                next = joint + dir * length;
                p.Speed = Vector3.ClampMagnitude((next - p.Tip) / dt, 9f) * (lies ? 0.5f : 1f);
                p.Still = p.Speed.sqrMagnitude < 0.05f ? p.Still + dt : 0f;
                p.Tip = next;
                p.Joint.rotation = Quaternion.FromToRotation(straight, dir) * _model.rotation;
            }
        }

        /// <summary>How it lies on its belly without its legs: how far forward it's tipped, how much it's lifted and pushed back then.</summary>
        static Vector3 Belly(MonsterKind k)
        {
            switch (k)
            {
                case MonsterKind.Gnash: return new Vector3(78f, -0.04f, -1.15f);
                case MonsterKind.Hollow: return new Vector3(82f, -0.05f, -1.9f);
                case MonsterKind.OreGolem: return new Vector3(72f, 0.19f, -1.3f);
                case MonsterKind.Sporeback: return new Vector3(76f, 0.15f, -1.0f);
                case MonsterKind.Cinder: return new Vector3(76f, 0.15f, -1.3f);
                case MonsterKind.Stitches: return new Vector3(76f, 0.16f, -1.2f);
                case MonsterKind.Longneck: return new Vector3(80f, 0f, -1.3f);
                case MonsterKind.Clown: return new Vector3(74f, 0.32f, -1.25f);
                case MonsterKind.Diver: return new Vector3(76f, 0.16f, -1.25f);
                case MonsterKind.Conductor: return new Vector3(80f, 0.04f, -1.45f);
                case MonsterKind.Bacteria: return new Vector3(80f, 0f, -1.6f);
                case MonsterKind.Partygoer: return new Vector3(76f, 0.14f, -1.25f);
                case MonsterKind.Lurch: return new Vector3(78f, 0.02f, -1.35f);
                case MonsterKind.Krampus: return new Vector3(76f, 0.14f, -1.45f);
                case MonsterKind.Wendigo: return new Vector3(80f, 0.03f, -1.55f);
                case MonsterKind.Warden: return new Vector3(74f, 0.12f, -1.9f);
                default: return new Vector3(78f, 0.1f, -1.3f);
            }
        }

        float _stun, _spark;
        /// <summary>It's a player's costume, so somebody else decides which way it stands every frame.</summary>
        public bool Worn;
        public void Stun(float seconds) => _stun = Mathf.Max(_stun, seconds);

        /// <summary>0 = curled up asleep, 1 = awake (Ore Golem looks like a rock pile while it sleeps).</summary>
        public void SetAwake(bool awake) => _wake = Mathf.MoveTowards(_wake, awake ? 1f : 0f, Time.deltaTime * 1.4f);

        /// <summary>Wilt: throw the vine at something for a moment.</summary>
        public void ThrowVine(Vector3 to, float seconds)
        {
            if (_vine == null)
            {
                var go = new GameObject("Vine") { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                _vine = go.AddComponent<LineRenderer>();
                _vine.sharedMaterial = Palette.Mat("Vine");
                _vine.widthMultiplier = 0.07f;
                _vine.positionCount = 8;
                _vine.numCapVertices = 2;
                _vine.startColor = _vine.endColor = Color.white;
            }
            _vineTo = to;
            _vineLeft = seconds;
        }

        /// <summary>Longneck: the neck shoots out at something and comes back.</summary>
        public void Stretch(Vector3 to, float seconds) { _biteAt = to; _biteLeft = _biteFor = Mathf.Clamp(seconds, 0.2f, 3f); }

        void Bite(float dt)
        {
            var head = _by[(int)Limb.Head];
            if (_biteFor <= 0f || head == null || head.Joint == null) return;
            _biteLeft -= dt;
            if (_biteLeft <= 0f || !Has(Limb.Head))
            {
                _biteFor = 0f;
                head.Joint.localPosition = head.Cut.Joint;
                if (_long != null) _long.enabled = false;
                return;
            }
            if (_long == null) { _long = BeastFx.Line(transform, "Longneck", 0.13f, 14); _long.gameObject.layer = gameObject.layer; }
            float k = Mathf.Sin(Mathf.Clamp01(1f - _biteLeft / _biteFor) * Mathf.PI);
            Vector3 from = _model.TransformPoint(head.Cut.Joint), way = _biteAt - from;
            Quaternion lean = Quaternion.FromToRotation(_model.up, way.normalized) * _model.rotation;
            head.Joint.rotation = Quaternion.Slerp(head.Joint.rotation, lean, k * 0.62f);
            head.Joint.position = from + way.normalized * Mathf.Max(0f, way.magnitude - 1f) * k;
            _long.enabled = k > 0.02f;
            for (int i = 0; i < 14; i++) { float t = i / 13f; _long.SetPosition(i, Vector3.Lerp(from, head.Joint.position, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f * k + transform.right * Mathf.Sin(t * 7f + _phase * 4f) * 0.07f * Mathf.Sin(t * Mathf.PI)); }
        }

        /// <summary>A real one, not a doll in a menu: it makes noise.</summary>
        public bool Loud;
        float _voice = -1f;
        bool _hunting;

        /// <summary>It roars when it's after you, and grumbles to itself when it isn't. Bun Bun and the statue keep quiet until they chase.</summary>
        void Speak(bool chasing, float dt)
        {
            if (_voice < 0f) _voice = Random.Range(3f, 9f);
            bool now = chasing && !_hunting;
            _hunting = chasing;
            _voice -= dt;
            if (now ? _voice > 6f && _roared : _voice > 0f) return;
            _roared = chasing;
            _voice = chasing ? Random.Range(3.5f, 7f) : Random.Range(9f, 20f);
            if (!chasing && (Kind == MonsterKind.BunBun || Kind == MonsterKind.Statue || Kind == MonsterKind.Mimic)) return;
            Sfx.Play(Sfx.Voice(Kind), transform.position + Vector3.up * 1.2f, chasing ? 1f : 0.45f);
        }
        bool _roared;
        float _step, _paced, _faced, _bank, _drive, _hunt, _jerkIn, _jerk, _jerkZ;

        /// <summary>How heavily it treads: 0 floats, 1 makes the cups rattle.</summary>
        static float Weight(MonsterKind k) => k == MonsterKind.OreGolem || k == MonsterKind.Cinder || k == MonsterKind.Warden || k == MonsterKind.Diver ? 1f : k == MonsterKind.Brute || k == MonsterKind.Sporeback || k == MonsterKind.Clown ? 0.85f : k == MonsterKind.Stitches || k == MonsterKind.Partygoer ? 0.6f : k == MonsterKind.Gnash ? 0.45f : k == MonsterKind.Wilt ? 0.35f : 0.2f;

        float _roof, _bent = 1f, _bend = 1f;
        /// <summary>The tall ones make themselves smaller under a low ceiling, or their heads would be in the floor above.</summary>
        float Stoop(float dt)
        {
            float tall = Kind == MonsterKind.Bacteria ? 3.05f : Kind == MonsterKind.Longneck ? 3.1f : Kind == MonsterKind.Hollow || Kind == MonsterKind.Warden ? 2.95f : 0f;
            if (tall <= 0f || Worn || Game.Instance == null) return 1f;
            _roof -= dt;
            if (_roof <= 0f)
            {
                _roof = 0.2f;
                RaycastHit hit;
                float size = Mathf.Max(0.1f, transform.lossyScale.y);
                _bend = Physics.Raycast(transform.position + Vector3.up * 0.9f, Vector3.up, out hit, tall * size, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Clamp((hit.distance + 0.8f) / (tall * size), 0.6f, 1f) : 1f;
            }
            return _bent = Mathf.MoveTowards(_bent, _bend, dt * 1.5f);
        }

        public void Animate(float speed, bool chasing)
        {
            float dt = Time.deltaTime;
            if (Loud) Speak(chasing, dt);
            var info = Monsters.Get(Kind);
            float amp = Mathf.Clamp01(speed / Mathf.Max(0.5f, info.Speed));
            // A step is as long as its legs allow, and it takes as many as it needs: feet on the ground don't slide.
            var walker = _by[(int)Limb.LegL] != null && _by[(int)Limb.LegL].Bones != null ? _by[(int)Limb.LegL].Bones : null;
            float size = walker != null ? Mathf.Abs(transform.lossyScale.y) : 1f;
            _step = walker == null ? 0f : Mathf.Min(walker.Length * (Kind == MonsterKind.Crawler ? 0.24f : 0.52f), 0.1f + speed / size * 0.17f);
            _phase += dt * (walker != null && speed > 0.15f ? Mathf.PI * speed / size / (2f * _step) : 1.5f + speed * 2.1f);
            if (_stun > 0f)
            {
                // Hit by a laser: stuck, shaking.
                _stun -= dt;
                var shake = _stun > 0f ? Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(-5f, 5f), Random.Range(-4f, 4f)) : Quaternion.identity;
                if (Worn) transform.rotation *= shake; else transform.localRotation = shake;
                speed = 0f;
                chasing = false;
                _spark -= dt;
                if (_spark <= 0f) { _spark = 0.35f; Gore.Dust(transform.position + Vector3.up * Random.Range(0.4f, 1.6f), Random.onUnitSphere, 3); }
            }

            if (_vine != null)
            {
                _vineLeft -= dt;
                _vine.enabled = _vineLeft > 0f;
                Vector3 a = transform.position + Vector3.up * 1.2f + transform.forward * 0.3f;
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    _vine.SetPosition(i, Vector3.Lerp(a, _vineTo, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f + transform.right * Mathf.Sin(t * 9f + _phase * 3f) * 0.06f);
                }
            }

            switch (Kind)
            {
                case MonsterKind.Mimic:
                    _acting.Animate(_monkey, transform, speed, chasing, false, chasing ? Gesture.None : Act);
                    _monkey.ShowMaw(chasing);
                    return;
                case MonsterKind.Umbra: _fog.Animate(speed, chasing); return;
                case MonsterKind.Wyrm: _wyrm.Animate(speed, chasing); return;
                case MonsterKind.Swarm:
                    for (int i = 0; i < _bugs.Count; i++)
                    {
                        float a = _phase * 0.9f + i * 2.4f, r = 0.32f + 0.22f * Mathf.Sin(i * 3.1f + _phase * 0.5f);
                        var p = new Vector3(Mathf.Cos(a) * r, 1.05f + Mathf.Sin(a * 1.3f + i) * 0.32f, Mathf.Sin(a * 1.1f) * r);
                        Vector3 d = p - _bugs[i].localPosition;
                        _bugs[i].localPosition = p;
                        Quaternion look = d.sqrMagnitude > 1e-7f ? Quaternion.Slerp(Quaternion.LookRotation(d.normalized), Quaternion.identity, amp * 0.7f) : Quaternion.identity;
                        _bugs[i].localRotation = Quaternion.Slerp(_bugs[i].localRotation, look, dt * 8f);
                    }
                    return;
                case MonsterKind.BunBun:
                    if (_model == null) return;
                    float hop = speed > 0.2f ? Mathf.Abs(Mathf.Sin(_phase * 1.2f)) : 0f;
                    _model.localPosition = Vector3.up * hop * 0.22f;
                    _model.localRotation = Quaternion.Euler(hop > 0.02f ? Mathf.Cos(_phase * 1.2f) * 12f : Mathf.Sin(_phase) * 2f, 0, 0);
                    return;
                case MonsterKind.Statue:
                    // It never moves while you watch, so it just slides. A tiny lean when it's hunting.
                    if (_model != null) _model.localRotation = Quaternion.Euler(chasing ? 7f : 0f, 0, 0);
                    return;
            }
            if (_model == null) return;

            // Its weight: into a bend, forward when it sets off, back when it stops.
            float heavy = Weight(Kind), ease = 1f - Mathf.Exp(-5f * dt);
            if (dt > 1e-4f)
            {
                float turn = Mathf.DeltaAngle(_faced, transform.eulerAngles.y) / dt;
                _bank = Mathf.Lerp(_bank, Mathf.Clamp(-turn * 0.055f * amp, -11f, 11f), ease);
                _drive = Mathf.Lerp(_drive, Mathf.Clamp((speed - _paced) / dt * 1.3f, -11f, 11f), ease);
                _paced = Mathf.Lerp(_paced, speed, 1f - Mathf.Exp(-8f * dt));
                _hunt = Mathf.Lerp(_hunt, chasing ? 1f : 0f, ease);
            }
            _faced = transform.eulerAngles.y;
            // Now and then the thin ones twitch, as if somebody else moves them.
            if (Kind == MonsterKind.Hollow || Kind == MonsterKind.Gnash || Kind == MonsterKind.Crawler || Kind == MonsterKind.Longneck || Kind == MonsterKind.Bacteria || Kind == MonsterKind.Lurch || Kind == MonsterKind.Wendigo)
            {
                _jerkIn -= dt;
                if (_jerkIn <= 0f) { bool on = _jerk == 0f; _jerk = on ? Random.Range(-28f, 28f) : 0f; _jerkZ = on ? Random.Range(-24f, 24f) : 0f; _jerkIn = on ? Random.Range(0.08f, 0.5f) : Random.Range(chasing ? 0.5f : 1.8f, chasing ? 1.8f : 6f); }
            }
            float step = Mathf.Abs(Mathf.Sin(_phase)), breath = Mathf.Sin(_phase * 1.1f + 0.7f);
            float bob = Mathf.Pow(step, Mathf.Lerp(1f, 0.45f, heavy)) * Mathf.Lerp(0.05f, 0.10f, heavy) * amp;
            float nod = Mathf.Sin(_phase * 2f) * 4f * amp + (chasing ? Random.Range(-1f, 1f) * (Kind == MonsterKind.Hollow ? 5f : 1.5f) : 0f), gaze = Mathf.Sin(_phase * 0.7f) * 10f;
            if (Kind == MonsterKind.Crawler)
            {
                // Tripod walk: legs 0 and 2 on one side move with leg 1 on the other. It sinks down on the side where legs are missing.
                int left = 0, right = 0;
                for (int row = 0; row < 3; row++)
                    for (int side = 0; side < 2; side++)
                    {
                        var l = (Limb)((int)Limb.LegL + row * 2 + side);
                        if (!Has(l)) { if (side == 0) left++; else right++; continue; }
                    }
                _lean = Mathf.Lerp(_lean, (left - right) * 7f, dt * 4f);
                _sag = Mathf.Lerp(_sag, Mathf.Max(left + right - 1, 0) * 0.075f + Mathf.Abs(left - right) * 0.02f, dt * 4f);
                Turn(Limb.Head, nod * 0.6f, gaze * 0.7f + _jerk, _jerkZ);
                _model.localRotation = Quaternion.Euler(_drive * 0.5f, Mathf.Sin(_phase * 2f) * 5f * amp, _lean + _bank);
                _model.localPosition = Vector3.up * (bob * 0.5f - _sag);
                for (int row = 0; row < 3; row++)
                    for (int side = 0; side < 2; side++)
                    {
                        var l = (Limb)((int)Limb.LegL + row * 2 + side);
                        if (Has(l)) Tread(l, _phase + ((row % 2 == 0) == (side == 0) ? 0f : Mathf.PI), amp, 0.24f, 0f);
                    }
                return;
            }

            bool legL = Has(Limb.LegL), legR = Has(Limb.LegR), legs = _by[(int)Limb.LegL] != null;
            // One leg: it hops along, leaning over the leg that's left. No legs: it lies on its belly and pulls itself along by its arms.
            _down = Mathf.MoveTowards(_down, legs && !legL && !legR ? 1f : 0f, dt * 2.4f);
            _lean = Mathf.Lerp(_lean, legs && legL != legR ? (legL ? 9f : -9f) : 0f, dt * 5f);
            if (legs && legL != legR) bob = Mathf.Abs(Mathf.Sin(_phase * 1.3f)) * 0.15f * amp;
            // The model leans and rolls with every step; the legs turn back by as much, so they still come down where the ground is.
            float walk = (1f - _down) * amp, hunch = (Mathf.Lerp(4f, 11f - heavy * 3f, _hunt) * amp + _drive) * (1f - _down), roll = (legL == legR ? Mathf.Cos(_phase) * Mathf.Lerp(2.5f, 5.5f, heavy) * walk : 0f) + _bank * (1f - _down), twist = Mathf.Sin(_phase) * Mathf.Lerp(9f, 5f, heavy) * walk;
            for (int side = 0; side < 2; side++)
            {
                var l = side == 0 ? Limb.ArmL : Limb.ArmR;
                float s = Mathf.Sin(_phase + (side == 0 ? Mathf.PI : 0) - 0.35f); // the arms come a little after the legs
                float reach = chasing ? (Kind == MonsterKind.Hollow || Kind == MonsterKind.Bacteria || Kind == MonsterKind.Wendigo ? -62f : Kind == MonsterKind.Partygoer || Kind == MonsterKind.Lurch ? -70f : Kind == MonsterKind.Gnash ? -52f : -38f) : 0f;
                float sway = Kind == MonsterKind.Wilt ? Mathf.Sin(_phase * 1.3f + side * 2f) * 12f : 0f;
                reach *= _hunt;
                // Hunting, it claws at the air: one arm, then the other.
                float claw = Mathf.Max(0f, Mathf.Sin(_phase * 0.8f + side * Mathf.PI)); claw = claw * claw * claw * _hunt * (Kind == MonsterKind.Wilt ? 12f : 34f);
                float x = s * 24f * Mathf.Max(amp, 0.06f) * (1f - 0.55f * _hunt) + reach - claw - hunch * 0.7f, spread = (side == 0 ? -1f : 1f) * (breath * 1.6f + claw * 0.35f) - roll * 0.5f;
                var arm = _by[(int)l];
                // The elbow gives when the arm swings forward and folds before it strikes; the wrist trails behind.
                if (arm != null && arm.Bones != null && !arm.Loose) arm.Bones.Flex(Mathf.Lerp(4f + Mathf.Max(0f, -s) * 26f * amp + (0.5f + 0.5f * breath) * 4f + _hunt * (16f - claw * 0.55f), 8f + Mathf.Max(0f, s) * 50f, _down), Mathf.Sin(_phase + (side == 0 ? Mathf.PI : 0) - 1.1f) * 14f * Mathf.Max(amp, 0.12f) - claw * 0.6f);
                Turn(l, Mathf.Lerp(x, -146f + s * 17f * Mathf.Max(amp, 0.1f), _down), 0, Mathf.Lerp(sway + spread, (side == 0 ? 1f : -1f) * 8f, _down));
            }
            // Its head stays level and on you while the body rolls underneath.
            Turn(Limb.Head, Mathf.Lerp(nod - hunch * 0.8f, nod - 52f, _down), gaze * (1f - 0.7f * _hunt) - twist * 0.8f + _jerk, -roll * 0.7f + _jerkZ);
            Bite(dt);
            float squash = Kind == MonsterKind.OreGolem ? Mathf.Lerp(0.42f, 1f, _wake) : 1f;
            float air = Kind == MonsterKind.OreGolem ? 0f : breath * 0.009f * (1f + _hunt); // breathing
            _model.localScale = new Vector3(1f + (1f - squash) * 0.25f + air, squash - air * 0.4f, 1f + (1f - squash) * 0.25f + air) * Stoop(dt);
            var belly = Belly(Kind);
            float fall = _down * _down * (3f - 2f * _down);
            _model.localRotation = Quaternion.Euler(belly.x * fall + hunch, twist, _lean * (1f - _down) + roll);
            _model.localPosition = new Vector3(0, bob * (1f - _down) + belly.y * fall, belly.z * fall + Mathf.Sin(_phase * 2f) * 0.05f * amp * _down);
            // Last of all the legs: wherever the body went, the feet go where the ground is.
            for (int side = 0; side < 2; side++)
            {
                var l = side == 0 ? Limb.LegL : Limb.LegR;
                if (Has(l)) Tread(l, _phase + (side == 0 ? 0f : Mathf.PI), amp, Mathf.Lerp(0.2f, 0.13f, heavy), 1f);
            }
        }

        /// <summary>
        /// One leg's part of the walk. For half a round the foot is on the ground and goes back exactly as fast as the body goes forward;
        /// for the other half it swings through the air: heel up first, then the toes.
        /// </summary>
        void Tread(Limb l, float phase, float amp, float high, float heel)
        {
            var p = _by[(int)l];
            if (p == null || p.Joint == null) return;
            if (p.Bones == null) { Turn(l, Stride(phase) * 30f * amp, 0, 0); return; }
            if (_down > 0.02f)
            {
                // On its belly the legs that are left (none, usually) just drag along.
                p.Joint.localRotation = Quaternion.identity;
                return;
            }
            float u = Mathf.Repeat(phase / (Mathf.PI * 2f), 1f), along, up = 0f, pitch;
            if (u < 0.5f) { along = 1f - u * 4f; pitch = u > 0.36f ? (u - 0.36f) / 0.14f * 24f : 0f; if (u < 0.06f) pitch = -10f * (1f - u / 0.06f); }
            else
            {
                float t = (u - 0.5f) * 2f, e = t * t * (3f - 2f * t);
                along = -1f + 2f * e;
                up = Mathf.Sin(t * Mathf.PI);
                pitch = Mathf.Lerp(24f, -10f, e) + up * 14f;
            }
            Vector3 ankle = p.Bones.Ankle, toe = p.Bones.Tip - ankle;
            var stand = transform.rotation;
            pitch *= amp * heel;
            // Tipped forward it stands on its toes: the ankle goes up by as much.
            float rise = Mathf.Max(0f, Mathf.Sin(pitch * Mathf.Deg2Rad)) * toe.z;
            Vector3 at = new Vector3(ankle.x, ankle.y + (up * high * p.Bones.Length + rise) * amp, ankle.z + along * _step * Mathf.Clamp01(amp * 3f));
            float ground = 0f;
            if (Loud && up < 0.75f)
            {
                // Stairs and bumps: the foot finds them.
                RaycastHit hit;
                Vector3 over = transform.TransformPoint(new Vector3(at.x, 0.45f, at.z));
                if (Physics.Raycast(over, Vector3.down, out hit, 0.8f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) ground = Mathf.Clamp((hit.point.y - transform.position.y) / Mathf.Max(0.1f, transform.lossyScale.y), -0.3f, 0.4f);
            }
            p.Lift = Mathf.Lerp(p.Lift, ground, 1f - Mathf.Exp(-18f * Time.deltaTime));
            at.y += p.Lift;
            p.Bones.Reach(transform.TransformPoint(at), stand, pitch);
        }

        /// <summary>A leg going round: slowly back while it carries the weight, quickly forward through the air.</summary>
        static float Stride(float p) { float s = Mathf.Sin(p); return s + 0.22f * Mathf.Sin(2f * p); }

        /// <summary>Turns a limb around the monster's own axes.</summary>
        void Turn(Limb l, float x, float y, float z)
        {
            var p = _by[(int)l];
            if (p != null && p.Joint != null) p.Joint.localRotation = Quaternion.Euler(x, y, z);
        }
    }

    public static class BotNames
    {
        static readonly string[] Names = { "BONGO", "SNOOT", "KEVIN", "MANGO", "HONK", "PICKLES", "BANANA JOE", "SIR NOSE", "BISCUIT", "TANGO", "NUGGET", "BEANS", "GERALD", "WAFFLES", "DOUG" };
        static readonly string[] Roads = { "BIG NOSE", "TINY", "SKENG", "YUTE", "FAZE", "LIL HONK", "DARGO", "SMUDGE", "RICO", "TWITCH" };
        public static string Road(int i) => Roads[Mathf.Abs(i) % Roads.Length];
        public static string Pick(int i) => Names[Mathf.Abs(i) % Names.Length];
    }
}
