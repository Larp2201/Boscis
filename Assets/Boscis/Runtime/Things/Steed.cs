using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The horse itself: four legs with a hip, a knee and a hoof, a neck and a tail. It works out by itself how to walk, trot and gallop from how
    /// fast it goes. Used under bots (War) and by the one you can ride (Car: SpawnItem.Horse).
    /// </summary>
    public class Steed : MonoBehaviour
    {
        sealed class Leg { public Transform Upper, Lower, Hoof; public Quaternion U, L, H; public bool Front; public float Beat; public bool Was; }

        /// <summary>Where a rider's feet would be (if monkeys had them).</summary>
        public Transform Seat { get; private set; }
        readonly List<Leg> _legs = new List<Leg>();
        Transform _back, _neck, _tail;
        Quaternion _neckRest, _tailRest;
        float _phase, _speed, _shown, _bolt = -1f, _toss, _yaw, _turn;
        int _seed;
        GameObject _hit;

        /// <summary>One for a bot, under it.</summary>
        public static Steed Under(Transform rider, int seed)
        {
            var go = new GameObject("Steed");
            go.transform.SetParent(rider, false);
            var s = go.AddComponent<Steed>();
            s.Build(seed);
            Layers.SetRecursive(go, Layers.Actor);
            return s;
        }

        /// <summary>The one you ride: its model is there already.</summary>
        public static Steed Of(GameObject ride, Transform model)
        {
            var s = ride.AddComponent<Steed>();
            s._back = model;
            s.Bones(model);
            return s;
        }

        void Build(int seed)
        {
            _seed = seed;
            _back = new GameObject("Back").transform;
            _back.SetParent(transform, false);
            // Every horse its own colour.
            var coats = new[] { new Color(0.30f, 0.17f, 0.09f), new Color(0.16f, 0.10f, 0.07f), new Color(0.52f, 0.33f, 0.18f), new Color(0.72f, 0.69f, 0.63f), new Color(0.40f, 0.20f, 0.10f) };
            var m = Make.Model("Horse", _back, new Dictionary<string, Material> { { "Fur", MonkeyAvatar.Hide(coats[seed % coats.Length]) } });
            if (m != null) Bones(m.transform);
            Seat = new GameObject("Seat").transform;
            Seat.SetParent(_back, false);
            Seat.localPosition = new Vector3(0, 1.3f, -0.06f);
            _shown = Time.time;
        }

        void Bones(Transform model)
        {
            foreach (var n in new[] { "FL", "FR", "BL", "BR" })
            {
                var l = new Leg { Upper = Make.Find(model, "Fur_" + n + "Upper"), Lower = Make.Find(model, "Fur_" + n + "Lower"), Hoof = Make.Find(model, "Fur_" + n + "Hoof"), Front = n[0] == 'F' };
                if (l.Upper == null || l.Lower == null || l.Hoof == null) { Debug.LogWarning("[Boscis] the horse has no leg " + n); continue; }
                var shoe = Make.Find(model, "Black_" + n + "Hoof");
                if (shoe != null) shoe.SetParent(l.Hoof, true);
                l.Hoof.SetParent(l.Lower, true);
                l.Lower.SetParent(l.Upper, true);
                l.U = l.Upper.localRotation; l.L = l.Lower.localRotation; l.H = l.Hoof.localRotation;
                _legs.Add(l);
            }
            _neck = Make.Find(model, "Fur_Neck");
            foreach (var n in new[] { "Eye_Neck", "Black_Nostrils", "Brow_Mane", "Leather_Bridle", "Metal_Bit" }) { var p = Make.Find(model, n); if (p != null && _neck != null) p.SetParent(_neck, true); }
            _tail = Make.Find(model, "Brow_Tail");
            if (_neck != null) _neckRest = _neck.localRotation;
            if (_tail != null) _tailRest = _tail.localRotation;
            _axis = model;
        }
        Transform _axis;

        /// <summary>The cloth under the saddle.</summary>
        public void Cloth(Color c) { foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Paint_")) r.sharedMaterial = MonkeyAvatar.Dye(c); }

        /// <summary>Whoever hits the horse hits who's on it.</summary>
        public void Hit(int id)
        {
            _hit = new GameObject("Horse") { layer = Layers.Actor };
            _hit.transform.SetParent(transform, false);
            var c = _hit.AddComponent<CapsuleCollider>();
            c.isTrigger = true;
            c.direction = 2;
            c.center = new Vector3(0, 1.08f, -0.05f);
            c.radius = 0.3f;
            c.height = 1.6f;
            _hit.AddComponent<Hitbox>().TargetId = id;
        }

        public void Go(float speed) => _speed = speed;
        public bool Bolting => _bolt >= 0f;

        /// <summary>Nobody on it any more: off it goes.</summary>
        public void Bolt()
        {
            if (_bolt >= 0f) return;
            _bolt = 0f;
            if (_hit != null) Destroy(_hit);
            transform.SetParent(GameMap.Loose, true);
            _yaw = transform.eulerAngles.y + Random.Range(-70f, 70f);
            Sfx.Play(Sfx.Neigh, transform.position, 0.9f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_bolt >= 0f)
            {
                _bolt += dt;
                _speed = Mathf.Min(11f, 5f + _bolt * 4f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, _yaw, 0), 1f - Mathf.Exp(-2.5f * dt));
                Vector3 to = transform.position + transform.forward * _speed * dt;
                RaycastHit hit;
                if (Physics.Raycast(to + Vector3.up * 1.2f, transform.forward, 2.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) _yaw += 200f * dt;
                else if (Physics.Raycast(to + Vector3.up * 2f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) transform.position = new Vector3(to.x, Mathf.Lerp(transform.position.y, hit.point.y, 0.3f), to.z);
                if (_bolt > 6f) { Destroy(gameObject); return; }
            }
            if (Hidden && Time.frameCount % 3 != 0) return;
            Animate(Hidden ? dt * 3f : dt);
        }

        /// <summary>Far away: Horde draws it.</summary>
        public bool Hidden { get; private set; }
        public void Distant(bool far)
        {
            if (far == Hidden) return;
            Hidden = far;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = far;
        }
        public Vector3 Hoof(int i) => i < _legs.Count ? _legs[i].Hoof.position : transform.position;

        void Animate(float dt)
        {
            if (_axis == null) return;
            float v = Mathf.Abs(_speed);
            _turn = Mathf.Lerp(_turn, Mathf.Clamp(Mathf.DeltaAngle(_faced, transform.eulerAngles.y) / Mathf.Max(1e-4f, dt) * 0.12f, -14f, 14f), 1f - Mathf.Exp(-5f * dt));
            _faced = transform.eulerAngles.y;
            float run = Mathf.Clamp01((v - 5f) / 3f), move = Mathf.Clamp01(v / 1.2f);
            _phase = Mathf.Repeat(_phase + dt * Mathf.Sign(_speed) * Mathf.Lerp(3.2f + v * 1.9f, 11f + v * 0.55f, run) * move, Mathf.PI * 200f);
            float t = Time.time + _seed;
            // Walk: one after the other. Trot: crosswise. Gallop: the back ones, then the front ones.
            float trot = Mathf.Clamp01((v - 2f) / 1.5f);
            float swing = Mathf.Lerp(20f, 44f, Mathf.Clamp01(v / 9f)) * move, bend = Mathf.Lerp(38f, 74f, Mathf.Clamp01(v / 8f)) * move;
            for (int i = 0; i < _legs.Count; i++)
            {
                var l = _legs[i];
                float walk = i == 0 ? 0f : i == 1 ? 0.5f : i == 2 ? 0.75f : 0.25f, cross = i == 0 || i == 3 ? 0f : 0.5f, gallop = i == 0 ? 0.52f : i == 1 ? 0.64f : i == 2 ? 0f : 0.12f;
                float beat = _phase + Mathf.PI * 2f * Mathf.Lerp(Mathf.Lerp(walk, cross, trot), gallop, run);
                float s = Mathf.Sin(beat), c = Mathf.Cos(beat);
                // On its way forward (c < 0) the leg folds; on its way back it's straight and pushes.
                float fold = Mathf.Max(0f, -c);
                float upper = s * swing - fold * (l.Front ? 14f : 20f) * move, lower = fold * bend * (l.Front ? 1f : 0.72f), hoof = fold * bend * 0.6f - Mathf.Max(0f, s) * 14f * move;
                if (move < 0.1f && i == 3) { upper = -5f; lower = 13f; hoof = 14f; } // one back foot resting on its toe
                Turn(l.Upper, l.U, upper);
                Turn(l.Lower, l.L, lower);
                Turn(l.Hoof, l.H, hoof);
                bool down = c > 0f;
                if (down && !l.Was && v > 0.8f && (transform.position - Eyes).sqrMagnitude < 900f) Sfx.Play(Sfx.Hoof, l.Hoof.position, Mathf.Lerp(0.16f, 0.5f, v / 9f));
                l.Was = down;
            }
            float nod = Mathf.Sin(_phase * (run > 0.5f ? 1f : 2f)) * Mathf.Lerp(3f, 9f, run) * move;
            _toss -= dt;
            if (_toss < -4f) _toss = Random.Range(0.4f, 5f);
            float idle = move < 0.1f ? Mathf.Sin(t * 0.8f) * 5f + (_toss > 0f && _toss < 0.5f ? Mathf.Sin(_toss * 25f) * 9f : 0f) : 0f;
            if (_neck != null) Turn(_neck, _neckRest, Mathf.Lerp(0f, 20f, run) + nod + idle, _turn * 1.4f);
            if (_tail != null) Turn(_tail, _tailRest, -Mathf.Lerp(0f, 48f, Mathf.Clamp01(v / 9f)) + Mathf.Sin(t * 3f) * 4f, Mathf.Sin(t * 2.1f) * 14f);
            if (_back != null && _back != _axis)
            {
                _back.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(_phase)) * Mathf.Lerp(0.02f, 0.11f, run) * move, 0);
                _back.localRotation = Quaternion.Euler(-Mathf.Sin(_phase + 0.6f) * Mathf.Lerp(0f, 6f, run), 0, -_turn * 0.5f);
            }
        }
        float _faced;
        static Vector3 Eyes => Game.Instance != null && Game.Instance.Player != null ? Game.Instance.Player.HeadPosition : Vector3.zero;

        /// <summary>Bend a joint round the horse's own left-right axis, whatever way the model's axes point.</summary>
        void Turn(Transform part, Quaternion rest, float bend, float side = 0f)
        {
            Vector3 x = Quaternion.Inverse(part.parent.rotation) * _axis.parent.right, y = Quaternion.Inverse(part.parent.rotation) * _axis.parent.up;
            part.localRotation = Quaternion.AngleAxis(side, y) * Quaternion.AngleAxis(bend, x) * rest;
        }
    }
}
