using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Things in a house that do something when you touch them: a toilet flushes, a vending machine drops a snack, a fridge has something in it,
    /// a till opens, a boom box plays, a bell rings, and with your hand on a pillow for a moment you're asleep. The same thing on every map.
    /// </summary>
    public class Touchy : MonoBehaviour
    {
        enum What { Flush, Snack, Fridge, Till, Radio, Bell, Sleep }
        /// <summary>How many times something was touched, and what it was, for the automatic playtest.</summary>
        public static string Last = "";
        public static int Times;

        static readonly string[] Snacks = { "Crisps", "A warm cola", "Banana chips", "A chocolate bar", "Somebody else's sandwich", "Peanuts" };
        static readonly string[] Leftovers = { "Half a pizza", "Old noodles", "One sad carrot", "Cold beans", "A banana. In a fridge?", "Nothing but ketchup" };

        What _what;
        Vector3 _at;
        float _reach, _rest, _held;
        AudioSource _tune;
        static Game G => Game.Instance;

        public static void On(GameObject o, string model)
        {
            switch (model)
            {
                case "Toilet": Put(o, What.Flush, new Vector3(-0.05f, 0.75f, -0.15f), 0.27f); break;
                case "Vending": Put(o, What.Snack, new Vector3(-0.3f, 1.3f, 0.4f), 0.3f); break;
                case "Fridge": Put(o, What.Fridge, new Vector3(-0.2f, 1.1f, 0.64f), 0.32f); break;
                case "Till": Put(o, What.Till, new Vector3(0, 0.2f, 0.05f), 0.28f); break;
                case "KitBoombox": Put(o, What.Radio, new Vector3(0, 0.3f, 0), 0.38f); break;
                case "ShipBell": Put(o, What.Bell, new Vector3(0, 1.1f, 0), 0.45f); break;
                case "MotelBed": Put(o, What.Sleep, new Vector3(0, 0.8f, -1f), 0.45f); break;
                case "BedSingle": case "BedBlack": case "Bed": Put(o, What.Sleep, new Vector3(0, 0.55f, 0.35f), 0.45f); break;
            }
        }

        static void Put(GameObject o, What what, Vector3 at, float reach)
        {
            var t = o.AddComponent<Touchy>();
            t._what = what; t._at = at; t._reach = reach;
        }

        void Update()
        {
            if (_rest > 0f) { _rest -= Time.deltaTime; return; }
            var rig = G != null ? G.Player : null;
            if (rig == null || !rig.InVR || rig.Dead || rig.Tools == null || rig.Driving) return;
            Vector3 p = transform.TransformPoint(_at);
            if ((rig.HeadPosition - p).sqrMagnitude > 4f) { _held = 0f; return; }
            bool on = false;
            foreach (bool left in new[] { true, false })
            {
                var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                if (hand == null || rig.Tools.HandBusy(Digits.Node(left)) || (hand.position - p).sqrMagnitude > _reach * _reach) continue;
                on = true;
                if (_held <= 0f && _what != What.Sleep) XRInputs.Buzz(Digits.Node(left), 0.25f, 0.04f);
            }
            _held = on ? _held + Time.deltaTime : 0f;
            // Just swinging past isn't touching: a short moment, for a bed a longer one.
            if (_held < (_what == What.Sleep ? 1.6f : 0.18f)) return;
            _held = 0f;
            Go(p);
        }

        void Go(Vector3 p)
        {
            Times++; Last = _what.ToString();
            switch (_what)
            {
                case What.Flush: Sfx.Play(Sfx.Click, p, 0.6f); Sfx.Play(Sfx.Splash, p, 0.7f); _rest = 4f; break;
                case What.Snack: Sfx.Play(Sfx.Click, p, 0.7f); Sfx.Play(Sfx.Tap("metal"), p + Vector3.down * 0.7f, 0.9f); Eat(Snacks[Random.Range(0, Snacks.Length)], 20); _rest = 12f; break;
                case What.Fridge: Sfx.Play(Sfx.Creak, p, 0.35f); Eat(Leftovers[Random.Range(0, Leftovers.Length)], 15); _rest = 25f; break;
                case What.Till: Sfx.Play(Sfx.Coin, p, 0.8f); G.ShowHud("Ka-ching", 1.2f); _rest = 3f; break;
                case What.Bell: Sfx.Play(Sfx.Bell, p, 1f); _rest = 0.7f; break;
                case What.Radio: Tune(); _rest = 1.2f; break;
                case What.Sleep: Sfx.Play(Sfx.Snore, p, 0.8f); G.ShowHud("Zzz...", 2.5f); Heal(100); _rest = 20f; break;
            }
        }

        void Tune()
        {
            if (_tune == null)
            {
                _tune = gameObject.AddComponent<AudioSource>();
                _tune.clip = Sfx.Radio; _tune.loop = true; _tune.spatialBlend = 1f; _tune.maxDistance = 14f; _tune.rolloffMode = AudioRolloffMode.Linear; _tune.volume = 0.35f;
            }
            if (_tune.isPlaying) _tune.Stop(); else _tune.Play();
            Sfx.Play(Sfx.Click, transform.position, 0.6f);
        }

        void Eat(string what, int good) { Sfx.Play(Sfx.Munch, G.Player.HeadPosition, 0.6f); G.ShowHud(what, 1.6f); Heal(good); }

        /// <summary>Only in the open world food does you good: in a fight nobody goes shopping.</summary>
        static void Heal(int much) { if (TaleView.Now != null) G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Eat, B = much }); }
    }
}
