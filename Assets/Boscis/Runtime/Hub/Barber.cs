using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A CUT ABOVE. Sit down, point at a haircut, and the barber turns your chair away from the mirror, gets to work and turns you back:
    /// that's how it looks. Then you pay for it, try another one, or leave with what you came with.
    /// </summary>
    public class Barber : MonoBehaviour
    {
        /// <summary>The haircut you're trying on in the chair; only you see it until it's yours.</summary>
        public static string Trying;
        /// <summary>For the automatic playtest.</summary>
        public static int Cuts;
        public static bool Seated;
        const float SeatHigh = 0.52f;

        sealed class Place { public Transform Chair; public Vector3 At; public float Yaw; public WorldBoard Board; public Collider Hull; public readonly List<Transform> Seat = new List<Transform>(); }
        readonly List<Place> _places = new List<Place>();
        Place _in;
        MonkeyAvatar _man;
        Mirror _mirror;
        Transform _spot;
        Vector3 _stand;
        float _busy, _snip;
        bool _cutting, _turning;
        static Game G => Game.Instance;

        public static Barber Build(HubMap map, Transform parent)
        {
            var b = new GameObject("Barber").AddComponent<Barber>();
            b.transform.SetParent(parent, false);
            foreach (var c in map.BarberChairs)
            {
                var p = new Place { Chair = c, At = c.position, Yaw = c.eulerAngles.y, Hull = c.GetComponentInChildren<Collider>() };
                foreach (var r in c.GetComponentsInChildren<MeshRenderer>()) if (!r.name.EndsWith("_Base")) p.Seat.Add(r.transform);
                var q = Quaternion.Euler(0, p.Yaw, 0);
                // Next to the mirror, turned to whoever sits there
                Vector3 at = p.At + q * new Vector3(-1.02f, 1.42f, 0.92f);
                p.Board = WorldBoard.Create(new Pose(at, Quaternion.LookRotation(Flat(p.At - at))), new Vector2(0.98f, 1.5f), "A CUT ABOVE", false, b.transform);
                b._places.Add(p);
                b.Menu(p);
            }
            if (b._places.Count == 0) return b;
            b._spot = new GameObject("The barber").transform;
            b._spot.SetParent(b.transform, false);
            b._man = MonkeyAvatar.Create(b._spot, false, Layers.Actor);
            b._man.SetLook(new Color(0.42f, 0.25f, 0.14f), "HairQuiff", "", false, "");
            b._stand = b.Beside(b._places[0], true);
            b._spot.position = b._stand;
            return b;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        Vector3 Beside(Place p, bool waiting) => p.At + Quaternion.Euler(0, p.Yaw, 0) * (waiting ? new Vector3(0.85f, 0, -0.55f) : new Vector3(0.28f, 0, -0.78f));
        void OnDestroy() { Trying = null; Seated = false; if (_in != null && G != null && G.Player != null) G.Player.Frozen = false; }

        void Menu(Place p)
        {
            var me = Save.Profile;
            p.Board.Clear();
            if (_in != p)
            {
                p.Board.AddButton("SIT DOWN", new Vector2(0, -0.1f), new Vector2(0.8f, 0.3f), () => Sit(p)).SetStyle("Yellow");
                return;
            }
            if (_cutting) { p.Board.ContentLabel("Hold still...", new Vector2(0, 0), 0.09f, Color.white); return; }
            var now = Trying != null ? ShopCatalog.Get(Trying) : null;
            var all = ShopCatalog.Of(Slot.Hat).Where(i => i.Hair).ToList();
            for (int i = 0; i < all.Count; i++)
            {
                var it = all[i];
                bool mine = me.Owns(it.Id);
                string say = it.Name + (mine ? "" : it.Bundle != null ? " *" : " " + it.Price);
                p.Board.AddButton(say, new Vector2(i % 2 == 0 ? -0.235f : 0.235f, 0.44f - i / 2 * 0.098f), new Vector2(0.45f, 0.086f), () => StartCoroutine(Cut(p, it))).SetStyle(now == it || now == null && me.Using(it) ? "ButtonOn" : "Button");
            }
            if (now != null)
            {
                bool mine = me.Owns(now.Id);
                p.Board.AddButton(mine ? "KEEP IT" : now.Bundle != null ? "IN THE " + now.Bundle + " BUNDLE" : "BUY: " + now.Price + " COINS", new Vector2(0, -0.45f), new Vector2(0.9f, 0.12f), () => Pay(p, now)).SetStyle("Yellow");
            }
            p.Board.AddButton("GET UP", new Vector2(0, -0.61f), new Vector2(0.9f, 0.1f), Leave);
        }

        void Sit(Place p)
        {
            if (_in != null) return;
            _in = p;
            Seated = true;
            if (p.Hull != null) p.Hull.enabled = false;
            var q = Quaternion.Euler(0, p.Yaw, 0);
            G.Player.Teleport(p.At + Vector3.up * SeatHigh, p.Yaw);
            G.Player.Frozen = true;
            _high = G.Player.transform.position.y;
            // A real mirror, but only while somebody's in the chair: it draws everything twice.
            _mirror = Mirror.Create(transform, p.At + q * new Vector3(0, 1.47f, 1.27f), new Vector2(0.86f, 0.98f), p.Yaw + 180f, true);
            _stand = Beside(p, false);
            Menu(p);
            StartCoroutine(Pump(p));
        }

        /// <summary>Four goes on the pump and your face is where the mirror is.</summary>
        IEnumerator Pump(Place p)
        {
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 4 && _in == p; i++)
            {
                Sfx.Play(Sfx.Swish, p.At, 0.35f);
                for (float t = 0f; t < 1f && _in == p;)
                {
                    float was = Mathf.SmoothStep(0f, High / 4f, t);
                    t = Mathf.Min(1f, t + Time.deltaTime / 0.28f);
                    Raise(p, Mathf.SmoothStep(0f, High / 4f, t) - was);
                    _high += Mathf.SmoothStep(0f, High / 4f, t) - was;
                    yield return null;
                }
                yield return new WaitForSeconds(0.12f);
            }
        }
        /// <summary>You sit on the seat, not on the floor under it.</summary>
        void LateUpdate()
        {
            if (_in == null || G == null || G.Player == null) return;
            var at = G.Player.transform.position;
            if (Mathf.Abs(at.y - _high) < 0.001f) return;
            at.y = _high;
            G.Player.transform.position = at;
            G.Player.Body.position = at;
            G.Player.Body.linearVelocity = Vector3.zero;
        }
        float _high;

        const float High = 0.32f;
        float _raised;
        void Raise(Place p, float by) { _raised += by; foreach (var t in p.Seat) t.position += Vector3.up * by; }

        void Leave()
        {
            var p = _in;
            if (p == null || _cutting) return;
            _in = null;
            Seated = false;
            Trying = null;
            G.Player.ApplyLook();
            G.Player.Frozen = false;
            G.Player.Teleport(p.At + Quaternion.Euler(0, p.Yaw, 0) * new Vector3(0, 0.05f, -1.15f), p.Yaw);
            if (p.Hull != null) p.Hull.enabled = true;
            p.Chair.rotation = Quaternion.Euler(0, p.Yaw, 0);
            Raise(p, -_raised);
            if (_mirror != null) Destroy(_mirror.gameObject);
            _stand = Beside(p, true);
            Menu(p);
        }

        void Pay(Place p, ShopItem it)
        {
            var me = Save.Profile;
            if (!me.Owns(it.Id))
            {
                if (it.Bundle != null) { G.ShowHud("That one comes with the " + it.Bundle + " bundle", 2f); return; }
                var r = me.Buy(it.Id);
                if (r == BuyResult.NotEnoughBananas) { G.ShowHud($"You need {it.Price - me.Data.Bananas} more coins", 2f); return; }
                if (r != BuyResult.Bought) { G.ShowHud(r == BuyResult.LevelTooLow ? $"You need level {it.Level}" : "Not this one", 2f); return; }
                Sfx.Play(Sfx.Coin, p.At + Vector3.up);
            }
            if (!me.Using(it)) me.ToggleEquip(it.Id);
            Trying = null;
            G.Player.ApplyLook();
            G.SendPicks();
            G.ShowHud("Looking sharp", 1.6f);
            Menu(p);
        }

        IEnumerator Cut(Place p, ShopItem it)
        {
            if (_cutting || _in != p) yield break;
            _cutting = true;
            Menu(p);
            yield return Spin(p, 180f, 1.3f);
            _busy = 2.6f;
            while (_busy > 0f)
            {
                _busy -= Time.deltaTime;
                _snip -= Time.deltaTime;
                if (_snip <= 0f) { _snip = Random.Range(0.45f, 0.8f); Sfx.Play(Sfx.Snip, G.Player.HeadPosition + Random.onUnitSphere * 0.15f, 0.8f); }
                if (_busy < 1.2f && Trying != it.Id) { Trying = it.Id; G.Player.ApplyLook(); }
                yield return null;
            }
            // And round you go: once all the way and back to the mirror.
            yield return Spin(p, 180f, 1.3f);
            Cuts++;
            _cutting = false;
            Menu(p);
        }

        /// <summary>Turns the chair and whoever sits in it, softly at both ends.</summary>
        IEnumerator Spin(Place p, float by, float seconds)
        {
            _turning = true;
            Sfx.Play(Sfx.Swish, p.At + Vector3.up * 0.6f, 0.6f);
            float t = 0f, was = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                float now = Mathf.SmoothStep(0f, by, t), step = now - was;
                was = now;
                p.Chair.Rotate(0, step, 0, Space.World);
                G.Player.transform.RotateAround(p.At, Vector3.up, step);
                yield return null;
            }
            _turning = false;
        }

        void Update()
        {
            if (_man == null || G == null || G.Player == null) return;
            Vector3 me = G.Player.HeadPosition;
            bool near = (me - _spot.position).sqrMagnitude < 20f * 20f;
            if (_spot.gameObject.activeSelf != near) _spot.gameObject.SetActive(near);
            if (!near) return;
            Vector3 d = _stand - _spot.position;
            bool walks = d.sqrMagnitude > 0.004f;
            if (walks) _spot.position += Vector3.ClampMagnitude(d, 1.7f * Time.deltaTime);
            Vector3 look = Flat(walks && !_cutting ? d : me - _spot.position);
            if (look.sqrMagnitude > 0.001f) _spot.rotation = Quaternion.Slerp(_spot.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-8f * Time.deltaTime));
            var q = _spot.rotation;
            float bob = walks ? Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.05f : Mathf.Sin(Time.time * 1.6f) * 0.01f;
            Vector3 head = _spot.position + Vector3.up * (MonkeyAvatar.BodyLength + (_in != null ? 0.34f : 0f) + bob);
            Vector3 l, r;
            if (_turning && _in != null)
            {
                // Both hands on the back of the chair, pushing
                Vector3 b = _in.Chair.TransformPoint(0.2f, 0.95f, -0.42f), c = _in.Chair.TransformPoint(-0.2f, 0.95f, -0.42f);
                l = Reach(head, b); r = Reach(head, c);
            }
            else if (_busy > 0f)
            {
                float t = Time.time;
                l = Reach(head, me + q * new Vector3(-0.13f, 0.06f + Mathf.Sin(t * 3f) * 0.03f, -0.1f));
                r = Reach(head, me + q * new Vector3(0.12f + Mathf.Sin(t * 9f) * 0.02f, 0.1f + Mathf.Sin(t * 4.1f) * 0.05f, -0.1f));
            }
            else
            {
                l = head + q * new Vector3(-0.26f, -0.48f, 0.12f + (walks ? Mathf.Sin(Time.time * 7f) * 0.1f : 0f));
                r = head + q * new Vector3(0.26f, -0.48f, 0.12f - (walks ? Mathf.Sin(Time.time * 7f) * 0.1f : 0f));
            }
            var hand = q * Quaternion.Euler(_busy > 0f || _turning ? -10f : 20f, 0, 0);
            _man.Pose(head, q, l, hand, r, hand, Curl.Open, Curl.Fist);
        }
        static Vector3 Reach(Vector3 from, Vector3 to) => from + Vector3.ClampMagnitude(to - from, 0.72f);
    }
}
