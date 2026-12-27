using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The songs. Worked out the same way by everybody, so nobody has to send notes around.</summary>
    public static class BandSongs
    {
        public struct Note { public float At; public int Pad; public float Pitch; }
        public const float Long = 132f;
        /// <summary>When each song starts, how long it is and how fast.</summary>
        static readonly float[,] Songs = { { 7f, 34f, 92f }, { 47f, 36f, 112f }, { 89f, 38f, 134f } };
        // C G Am F, and A minor for the last one
        static readonly int[][] Chords = { new[] { 0, 4, 7 }, new[] { -5, -1, 2 }, new[] { -3, 0, 4 }, new[] { -7, -3, 0 } };

        public static float Start(int song) => Songs[song, 0];
        public static bool Break(float t) { for (int i = 0; i < 3; i++) if (t >= Songs[i, 0] - 1.5f && t <= Songs[i, 0] + Songs[i, 1]) return false; return true; }

        public static List<Note> For(int seat, int seed)
        {
            var all = new List<Note>();
            var r = new System.Random(seed * 31 + seat * 7 + 5);
            for (int s = 0; s < 3; s++)
            {
                float beat = 60f / Songs[s, 2];
                int n = Mathf.FloorToInt(Songs[s, 1] / beat);
                for (int i = 0; i < n; i++)
                {
                    var chord = Chords[(i / 4 + (s == 2 ? 2 : 0)) % 4];
                    // Everybody has a rhythm of their own; it gets busier with every song. The drums never stop.
                    bool plays = seat == 5 || (seat == 4 ? i % 2 == 0 : seat == 0 ? i % 8 < 5 : (i + seat) % 4 != 3) && r.NextDouble() < 0.78 + s * 0.1;
                    if (!plays) continue;
                    int pad = seat == 5 ? i % 2 == 0 ? 0 : 1 : r.Next(3);
                    all.Add(new Note { At = Songs[s, 0] + i * beat, Pad = pad, Pitch = Mathf.Pow(2f, chord[pad] / 12f) });
                    if (s > 0 && r.NextDouble() < 0.12 + s * 0.09) all.Add(new Note { At = Songs[s, 0] + (i + 0.5f) * beat, Pad = (pad + 1) % 3, Pitch = Mathf.Pow(2f, chord[(pad + 1) % 3] / 12f) });
                }
            }
            return all;
        }
    }

    /// <summary>
    /// PLAY OR DIE. You were taken from the street and you wake up on a stage, with friends and strangers, in front of people who don't say anything.
    /// Behind the curtain stands somebody with a handgun. Hit the pads when the notes land on them. Miss too much, or leave the stage, and he's had enough of you.
    /// </summary>
    public class BandMode : PartyMode
    {
        protected override int Fill => 6;
        protected override float Length => BandSongs.Long;
        protected override bool JoinMidRound => false;
        protected override float CountdownTime => 3f;

        sealed class Player1 { public int Seat, Next, Hits; public float Anger, Told; public List<BandSongs.Note> Notes; public bool Shot; }
        readonly Dictionary<int, Player1> _band = new Dictionary<int, Player1>();
        float _show;

        protected override void Setup()
        {
            Info.Goal = "Keep playing";
            Info.Extra = Random.Range(1, 9999);
            int i = 0;
            foreach (var a in Shuffled(People).Concat(Bots.Select(b => (Actor)b.Actor)))
            {
                int seat = i++ % ClubMap.Seats.Length;
                _band[a.Id] = new Player1 { Seat = seat, Notes = BandSongs.For(seat, Info.Extra) };
                a.Give(WeaponId.None, true);
                Put(a, ClubMap.Seats[seat] + Vector3.up * 0.05f, ClubMap.Seats[seat] + Vector3.back * 5f);
            }
            foreach (var b in Bots) { b.Frozen = true; b.Goal = null; }
            foreach (var a in People) a.Hud("You don't remember getting here.\nHit the pads when the notes land. Don't stop playing", 6.5f);
            Show();
        }

        void Show()
        {
            Info.Options.Clear();
            foreach (var x in _band) Info.Options.Add("seat " + x.Key + " " + x.Value.Seat + " " + Mathf.RoundToInt(x.Value.Anger));
            Dirty();
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Perk || !Playing || !who.Alive) return;
            Player1 p;
            if (_band.TryGetValue(who.Id, out p)) Played(who, p, a.A == 1, a.F);
        }

        void Played(Actor who, Player1 p, bool hit, float pitch)
        {
            if (hit)
            {
                p.Hits++;
                who.Score = p.Hits;
                p.Anger = Mathf.Max(0f, p.Anger - 5f);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 62, B = who.Id, F = pitch, P = Num.N(who.Body) });
            }
            else p.Anger += who.IsBot ? 7f : 9f;
        }

        protected override void Tick(float dt)
        {
            float t = Length - Info.Time;
            foreach (var a in Actors.ToList())
            {
                Player1 p;
                if (!a.Alive || Out(a, out p)) continue;
                if (a.IsBot)
                    while (p.Next < p.Notes.Count && p.Notes[p.Next].At <= t)
                    {
                        var n = p.Notes[p.Next++];
                        bool hit = Random.value < 0.8f;
                        Played(a, p, hit, n.Pitch);
                        if (hit) ((BotActor)a).Bot.Thing.Swing();
                    }
                // Off the stage? He doesn't like that at all.
                bool off = a.Feet.z < ClubMap.StageZ - 0.3f || a.Feet.z > ClubMap.Curtain - 0.3f;
                if (off) p.Anger += 24f * dt;
                p.Told -= dt;
                if (p.Told <= 0f && !a.IsBot && (off || p.Anger > 60f)) { p.Told = 6f; a.Hud(off ? "Get back up there" : "He's pointing it at you", 2f); }
                if (p.Anger >= 100f) StartCoroutine(Shoot(a, p));
            }
            _show -= dt;
            if (_show <= 0f) { _show = 0.35f; Show(); }
            if (People.All(x => !x.Alive)) { Finish("NO ENCORE", null); return; }
        }

        bool Out(Actor a, out Player1 p) => !_band.TryGetValue(a.Id, out p) || p.Shot;

        System.Collections.IEnumerator Shoot(Actor a, Player1 p)
        {
            p.Shot = true;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 62, B = a.Id, F = -1f, P = Num.N(a.Head) });
            yield return new WaitForSeconds(0.12f);
            if (Playing && a.Alive) Kill(null, a);
        }

        protected override void TimeUp()
        {
            foreach (var b in Bots) b.Act = Gesture.Cheer;
            Finish("HE LIKED IT. YOU CAN GO", a => a.Alive, 60);
        }
    }
}
