using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The revolver on the Russian Roulette table, the same on every machine: it slides over to whoever's turn it is.
    /// Your turn: pick it up (VR: squeeze the grip, and keep squeezing), point it at your own head or at somebody else, pull the trigger.
    /// On a screen you shoot whoever you look at, or else yourself. Only the host knows where the bullet is (RouletteMode).
    /// </summary>
    public class RouletteTable : MonoBehaviour
    {
        /// <summary>How high the table is, and how far from its middle the gun waits: right in front of somebody on a stool.</summary>
        public const float Top = 0.567f, Edge = 1.46f;
        static bool _toldGrab, _toldAim, _toldAgain; // once is enough

        Game G => Game.Instance;
        RoundInfo _info = new RoundInfo();
        Transform _gun;
        Vector3 _at, _from, _to;
        Quaternion _turned = Quaternion.identity, _fromTurn = Quaternion.identity, _toTurn = Quaternion.identity;
        float _slide = 1f, _wait, _drum, _heart;
        int _aim = int.MinValue, _turn = -1, _left;
        readonly List<int> _ids = new List<int>();
        readonly List<System.Numerics.Vector3> _heads = new List<System.Numerics.Vector3>();

        public static RouletteTable Create(Transform parent)
        {
            var go = new GameObject("RouletteTable");
            go.transform.SetParent(parent, false);
            var t = Now = go.AddComponent<RouletteTable>();
            t._gun = new GameObject("Gun").transform;
            t._gun.SetParent(go.transform, false);
            Make.Model("Revolver", t._gun);
            // Only to take hold of it: hands and bullets go straight through.
            var c = t._gun.gameObject.AddComponent<SphereCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0, 0.02f, 0.06f);
            c.radius = 0.2f;
            Layers.SetRecursive(t._gun.gameObject, Layers.Actor);
            t._at = t._to = new Vector3(0, Top + 0.03f, 0);
            t._turned = t._toTurn = Flat(Vector3.forward);
            t.Place();
            return t;
        }

        /// <summary>The host's news.</summary>
        public void Hear(RoundInfo r)
        {
            _info = r;
            int left = Mathf.RoundToInt(r.Hazard);
            if (left > _left) { _drum += 1440f; Sfx.Play(Sfx.Whirr, _at, 0.8f); } // loaded again
            else if (left < _left && r.Extra == _turn && Mine && Held && !_toldAgain) { _toldAgain = true; G.ShowHud("Blank! Go again, or shoot somebody else", 3f); }
            _left = left;
        }

        /// <summary>On its side on the felt, the barrel along <paramref name="way"/>.</summary>
        static Quaternion Flat(Vector3 way) => Quaternion.LookRotation(way, Quaternion.Euler(0, -90f, 0) * way);

        public static RouletteTable Now { get; private set; }
        public Vector3 GunAt => _at;
        public bool Mine => _turn >= 0 && _turn == G.MyId && !G.Player.Dead;
        bool Held => G.Player.Tools.Loan == WeaponId.Revolver;

        /// <summary>You reached for it. False: it isn't your turn.</summary>
        public bool Take(bool left)
        {
            if (!Mine || Held || G.Player.Stunned) return false;
            G.Player.Tools.Lend(WeaponId.Revolver, left);
            G.Player.Tools.Trigger = Pull;
            _aim = int.MinValue;
            _wait = 0.35f; // the same squeeze doesn't fire it
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 26, P = Num.N(_at) });
            if (_toldAim) return true;
            _toldAim = true;
            G.ShowHud(G.Player.InVR ? "Hold it to your own head, or point it at somebody else.\nThen pull the trigger" : "Look at somebody to aim at them, look away to aim at yourself.\nThen " + (Controls.Phone ? "USE" : "click"), 5f);
            return true;
        }

        void PutDown()
        {
            G.Player.Tools.Lend(WeaponId.None, false);
            G.Player.Tools.Trigger = null;
        }

        void OnDestroy() { if (G != null && G.Player != null && Held) PutDown(); }

        void Update()
        {
            float dt = Time.deltaTime;
            _wait -= dt;
            int turn = _info.Phase == RoundPhase.Playing ? _info.Extra : -1;
            if (turn != _turn) Pass(turn);
            if (Held) { if (Mine) Aim(); else PutDown(); }
            Pounding(dt);

            bool up = _turn >= 0 && InHand(_turn);
            if (_gun.gameObject.activeSelf == up) _gun.gameObject.SetActive(!up);
            if (up)
            {
                // From here it goes back on the table.
                var hand = HandOf(_turn);
                if (hand != null) { _at = _from = hand.position; _turned = _fromTurn = hand.rotation; }
                _slide = 0f;
            }
            else if (_slide < 1f)
            {
                _slide = Mathf.Min(1f, _slide + dt / 0.7f);
                float k = Mathf.SmoothStep(0f, 1f, _slide);
                _at = Vector3.Lerp(_from, _to, k);
                _turned = Quaternion.Euler(0, -360f * (1f - k), 0) * Quaternion.Slerp(_fromTurn, _toTurn, k);
            }
            Place();
            float step = Mathf.Min(_drum, dt * Mathf.Clamp(_drum * 4f, 420f, 2600f));
            if (step <= 0f) return;
            _drum -= step;
            if (up && _turn == G.MyId) G.Player.Tools.TurnDrum(step); else TurnDrum(_gun, step);
        }

        void Place() => _gun.SetPositionAndRotation(_at, _turned);

        /// <summary>Somebody else's turn: over the table it goes, spinning.</summary>
        void Pass(int turn)
        {
            _turn = turn;
            if (turn < 0) return;
            Vector3 seat = Num.U(_info.Spot) - transform.position;
            seat.y = 0;
            seat = seat.sqrMagnitude > 0.01f ? seat.normalized : Vector3.back;
            _from = _at;
            _fromTurn = _turned;
            _to = transform.position + seat * Edge + Vector3.up * (Top + 0.03f);
            _toTurn = Flat(Quaternion.Euler(0, -32f, 0) * -seat);
            _slide = 0f;
            Sfx.Play(Sfx.Slide, _at, 0.7f);
            if (!Mine) return;
            G.Player.Buzz(0.5f, 0.12f);
            if (_toldGrab) return;
            _toldGrab = true;
            G.ShowHud("YOUR TURN\n" + (G.Player.InVR ? "Pick up the gun" : Controls.Phone ? "GRAB the gun" : "Click the gun to pick it up"), 3f);
        }

        bool InHand(int id)
        {
            if (id == G.MyId) return Held;
            if (id < 1000) { var p = G.Net.Remote(id); return p != null && p.State.Weapon == (byte)WeaponId.Revolver; }
            var t = NetThing.Get(id);
            return t != null && (t.Anim & NetThing.Mood.Armed) != 0;
        }

        Transform HandOf(int id)
        {
            var av = G.AvatarOf(id);
            return av == null ? null : id == G.MyId && G.Player.Tools.Left ? av.LeftHand : av.RightHand;
        }

        /// <summary>Who are you pointing it at?</summary>
        void Aim()
        {
            _ids.Clear();
            _heads.Clear();
            foreach (var a in _info.Actors)
            {
                if ((a.Flags & ActorFlags.Dead) != 0) continue;
                var av = G.AvatarOf(a.Id);
                if (av == null) continue;
                _ids.Add(a.Id);
                _heads.Add(Num.N(av.Body.TransformPoint(new Vector3(0, 0, -0.08f))));
            }
            var p = G.Player;
            var me = Num.N(p.Camera.transform.TransformPoint(new Vector3(0, 0, -0.08f)));
            int at;
            if (p.InVR) at = RouletteGame.AimedAt(Num.N(p.Tools.MuzzlePoint), Num.N(p.Tools.Barrel), me, G.MyId, _ids, _heads);
            else
            {
                var look = p.AimRay;
                at = RouletteGame.AimedAt(Num.N(look.GetPoint(0.3f)), Num.N(look.direction), me, G.MyId, _ids, _heads);
                if (at < 0) at = G.MyId;
            }
            if (at == _aim) return;
            _aim = at;
            if (at >= 0) XRInputs.Buzz(p.Tools.Node, 0.35f, 0.04f);
            G.Do(new NetAct { Kind = ActKind.RouletteAim, A = at });
        }

        void Pull()
        {
            if (!Mine || _wait > 0f) return;
            if (_aim < 0) { G.ShowHud("Point it at your own head, or at somebody else", 1.5f); _wait = 0.5f; return; }
            _wait = 1.1f;
            _drum += 60f;
            var t = G.Player.Tools;
            G.Do(new NetAct { Kind = ActKind.RoulettePull, A = _aim, P = Num.N(t.MuzzlePoint), Q = Num.N(t.Barrel) });
        }

        /// <summary>With that thing pointed at you, you hear your own heart.</summary>
        void Pounding(float dt)
        {
            _heart -= dt;
            if (_heart > 0f || _info.Phase != RoundPhase.Playing) return;
            var me = G.InfoOf(G.MyId);
            if (!me.HasValue || (me.Value.Flags & ActorFlags.Aimed) == 0 || (me.Value.Flags & ActorFlags.Dead) != 0) return;
            _heart = Mathf.Lerp(0.42f, 0.95f, (_left - 1) / 5f);
            Sfx.Play(Sfx.Heart, G.Player.HeadPosition, 1f);
            G.Player.Buzz(0.3f, 0.05f);
        }

        /// <summary>The cylinder goes round by this much.</summary>
        public static void TurnDrum(Transform gun, float degrees)
        {
            var drum = Make.Find(gun, "Metal_Cylinder");
            if (drum != null) drum.RotateAround(gun.TransformPoint(new Vector3(0, 0.054f, 0.05f)), gun.forward, degrees);
        }
    }
}
