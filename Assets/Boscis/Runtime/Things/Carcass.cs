using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What's left when something dies (host only: everybody else sees the limp thing it belongs to). It drops where it stood, gets
    /// thrown about by explosions, can be shot and torn apart some more, and after a while it sinks into the floor.
    /// </summary>
    public class Carcass : MonoBehaviour
    {
        const float Stays = 150f, Sinking = 5f;
        const int Most = 5;
        static readonly List<Carcass> All = new List<Carcass>();

        NetThing _t;
        Rigidbody _body;
        GameObject _head;
        float _age, _wounds;
        readonly int[] _shot = new int[10];

        // ---------------------------------------------------------------- monsters

        /// <summary>A monster just died: its brain is gone, nothing holds it up any more. <paramref name="push"/>: what hit it.</summary>
        public static void Drop(NetThing t, Vector3 push)
        {
            var kind = t.Beast;
            var mode = Game.Instance.Mode;
            t.Speed = 0f;
            t.Act = Gesture.None;
            t.Anim = NetThing.Mood.Limp;
            t.Hurry();
            switch (kind)
            {
                case MonsterKind.Swarm:
                    t.Change(Limbs.Pack(kind, Limbs.Bugs));
                    t.Look.SetLost(Limbs.Bugs, true);
                    t.Expires = Time.time + 2f;
                    return;
                case MonsterKind.Umbra:
                    Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 20, P = Num.N(t.Centre) });
                    t.Expires = Time.time + 2.5f;
                    return;
                case MonsterKind.Wyrm:
                    Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 12, P = Num.N(t.Centre) });
                    t.Expires = Time.time + 2.5f;
                    return;
                case MonsterKind.OreGolem:
                case MonsterKind.Warden:
                case MonsterKind.Shard:
                case MonsterKind.Cinder:
                case MonsterKind.Statue:
                    // Stone falls apart.
                    Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 8, P = Num.N(t.Centre) });
                    foreach (var l in Limbs.Has(kind)) if (t.Look.Has(l)) mode.Sever(t, l, null, push * 0.3f + Random.insideUnitSphere * 1.2f, false);
                    if (kind == MonsterKind.Statue) mode.Sever(t, Limb.Body, null, push * 0.3f, false);
                    Destroy(t.gameObject);
                    return;
                case MonsterKind.BunBun:
                    mode.Sever(t, Limb.Head, null, Vector3.up * 3.5f + Random.insideUnitSphere * 1.5f, false);
                    mode.Sever(t, Limb.Body, null, Vector3.up * 1.5f + Random.insideUnitSphere * 1.5f, false);
                    Destroy(t.gameObject);
                    return;
            }
            // It may have been lying on its belly: from here on the thing itself lies down, not just the model in it.
            var model = t.Look.Model;
            if (model != null)
            {
                Vector3 at = model.position;
                Quaternion turn = model.rotation;
                t.transform.SetPositionAndRotation(at, turn);
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
            }
            var c = t.gameObject.AddComponent<Carcass>();
            if (kind == MonsterKind.Mimic) c.Monkey(t, push); else c.Beast(t, push);
        }

        void Beast(NetThing t, Vector3 push)
        {
            string kind = t.Beast + "|";
            Vector3 middle = Vector3.up;
            Solid(kind + Limb.Body, Limb.Body, ref middle);
            Vector3 no = Vector3.zero;
            if (t.Look.Has(Limb.Head)) _head = Solid(kind + Limb.Head, Limb.Head, ref no);
            float mass = t.Beast == MonsterKind.Brute ? 70f : t.Beast == MonsterKind.Wilt ? 25f : 40f;
            Fall(t, mass, middle, push, 2.6f);
        }

        GameObject Solid(string key, Limb limb, ref Vector3 middle)
        {
            var go = new GameObject("Solid_" + limb) { layer = Layers.Actor };
            go.transform.SetParent(transform, false);
            if (!Shapes.Fit(go, key)) go.AddComponent<SphereCollider>().radius = 0.25f;
            var h = go.AddComponent<Hitbox>();
            h.TargetId = GetComponent<NetThing>().Id;
            h.Limb = (int)limb;
            var b = new Bounds();
            bool any = false;
            foreach (var m in go.GetComponents<MeshCollider>()) { if (any) b.Encapsulate(m.sharedMesh.bounds); else { b = m.sharedMesh.bounds; any = true; } }
            if (any) middle = b.center;
            return go;
        }

        void Monkey(NetThing t, Vector3 push)
        {
            var c = gameObject.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0, 0.42f, 0);
            c.height = 0.78f;
            c.radius = 0.19f;
            gameObject.layer = Layers.Actor;
            Fall(t, 10f, new Vector3(0, 0.45f, 0), push, 4f);
        }

        void Fall(NetThing t, float mass, Vector3 middle, Vector3 push, float topple)
        {
            _t = t;
            _body = Grabbable.Physical(gameObject, mass);
            _body.isKinematic = false;
            _body.constraints = RigidbodyConstraints.None;
            _body.centerOfMass = middle;
            _body.linearDamping = 0.2f;
            _body.angularDamping = 1.1f;
            _body.maxAngularVelocity = 9f;
            push = Vector3.ClampMagnitude(push, 7f);
            Vector3 flat = new Vector3(push.x, 0, push.z);
            if (flat.sqrMagnitude < 0.04f) flat = -transform.forward;
            _body.linearVelocity = push * 0.55f + Vector3.up * 0.4f;
            _body.angularVelocity = Vector3.Cross(Vector3.up, flat.normalized) * topple + Random.insideUnitSphere * 0.5f;
            t.Body = _body;
            All.RemoveAll(x => x == null);
            All.Add(this);
            for (int i = 0; i < All.Count - Most; i++) All[i]._age = Mathf.Max(All[i]._age, Stays);
        }

        // ---------------------------------------------------------------- monkeys

        /// <summary>A player died. They float around as a ghost from here on; this is the body they leave behind.</summary>
        public static void Leave(Actor who, Vector3 push)
        {
            var av = who.Avatar;
            if (av == null || av.Body == null) return;
            if (av.Monster != null)
            {
                var from = av.Monster.transform;
                var beast = MonsterBot.Shell(av.Monster.Kind, from.position, from.rotation);
                Drop(beast, push);
                return;
            }
            var go = new GameObject("Body");
            var turn = Quaternion.Euler(0, av.Body.eulerAngles.y, 0);
            go.transform.SetPositionAndRotation(av.Body.position - turn * new Vector3(0, 0.62f, 0), turn);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Corpse, Props.PartVariant(Props.Piece.Nose, av.Fur.GetColor("_BaseColor")));
            t.Avatar = MonkeyAvatar.Create(go.transform, false, Layers.Actor);
            t.Avatar.MakeTarget(t.Id);
            Dress(t.Avatar, t.Variant);
            t.Missing = MissingOf(av);
            Show(t.Avatar, 0, t.Missing, true);
            t.Avatar.PoseLimp(av.Body.position, turn, av.LeftHand.position, av.RightHand.position);
            t.Anim = NetThing.Mood.Limp;
            // The holes it was shot with are still in it.
            if (av.ShotThrough > 0) foreach (var h in av.Shot.Told) Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 11, B = t.Id, F = (int)h.Key, S = h.Value });
            go.AddComponent<Carcass>().Monkey(t, push);
        }

        public static void Dress(MonkeyAvatar a, ushort variant) => a.SetLook(Props.PartColor(variant), "", "", false);

        static byte MissingOf(MonkeyAvatar a)
        {
            int n = 0;
            bool split = a.Halved;
            for (int i = 0; i < 7; i++) if (!a.Has((BodyPart)i) && !(split && (i == (int)BodyPart.Head || i == (int)BodyPart.Half || i == (int)BodyPart.Nose || i == (int)BodyPart.RightArm || i == (int)BodyPart.RightHand))) n |= 1 << i;
            if (split) n |= 1 << (int)BodyPart.Side;
            return (byte)n;
        }

        /// <summary>Takes off a body what it has lost since we last looked.</summary>
        public static void Show(MonkeyAvatar a, byte was, byte now, bool quiet)
        {
            // Big things first: a nose goes with its head.
            foreach (var p in new[] { BodyPart.Side, BodyPart.Half, BodyPart.Head, BodyPart.LeftArm, BodyPart.RightArm, BodyPart.LeftHand, BodyPart.RightHand, BodyPart.Nose })
                if ((now & ~was & 1 << (int)p) != 0 && a.Has(p)) a.LosePart(p, 99999f, quiet);
        }

        // ---------------------------------------------------------------- what happens to it then

        /// <summary>Somebody shoots a dead body. Enough of that takes a limb off.</summary>
        public void Shot(int damage, int limb, Vector3 at, Vector3 way)
        {
            _body.AddForceAtPosition(way.normalized * Mathf.Min(12f, damage * 0.25f) * Mathf.Sqrt(_body.mass), at, ForceMode.Impulse);
            if (_t.Kind != NetThing.Monster || !Game.Instance.Mode.Breakable || limb < 0 || limb >= _shot.Length || !_t.Look.Has((Limb)limb)) return;
            _shot[limb] += damage;
            if (_shot[limb] < 0.16f * Monsters.Get(_t.Beast).Hp) return;
            Game.Instance.Mode.Sever(_t, (Limb)limb, null, way.normalized * 3f + Vector3.up);
        }

        /// <summary>An explosion right next to it: that's a limb or three.</summary>
        public static void Blast(NetThing t, Vector3 at, float strength)
        {
            if (!Game.Instance.Mode.Breakable) return;
            var left = new List<Limb>();
            foreach (var l in Limbs.Has(t.Beast)) if (t.Look.Has(l)) left.Add(l);
            for (int n = Mathf.CeilToInt(strength * 3f); n > 0 && left.Count > 0; n--)
            {
                var l = left[Random.Range(0, left.Count)];
                left.Remove(l);
                Game.Instance.Mode.Sever(t, l, null, (t.Centre - at).normalized * 5f + Random.insideUnitSphere * 3f + Vector3.up * 3f);
            }
        }

        void Update()
        {
            if (_t == null || _body == null) return;
            if (_head != null && _t.Look != null && !_t.Look.Has(Limb.Head)) { Destroy(_head); _head = null; }
            if (_t.HeldBy >= 0) return;
            _age += Time.deltaTime;
            if (_age < Stays && transform.position.y > Game.Instance.Map.FallY) return;
            if (_age < Stays) { Destroy(gameObject); return; }
            if (!_body.isKinematic) { _body.linearVelocity = Vector3.zero; _body.isKinematic = true; }
            transform.position += Vector3.down * 0.16f * Time.deltaTime;
            if (_age > Stays + Sinking) Destroy(gameObject);
        }

        void OnDestroy() => All.Remove(this);
    }
}
