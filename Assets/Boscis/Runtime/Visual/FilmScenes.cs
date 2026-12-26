using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The twelve finishers, one scene each. _a wins and starts on the left, _b doesn't and starts on the right; the camera usually stands
    /// at -Z. Keep what matters at eye height: in a headset the camera can go anywhere, but it can't make anybody look up.
    /// </summary>
    public partial class Film
    {
        IEnumerator Scene(Finisher f)
        {
            switch (f)
            {
                case Finisher.HomeRun: return HomeRun();
                case Finisher.BananaSplit: return BananaSplit();
                case Finisher.PianoDrop: return PianoDrop();
                case Finisher.Shark: return SharkAttack();
                case Finisher.FreezeShatter: return FreezeShatter();
                case Finisher.Train: return TrainHits();
                case Finisher.RocketRide: return RocketRide();
                case Finisher.Woodchipper: return Woodchipper();
                case Finisher.Meteor: return MeteorFalls();
                case Finisher.SpinePull: return SpinePull();
                case Finisher.BlackHole: return BlackHole();
                default: return ThousandPunches();
            }
        }

        // ---------------------------------------------------------------- what they have in common

        static readonly Vector3 Low = new Vector3(0, 0.62f, 0);

        /// <summary>The loser sways, the winner gets ready. Two words over their heads.</summary>
        IEnumerator Opening(float seconds, System.Action<float> each = null)
        {
            Vector3 from = new Vector3(0.15f, 0.78f, -3.1f), to = new Vector3(0.05f, 0.7f, -2.35f);
            Words("FINISH THEM!", new Vector3(0, 1.32f, 0.5f), from, 0.36f, BloodRed);
            Play(Sfx.Bell, Low, 0.9f);
            Play(Sfx.Growl, Low, 0.35f);
            _b.Do = Gesture.Beg;
            _a.Do = Gesture.ChestBeat;
            yield return Shot(seconds, from, to, Low, k => { Dizzy(); if (each != null) each(k); });
            NoWords();
        }

        float _swirl;
        /// <summary>Little stars round the loser's head.</summary>
        void Dizzy()
        {
            _swirl += Time.deltaTime * 7f;
            for (int i = 0; i < 2; i++)
            {
                float a = _swirl + i * Mathf.PI;
                if (Random.value < Time.deltaTime * 40f) Gore.Spore(_b.Head + new Vector3(Mathf.Cos(a) * 0.2f, 0.2f, Mathf.Sin(a) * 0.2f), Vector3.zero, 0.25f);
            }
        }

        /// <summary>The winner enjoys it, with the name of what they did behind them.</summary>
        IEnumerator Ending(string name, float seconds, Gesture how = Gesture.Cheer, System.Action<float> each = null)
        {
            _a.Want = null;
            _a.Limp = false;
            _a.Speed = 0f;
            _a.Do = how;
            _a.M.Looks.Feel(Feeling.Happy);
            Vector3 at = _a.Feet, eye = at + new Vector3(0.55f, 0.6f, -1.75f);
            _a.Yaw = 180f - 17f;
            Words(name.ToUpperInvariant(), at + new Vector3(-0.25f, 1.08f, 1.0f), eye, 0.34f, Yellowish);
            Play(Sfx.Slam, at + Low, 0.6f);
            Bump(0.4f);
            yield return Shot(seconds, eye, eye + new Vector3(-0.12f, 0.02f, 0.22f), at + new Vector3(0, 0.68f, 0), each);
        }

        void Bleed(Vector3 at, Vector3 way, int amount, int lumps = 0, float size = 0.8f)
        {
            Gore.Burst(at, way, amount);
            if (lumps > 0) Lump.Throw(at, way * 2f, lumps, Save.Gore ? Inside.Flesh : Inside.Stuffing, null, size);
        }

        GameObject Piece(Props.Piece p, Vector3 at, Quaternion turn, Vector3 speed, Vector3 spin)
        {
            var go = Props.BuildPart(Props.PartVariant(p, _b.M.Hue), at, turn);
            go.transform.SetParent(_set, true);
            var body = go.GetComponent<Rigidbody>();
            body.linearVelocity = speed;
            body.angularVelocity = spin;
            return go;
        }

        /// <summary>Hangs up a thing that falls (or flies) along a curve by itself.</summary>
        static Vector3 Arc(Vector3 a, Vector3 b, float high, float k) => Vector3.Lerp(a, b, k) + Vector3.up * (high * 4f * k * (1f - k));

        static readonly Vector3 Rest_L = new Vector3(-0.27f, 0.06f, 0.16f), Rest_R = new Vector3(0.27f, 0.06f, 0.16f), Top = new Vector3(0, 0.71f, 0);

        // ---------------------------------------------------------------- 1: a thousand punches

        IEnumerator ThousandPunches()
        {
            Stage(new Color(0.16f, 0.03f, 0.05f), "Darkness", new Color(1f, 0.62f, 0.35f), new Color(1f, 0.15f, 0.12f), 0.7f);
            Around("Brazier", 8, 5.2f, 0.9f);
            yield return Opening(1.2f);
            _a.Do = Gesture.None;
            _a.Speed = 6f;
            Play(Sfx.Swish, Low);
            yield return Shot(0.35f, new Vector3(-0.1f, 0.66f, -1.7f), new Vector3(0.1f, 0.66f, -1.55f), Low, k => _a.Feet = new Vector3(Mathf.Lerp(-0.85f, 0.08f, k * k), 0, 0));
            // Fists: two real ones and six that are only there because it's so fast.
            var ghosts = new List<Transform>();
            for (int i = 0; i < 6; i++) { var f = Put("Hand", Vector3.zero, 90f); foreach (var r in f.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("Fur")) r.sharedMaterial = _a.M.Fur; ghosts.Add(f); }
            _a.Speed = 0f;
            _a.Rate = 60f;
            _b.Rate = 40f;
            float next = 0f, blood = 0f;
            int n = 0;
            System.Action<float> beat = k =>
            {
                float t = Time.time * 26f;
                bool left = Mathf.Sin(t) > 0f;
                Vector3 hit = new Vector3(0, 0.68f, 0.40f) + Random.insideUnitSphere * 0.09f, back = new Vector3(0.16f, 0.5f, 0.05f);
                _a.Want = St(new Vector3(0, 0.70f, 0.05f), -4f, left ? 16f : -16f, left ? hit : new Vector3(-back.x, back.y, back.z), left ? back : hit, true);
                _b.Want = St(new Vector3(Random.Range(-0.03f, 0.03f), 0.71f, -0.05f), Random.Range(5f, 24f), Random.Range(-34f, 34f), new Vector3(-0.34f, 0.4f, -0.1f), new Vector3(0.34f, 0.42f, -0.12f), false, Random.Range(-16f, 16f));
                for (int i = 0; i < ghosts.Count; i++)
                {
                    float p = Mathf.Repeat(t * 0.19f + i / 6f, 1f), reach = Mathf.Sin(p * Mathf.PI);
                    ghosts[i].localPosition = new Vector3(0.16f + reach * 0.27f, 0.62f + Mathf.Sin(i * 2.4f + Mathf.Floor(t * 0.19f + i / 6f)) * 0.17f, Mathf.Cos(i * 3.1f + Mathf.Floor(t * 0.19f + i / 6f) * 2f) * 0.13f);
                }
                next -= Time.deltaTime;
                blood -= Time.deltaTime;
                if (next <= 0f) { next = 0.055f; n++; Play(n % 3 == 0 ? Sfx.Thud : Sfx.Hit, Low, 0.55f); Bump(0.5f); _b.M.Looks.Wince(0.2f); }
                if (blood <= 0f) { blood = 0.14f; Gore.Burst(_b.Head, new Vector3(1f, 0.4f, Random.Range(-0.7f, 0.7f)), 12); }
            };
            yield return Shot(1.5f, new Vector3(0.3f, 0.66f, -1.25f), new Vector3(0.34f, 0.66f, -0.95f), new Vector3(0.36f, 0.66f, 0), beat);
            yield return Shot(1.0f, new Vector3(1.35f, 0.78f, 0.35f), new Vector3(1.15f, 0.76f, 0.3f), new Vector3(0.1f, 0.66f, 0), beat); // from behind the one who gets them
            foreach (var g in ghosts) g.gameObject.SetActive(false);
            // Then one last one, slowly.
            _a.Rate = 9f;
            _b.Rate = 6f;
            _a.Want = St(new Vector3(-0.05f, 0.56f, -0.1f), 8f, 30f, new Vector3(-0.2f, 0.55f, 0.25f), new Vector3(0.3f, 0.16f, -0.25f), true);
            _b.Want = St(new Vector3(0.02f, 0.68f, 0), -14f, 6f, new Vector3(-0.3f, 0.12f, 0.1f), new Vector3(0.3f, 0.14f, 0.05f), false, 12f);
            yield return Shot(0.7f, new Vector3(-0.35f, 0.4f, -1.15f), new Vector3(-0.2f, 0.42f, -1.0f), new Vector3(0.2f, 0.5f, 0));
            _a.Rate = 45f;
            _a.Want = St(new Vector3(0.05f, 0.78f, 0.2f), 28f, -20f, new Vector3(-0.3f, 0.35f, 0f), new Vector3(0.05f, 1.1f, 0.42f), true);
            Play(Sfx.Slam, Low);
            Play(Sfx.Splat, Low);
            Bump(1f);
            Bleed(_b.Head, new Vector3(0.4f, 1f, 0), 70, 3);
            _b.M.LosePart(BodyPart.Head, 99f);
            Piece(Props.Piece.Head, _b.Head + Vector3.up * 0.1f, Quaternion.Euler(0, -90f, 0), new Vector3(0.9f, 6.2f, 0.4f), new Vector3(2f, 4f, 13f));
            _b.Drop();
            Vector3 up = _b.Feet;
            yield return Shot(1.1f, new Vector3(0.2f, 0.7f, -2.3f), new Vector3(0.2f, 0.95f, -2.5f), new Vector3(0.35f, 0.75f, 0), new Vector3(0.45f, 1.2f, 0), k =>
            {
                _b.Feet = Arc(up, new Vector3(1.9f, 0.16f, 0.5f), 0.9f, Mathf.Min(1f, k * 1.25f));
                _b.At.localRotation = Quaternion.Euler(-80f * Mathf.Min(1f, k * 1.3f), -90f, 0);
                _b.Loose = 1f - k;
            });
            Play(Sfx.Thud, Low);
            yield return Ending("Thousand Punches", 2.2f, Gesture.Clap);
        }

        // ---------------------------------------------------------------- 2: a home run

        IEnumerator HomeRun()
        {
            Stage(new Color(0.03f, 0.05f, 0.13f), "Turf", new Color(1f, 0.97f, 0.85f), new Color(0.6f, 0.75f, 1f), 1.1f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 30f;
                Vector3 p = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 11f);
                Lump_(PrimitiveType.Cylinder, p + Vector3.up * 3f, new Vector3(0.2f, 3f, 0.2f), "Gunmetal");
                Lump_(PrimitiveType.Cube, p + Vector3.up * 6.2f, new Vector3(1.8f, 1f, 0.3f), "Light").localRotation = Quaternion.Euler(0, a, 0);
            }
            foreach (int s in new[] { -1, 1 }) Lump_(PrimitiveType.Cube, new Vector3(4f, 0.01f, s * 5f), new Vector3(16f, 0.02f, 0.12f), "White").localRotation = Quaternion.Euler(0, s * -45f, 0);
            Lump_(PrimitiveType.Cylinder, new Vector3(0.6f, 0.01f, 0), new Vector3(0.75f, 0.01f, 0.75f), "White");
            var bat = Put("Bat", Vector3.zero);
            System.Action hold = () =>
            {
                // In both hands: from the lower one through the upper one.
                Vector3 r = _a.M.RightHand.position, l = _a.M.LeftHand.position, d = r - l;
                bat.position = l;
                bat.rotation = d.sqrMagnitude > 1e-4f ? Quaternion.FromToRotation(Vector3.up, d) : Quaternion.identity;
            };
            _a.Rate = 10f;
            _a.Feet = new Vector3(-0.15f, 0, 0);
            var wait = St(new Vector3(-0.02f, 0.70f, 0), 0f, 0f, new Vector3(0.16f, 0.62f, 0.02f), new Vector3(0.19f, 0.74f, -0.05f), true);
            yield return Opening(1.4f, k => { _a.Want = wait; hold(); });
            _b.Do = Gesture.None;
            _b.Want = St(Top, 0f, 0f, Rest_L, Rest_R);
            // Pointing at where it's going to go. Everybody knows what that means.
            _a.Want = St(new Vector3(0, 0.72f, 0), 10f, 20f, new Vector3(-0.12f, 0.85f, 0.42f), new Vector3(-0.06f, 0.95f, 0.55f), true);
            yield return Shot(0.9f, new Vector3(-0.75f, 0.72f, -1.35f), new Vector3(-0.6f, 0.72f, -1.25f), new Vector3(0.05f, 0.75f, 0), k => hold());
            _a.Want = St(new Vector3(-0.04f, 0.68f, -0.04f), 0f, 0f, new Vector3(0.28f, 0.60f, -0.10f), new Vector3(0.36f, 0.70f, -0.20f), true);
            yield return Shot(0.6f, new Vector3(0.95f, 0.72f, -1.0f), new Vector3(0.85f, 0.71f, -0.9f), new Vector3(0.1f, 0.7f, 0), k => hold());
            _a.Rate = 38f;
            _a.Want = St(new Vector3(0.02f, 0.68f, 0.06f), 0f, -25f, new Vector3(-0.1f, 0.62f, 0.34f), new Vector3(-0.02f, 0.66f, 0.45f), true);
            Play(Sfx.Swish, Low);
            yield return Shot(0.09f, new Vector3(0.1f, 0.72f, -1.5f), new Vector3(0.1f, 0.72f, -1.5f), new Vector3(0.3f, 0.68f, 0), k => hold());
            Play(Sfx.Knock, Low);
            Play(Sfx.Slam, Low);
            Bump(1f);
            Vector3 neck = _b.Head;
            Bleed(neck, new Vector3(1f, 0.7f, 0), 60, 2);
            _b.M.LosePart(BodyPart.Head, 99f);
            var ball = Piece(Props.Piece.Head, neck, Quaternion.Euler(0, -90f, 0), Vector3.zero, Vector3.zero);
            ball.GetComponent<Rigidbody>().isKinematic = true;
            _a.Want = St(new Vector3(0.04f, 0.70f, 0.08f), 8f, -55f, new Vector3(-0.34f, 0.70f, 0.10f), new Vector3(-0.42f, 0.82f, 0.02f), true);
            Vector3 from = ball.transform.localPosition;
            System.Action<float> fly = k => { hold(); ball.transform.localRotation = Quaternion.Euler(0, -90f, 0) * Quaternion.Euler(k * 900f, 0, k * 300f); };
            yield return Shot(0.45f, new Vector3(0.1f, 0.72f, -1.7f), new Vector3(0.15f, 0.72f, -1.75f), new Vector3(0.35f, 0.7f, 0), new Vector3(0.6f, 0.8f, 0), k => { fly(k); ball.transform.localPosition = Vector3.Lerp(from, from + new Vector3(3.2f, 1.4f, 0), k); });
            // Along with it, over the lights.
            Vector3 high = new Vector3(0, 9f, 0);
            Play(Sfx.Whoosh2, high);
            foreach (var l in new[] { 0f, 1f }) Lamp(new Vector3(4f + l * 9f, 11f, -2f), Color.white, 9f, 1.3f);
            yield return Shot(1.3f, new Vector3(2f, 9f, -1.3f), new Vector3(12f, 10f, -1.25f), new Vector3(2.4f, 9.05f, 0), new Vector3(12.4f, 10.05f, 0), k =>
            {
                fly(k * 1.6f);
                float s = k * k * (3f - 2f * k);
                ball.transform.localPosition = new Vector3(2.3f + 10f * s, 9.02f + s, 0);
                if (Random.value < 0.5f) Gore.Burst(ball.transform.position + Vector3.down * 0.15f, Vector3.left, 3);
            });
            var bang = new Vector3(3f, 2.6f, 3.4f);
            for (int i = 0; i < 3; i++) Confetti.Throw(W(bang + new Vector3(-3f + i * 2.2f, 1f, 0)));
            Play(Sfx.Win, Low);
            _b.Want = null;
            _b.Drop();
            _b.Feet = new Vector3(0.9f, 0.14f, 0.35f);
            _b.At.localRotation = Quaternion.Euler(-84f, -60f, 0);
            _b.Loose = 0f;
            bat.gameObject.SetActive(false);
            float bangs = 0.2f;
            yield return Ending("Home Run", 2.4f, Gesture.Cheer, k => { bangs -= Time.deltaTime; if (bangs > 0f) return; bangs = 0.5f; Confetti.Throw(W(new Vector3(Random.Range(-2.5f, 2f), 2.7f, 2.4f))); });
        }

        // ---------------------------------------------------------------- 3: a banana split

        IEnumerator BananaSplit()
        {
            Stage(new Color(0.98f, 0.62f, 0.75f), "White", new Color(1f, 0.95f, 0.8f), new Color(0.55f, 0.85f, 1f), 0.9f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40f;
                Lump_(PrimitiveType.Sphere, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.2f, 6.5f + i % 3), Vector3.one * (2.2f + i % 4 * 0.4f), i % 3 == 0 ? "Pink" : i % 3 == 1 ? "Belly" : "Leather");
            }
            yield return Opening(1.2f);
            var knife = Put("Banana", new Vector3(0.6f, 3.4f, 0), 90f, 9f);
            knife.localRotation = Quaternion.Euler(0, 0, 0) * Quaternion.Euler(-6f, 0, 0);
            _b.Do = Gesture.None;
            _b.Rate = 8f;
            _b.Want = St(new Vector3(0, 0.68f, -0.03f), 42f, 0f, Rest_L, Rest_R);
            _a.Do = Gesture.Eat;
            _b.M.Looks.Feel(Feeling.Shocked);
            var shade = Lump_(PrimitiveType.Cylinder, new Vector3(0.6f, 0.012f, 0), new Vector3(0.2f, 0.005f, 0.5f), "Shade");
            yield return Shot(0.9f, new Vector3(0.55f, 0.66f, -1.5f), new Vector3(0.58f, 0.64f, -1.25f), new Vector3(0.6f, 0.68f, 0), k => shade.localScale = new Vector3(0.2f + k * 0.5f, 0.005f, 0.5f + k * 1.9f));
            // Down it comes, and through.
            Play(Sfx.Whoosh2, Low);
            float cut = 0f;
            bool done = false;
            GameObject half = null;
            yield return Shot(0.8f, new Vector3(-0.35f, 0.62f, -2.0f), new Vector3(-0.3f, 0.6f, -1.9f), new Vector3(0.55f, 0.72f, 0), k =>
            {
                cut = Mathf.Min(1f, k * 3.2f);
                knife.localPosition = new Vector3(0.6f, Mathf.Lerp(3.4f, 0.16f, cut * cut), 0);
                if (done || knife.localPosition.y > 0.75f) return;
                done = true;
                _b.M.Looks.Feel(Feeling.Dead);
                _b.M.LosePart(BodyPart.Side, 99f, true);
                half = Props.BuildPart(Props.PartVariant(Props.Piece.Side, _b.M.Hue), _b.Head + Vector3.up * BodySlicer.Middle, _b.M.Body.rotation);
                half.transform.SetParent(_set, true);
                half.GetComponent<Rigidbody>().isKinematic = true;
                _b.Drop();
                Bleed(_b.Head + Vector3.down * 0.1f, new Vector3(0, 0.6f, -1f), 70, 3);
                Bleed(_b.Head + Vector3.down * 0.3f, new Vector3(0, 0.6f, 1f), 70, 2);
                Play(Sfx.Rip, Low);
                Play(Sfx.Slam, Low, 0.8f);
                Bump(1f);
            });
            // Both halves fall over, away from the banana. (It stands with its back to +X, so its sides are along Z.)
            Vector3 l0 = _b.Feet, r0 = half != null ? half.transform.localPosition : l0;
            Quaternion lq = _b.At.localRotation, rq = half != null ? half.transform.localRotation : lq;
            yield return Shot(1.0f, new Vector3(-1.35f, 0.66f, -0.25f), new Vector3(-1.2f, 0.6f, -0.1f), new Vector3(0.6f, 0.5f, 0), k =>
            {
                float f = k * k;
                _b.Feet = l0 + new Vector3(0, -0.5f * f, -0.55f * f);
                _b.At.localRotation = Quaternion.AngleAxis(-84f * f, Vector3.right) * lq;
                _b.Loose = 1f - k;
                if (half == null) return;
                half.transform.localPosition = r0 + new Vector3(0, -0.36f * f, 0.5f * f);
                half.transform.localRotation = Quaternion.AngleAxis(84f * f, Vector3.right) * rq;
            });
            Play(Sfx.Thud, Low);
            // And then it gets served.
            var cream = new List<Transform>();
            Vector3[] spots = { new Vector3(0.6f, 0.52f, 0), new Vector3(0.6f, 0.10f, -0.58f), new Vector3(0.6f, 0.10f, 0.58f) };
            for (int i = 0; i < 3; i++) cream.Add(Put("Cherry", spots[i] + Vector3.up * 3f, i * 70f, i == 0 ? 0.62f : 0.4f));
            int plops = 0;
            yield return Shot(1.0f, new Vector3(-0.5f, 0.85f, -2.0f), new Vector3(-0.25f, 0.75f, -1.7f), new Vector3(0.6f, 0.45f, 0), k =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float t = Mathf.Clamp01((k - i * 0.2f) / 0.28f), squash = t >= 1f ? Mathf.Max(0f, 0.28f - (k - i * 0.2f - 0.28f)) : 0f;
                    cream[i].localPosition = spots[i] + Vector3.up * (3f * (1f - t * t));
                    cream[i].localScale = Vector3.Scale(Vector3.one * (i == 0 ? 0.62f : 0.4f), new Vector3(1f + squash, 1f - squash * 1.4f, 1f + squash));
                    if (t >= 1f && plops == i) { plops++; Play(Sfx.Splat, Low, 0.8f); Bump(0.35f); }
                }
            });
            yield return Ending("Banana Split", 2.1f, Gesture.Eat);
        }

        // ---------------------------------------------------------------- 4: a piano

        IEnumerator PianoDrop()
        {
            Stage(new Color(0.42f, 0.46f, 0.55f), "Sidewalk", new Color(1f, 0.92f, 0.8f), new Color(0.6f, 0.7f, 1f), 0.95f);
            for (int i = 0; i < 5; i++) Lump_(PrimitiveType.Cube, new Vector3(-7f + i * 3.6f, 3.5f, 6.5f + i % 2), new Vector3(3.4f, 7f, 2f), i % 2 == 0 ? "RedSandstone" : "BlondSandstone");
            for (int i = 0; i < 10; i++) Lump_(PrimitiveType.Cube, new Vector3(-7.6f + i * 1.7f, 1.7f, 5.45f), new Vector3(0.7f, 1.2f, 0.1f), i % 3 == 0 ? "NightGlow" : "Pane");
            yield return Opening(1.2f);
            var piano = Put("Piano", new Vector3(0.6f, 6f, 0), 180f);
            var shade = Lump_(PrimitiveType.Cylinder, new Vector3(0.6f, 0.012f, 0), new Vector3(0.1f, 0.005f, 0.1f), "Shade");
            _b.Do = Gesture.Think;
            _a.Do = Gesture.None;
            _a.Rate = 9f;
            _a.Want = St(new Vector3(0, 0.69f, -0.05f), 38f, 0f, Rest_L, new Vector3(0.2f, 1.02f, 0.25f)); // look up
            float whistle = 0f;
            yield return Shot(1.4f, new Vector3(0.35f, 0.62f, -1.65f), new Vector3(0.45f, 0.62f, -1.3f), new Vector3(0.5f, 0.66f, 0), k =>
            {
                shade.localScale = new Vector3(0.1f + k * 1.7f, 0.005f, 0.1f + k * 1.3f);
                whistle -= Time.deltaTime;
                if (whistle > 0f) return;
                whistle = 0.12f;
                Sfx.Note(Sfx.PianoKey(3), G.Player.HeadPosition + Vector3.up, 0.16f, 2f - k * 1.2f);
                if (k > 0.55f && _b.Do != Gesture.None) { _b.Do = Gesture.None; _b.Want = St(new Vector3(0, 0.69f, -0.04f), 46f, 0f, new Vector3(-0.3f, 0.7f, 0.2f), new Vector3(0.3f, 0.72f, 0.2f)); _b.M.Looks.Feel(Feeling.Shocked); }
            });
            bool down = false;
            yield return Shot(1.0f, new Vector3(0.2f, 0.75f, -2.7f), new Vector3(0.25f, 0.72f, -2.5f), new Vector3(0.45f, 0.7f, 0), k =>
            {
                float t = Mathf.Min(1f, k * 5f);
                piano.localPosition = new Vector3(0.6f, Mathf.Lerp(5f, -0.05f, t * t), 0);
                if (t < 1f || down) return;
                down = true;
                piano.localRotation = Quaternion.Euler(0, 172f, 5f);
                foreach (int o in new[] { 1, 2, 3, 4 }) for (int i = 0; i < 3; i++) Sfx.Note(Sfx.PianoKey(o), Vector3.Lerp(W(Low), G.Player.HeadPosition, 0.5f), 0.7f, 0.8f + i * 0.13f + o * 0.05f);
                Play(Sfx.Slam, Low);
                Play(Sfx.Splat, Low);
                Bump(1f);
                Gore.Dust(W(new Vector3(0.6f, 0.2f, 0)), Vector3.up, 60);
                for (int i = 0; i < 6; i++) Bleed(W(new Vector3(0.6f, 0.12f, 0)), Quaternion.Euler(0, i * 60f, 0) * new Vector3(0, 0.25f, 1f), 26, i % 2);
                _b.M.gameObject.SetActive(false);
                for (int i = 0; i < 14; i++)
                {
                    // The keys go everywhere.
                    var key = Lump_(PrimitiveType.Cube, new Vector3(0.1f + i * 0.07f, 0.7f, -0.4f), new Vector3(0.022f, 0.02f, 0.14f), i % 3 == 1 ? "Black" : "White").gameObject;
                    Lump.Toss(key, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(2f, 4.4f), Random.Range(-2.6f, -0.6f)), Inside.Stone);
                }
            });
            // One hand sticks out from under it, and lets go.
            var hand = Piece(Props.Piece.Hand, W(new Vector3(0.12f, 0.06f, -0.55f)), Quaternion.Euler(0, 200f, 0), Vector3.zero, Vector3.zero);
            hand.GetComponent<Rigidbody>().isKinematic = true;
            yield return Shot(0.9f, new Vector3(-0.3f, 0.36f, -1.45f), new Vector3(-0.2f, 0.32f, -1.3f), new Vector3(0.15f, 0.16f, -0.4f), k => hand.transform.localRotation = Quaternion.Euler(k < 0.6f ? -26f * Mathf.Abs(Mathf.Sin(k * 26f)) : 0f, 200f, 0));
            // Well, it still works.
            _a.Want = null;
            _a.Feet = new Vector3(0.6f, 0.05f, -0.75f);
            _a.Yaw = 0f;
            _a.Do = Gesture.Drum;
            _a.M.Looks.Feel(Feeling.Happy);
            int note = 0;
            float[] tune = { 1f, 1.26f, 1.5f, 1.26f, 1.68f, 1.5f, 1.26f, 1f };
            float wait = 0f;
            Vector3 eye = new Vector3(-0.95f, 0.72f, -1.75f);
            Words("PIANO DROP", new Vector3(1.05f, 1.62f, 0.6f), eye, 0.32f, Yellowish);
            yield return Shot(3f, eye, new Vector3(-0.8f, 0.72f, -1.6f), new Vector3(0.6f, 0.72f, -0.3f), k =>
            {
                wait -= Time.deltaTime;
                if (wait > 0f || k > 0.94f) return;
                wait = 0.19f;
                Sfx.Note(Sfx.PianoKey(2), G.Player.HeadPosition + new Vector3(0.4f, 0, 0.6f), 0.6f, tune[note++ % tune.Length] * (note % 5 == 0 ? 1.06f : 1f));
            });
        }

        // ---------------------------------------------------------------- 5: a shark, on dry land

        IEnumerator SharkAttack()
        {
            Stage(new Color(0.88f, 0.76f, 0.56f), "Sand", new Color(1f, 0.93f, 0.75f), new Color(0.45f, 0.75f, 1f), 1.05f);
            Around("Palm", 7, 7f, 0.9f);
            yield return Opening(1.2f);
            _a.Do = Gesture.Wave;
            var shark = Put("Shark", new Vector3(0, -1.0f, 2f));
            _b.Do = Gesture.None;
            float turn = 0f, hiss = 0f;
            System.Action<float> circle = k =>
            {
                turn += Time.deltaTime * 215f;
                float r = Mathf.Lerp(1.35f, 0.95f, k);
                Vector3 p = new Vector3(0.6f, 0, 0) + Quaternion.Euler(0, turn, 0) * new Vector3(0, 0, r), way = Quaternion.Euler(0, turn, 0) * Vector3.right;
                shark.localPosition = p + Vector3.up * -0.92f;
                shark.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(90f, 0, 0);
                // The sand gives way in front of the fin.
                hiss -= Time.deltaTime;
                if (hiss <= 0f) { hiss = 0.035f; Gore.Dust(W(p + way * 0.25f), Vector3.up + way * -0.6f, 4); }
                Vector3 to = p - _b.Feet;
                _b.Rate = 9f;
                _b.Want = St(Top, -16f, Mathf.DeltaAngle(-90f, Quaternion.LookRotation(to).eulerAngles.y) * 0.45f, new Vector3(-0.22f, 0.5f, 0.24f), new Vector3(0.22f, 0.5f, 0.24f));
            };
            Play(Sfx.Slide, Low);
            yield return Shot(1.3f, new Vector3(0.1f, 0.7f, -2.6f), new Vector3(0.2f, 0.62f, -2.3f), new Vector3(0.55f, 0.45f, 0), circle);
            Play(Sfx.Slide, Low);
            _b.M.Looks.Feel(Feeling.Shocked);
            yield return Shot(0.7f, new Vector3(1.35f, 0.62f, -0.75f), new Vector3(1.25f, 0.62f, -0.65f), new Vector3(0.55f, 0.6f, 0), circle);
            // Quiet. It's gone.
            shark.gameObject.SetActive(false);
            _b.Want = St(Top, 0f, 0f, new Vector3(-0.24f, 0.3f, 0.2f), new Vector3(0.24f, 0.3f, 0.2f));
            _b.M.Looks.Feel(Feeling.Calm);
            yield return Shot(0.65f, new Vector3(-0.15f, 0.7f, -1.6f), new Vector3(-0.1f, 0.7f, -1.5f), new Vector3(0.6f, 0.62f, 0));
            shark.gameObject.SetActive(true);
            _b.M.Looks.Feel(Feeling.Shocked);
            bool bit = false;
            Play(Sfx.RockBreak, Low);
            Play(Sfx.Slam, Low);
            Bump(1f);
            for (int i = 0; i < 5; i++) Gore.Dust(W(new Vector3(0.6f, 0.1f, 0)), Quaternion.Euler(0, i * 72f, 0) * new Vector3(0.5f, 1f, 0), 26);
            _b.Drop();
            yield return Shot(1.35f, new Vector3(-0.35f, 0.75f, -3.1f), new Vector3(-0.3f, 0.95f, -3.0f), new Vector3(0.6f, 0.9f, 0), k =>
            {
                float up = k < 0.35f ? Mathf.Sin(k / 0.35f * Mathf.PI * 0.5f) : k < 0.6f ? 1f : 1f - Mathf.Pow((k - 0.6f) / 0.4f, 2f);
                shark.localPosition = new Vector3(0.6f, Mathf.Lerp(-2.3f, 0.35f, up), 0.35f);
                shark.localRotation = Quaternion.Euler(-8f, 180f + Mathf.Sin(k * 40f) * 9f * up, Mathf.Sin(k * 31f) * 6f * up);
                _b.At.position = shark.TransformPoint(new Vector3(0, 1.02f, 0.62f));
                _b.At.rotation = shark.rotation * Quaternion.Euler(-35f, 180f, 60f);
                _b.Loose = 2.2f;
                if (Random.value < Time.deltaTime * 16f) { Bleed(_b.At.position, new Vector3(Random.Range(-1f, 1f), 0.5f, -1f), 22, Random.value < 0.3f ? 1 : 0); Play(Sfx.Munch, Low, 0.7f); Bump(0.5f); }
                if (!bit && k > 0.4f) { bit = true; _b.M.LosePart(BodyPart.LeftArm, 99f); Piece(Props.Piece.Arm, _b.At.position, Random.rotation, new Vector3(-2.2f, 3.2f, -0.8f), new Vector3(3f, 5f, 7f)); Play(Sfx.Rip, Low); }
            });
            _b.M.gameObject.SetActive(false);
            shark.gameObject.SetActive(false);
            for (int i = 0; i < 5; i++) Gore.Splat(W(new Vector3(0.6f + Random.Range(-0.5f, 0.5f), 0.004f, Random.Range(-0.5f, 0.5f))), Vector3.up, 0.6f);
            bool burp = false;
            yield return Ending("Shark", 2.2f, Gesture.Laugh, k =>
            {
                if (burp || k < 0.35f) return;
                burp = true;
                Sfx.Note(Sfx.Growl, G.Player.HeadPosition, 0.5f, 0.8f);
                Piece(Props.Piece.Hand, W(new Vector3(0.3f, 0.2f, 0.3f)), Random.rotation, new Vector3(-0.9f, 3.4f, -0.6f), new Vector3(9f, 3f, 5f));
                Gore.Dust(W(new Vector3(0.3f, 0.05f, 0.3f)), Vector3.up, 20);
            });
        }

        // ---------------------------------------------------------------- 6: frozen

        IEnumerator FreezeShatter()
        {
            Stage(new Color(0.60f, 0.78f, 0.92f), "LakeIce", new Color(0.8f, 0.93f, 1f), new Color(0.35f, 0.6f, 1f), 0.95f);
            Around("IceCluster", 9, 5.6f, 1.2f);
            yield return Opening(1.2f, k => { if (Random.value < 0.6f) Gore.Flake(W(new Vector3(Random.Range(-2f, 2f), 2f, Random.Range(-1.5f, 1f))), new Vector3(0.3f, -0.8f, 0), 2f); });
            // It takes a deep breath, and blows.
            _a.Do = Gesture.None;
            _a.Rate = 7f;
            _a.Want = St(new Vector3(0, 0.76f, -0.12f), 20f, 0f, new Vector3(-0.34f, 0.3f, -0.05f), new Vector3(0.34f, 0.3f, -0.05f), true);
            yield return Shot(0.7f, new Vector3(-0.35f, 0.72f, -1.35f), new Vector3(-0.4f, 0.72f, -1.15f), new Vector3(-0.8f, 0.72f, 0));
            _a.Rate = 16f;
            _a.Want = St(new Vector3(0, 0.70f, 0.16f), -2f, 0f, new Vector3(-0.3f, 0.12f, 0.2f), new Vector3(0.3f, 0.12f, 0.2f));
            _b.Do = Gesture.None;
            _b.Rate = 10f;
            _b.Want = St(new Vector3(0, 0.70f, -0.06f), 6f, 14f, new Vector3(-0.26f, 0.62f, 0.26f), new Vector3(0.24f, 0.84f, 0.2f));
            _b.M.Looks.Feel(Feeling.Shocked);
            Play(Sfx.Whoosh2, Low);
            var ice = Put("IceBlock", new Vector3(0.6f, 0, 0), 8f, 0.01f);
            yield return Shot(1.5f, new Vector3(0.0f, 0.74f, -2.0f), new Vector3(0.25f, 0.7f, -1.65f), new Vector3(0.05f, 0.64f, 0), new Vector3(0.45f, 0.6f, 0), k =>
            {
                Vector3 mouth = _a.Head + new Vector3(0.14f, -0.07f, 0);
                if (k < 0.75f) for (int i = 0; i < 5; i++) Gore.Flake(mouth, new Vector3(3.4f, Random.Range(-0.5f, 0.5f), Random.Range(-0.6f, 0.6f)), 0.5f);
                float s = Mathf.Clamp01((k - 0.2f) / 0.6f);
                ice.localScale = new Vector3(0.6f + s * 0.5f, Mathf.Max(0.01f, s * 1.08f), 0.6f + s * 0.5f);
                _b.Rate = 10f * (1f - s);
                if (Random.value < Time.deltaTime * 14f && s < 1f) Play(Sfx.Clink, Low, 0.5f);
            });
            // Closer. You can see the eyes move.
            yield return Shot(0.8f, new Vector3(0.25f, 0.68f, -1.15f), new Vector3(0.35f, 0.68f, -0.95f), new Vector3(0.6f, 0.68f, 0));
            // One finger.
            _a.Feet = new Vector3(-0.12f, 0, -0.05f);
            _a.Rate = 6f;
            _a.Want = St(new Vector3(0, 0.71f, 0), -3f, 0f, Rest_L, new Vector3(0.05f, 0.62f, 0.33f));
            yield return Shot(0.7f, new Vector3(0.05f, 0.7f, -1.1f), new Vector3(0.1f, 0.68f, -1.0f), new Vector3(0.2f, 0.64f, 0));
            Play(Sfx.Clink, Low);
            Play(Sfx.RockBreak, Low);
            Play(Sfx.Slam, Low, 0.6f);
            Bump(1f);
            ice.gameObject.SetActive(false);
            _b.M.gameObject.SetActive(false);
            Vector3 mid = W(new Vector3(0.6f, 0.45f, 0));
            foreach (var p in new[] { Props.Piece.Head, Props.Piece.Arm, Props.Piece.Hand, Props.Piece.Arm, Props.Piece.Bottom, Props.Piece.Nose })
                Piece(p, mid + Random.insideUnitSphere * 0.2f, Random.rotation, Random.insideUnitSphere * 2.2f + new Vector3(0.8f, 1.8f, -0.4f), Random.insideUnitSphere * 9f);
            for (int i = 0; i < 26; i++)
            {
                var shard = Lump_(PrimitiveType.Cube, new Vector3(0.6f, 0.45f, 0) + Random.insideUnitSphere * 0.35f, new Vector3(Random.Range(0.05f, 0.2f), Random.Range(0.03f, 0.1f), Random.Range(0.05f, 0.17f)), i % 3 == 0 ? "Ice" : "ClearIce").gameObject;
                Lump.Toss(shard, Random.insideUnitSphere * 2.6f + new Vector3(0.6f, 1.9f, 0), Inside.Crystal);
            }
            Gore.Dust(mid, Vector3.up, 30);
            for (int i = 0; i < 40; i++) Gore.Flake(mid, Random.insideUnitSphere * 2.4f, 1.6f);
            yield return Shot(1.0f, new Vector3(0.1f, 0.72f, -2.3f), new Vector3(0.1f, 0.7f, -2.4f), new Vector3(0.4f, 0.5f, 0));
            yield return Ending("Freeze + Shatter", 1.8f, Gesture.Think);
        }

        // ---------------------------------------------------------------- 7: the train

        IEnumerator TrainHits()
        {
            Stage(new Color(0.09f, 0.10f, 0.12f), "Gravel", new Color(1f, 0.85f, 0.6f), new Color(0.6f, 0.8f, 1f), 0.9f);
            for (int i = 0; i < 26; i++) Lump_(PrimitiveType.Cube, new Vector3(0.6f, 0.02f, -13f + i), new Vector3(2.4f, 0.09f, 0.28f), "Wood");
            foreach (int s in new[] { -1, 1 }) Lump_(PrimitiveType.Cube, new Vector3(0.6f + s * 0.72f, 0.1f, 0), new Vector3(0.09f, 0.1f, 30f), "Rail");
            for (int i = 0; i < 7; i++) { var post = Lump_(PrimitiveType.Cylinder, new Vector3(3.3f, 1.8f, -12f + i * 4f), new Vector3(0.14f, 1.8f, 0.14f), "Bark"); Lump_(PrimitiveType.Cube, post.localPosition + new Vector3(0, 1.4f, 0), new Vector3(1.1f, 0.08f, 0.08f), "Bark"); }
            _a.Feet = new Vector3(-1.25f, 0, 0);
            _b.Feet = new Vector3(0.6f, 0.12f, 0);
            yield return Opening(1.2f);
            Play(Sfx.Bell, Low);
            _b.Do = Gesture.None;
            _a.Do = Gesture.None;
            _a.Rate = 8f;
            _a.Want = St(Top, 0f, 60f, Rest_L, new Vector3(0.42f, 0.72f, 0.28f)); // over there, look
            _b.Want = St(Top, 0f, 0f, Rest_L, Rest_R);
            var lamp = Lamp(new Vector3(0.6f, 1.3f, 14f), new Color(1f, 0.95f, 0.8f), 14f, 0f);
            yield return Shot(1.2f, new Vector3(0.2f, 0.78f, -1.5f), new Vector3(0.25f, 0.76f, -1.3f), new Vector3(0.55f, 0.72f, 0), k =>
            {
                lamp.intensity = k * 3.5f;
                lamp.transform.localPosition = new Vector3(0.6f, 1.3f, Mathf.Lerp(16f, 7f, k));
                if (k > 0.45f) { _b.Want = St(Top, 0f, 84f, new Vector3(-0.2f, 0.5f, 0.2f), new Vector3(0.3f, 0.6f, 0.2f)); _b.M.Looks.Feel(Feeling.Shocked); }
                if (Random.value < Time.deltaTime * 9f) Bump(0.15f + k * 0.4f);
            });
            Sfx.Note(Sfx.Growl, G.Player.HeadPosition, 0.9f, 2.1f);
            Sfx.Note(Sfx.Growl, G.Player.HeadPosition, 0.7f, 2.65f);
            // Out of the dark, three wagons long.
            var cars = new List<Transform>();
            for (int i = 0; i < 3; i++) cars.Add(Put("TrainCar", new Vector3(0.6f, 0.12f, 30f + i * 16.4f), 180f));
            bool hit = false;
            float clack = 0f;
            Play(Sfx.Rumble, Low);
            yield return Shot(2.0f, new Vector3(-3.0f, 0.86f, -1.7f), new Vector3(-3.1f, 0.86f, -1.8f), new Vector3(0.2f, 0.9f, 0.4f), k =>
            {
                float z = Mathf.Lerp(24f, -58f, k);
                for (int i = 0; i < 3; i++) cars[i].localPosition = new Vector3(0.6f, 0.12f, z + i * 16.4f);
                lamp.transform.localPosition = new Vector3(0.6f, 1.3f, z - 9f);
                clack -= Time.deltaTime;
                if (clack <= 0f) { clack = 0.13f; Play(Sfx.Thud, Low, 0.6f); Bump(hit ? 0.5f : 0.25f); if (hit) Gore.Dust(W(new Vector3(-0.6f, 0.1f, Random.Range(-1f, 1f))), new Vector3(-1f, 0.6f, -1f), 5); }
                if (hit || z - 8.35f > 0.2f) return;
                hit = true;
                _b.M.gameObject.SetActive(false);
                Play(Sfx.Slam, Low);
                Play(Sfx.Splat, Low);
                Bump(1f);
                Vector3 at = W(new Vector3(0.5f, 0.6f, -0.3f));
                for (int i = 0; i < 4; i++) Bleed(at, new Vector3(-0.9f, 0.7f, -0.4f - i * 0.3f), 50, 2);
                Piece(Props.Piece.Arm, at, Random.rotation, new Vector3(-2.6f, 2.8f, -1.6f), new Vector3(8f, 2f, 9f));
                Piece(Props.Piece.Head, at + Vector3.left * 0.5f, Random.rotation, new Vector3(-1.9f, 3.6f, -0.6f), new Vector3(3f, 9f, 6f));
            });
            yield return Ending("Train", 2.6f, Gesture.Wave);
        }

        // ---------------------------------------------------------------- 8: a rocket

        IEnumerator RocketRide()
        {
            Stage(new Color(0.05f, 0.05f, 0.14f), "Concrete", new Color(1f, 0.8f, 0.55f), new Color(0.5f, 0.6f, 1f), 0.95f);
            for (int i = 0; i < 40; i++) Lump_(PrimitiveType.Sphere, Quaternion.Euler(-Random.Range(4f, 60f), Random.Range(0f, 360f), 0) * new Vector3(0, 0, 21f), Vector3.one * Random.Range(0.05f, 0.13f), "White");
            var rocket = new GameObject("Ride").transform;
            rocket.SetParent(_set, false);
            rocket.localPosition = new Vector3(0.6f, 0, 0.32f);
            var hull = Put("MoonRocket", Vector3.zero, 0f, 0.17f);
            hull.SetParent(rocket, false);
            yield return Opening(1.2f);
            // Tied to it, with a rope round and round.
            for (int i = 0; i < 3; i++) { var rope = Lump_(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.44f, 0.018f, 0.62f), "Rope"); rope.SetParent(rocket, false); rope.localPosition = new Vector3(0, 0.50f + i * 0.09f, -0.16f); }
            _b.Do = Gesture.None;
            _b.Feet = new Vector3(0.6f, 0.18f, -0.02f);
            _b.Yaw = 180f;
            _b.Rate = 12f;
            _b.At.SetParent(rocket, true);
            _a.Feet = new Vector3(-0.3f, 0, -0.1f);
            _a.Do = Gesture.None;
            _a.Rate = 8f;
            _a.Want = St(new Vector3(0, 0.56f, 0.08f), -18f, 0f, Rest_L, new Vector3(0.05f, 0.16f, 0.5f), true);
            float fizz = 0f;
            System.Action struggle = () => _b.Want = St(new Vector3(Mathf.Sin(Time.time * 17f) * 0.02f, 0.71f, 0), Mathf.Sin(Time.time * 9f) * 12f, Mathf.Sin(Time.time * 13f) * 30f, new Vector3(-0.32f, 0.3f + Mathf.Sin(Time.time * 21f) * 0.14f, 0.1f), new Vector3(0.32f, 0.3f - Mathf.Sin(Time.time * 19f) * 0.14f, 0.1f));
            Play(Sfx.Torch, Low);
            yield return Shot(1.3f, new Vector3(-0.15f, 0.6f, -1.9f), new Vector3(0.05f, 0.6f, -1.6f), new Vector3(0.25f, 0.55f, 0), k =>
            {
                struggle();
                fizz -= Time.deltaTime;
                if (fizz > 0f) return;
                fizz = 0.03f;
                Gore.Flame(W(new Vector3(0.6f, 0.08f, 0.1f)), Random.insideUnitSphere * 0.5f + Vector3.up * 0.4f, 0.16f, 0.05f);
            });
            _a.Want = null;
            _a.Do = Gesture.Scared;
            _a.Feet = new Vector3(-1.3f, 0, 0.1f);
            Play(Sfx.Launch, Low);
            Play(Sfx.Whoosh2, Low);
            System.Action<float> burn = power =>
            {
                Vector3 tail = rocket.position + Vector3.up * 0.06f;
                for (int i = 0; i < 5; i++) Gore.Flame(tail + Random.insideUnitSphere * 0.12f, Vector3.down * Random.Range(1.5f, 4f) * power + Random.insideUnitSphere * 0.6f, 0.4f, Random.Range(0.12f, 0.28f));
            };
            yield return Shot(1.1f, new Vector3(-0.2f, 0.75f, -3.3f), new Vector3(-0.2f, 0.95f, -3.3f), new Vector3(0.4f, 0.8f, 0), new Vector3(0.4f, 1.7f, 0), k =>
            {
                struggle();
                burn(1f);
                rocket.localPosition = new Vector3(0.6f + Random.Range(-0.012f, 0.012f), k * k * 5.5f, 0.32f);
                if (Random.value < Time.deltaTime * 20f) { Gore.Dust(W(new Vector3(0.6f, 0.05f, 0.3f)), new Vector3(Random.Range(-1f, 1f), 0.25f, Random.Range(-1f, 1f)), 8); Bump(0.7f - k * 0.4f); }
            });
            // Up there it's quite pretty.
            _b.M.Looks.Feel(Feeling.Shocked);
            Lamp(new Vector3(0, 13.3f, -2f), new Color(1f, 0.9f, 0.75f), 7f, 2f);
            yield return Shot(1.4f, new Vector3(0.35f, 13.0f, -1.9f), new Vector3(0.1f, 13.0f, -2.3f), new Vector3(0.6f, 12.95f, 0.2f), k =>
            {
                struggle();
                burn(1.3f);
                rocket.localPosition = new Vector3(0.6f, 12.2f + Mathf.Sin(k * 9f) * 0.07f, 0.32f);
                rocket.localRotation = Quaternion.Euler(Mathf.Sin(k * 7f) * 5f, 0, Mathf.Sin(k * 5f) * 7f);
                for (int i = 0; i < 2; i++) Gore.Flake(W(new Vector3(Random.Range(-2.5f, 3.5f), 15.5f, Random.Range(-1f, 3f))), Vector3.down * 9f, 0.5f);
            });
            // From the ground: a dot, and then the biggest firework ever.
            rocket.gameObject.SetActive(false);
            _b.M.gameObject.SetActive(false);
            _a.Do = Gesture.None;
            _a.Rate = 8f;
            _a.Want = St(new Vector3(0, 0.69f, -0.05f), 34f, 0f, Rest_L, Rest_R);
            _a.Yaw = 25f;
            Vector3 bang = new Vector3(0.2f, 3.1f, 6.5f);
            int stage = 0;
            yield return Shot(1.0f, new Vector3(-1.55f, 0.72f, -1.9f), new Vector3(-1.5f, 0.74f, -1.7f), new Vector3(-0.4f, 1.3f, 2.5f), k =>
            {
                if (stage > 2 || k < stage * 0.24f) return;
                stage++;
                Gore.Boom(W(bang), 1.6f);
                for (int i = 0; i < 26; i++) { Vector3 d = Random.onUnitSphere; Gore.Flame(W(bang), d * 5f, 1.1f, 0.18f); Gore.Spore(W(bang), d * 6f, 1.6f); }
                Confetti.Throw(W(bang + Vector3.down));
                Bump(0.8f);
            });
            Piece(Props.Piece.Hand, W(new Vector3(-0.9f, 3.0f, 0.25f)), Random.rotation, new Vector3(0, -1f, -0.1f), new Vector3(8f, 3f, 2f));
            Piece(Props.Piece.Head, W(new Vector3(-0.4f, 4.4f, 0.5f)), Random.rotation, new Vector3(0, -1f, -0.1f), new Vector3(4f, 3f, 5f));
            yield return Ending("Rocket Ride", 2f, Gesture.Cheer);
        }

        // ---------------------------------------------------------------- 9: a woodchipper

        IEnumerator Woodchipper()
        {
            Stage(new Color(0.36f, 0.46f, 0.36f), "Grass", new Color(1f, 0.95f, 0.8f), new Color(0.7f, 1f, 0.7f), 0.95f);
            Around("Tree", 9, 7.5f, 1f);
            // Its mouth is on the left (-X), the spout on the right.
            var chip = Put("Chipper", new Vector3(1.75f, 0, 0.35f), 90f, 0.62f);
            var top = Make.Find(chip, "Iron_RollTop");
            var low = Make.Find(chip, "Iron_RollLow");
            Vector3 mouth = new Vector3(1.18f, 0.88f, 0.35f), spout = new Vector3(2.6f, 1.70f, 0.35f);
            _a.Feet = new Vector3(-0.95f, 0, 0.2f);
            _b.Feet = new Vector3(0.05f, 0, 0.3f);
            yield return Opening(1.2f);
            var hum = Sfx.Looped(chip.gameObject, Sfx.JetLoop, 0.0f, true);
            hum.pitch = 0.55f;
            float jam = 0f;
            System.Action spin = () =>
            {
                float v = Time.deltaTime * (jam > 0f ? 260f : 620f);
                if (top != null) top.localRotation *= Quaternion.Euler(v, 0, 0);
                if (low != null) low.localRotation *= Quaternion.Euler(-v, 0, 0);
                chip.localPosition = new Vector3(1.75f, Mathf.Abs(Mathf.Sin(Time.time * 60f)) * (jam > 0f ? 0.022f : 0.008f), 0.35f);
                hum.volume = Mathf.MoveTowards(hum.volume, 0.5f, Time.deltaTime);
                hum.pitch = Mathf.Lerp(hum.pitch, jam > 0f ? 0.42f + Mathf.Sin(Time.time * 30f) * 0.05f : 0.62f, Time.deltaTime * 6f);
                jam -= Time.deltaTime;
            };
            Play(Sfx.Cock, Low);
            _b.Do = Gesture.None;
            _b.Yaw = 90f;
            _b.Rate = 9f;
            _b.Want = St(Top, 4f, 0f, new Vector3(-0.3f, 0.6f, 0.1f), new Vector3(0.3f, 0.6f, 0.1f));
            _b.M.Looks.Feel(Feeling.Shocked);
            yield return Shot(0.9f, new Vector3(-0.5f, 0.82f, -1.0f), new Vector3(-0.3f, 0.82f, -0.75f), new Vector3(1.1f, 0.8f, 0.4f), k => spin());
            // One good push.
            _a.Do = Gesture.None;
            _a.Rate = 26f;
            _a.Want = St(new Vector3(0, 0.68f, 0.12f), 0f, 0f, new Vector3(-0.12f, 0.6f, 0.52f), new Vector3(0.12f, 0.6f, 0.52f));
            _a.Feet = new Vector3(-0.42f, 0, 0.3f);
            Play(Sfx.Thud, Low);
            Bump(0.6f);
            _b.Drop();
            Vector3 from = _b.Feet;
            Quaternion was = _b.At.localRotation, flat = Quaternion.LookRotation(Vector3.down, Vector3.right); // head first, on its belly
            yield return Shot(0.5f, new Vector3(0.1f, 0.85f, -2.3f), new Vector3(0.3f, 0.85f, -2.2f), new Vector3(0.7f, 0.8f, 0.3f), k =>
            {
                spin();
                _b.Feet = Arc(from, mouth + new Vector3(-0.12f, 0.02f, 0), 0.12f, k);
                _b.At.localRotation = Quaternion.Slerp(was, flat, k);
                _b.Loose = 2f;
            });
            float next = 0f;
            bool headless = false;
            System.Action<float> eat = k =>
            {
                jam = 0.1f;
                spin();
                _b.Feet = mouth + new Vector3(-0.12f + k * 0.75f, 0.02f + Mathf.Sin(Time.time * 50f) * 0.015f, Mathf.Sin(Time.time * 37f) * 0.015f);
                _b.At.localRotation = flat * Quaternion.Euler(0, Mathf.Sin(Time.time * 41f) * 7f, 0);
                _b.Loose = 2.5f;
                next -= Time.deltaTime;
                if (next > 0f) return;
                next = 0.075f;
                Play(Sfx.Munch, Low, 0.6f);
                Bump(0.45f);
                Gore.Burst(W(mouth + new Vector3(0.05f, 0.05f, 0)), new Vector3(-0.8f, 0.7f, Random.Range(-0.7f, 0.2f)), 9);
                Vector3 o = W(spout);
                Gore.Burst(o, new Vector3(1f, -0.15f, Random.Range(-0.25f, 0.25f)), 22);
                Lump.Throw(o, new Vector3(2.4f, 0.2f, 0), 1, Save.Gore ? Inside.Flesh : Inside.Stuffing, null, 0.55f);
                if (!headless && k > 0.25f) { headless = true; _b.M.LosePart(BodyPart.Head, 99f, true); Play(Sfx.Rip, Low); }
            };
            yield return Shot(1.0f, new Vector3(0.15f, 1.0f, -1.25f), new Vector3(0.3f, 0.98f, -1.1f), new Vector3(0.95f, 0.86f, 0.35f), k => eat(k * 0.5f));
            yield return Shot(1.1f, new Vector3(3.2f, 1.25f, -2.4f), new Vector3(3.3f, 1.2f, -2.5f), new Vector3(2.7f, 1.15f, 0.35f), k => eat(0.5f + k * 0.5f));
            _b.M.gameObject.SetActive(false);
            Play(Sfx.Chirp, Low);
            Piece(Props.Piece.Hand, W(spout), Random.rotation, new Vector3(1.6f, 0.4f, -0.2f), new Vector3(6f, 3f, 5f));
            yield return Ending("Woodchipper", 2.1f, Gesture.Clap, k => spin());
        }

        // ---------------------------------------------------------------- 10: a meteor

        IEnumerator MeteorFalls()
        {
            Stage(new Color(0.24f, 0.09f, 0.10f), "Basalt", new Color(1f, 0.6f, 0.35f), new Color(1f, 0.35f, 0.15f), 0.8f);
            Around("Basalt", 8, 6.5f, 1.3f);
            yield return Opening(1.2f);
            _a.Do = Gesture.None;
            _a.Rate = 7f;
            _a.Want = St(new Vector3(0, 0.70f, -0.03f), 22f, 0f, Rest_L, new Vector3(0.12f, 1.12f, 0.3f));
            var glow = Lamp(new Vector3(3f, 5f, 3f), new Color(1f, 0.5f, 0.15f), 16f, 0f);
            Play(Sfx.Rumble, Low);
            yield return Shot(1.0f, new Vector3(-0.15f, 0.7f, -1.45f), new Vector3(-0.3f, 0.7f, -1.3f), new Vector3(-0.75f, 0.78f, 0), k => glow.intensity = k * 1.2f);
            // Behind them it gets very bright.
            var rock = new GameObject("Meteor").transform;
            rock.SetParent(_set, false);
            for (int i = 0; i < 3; i++) { var r = Put("Boulder", Vector3.zero, i * 120f, 1.1f); r.SetParent(rock, false); r.localPosition = new Vector3(0, -0.3f, 0); r.localRotation = Quaternion.Euler(i * 70f, i * 120f, 30f); }
            Lump_(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.55f, "Lava").SetParent(rock, false);
            Vector3 far = new Vector3(6.5f, 6.4f, 13f), hit = new Vector3(0.6f, 0.3f, 0);
            _b.Do = Gesture.None;
            _b.Rate = 7f;
            _b.Want = St(Top, 8f, 60f, new Vector3(-0.3f, 0.2f, 0.1f), new Vector3(0.32f, 0.5f, 0.15f));
            System.Action<float, float> come = (k, size) =>
            {
                rock.localPosition = Vector3.Lerp(far, hit, k);
                rock.localScale = Vector3.one * size;
                rock.localRotation = Quaternion.Euler(Time.time * 220f, Time.time * 130f, 0);
                Vector3 back = (far - hit).normalized;
                for (int i = 0; i < 6; i++) Gore.Flame(rock.position + Random.insideUnitSphere * 0.7f * size, back * 3f + Random.insideUnitSphere, 0.5f, Random.Range(0.25f, 0.6f) * size);
                glow.transform.localPosition = rock.localPosition + new Vector3(-0.4f, 0.4f, -1.2f);
                glow.intensity = 1.2f + k * 5f;
            };
            yield return Shot(1.5f, new Vector3(-0.35f, 0.72f, -2.6f), new Vector3(-0.2f, 0.72f, -2.3f), new Vector3(0.75f, 0.95f, 1f), k =>
            {
                come(k * 0.8f, 1f);
                if (k > 0.55f) { _b.Want = St(new Vector3(0, 0.60f, 0), 25f, 60f, new Vector3(-0.12f, 0.86f, 0.12f), new Vector3(0.14f, 0.88f, 0.12f)); _b.M.Looks.Feel(Feeling.Shocked); }
                if (Random.value < Time.deltaTime * 12f) Bump(k * 0.6f);
            });
            Play(Sfx.Whoosh2, Low);
            yield return Shot(0.35f, new Vector3(-1.5f, 0.8f, -3.0f), new Vector3(-1.5f, 0.8f, -3.0f), new Vector3(0.4f, 0.8f, 0), k => come(0.8f + 0.2f * k, 1f));
            // White, and then not much.
            _b.M.gameObject.SetActive(false);
            Gore.Boom(W(hit), 2.6f);
            Play(Sfx.Boom, Low);
            Play(Sfx.RockBreak, Low);
            Bump(1f);
            rock.localPosition = new Vector3(0.95f, 0.05f, 0.6f);
            glow.intensity = 6f;
            for (int i = 0; i < 40; i++) Gore.Flame(W(hit), Quaternion.Euler(0, Random.Range(0f, 360f), 0) * new Vector3(5f, Random.Range(0.4f, 4f), 0), 1f, Random.Range(0.2f, 0.5f));
            for (int i = 0; i < 14; i++) Lump.Throw(W(hit + Vector3.up * 0.3f), new Vector3(Random.Range(-2.5f, 2f), 3f, Random.Range(-2.5f, 0.5f)), 1, Inside.Stone, null, 1f);
            var bones = Put("Skeleton", new Vector3(0.35f, 0, -0.35f), 205f, 0.46f);
            _a.Want = null;
            _a.Do = Gesture.Scared;
            _a.Feet = new Vector3(-1.5f, 0, -0.2f);
            yield return Shot(1.35f, new Vector3(-0.4f, 0.72f, -2.7f), new Vector3(-0.1f, 0.66f, -2.1f), new Vector3(0.4f, 0.55f, 0), k =>
            {
                glow.intensity = Mathf.Lerp(6f, 1.6f, k);
                if (Random.value < Time.deltaTime * 30f) Gore.Flame(rock.position + Random.insideUnitSphere * 0.6f, Vector3.up * 1.2f, 0.6f, 0.3f);
                // It stands there for a moment longer, and then it doesn't.
                float fall = Mathf.Clamp01((k - 0.62f) / 0.25f);
                bones.localRotation = Quaternion.Euler(0, 205f, 0) * Quaternion.Euler(fall * fall * 86f, 0, 0);
                if (fall >= 1f && _swirl > -1f) { _swirl = -2f; Play(Sfx.Pebble, Low); Play(Sfx.Knock, Low); }
            });
            yield return Ending("Meteor", 2f, Gesture.Cheer);
        }

        // ---------------------------------------------------------------- 11: the old classic

        IEnumerator SpinePull()
        {
            Stage(new Color(0.05f, 0.05f, 0.08f), "Slate", new Color(0.75f, 0.8f, 1f), new Color(1f, 0.12f, 0.1f), 0.75f);
            Around("CastleTower", 5, 13f, 0.5f);
            Around("Brazier", 6, 4.6f, 0.9f);
            System.Action rain = () => { for (int i = 0; i < 4; i++) Gore.Water(W(new Vector3(Random.Range(-3f, 3f), 3.2f, Random.Range(-2f, 3f))), new Vector3(0.6f, -7f, 0), 0.5f); };
            yield return Opening(1.2f, k => rain());
            // Behind them.
            _a.Do = Gesture.None;
            _a.Rate = 10f;
            _a.Feet = new Vector3(1.02f, 0, 0);
            _a.Yaw = -90f;
            _b.Do = Gesture.None;
            _b.Rate = 8f;
            _b.Want = St(new Vector3(0, 0.66f, 0.02f), -4f, 0f, Rest_L, Rest_R);
            _a.Want = St(new Vector3(0, 0.76f, 0), -6f, 0f, new Vector3(-0.2f, 0.72f, 0.2f), new Vector3(0.2f, 0.72f, 0.2f));
            yield return Shot(0.8f, new Vector3(-0.35f, 0.72f, -0.95f), new Vector3(-0.2f, 0.72f, -0.8f), new Vector3(0.75f, 0.72f, 0), k => rain());
            // In it goes.
            _a.Rate = 30f;
            _a.Want = St(new Vector3(0, 0.72f, 0.1f), -8f, 0f, new Vector3(-0.09f, 0.74f, 0.36f), new Vector3(0.03f, 0.42f, 0.36f), true);
            _b.Rate = 26f;
            _b.Want = St(new Vector3(0, 0.70f, 0.06f), 26f, 0f, new Vector3(-0.42f, 0.42f, 0.1f), new Vector3(0.42f, 0.42f, 0.1f));
            _b.M.Looks.Feel(Feeling.Pain);
            Play(Sfx.Splat, Low);
            Play(Sfx.Thud, Low);
            Bump(0.9f);
            Bleed(_b.Head + new Vector3(0.1f, -0.3f, 0), new Vector3(1f, 0.2f, -0.6f), 40, 1);
            yield return Shot(0.9f, new Vector3(0.4f, 0.62f, -1.3f), new Vector3(0.45f, 0.62f, -1.1f), new Vector3(0.65f, 0.58f, 0), k =>
            {
                rain();
                _b.M.Strain(BodyPart.Head, Vector3.up * (0.02f + k * 0.16f), k * 0.95f);
                if (Random.value < Time.deltaTime * 11f) { Bump(0.3f + k * 0.4f); Gore.Burst(_b.Head + Vector3.down * 0.15f, new Vector3(0, 0.5f, -1f), 8); }
            });
            // And out.
            Vector3 neck = _b.Head;
            _b.M.LosePart(BodyPart.Head, 99f);
            Play(Sfx.Rip, Low);
            Bump(1f);
            var head = Piece(Props.Piece.Head, neck, Quaternion.Euler(0, -90f, 0), Vector3.zero, Vector3.zero).transform;
            head.GetComponent<Rigidbody>().isKinematic = true;
            head.GetComponent<Collider>().enabled = false;
            var spine = Put("Spine", Vector3.zero);
            spine.SetParent(head, false);
            spine.localPosition = new Vector3(0, -0.155f, -0.01f);
            spine.localScale = Vector3.one * (Save.Gore ? 1f : 0.001f);
            Vector3 a0 = head.localPosition;
            _a.Rate = 9f;
            _a.Want = St(new Vector3(0, 0.78f, 0), 24f, 0f, new Vector3(-0.3f, 0.3f, 0.12f), new Vector3(0.05f, 1.22f, 0.32f), true);
            float drops = 0f;
            yield return Shot(1.2f, new Vector3(0.1f, 0.78f, -1.75f), new Vector3(0.15f, 0.95f, -1.7f), new Vector3(0.7f, 0.75f, 0), new Vector3(0.75f, 1.0f, 0), k =>
            {
                rain();
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 1.35f));
                head.localPosition = Vector3.Lerp(a0, new Vector3(0.70f, 1.40f, 0), s);
                head.localRotation = Quaternion.Euler(-14f * s, -90f, Mathf.Sin(k * 14f) * 6f * (1f - k));
                spine.localRotation = Quaternion.Euler(Mathf.Sin(k * 17f) * 9f, 0, Mathf.Cos(k * 13f) * 7f);
                drops -= Time.deltaTime;
                if (drops <= 0f) { drops = 0.06f; Gore.Burst(neck + Vector3.down * 0.1f, new Vector3(Random.Range(-0.4f, 0.4f), 1f, -0.3f), 10); }
                _b.Want = St(new Vector3(0, 0.68f, 0.02f), 0f, 0f, new Vector3(-0.3f, 0.12f, 0.08f), new Vector3(0.3f, 0.12f, 0.08f), false, Mathf.Sin(k * 9f) * 5f);
            });
            // The rest of it needs a moment to notice.
            _b.Drop();
            Vector3 stood = _b.Feet;
            Quaternion q0 = _b.At.localRotation;
            yield return Shot(0.9f, new Vector3(-0.6f, 0.62f, -1.6f), new Vector3(-0.55f, 0.5f, -1.5f), new Vector3(0.45f, 0.45f, 0), k =>
            {
                rain();
                float f = Mathf.Clamp01(k * 1.3f);
                f *= f;
                _b.Feet = Vector3.Lerp(stood, new Vector3(-0.12f, 0.15f, 0), f);
                _b.At.localRotation = Quaternion.Slerp(q0, Quaternion.LookRotation(Vector3.down, Vector3.left), f);
                _b.Loose = 1f - f;
                head.position = _a.M.RightHand.position + Vector3.up * 0.18f;
            });
            Play(Sfx.Thud, Low);
            Bump(0.5f);
            // Up high, with lightning.
            _a.Yaw = 180f + 10f;
            _a.Rate = 12f;
            _a.Want = St(new Vector3(0, 0.76f, 0), 16f, 0f, new Vector3(-0.34f, 0.22f, 0.1f), new Vector3(0.24f, 1.08f, 0.22f), true);
            var bolt = Lamp(new Vector3(0.4f, 3f, -1f), new Color(0.8f, 0.88f, 1f), 12f, 0f);
            Vector3 eye = new Vector3(0.45f, 0.84f, -2.1f);
            Words("SPINE PULL", new Vector3(0.6f, 1.55f, 1.1f), eye, 0.36f, BloodRed);
            Play(Sfx.Boom, Low);
            yield return Shot(3f, eye, new Vector3(0.6f, 0.86f, -1.7f), new Vector3(0.9f, 0.88f, 0), k =>
            {
                rain();
                bolt.intensity = k < 0.03f || k > 0.08f && k < 0.12f || k > 0.5f && k < 0.54f ? 7f : Mathf.MoveTowards(bolt.intensity, 0f, Time.deltaTime * 14f);
                head.position = _a.M.RightHand.position + Vector3.up * 0.18f;
                head.localRotation = Quaternion.Euler(0, 185f + Mathf.Sin(k * 6f) * 14f, 0);
                spine.localRotation = Quaternion.Euler(Mathf.Sin(k * 11f) * 7f, 0, Mathf.Cos(k * 9f) * 5f);
            });
        }

        // ---------------------------------------------------------------- 12: a black hole

        IEnumerator BlackHole()
        {
            Stage(new Color(0.07f, 0.02f, 0.14f), "Obsidian", new Color(0.75f, 0.55f, 1f), new Color(0.35f, 0.3f, 1f), 0.85f);
            var bits = new List<Transform>();
            foreach (var m in new[] { "Crate", "Barrel", "Cone", "Boulder", "Crate", "Bench", "Cone", "Barrel", "Tree" })
            {
                float a = bits.Count * 40f + 20f;
                bits.Add(Put(m, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 3.4f + bits.Count % 3), a * 2f, m == "Tree" ? 0.6f : 0.8f));
            }
            yield return Opening(1.2f);
            // It holds something very small.
            _a.Do = Gesture.None;
            _a.Rate = 8f;
            _a.Want = St(new Vector3(0, 0.71f, 0), -8f, 0f, new Vector3(-0.13f, 0.66f, 0.34f), new Vector3(0.13f, 0.66f, 0.34f));
            var hole = Lump_(PrimitiveType.Sphere, new Vector3(-0.5f, 0.74f, 0), Vector3.one * 0.05f, "Darkness");
            var rim = Lump_(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.16f, "Shock");
            rim.SetParent(hole, false);
            var ring = Lump_(PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.5f, 0.012f, 2.5f), "NeonPurple");
            ring.SetParent(hole, false);
            var ring2 = Lump_(PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.8f, 0.016f, 1.8f), "MuzzleHot");
            ring2.SetParent(hole, false);
            foreach (var r in new[] { ring, ring2 }) r.localRotation = Quaternion.Euler(16f, 0, 12f);
            var glow = Lamp(new Vector3(-0.5f, 0.8f, -0.4f), new Color(0.7f, 0.4f, 1f), 5f, 1f);
            var hum = Sfx.Looped(hole.gameObject, Sfx.JetLoop, 0.2f, true);
            hum.pitch = 0.3f;
            System.Action<Vector3, float> be = (at, size) =>
            {
                hole.localPosition = at;
                hole.localScale = Vector3.one * size;
                glow.transform.localPosition = at + new Vector3(0, 0, -size);
                glow.range = 4f + size * 6f;
                hum.pitch = 0.3f + size * 0.35f;
                // Light falls in, round and round.
                for (int i = 0; i < 2; i++)
                {
                    Vector3 d = Quaternion.Euler(16f, Random.Range(0f, 360f), 12f) * Vector3.forward, r = d * (size * 1.5f + 0.3f);
                    Gore.Spore(W(at + r), (Vector3.Cross(Vector3.up, d) * 1.6f - d * 1.4f) * (0.5f + size), 0.6f);
                }
            };
            yield return Shot(1.1f, new Vector3(-0.25f, 0.74f, -1.25f), new Vector3(-0.35f, 0.74f, -1.0f), new Vector3(-0.55f, 0.72f, 0), k => be(new Vector3(-0.5f, 0.74f, 0), 0.04f + k * 0.11f));
            // It lets go of it. The loser holds on to the floor.
            _a.Want = St(new Vector3(0, 0.70f, -0.1f), 6f, 0f, Rest_L, Rest_R);
            _a.Feet = new Vector3(-1.5f, 0, -0.1f);
            _b.Do = Gesture.None;
            _b.Rate = 14f;
            Vector3 home = new Vector3(0.1f, 1.25f, 1.7f);
            Play(Sfx.Rumble, Low);
            System.Action<float, float> suck = (from, to) =>
            {
                foreach (var b in bits)
                {
                    if (!b.gameObject.activeSelf) continue;
                    Vector3 d = hole.localPosition - b.localPosition;
                    float pull = Mathf.Lerp(from, to, 0.5f) * 4.2f / Mathf.Max(0.6f, d.magnitude) + 0.1f;
                    b.localPosition += d.normalized * Mathf.Min(d.magnitude, pull * Time.deltaTime * 3f);
                    b.localRotation *= Quaternion.Euler(170f * Time.deltaTime, 90f * Time.deltaTime, 0);
                    if (d.magnitude < 1.2f) b.localScale = Vector3.MoveTowards(b.localScale, Vector3.zero, Time.deltaTime * 2.6f);
                    if (d.magnitude < 0.25f || b.localScale.x < 0.03f) { b.gameObject.SetActive(false); Play(Sfx.Swish, Low, 0.6f); Bump(0.3f); }
                }
            };
            yield return Shot(1.5f, new Vector3(-0.1f, 0.8f, -2.7f), new Vector3(0.0f, 0.85f, -2.4f), new Vector3(0.3f, 0.8f, 0.6f), k =>
            {
                be(Vector3.Lerp(new Vector3(-0.5f, 0.74f, 0), home, Mathf.Min(1f, k * 2f)), 0.15f + k * 0.55f);
                suck(0f, k);
                float shiver = Mathf.Sin(Time.time * 45f) * 0.012f * k;
                _b.Want = St(new Vector3(shiver, 0.66f + k * 0.08f, -0.05f - 0.1f * k), 20f + k * 20f, 20f, new Vector3(-0.24f, 0.05f, 0.3f), new Vector3(0.24f, 0.05f, 0.3f), true);
                _b.M.Looks.Feel(Feeling.Shocked);
                if (Random.value < Time.deltaTime * 10f) Bump(0.2f + k * 0.3f);
            });
            // First the arms get longer. Then everything does.
            _b.Drop();
            Vector3 b0 = _b.Feet;
            Quaternion bq = _b.At.localRotation;
            bool arm = false, other = false;
            Play(Sfx.Whoosh2, Low);
            yield return Shot(1.9f, new Vector3(1.35f, 0.95f, -1.1f), new Vector3(1.15f, 1.0f, -0.9f), new Vector3(0.35f, 0.95f, 0.8f), new Vector3(0.15f, 1.15f, 1.5f), k =>
            {
                be(home, 0.7f + k * 0.35f);
                suck(k, 1f);
                Vector3 d = home - b0;
                float go = k * k;
                _b.Feet = b0 + d * go;
                _b.At.localRotation = Quaternion.Slerp(bq, Quaternion.FromToRotation(Vector3.down, d.normalized) * bq, Mathf.Min(1f, k * 2.5f));
                // Spaghetti: long towards it, thin across.
                float near = Mathf.Clamp01((k - 0.3f) / 0.7f);
                _b.M.transform.localScale = Vector3.one;
                _b.At.localScale = Vector3.one;
                _b.M.Body.localScale = new Vector3(1f - near * 0.78f, 1f + near * 1.5f, 1f - near * 0.78f);
                _b.Loose = 2.5f;
                if (!arm && k > 0.35f) { arm = true; _b.M.LosePart(BodyPart.LeftArm, 99f); Inhale(Props.Piece.Arm, _b.Head, home); }
                if (!other && k > 0.55f) { other = true; _b.M.LosePart(BodyPart.RightArm, 99f); Inhale(Props.Piece.Arm, _b.Head, home); }
                if (Save.Gore && Random.value < Time.deltaTime * 14f) Gore.Burst(_b.Head, W(home) - _b.Head, 10);
                if (Random.value < Time.deltaTime * 10f) Bump(0.5f);
            });
            _b.M.gameObject.SetActive(false);
            Play(Sfx.Munch, Low);
            // It shuts, with the tiniest pop you've ever heard.
            bool pop = false;
            yield return Shot(0.8f, new Vector3(-0.4f, 0.85f, -2.2f), new Vector3(-0.35f, 0.85f, -2.1f), new Vector3(0f, 0.95f, 0.9f), k =>
            {
                float s = 1.05f * (1f - Mathf.Clamp01(k / 0.55f));
                if (s > 0.01f) { be(home, s); return; }
                if (pop) return;
                pop = true;
                hole.gameObject.SetActive(false);
                glow.intensity = 0f;
                Play(Sfx.Squeak, Low, 0.8f);
                var nana = Put("Banana", home, 40f).gameObject; // it didn't want that
                Lump.Toss(nana, new Vector3(-0.4f, 0.6f, -1.2f), Inside.Stone);
            });
            yield return Ending("Black Hole", 1.7f, Gesture.Think);
        }

        readonly List<Coroutine> _pulls = new List<Coroutine>();
        /// <summary>A piece that goes the same way as the rest.</summary>
        void Inhale(Props.Piece p, Vector3 at, Vector3 home)
        {
            var go = Piece(p, at, Random.rotation, Vector3.zero, Vector3.zero);
            go.GetComponent<Rigidbody>().isKinematic = true;
            _pulls.Add(StartCoroutine(Pulled(go.transform, home)));
        }

        IEnumerator Pulled(Transform t, Vector3 home)
        {
            Vector3 a = t.localPosition;
            for (float k = 0f; k < 1f && t != null; k += Time.deltaTime * 2f)
            {
                t.localPosition = Vector3.Lerp(a, home, k * k);
                t.localScale = Vector3.one * (1f - k * 0.9f);
                t.localRotation *= Quaternion.Euler(500f * Time.deltaTime, 0, 200f * Time.deltaTime);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }
    }
}
