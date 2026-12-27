using System;
using NUnit.Framework;
using Boscis.Core;

public class RecitalTests
{
    const int Rate = 8000, N = 320;

    /// <summary>A voice: a pitch with overtones, and a bit of breath. The pitch comes from a function of time.</summary>
    static Recital Listen(float seconds, Func<float, float> hz, Func<float, float> loud)
    {
        var r = new Recital();
        var rng = new Random(3);
        double phase = 0;
        var s = new float[N];
        for (int k = 0; k < seconds * Rate / N; k++)
        {
            for (int i = 0; i < N; i++)
            {
                float t = (k * N + i) / (float)Rate;
                phase += 2 * Math.PI * hz(t) / Rate;
                double v = Math.Sin(phase) + 0.6 * Math.Sin(2 * phase) + 0.35 * Math.Sin(3 * phase) + 0.2 * Math.Sin(5 * phase) + 0.1 * (rng.NextDouble() * 2 - 1);
                s[i] = (float)(v * 0.1 * loud(t));
            }
            r.Hear(s, N, Rate);
        }
        return r;
    }

    /// <summary>Words: four or five syllables a second, and the pitch slides all the time.</summary>
    static float Slide(float t, float at) { return at * (float)Math.Pow(2, (3.2 * Math.Sin(t * 9.1) + 2.1 * Math.Sin(t * 5.3 + 1)) / 12); }
    static float Words(float t) { return Math.Sin(t * 27) > -0.55 ? 1f : 0.02f; }

    [TestCase(82f), TestCase(110f), TestCase(220f), TestCase(440f), TestCase(620f)]
    public void HearsTheRightNote(float hz)
    {
        var s = new float[N];
        for (int i = 0; i < N; i++) s[i] = (float)(0.2 * Math.Sin(2 * Math.PI * hz * i / Rate) + 0.1 * Math.Sin(4 * Math.PI * hz * i / Rate));
        Assert.AreEqual(hz, Recital.Pitch(s, N, Rate), hz * 0.03f);
    }

    [Test] public void SilenceIsNothing() { Assert.AreEqual(Act.Nothing, Listen(20, t => 150, t => 0.01f).Verdict); }
    [Test] public void AShoutIsNothingYet() { Assert.AreEqual(Act.Nothing, Listen(20, t => 150, t => t < 0.6f ? 1f : 0f).Verdict); }

    [TestCase(105f), TestCase(150f), TestCase(230f)]
    public void TalkingIsASpeech(float at) { var r = Listen(15, t => Slide(t, at), Words); Assert.AreEqual(Act.Speech, r.Verdict, r.Notes + " of " + r.Voice); }

    [TestCase(110f), TestCase(196f), TestCase(330f)]
    public void NotesAreASong(float at)
    {
        int[] tune = { 0, 2, 4, 5, 7, 7, 9, 7, 5, 4, 2, 0 };
        // A note every six tenths of a second, a bit of vibrato, a breath in between
        var r = Listen(14, t => at * (float)Math.Pow(2, (tune[(int)(t / 0.6f) % tune.Length] + 0.35 * Math.Sin(t * 35)) / 12), t => t % 0.6f < 0.52f ? 1f : 0.01f);
        Assert.AreEqual(Act.Singing, r.Verdict, r.Notes + " of " + r.Voice);
    }

    [Test] public void HissingIsNoSong()
    {
        var r = new Recital(); var rng = new Random(1); var s = new float[N];
        for (int k = 0; k < 250; k++) { for (int i = 0; i < N; i++) s[i] = (float)(rng.NextDouble() - 0.5) * 0.3f; r.Hear(s, N, Rate); }
        Assert.AreEqual(Act.Speech, r.Verdict);
    }

    [Test] public void MarksAreWhatTheJurySays() { Assert.AreEqual(new[] { 0, 3, 7, 9 }, new[] { Recital.Marks(Act.Nothing), Recital.Marks(Act.Speech), Recital.Marks(Act.Singing), Recital.Marks(Act.Magic) }); }
}
