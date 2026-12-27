using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What everybody sees of the talent show: the jury with their cards, the people in the seats, a light on whoever is on, the rabbit.
    /// If it's you up there, your own headset listens to what you do (nothing of it is kept or sent, only "that was a song").
    /// </summary>
    public class TalentView : MonoBehaviour
    {
        static TalentView _now;
        /// <summary>You're on: the microphone is wanted, also when you play alone.</summary>
        public static bool Listening => _now != null && _now._mine && !_now._judged;
        /// <summary>For the automatic playtest.</summary>
        public static bool RabbitOut => _now != null && _now._rabbit != null && _now._rabbit.activeSelf;
        public static int Cards => _now == null || !_now._judged ? -1 : _now._marks;

        sealed class Guest { public MonkeyAvatar Look; public Transform Spot; public Acting Acts; public Gesture Does; public float For; public int Seed; }
        readonly List<Guest> _seats = new List<Guest>(), _jury = new List<Guest>();
        readonly Transform[] _card = new Transform[3];
        readonly TextMesh[] _number = new TextMesh[3];
        readonly Recital _ear = new Recital();
        static readonly Gesture[] Bored = { Gesture.None, Gesture.None, Gesture.Scratch, Gesture.Nose, Gesture.Think, Gesture.Eat }, Happy = { Gesture.Clap, Gesture.Clap, Gesture.Cheer, Gesture.Clap }, Mean = { Gesture.Laugh, Gesture.Scratch, Gesture.None };
        int _who = -1, _marks, _told;
        Act _act;
        bool _judged, _mine, _pulling, _left;
        float _up, _sing, _next, _wait;
        GameObject _rabbit;
        Transform _beam;
        Light _spot;
        TextMesh _clock;
        AudioSource _crowd;
        static Game G => Game.Instance;

        void Start()
        {
            _now = this;
            Color[] fur = { new Color(0.45f, 0.28f, 0.16f), new Color(0.62f, 0.42f, 0.24f), new Color(0.3f, 0.2f, 0.14f) };
            string[] hat = { "HatTop", "", "HatCrown" }, face = { "", "Glasses", "Monocle" };
            for (int i = 0; i < 3; i++)
            {
                _jury.Add(Sit(TheatreMap.Jury[i], Quaternion.identity, fur[i], hat[i], face[i], 11 + i * 5));
                var c = new GameObject("Card").transform;
                c.SetParent(transform, false);
                Make.Model("ScoreCard", c, null);
                _number[i] = Make.Text(c, "", new Vector3(0, 0.262f, 0.014f), 0.17f, new Color(0.1f, 0.09f, 0.1f));
                _number[i].transform.localRotation = Quaternion.Euler(0, 180f, 0);
                _card[i] = c;
            }
            var map = G.Map as TheatreMap;
            if (map != null)
            {
                string[] hats = { "", "HatCap", "", "HatBeanie", "", "HatParty", "", "HatCowboy" };
                for (int i = 0; i < map.Crowd.Count; i++) _seats.Add(Sit(map.Crowd[i].position, map.Crowd[i].rotation, Color.Lerp(new Color(0.24f, 0.14f, 0.09f), new Color(0.66f, 0.45f, 0.26f), i * 0.37f % 1f), hats[i * 5 % 8], i % 7 == 3 ? "Glasses" : "", i));
            }
            _rabbit = new GameObject("Rabbit");
            _rabbit.transform.SetParent(transform, false);
            Make.Model("Rabbit", _rabbit.transform, null);
            _rabbit.SetActive(false);
            var l = new GameObject("Spotlight");
            l.transform.SetParent(transform, false);
            _spot = l.AddComponent<Light>();
            _spot.type = LightType.Spot; _spot.spotAngle = 26f; _spot.range = 16f; _spot.intensity = 9f; _spot.color = new Color(1f, 0.96f, 0.86f); _spot.shadows = LightShadows.None;
            l.transform.position = new Vector3(0, 8.2f, -1.4f);
            _clock = Make.Text(transform, "", new Vector3(0, TheatreMap.High - 0.42f, TheatreMap.Lip - 0.12f), 0.5f, new Color(1f, 0.86f, 0.4f));
            _clock.transform.localRotation = Quaternion.identity;
            _crowd = Sfx.Looped(gameObject, Sfx.CrowdHum, 0.05f, true);
        }

        void OnDestroy() { if (_now == this) _now = null; }

        Guest Sit(Vector3 at, Quaternion turn, Color fur, string hat, string face, int seed)
        {
            var on = new GameObject("Guest").transform;
            on.SetParent(transform, false);
            on.SetPositionAndRotation(at, turn);
            var m = MonkeyAvatar.Create(on, false, Layers.Actor);
            m.SetLook(fur, hat, face, false, "");
            Looks.Stand(m, at, turn);
            return new Guest { Look = m, Spot = on, Acts = new Acting(seed), Seed = seed };
        }

        /// <summary>From the round: "stage who act judged seconds".</summary>
        public void Hear(RoundInfo r)
        {
            int who = -1, act = 0, judged = 0, left = 0;
            foreach (var o in r.Options)
            {
                var p = o.Split(' ');
                if (p.Length < 5 || p[0] != "stage") continue;
                int.TryParse(p[1], out who); int.TryParse(p[2], out act); int.TryParse(p[3], out judged); int.TryParse(p[4], out left);
            }
            if (who != _who)
            {
                _who = who;
                _mine = who == G.MyId;
                _pulling = false;
                _told = 0;
                _ear.Clear();
                _sing = 1f;
                if (_rabbit != null) _rabbit.SetActive(false);
                if (_spot != null) Sfx.Play(Sfx.Click, _spot.transform.position, 1f);
            }
            bool showed = _act != Act.Magic && (Act)act == Act.Magic;
            _act = (Act)act;
            if (showed && _rabbit != null) { _rabbit.SetActive(true); Sparkle.Show(TheatreMap.Hat + Vector3.up * 0.25f, true); Sfx.Play(Sfx.Win, TheatreMap.Hat, 0.8f); Does(Happy, 3f); }
            if (judged == 1 && !_judged)
            {
                _marks = Recital.Marks(_act);
                foreach (var n in _number) if (n != null) n.text = _marks.ToString();
                Sfx.Play(_marks > 5 ? Sfx.Win : _marks > 0 ? Sfx.Coin : Sfx.Lose, TheatreMap.Jury[1] + Vector3.up, 0.9f);
                Does(_marks > 0 ? Happy : Mean, 6f);
            }
            _judged = judged == 1;
            if (_clock != null) _clock.text = who < 0 || _judged ? "" : left.ToString();
        }

        void Does(Gesture[] all, float seconds) { foreach (var g in _seats) { g.Does = all[Random.Range(0, all.Length)]; g.For = seconds + Random.value; } foreach (var g in _jury) { g.Does = all == Happy ? Gesture.Clap : Gesture.None; g.For = all == Happy ? 2f : 1f; } }

        /// <summary>What the microphone hears while you're on.</summary>
        public static void Heard(float[] sound, int n, int rate) { if (Listening) _now._ear.Hear(sound, n, rate); }

        /// <summary>For the automatic playtest: a voice that talks (1) or sings (2) for this many seconds.</summary>
        public static void DevVoice(int what, float seconds)
        {
            const int rate = 8000, n = 320;
            var s = new float[n];
            float phase = 0f;
            for (int k = 0; k < seconds * rate / n; k++)
            {
                for (int i = 0; i < n; i++)
                {
                    float t = (k * n + i) / (float)rate;
                    float hz = what == 2 ? 196f * Mathf.Pow(2f, new[] { 0, 4, 7, 5 }[(int)(t / 0.6f) % 4] / 12f) : 130f * Mathf.Pow(2f, (3.2f * Mathf.Sin(t * 9.1f) + 2f * Mathf.Sin(t * 5.3f)) / 12f);
                    float loud = what == 2 ? (t % 0.6f < 0.52f ? 1f : 0.02f) : Mathf.Sin(t * 27f) > -0.55f ? 1f : 0.02f;
                    phase += 6.2831853f * hz / rate;
                    s[i] = 0.12f * loud * (Mathf.Sin(phase) + 0.5f * Mathf.Sin(2f * phase));
                }
                Heard(s, n, rate);
            }
        }

        void Update()
        {
            if (G == null || G.Player == null) return;
            float dt = Time.deltaTime;
            // Everybody in the seats: the far ones move less often
            _wait -= dt;
            bool all = _wait <= 0f;
            if (all) _wait = 0.09f;
            int turn = Time.frameCount % 3;
            for (int i = 0; i < _seats.Count; i++) if (i % 3 == turn) Moves(_seats[i]);
            foreach (var j in _jury) Moves(j);
            // The cards come up from behind the desk
            _up = Mathf.MoveTowards(_up, _judged ? 1f : 0f, dt * 2.6f);
            float k = Mathf.SmoothStep(0f, 1f, _up);
            for (int i = 0; i < 3; i++)
            {
                var at = TheatreMap.Jury[i] + new Vector3(0.24f, Mathf.Lerp(-0.35f, 0.62f + 0.05f * Mathf.Sin(Time.time * 3f + i), k), 0.42f);
                _card[i].position = at;
                _card[i].rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2f + i * 2f) * 5f);
                if (_card[i].gameObject.activeSelf != _up > 0f) _card[i].gameObject.SetActive(_up > 0f);
                if (_up > 0f && _jury[i].Look.RightHand != null) _jury[i].Look.RightHand.position = at - _card[i].up * 0.03f;
            }
            var av = _who < 0 ? null : G.AvatarOf(_who);
            Vector3 on = _mine ? G.Player.HeadPosition : av != null ? av.Body.position : TheatreMap.Mark + Vector3.up * 0.5f;
            _spot.enabled = _who >= 0;
            _spot.transform.rotation = Quaternion.Slerp(_spot.transform.rotation, Quaternion.LookRotation(on - _spot.transform.position), 1f - Mathf.Exp(-6f * dt));
            Noises(dt, av);
            if (_mine && !_judged) Mine();
            // The rabbit hangs from the hand that has it
            if (_rabbit.activeSelf)
            {
                Transform hand = _mine ? (_left ? G.Player.LeftHandVisual : G.Player.RightHandVisual) : av != null ? av.RightHand : null;
                if (hand != null) _rabbit.transform.SetPositionAndRotation(hand.position + Vector3.down * 0.02f, Quaternion.Euler(Mathf.Sin(Time.time * 9f) * 6f, 180f, Mathf.Sin(Time.time * 7f) * 9f));
            }
        }

        void Moves(Guest g)
        {
            g.For -= Time.deltaTime * (g.Seed < 0 ? 1f : 3f);
            if (g.For <= 0f) { g.For = Random.Range(6f, 18f); g.Does = Bored[Random.Range(0, Bored.Length)]; }
            g.Acts.Animate(g.Look, g.Spot, 0f, false, false, g.Does);
        }

        /// <summary>Bots don't talk: a speech is monkey noises, a song is the marimba going along with them.</summary>
        void Noises(float dt, MonkeyAvatar av)
        {
            if (_who < 0 || _mine || av == null || _judged || _act == Act.Nothing || _act == Act.Magic || NetThing.Get(_who) == null) return;
            _sing -= dt;
            if (_sing > 0f) return;
            _sing = _act == Act.Singing ? 0.55f : Random.Range(1.1f, 1.8f);
            if (_act == Act.Singing) Sfx.Note(Sfx.Marimba, av.Body.position, 0.5f, new[] { 1f, 1.26f, 1.5f, 1.33f, 1.68f, 1.5f, 1.26f, 1.12f }[(int)(_next++) % 8]);
            if (_act == Act.Speech || (int)_next % 4 == 1) Speech.Aloud(av, Line.Chat, Random.Range(0, 99), _who);
        }

        /// <summary>You're on. What have you done so far, and is your hand in the hat?</summary>
        void Mine()
        {
            var v = _ear.Verdict;
            if ((int)v > _told) { _told = (int)v; G.Do(new NetAct { Kind = ActKind.Perk, A = (int)v }); }
            if (_told == (int)Act.Magic) return;
            foreach (bool left in new[] { true, false })
            {
                Vector3 hand = (left ? G.Player.LeftHandVisual : G.Player.RightHandVisual).position;
                bool shut = XRInputs.Grip(left ? XRNode.LeftHand : XRNode.RightHand) > 0.5f;
                if (_pulling && left == _left)
                {
                    if (!shut) { _pulling = false; _rabbit.SetActive(false); }
                    else if (hand.y > TheatreMap.Hat.y + 0.24f) { _told = (int)Act.Magic; G.Do(new NetAct { Kind = ActKind.Perk, A = _told }); return; }
                }
                else if (!_pulling && shut && (hand - TheatreMap.Hat).sqrMagnitude < 0.17f * 0.17f)
                {
                    _pulling = true;
                    _left = left;
                    _rabbit.SetActive(true);
                    Sfx.Play(Sfx.Pick, hand, 0.7f);
                }
            }
        }
    }
}
