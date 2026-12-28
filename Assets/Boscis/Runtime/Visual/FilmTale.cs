using System.Collections;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The story's four short films: caught, Dial, and the two endings.</summary>
    public partial class Film
    {
        public static void Tell(string scene)
        {
            if (G == null || G.Player == null || G.Player.Avatar == null) return;
            float s = scene.StartsWith("arc") ? 6.4f : scene == "alone" ? 14f : scene == "gang" ? 11f : 8f;
            var f = Roll("Tale " + scene, s);
            if (scene.StartsWith("arc")) { f.StartCoroutine(f.Arc1(scene[3] - '0')); return; }
            f.StartCoroutine(scene == "alone" ? f.Alone1() : scene == "gang" ? f.Gang1() : scene == "dial" ? f.Dial1() : f.Caught1());
        }

        Star Extra(string hat, string face, string coat, Vector3 feet, float yaw, int seed)
        {
            var s = Hire(G.Player.Avatar, feet, yaw, seed);
            s.M.SetLook(Color.HSVToRGB(0.05f + seed * 0.013f % 0.06f, 0.5f, 0.45f + seed * 0.11f % 0.3f), hat, face, false, coat);
            _extras.Add(s);
            return s;
        }

        /// <summary>A new part of the story: a slow flight over the piece of the island where it happens, and its name in big letters.</summary>
        IEnumerator Arc1(int part)
        {
            Vector3 at, from, to;
            switch (part)
            {
                case 1: at = Spot1("bank3"); from = new Vector3(26f, 13f, -34f); to = new Vector3(12f, 8f, -30f); break;      // the bank on the rich island
                case 2: at = Spot1("motel"); from = new Vector3(-24f, 12f, -30f); to = new Vector3(-8f, 7f, -27f); break;   // the motel in the south
                case 3: at = Spot1("camp"); from = new Vector3(-21f, 11f, 9f); to = new Vector3(-15f, 6.5f, -1f); break;     // the house in the woods
                default: at = Spot1("village"); from = new Vector3(22f, 12f, 30f); to = new Vector3(8f, 7.5f, 26f); break;    // the village
            }
            from = Clear(at, from); to = Clear(at, to);
            _set.position = at;
            GetComponent<BoxCollider>().enabled = false;
            _air = G.Player.Camera.backgroundColor;
            // The name hangs in the air between you and the place, above its roof: never inside a building.
            Vector3 way = to; way.y = 0f;
            Vector3 stands = to - way.normalized * 13f + Vector3.up * 3.9f;
            var t = Put("TitleArc" + part, stands, 0f);
            t.localScale = Vector3.one * 3.6f;
            t.localRotation = Quaternion.LookRotation(way);
            Layers.SetRecursive(t.gameObject, Layers.World);
            Punch.On(t);
            Play(Sfx.Slam, to, 0.7f); Bump(0.4f);
            yield return Shot(6.4f, from, to, stands + Vector3.down * 4f, stands + Vector3.down * 3.2f, null);
        }
        /// <summary>As high as it takes to see the place over the hills in between.</summary>
        static Vector3 Clear(Vector3 at, Vector3 eye)
        {
            float up = 0f;
            for (int i = 0; i < 9; i++)
            {
                float k = i / 10f;
                Vector3 p = at + Vector3.Lerp(eye, Vector3.up * 2f, k);
                up = Mathf.Max(up, (IslandMap.High(p.x, p.z) + 1.2f - p.y) / (1f - k));
            }
            return eye + Vector3.up * Mathf.Min(up, 14f);
        }
        static Vector3 Spot1(string name) { Vector3 p; return IslandMap.Spots.TryGetValue(name, out p) ? p : Vector3.zero; }

        IEnumerator Caught1()
        {
            Stage(new Color(0.05f, 0.06f, 0.11f), "Concrete", new Color(1f, 0.85f, 0.6f), new Color(0.3f, 0.45f, 1f), 0.6f);
            Put("IsleBank", new Vector3(0, -0.36f, 9f), 180f);
            _a = Hire(G.Player.Avatar, new Vector3(0, 0, 2.4f), 180f, 1);
            var pals = new[] { Extra("CapRed", "Glasses", "Dungarees", new Vector3(-0.8f, 0, 0.6f), 180f, 3), Extra("HatBeanie", "", "Puffer", new Vector3(0.1f, 0, 0.1f), 180f, 4), Extra("HatFedora", "FaceMonocle", "SuitGrey", new Vector3(0.9f, 0, 0.7f), 180f, 5) };
            foreach (var p in pals) p.Speed = 3.6f;
            var gate = Put("MallShutter", new Vector3(0, 3.2f, 1.6f), 0f);
            Play(Sfx.Bell, Low, 0.8f);
            yield return Shot(2.6f, new Vector3(1.6f, 1f, -3.4f), new Vector3(1.2f, 0.9f, -2.6f), new Vector3(0, 0.7f, 1.6f), k => { foreach (var p in pals) p.Feet += Vector3.back * Time.deltaTime * 3.4f; gate.localPosition = new Vector3(0, Mathf.Lerp(3.2f, 0f, Mathf.Clamp01(k * 1.6f - 0.4f)), 1.6f); });
            Play(Sfx.Slam, Low); Bump(0.7f);
            _a.Do = Gesture.Scared;
            var cops = new[] { Extra("HatPolice", "", "HiVis", new Vector3(-1.5f, 0, 3.6f), 140f, 8), Extra("HatPolice", "Glasses", "SuitGrey", new Vector3(1.4f, 0, 3.7f), 220f, 9) };
            foreach (var c in cops) c.Do = Gesture.GunDown;
            Words("P B I", new Vector3(0, 1.7f, 3.8f), new Vector3(0, 0.8f, 0f), 0.34f, Yellowish);
            yield return Shot(4.8f, new Vector3(-0.5f, 0.85f, 0.2f), new Vector3(0.4f, 0.8f, 0.5f), new Vector3(0, 0.75f, 3f), k => { gate.gameObject.SetActive(false); });
        }

        IEnumerator Dial1()
        {
            Stage(new Color(0.09f, 0.06f, 0.09f), "Tarmac", new Color(1f, 0.5f, 0.25f), new Color(0.4f, 0.3f, 0.7f), 0.5f);
            Put("Motel", new Vector3(0, 0, 8f), 180f);
            _a = Hire(G.Player.Avatar, new Vector3(-0.6f, 0, 0.2f), 70f, 1);
            _b = Extra("HatFedora", "FaceMonocle", "SuitGrey", new Vector3(0.35f, 0, 0.6f), -110f, 5);
            _a.Do = Gesture.Beg;
            float next = 0f;
            yield return Shot(3.6f, new Vector3(-0.4f, 0.8f, -2.6f), new Vector3(0.2f, 0.75f, -1.9f), Low, k =>
            {
                if (k > 0.35f && !_b.Limp) { _b.Drop(); Play(Sfx.Slam, Low, 0.5f); }
                if (Time.time > next) { next = Time.time + 0.7f; Gore.Boom(W(new Vector3(Random.Range(-6f, 6f), Random.Range(0.6f, 2.4f), 5.5f)), 1.2f); Play(Sfx.Boom, Low, 0.35f); Bump(0.25f); }
            });
            _a.Do = Gesture.None;
            Words("DIAL", new Vector3(0.3f, 1.2f, 1.6f), new Vector3(0.2f, 0.8f, -2.6f), 0.3f, Color.white);
            yield return Shot(4f, new Vector3(1.2f, 0.6f, -1.6f), new Vector3(1.7f, 1.6f, -4.2f), new Vector3(0, 0.4f, 0.5f), null);
        }

        /// <summary>Everybody at the villa. One chair stays empty.</summary>
        IEnumerator Gang1()
        {
            Stage(new Color(1f, 0.66f, 0.42f), "Limestone", new Color(1f, 0.82f, 0.6f), new Color(1f, 0.5f, 0.4f), 0.75f);
            Put("Villa", new Vector3(0, -0.06f, 22f), 180f); Put("Palm", new Vector3(-5f, 0, 5f), 20f); Put("Palm", new Vector3(5.4f, 0, 6f), 140f);
            string[] hats = { "CapRed", "HatBeanie", "", "HatMiner", "HatCaptain" }, faces = { "Glasses", "", "", "FaceGoggles", "FaceMoustache" }, coats = { "Dungarees", "Puffer", "", "HiVis", "HawaiiRed" };
            for (int i = 0; i < 5; i++)
            {
                float x = -2.4f + i * 1.2f;
                Put("DeckChair", new Vector3(x, 0, 1.6f), 180f);
                if (i == 2) { Put("HatFedora", new Vector3(x, 0.55f, 1.5f), 160f); continue; }
                Extra(hats[i], faces[i], coats[i], new Vector3(x + 0.1f, 0, 0.9f), 180f, i + 3).Do = i == 0 ? Gesture.Eat : i == 1 ? Gesture.Laugh : i == 3 ? Gesture.Clap : Gesture.Wave;
            }
            _a = Hire(G.Player.Avatar, new Vector3(0.35f, 0, -0.5f), 200f, 1);
            _a.Do = Gesture.Cheer;
            Play(Sfx.Win, Low, 0.7f);
            yield return Shot(5.2f, new Vector3(-2.6f, 1f, -3.6f), new Vector3(1.4f, 1f, -3.8f), new Vector3(0, 0.6f, 1f), null);
            yield return Shot(5.4f, new Vector3(0.1f, 0.8f, -0.9f), new Vector3(0.3f, 2.6f, -7.5f), new Vector3(0, 0.6f, 1.6f), null);
        }

        /// <summary>You walk away from the old house. You open your arms, and behind you it goes up.</summary>
        IEnumerator Alone1()
        {
            Stage(new Color(0.34f, 0.40f, 0.44f), "Dirt", new Color(1f, 0.88f, 0.7f), new Color(1f, 0.55f, 0.3f), 0.68f);
            var house = Put("LogCabin", new Vector3(0, 0, 15f), 180f);
            for (int i = 0; i < 9; i++) Put(i % 3 == 0 ? "DeadTree" : "Tree", new Vector3((i % 2 == 0 ? -1 : 1) * (5.5f + i % 4 * 1.6f), 0, 6f + i * 1.7f), i * 50f);
            _a = Hire(G.Player.Avatar, new Vector3(0, 0, 6f), 180f, 1);
            _a.Speed = 1.1f;
            Vector3 eye = new Vector3(0.3f, 0.72f, -3.2f);
            TextMesh line = Words("Better to work for the government,", new Vector3(0, 1.55f, 0.6f), eye, 0.17f, Color.white);
            yield return Shot(3.6f, eye, eye + Vector3.back * 0.3f, new Vector3(0, 0.75f, 4f), k => _a.Feet += Vector3.back * Time.deltaTime * 0.8f);
            NoWords(); Words("or live out rich?", new Vector3(0, 1.55f, 0.6f), eye, 0.17f, Color.white);
            yield return Shot(2.4f, eye + Vector3.back * 0.3f, eye, new Vector3(0, 0.75f, 3f), k => _a.Feet += Vector3.back * Time.deltaTime * 0.8f);
            NoWords(); Words("Why not both?", new Vector3(0, 1.55f, 0.6f), eye, 0.21f, Yellowish);
            _a.Speed = 0f;
            // The arms go out slowly, all the way, chin up. Then the whole wood behind goes, one after the other.
            float next = 0f; int n = 0;
            Vector3 l0 = new Vector3(-0.22f, 0.22f, 0.1f), r0 = new Vector3(0.22f, 0.22f, 0.1f), l1 = new Vector3(-0.68f, 0.86f, 0.04f), r1 = new Vector3(0.68f, 0.86f, 0.04f);
            yield return Shot(7.4f, eye, eye + new Vector3(-0.3f, -0.1f, -1.3f), new Vector3(0, 0.8f, 2f), k =>
            {
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.2f));
                _a.Want = St(new Vector3(0, 0.74f, 0), Mathf.Lerp(0f, 16f, a), 0f, Vector3.Lerp(l0, l1, a), Vector3.Lerp(r0, r1, a));
                if (k < 0.2f || Time.time < next || n > 11) return;
                next = Time.time + (n < 2 ? 0.16f : 0.3f);
                Gore.Boom(W(new Vector3((n % 3 - 1) * (2.2f + n * 0.4f), 0.8f + n % 4 * 0.9f, 14f - n * 0.35f)), n < 3 ? 6f : 3.6f);
                Play(Sfx.Boom, Low, n < 2 ? 1f : 0.55f); Bump(n < 2 ? 0.9f : 0.35f);
                if (n == 1) { house.gameObject.SetActive(false); NoWords(); }
                n++;
            });
            if (line != null) NoWords();
        }
    }
}
