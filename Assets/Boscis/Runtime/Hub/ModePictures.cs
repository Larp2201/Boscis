using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The little pictures on the lobby screen. Maps: photos taken in the game (Resources/Previews). Modes: a tiny scene built far
    /// up in the sky, photographed once, and taken down again. 
    /// </summary>
    public class ModePictures : MonoBehaviour
    {
        static ModePictures _i;
        static readonly Vector3 Place = new Vector3(80f, 620f, 0);
        readonly Dictionary<GameMode, RenderTexture> _done = new Dictionary<GameMode, RenderTexture>();
        readonly Queue<GameMode> _todo = new Queue<GameMode>();
        Camera _cam;
        Transform _set;
        Color _back;

        public static Texture OfMap(string id) => Resources.Load<Texture2D>("Previews/" + id);

        public static Texture Of(GameMode m)
        {
            if (_i == null)
            {
                var go = new GameObject("ModePictures");
                DontDestroyOnLoad(go);
                _i = go.AddComponent<ModePictures>();
            }
            RenderTexture t;
            if (_i._done.TryGetValue(m, out t)) return t;
            t = Make.Picture("Mode" + m, 384, 256);
            _i._done[m] = t;
            _i._todo.Enqueue(m);
            return t;
        }

        System.Collections.IEnumerator Start()
        {
            _cam = new GameObject("PictureCamera").AddComponent<Camera>();
            _cam.transform.SetParent(transform, false);
            _cam.stereoTargetEye = StereoTargetEyeMask.None;
            _cam.cullingMask = 1 << Layers.Actor;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.farClipPlane = 40f;
            _cam.nearClipPlane = 0.05f;
            _cam.fieldOfView = 34f;
            _cam.depth = -12;
            _cam.enabled = false;
            while (true)
            {
                while (_todo.Count == 0) yield return null;
                var m = _todo.Dequeue();
                _set = new GameObject("Set_" + m).transform;
                _set.position = Place;
                _back = new Color(0.16f, 0.22f, 0.36f);
                Vector3 eye = new Vector3(0, 1.0f, -3.1f), look = new Vector3(0, 0.5f, 0);
                Build(m, ref eye, ref look);
                Looks.Tame(_set.gameObject);
                Layers.SetRecursive(_set.gameObject, Layers.Actor);
                Looks.Lit(_set.gameObject, m == GameMode.Blackout ? 0.05f : 0.42f);
                _cam.backgroundColor = _back;
                _cam.transform.position = Place + eye;
                _cam.transform.LookAt(Place + look);
                _cam.targetTexture = _done[m];
                _cam.enabled = true;
                yield return null;
                yield return new WaitForEndOfFrame();
                _cam.enabled = false;
                _cam.targetTexture = null;
                Destroy(_set.gameObject);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- the scenes. The camera looks along +Z.

        void Ground(string mat) => Make.Shape(PrimitiveType.Cylinder, _set, "Ground", new Vector3(0, -0.06f, 0), new Vector3(3.4f, 0.06f, 3.4f), mat);

        MonkeyAvatar Monkey(Vector3 at, float yaw, Color fur)
        {
            var m = MonkeyAvatar.Create(_set, false, Layers.Actor);
            m.SetLook(fur);
            Looks.Stand(m, Place + at, Quaternion.Euler(0, yaw, 0));
            return m;
        }

        /// <summary>Hands up, screaming; or holding something out in front.</summary>
        void Arms(MonkeyAvatar m, Vector3 at, float yaw, Vector3 l, Vector3 r, bool fist)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 h = Place + at + Vector3.up * MonkeyAvatar.BodyLength;
            m.Pose(h, q, h + q * l, q * Quaternion.Euler(-40f, 0, 0), h + q * r, q * (fist ? Quaternion.Euler(20f, 0, 0) : Quaternion.Euler(-40f, 0, 0)), fist ? Curl.Fist : Curl.Open, fist ? Curl.Fist : Curl.Open);
        }

        void Armed(MonkeyAvatar m, Vector3 at, float yaw, WeaponId gun)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 h = Place + at + Vector3.up * MonkeyAvatar.BodyLength, r = h + q * new Vector3(0.12f, -0.17f, 0.42f), l = h + q * new Vector3(-0.25f, -0.4f, 0.2f);
            m.Pose(h, q, l, q * Quaternion.Euler(20f, 0, 0), r, Fist.HandFor(q, false), Curl.Fist, Curl.OnGun(0f));
            var g = ToolBelt.BuildTool(gun);
            if (g == null) return;
            g.transform.SetParent(_set, false);
            g.transform.SetPositionAndRotation(r + Fist.HandFor(q, false) * Fist.Palm, Weapons.Get(gun).Melee ? q * Quaternion.Euler(35f, 0, 0) : q);
        }

        static MonkeyAvatar Soldier(MonkeyAvatar m, string hat, int side, bool banner = false) { m.Issue(new MonkeyAvatar.Uniform { Hat = hat, Coat = "SamuraiArmour", Banner = banner, Dye = WarView.Sides[side] }); return m; }

        MonsterVisual Beast(MonsterKind k, Vector3 at, float yaw, float scale = 1f, float speed = 3f)
        {
            var v = MonsterVisual.Create(_set, k, 3);
            v.transform.localPosition = at;
            v.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            v.transform.localScale = Vector3.one * scale;
            Looks.Tame(v.gameObject);
            v.Animate(speed, true);
            return v;
        }

        Transform Model(string name, Vector3 at, float yaw, float high)
        {
            var g = Make.Model(name, _set);
            if (g == null) return null;
            var b = Make.RenderBounds(g.transform);
            float k = high / Mathf.Max(0.01f, b.size.y);
            g.transform.localScale *= k;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * g.transform.localRotation;
            b = Make.RenderBounds(g.transform);
            g.transform.position += Place + at - new Vector3(b.center.x, b.min.y, b.center.z);
            return g.transform;
        }

        static readonly Color Brown = new Color(0.62f, 0.34f, 0.17f), Blue = new Color(0.2f, 0.4f, 0.85f), Red = new Color(0.8f, 0.2f, 0.16f), Green = new Color(0.3f, 0.75f, 0.25f), Gold = new Color(0.9f, 0.7f, 0.2f);

        void Build(GameMode m, ref Vector3 eye, ref Vector3 look)
        {
            switch (m)
            {
                case GameMode.Backrooms:
                    _back = new Color(0.46f, 0.42f, 0.22f); Ground("Carpet");
                    foreach (int s in new[] { -1, 1 }) Make.Box(_set, "Wall", new Vector3(s * 1.7f, 1.3f, 1.2f), new Vector3(0.1f, 2.8f, 7f), "Wallpaper", 0f, false);
                    Make.Box(_set, "Back", new Vector3(0, 1.3f, 3.4f), new Vector3(3.6f, 2.8f, 0.1f), "Wallpaper", 0f, false);
                    for (int i = 0; i < 3; i++) Make.Box(_set, "Light", new Vector3(0, 2.5f, 0.2f + i * 1.3f), new Vector3(1.0f, 0.05f, 0.5f), "Light", 0f, false);
                    Model("WayDoor", new Vector3(0.1f, 0, 2.7f), 180f, 1f); Beast(MonsterKind.Statue, new Vector3(-1.0f, 0, 2.2f), 165f, 0.9f);
                    Monkey(new Vector3(0.25f, 0, 0.1f), 180f, Gold);
                    eye = new Vector3(0, 0.75f, -2.4f); look = new Vector3(0, 0.9f, 0.8f);
                    break;
                case GameMode.Cheated:
                    _back = new Color(0.10f, 0.01f, 0.01f); Ground("RedCarpet");
                    foreach (int s in new[] { -1, 1 }) Make.Box(_set, "Wall", new Vector3(s * 1.7f, 1.3f, 1.2f), new Vector3(0.1f, 2.8f, 7f), "RedWall", 0f, false);
                    for (int i = 0; i < 3; i++) Make.Box(_set, "Light", new Vector3(0, 2.45f, 0.2f + i * 1.7f), new Vector3(0.45f, 0.05f, 0.8f), "RedGlow", 0f, false);
                    Beast(MonsterKind.Bacteria, new Vector3(-0.75f, 0, 2.2f), 170f, 0.9f); Beast(MonsterKind.Brute, new Vector3(0.65f, 0, 2.0f), 190f, 0.9f); Beast(MonsterKind.Partygoer, new Vector3(0, 0, 3.4f), 180f, 1f);
                    Monkey(Vector3.zero, 180f, Gold);
                    eye = new Vector3(0, 0.75f, -2.5f); look = new Vector3(0, 0.85f, 0.6f);
                    break;
                case GameMode.PipeDreams:
                    _back = new Color(0.03f, 0.02f, 0.015f); Ground("PipePlate");
                    foreach (int s in new[] { -1, 1 }) Make.Box(_set, "Wall", new Vector3(s * 1.15f, 1.3f, 1.2f), new Vector3(0.1f, 2.8f, 7f), "PipeWall", 0f, false);
                    for (int i = 0; i < 4; i++) Make.Box(_set, "Pipe", new Vector3(i % 2 == 0 ? -1.02f : 1.02f, 0.5f + i * 0.4f, 1.2f), new Vector3(0.13f, 0.13f, 7f), i == 1 ? "PipeRed" : "PipeSteel", 0f, false);
                    Beast(MonsterKind.Bacteria, new Vector3(0.1f, 0, 3.1f), 180f, 0.85f);
                    Monkey(new Vector3(0, 0, 0.1f), 180f, Gold);
                    eye = new Vector3(0, 0.75f, -2.3f); look = new Vector3(0, 0.95f, 0.8f);
                    break;
                case GameMode.War:
                    _back = new Color(0.62f, 0.68f, 0.78f);
                    Ground("Snow");
                    Armed(Soldier(Monkey(Vector3.zero, 0, Brown), "Kabuto", 0), new Vector3(-0.62f, 0, -0.35f), 62f, WeaponId.Katana);
                    Armed(Soldier(Monkey(Vector3.zero, 0, Gold), "Jingasa", 1), new Vector3(0.78f, 0, -0.1f), -72f, WeaponId.Sword);
                    Armed(Soldier(Monkey(Vector3.zero, 0, Brown), "Jingasa", 0, true), new Vector3(-1.15f, 0, 1.05f), 150f, WeaponId.Sword);
                    Armed(Soldier(Monkey(Vector3.zero, 0, Gold), "Kabuto", 1, true), new Vector3(1.35f, 0, 1.15f), 205f, WeaponId.Katana);
                    eye = new Vector3(0.05f, 0.62f, -2.7f); look = new Vector3(0.05f, 0.56f, 0);
                    break;
                case GameMode.BotIsMonster:
                    _back = new Color(0.2f, 0.08f, 0.08f);
                    Ground("Tarmac");
                    Beast(MonsterKind.Brute, new Vector3(-0.5f, 0, 0.9f), 145f, 0.9f);
                    Arms(Monkey(Vector3.zero, 0, Brown), new Vector3(0.45f, 0, -0.55f), 160f, new Vector3(-0.35f, 0.2f, 0.1f), new Vector3(0.35f, 0.25f, 0.1f), false);
                    eye = new Vector3(0.3f, 0.75f, -3.1f); look = new Vector3(0, 0.8f, 0);
                    break;
                case GameMode.BeTheMonster:
                    _back = new Color(0.24f, 0.05f, 0.12f);
                    Ground("Tarmac");
                    Beast(MonsterKind.Crawler, new Vector3(0, 0, -0.1f), 195f, 1.15f);
                    foreach (int s in new[] { -1, 1 }) Monkey(new Vector3(s * 0.95f, 0, 0.95f), 180f + s * 20f, s < 0 ? Blue : Gold);
                    eye = new Vector3(0, 0.85f, -2.7f); look = new Vector3(0, 0.45f, 0);
                    break;
                case GameMode.Blackout:
                {
                    _back = new Color(0.006f, 0.006f, 0.01f);
                    foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, _set, "Eye", new Vector3(0.45f + s * 0.085f, 0.98f, 0.4f), Vector3.one * 0.075f, "FogEye");
                    foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, _set, "Eye", new Vector3(-0.8f + s * 0.05f, 0.4f, 0.8f), Vector3.one * 0.04f, "FogEye");
                    var fuse = Pickup.Model(Pickup.Fuse);
                    fuse.transform.SetParent(_set, false);
                    fuse.transform.localPosition = new Vector3(-0.3f, 0.4f, -0.8f);
                    fuse.transform.localRotation = Quaternion.Euler(0, 20f, 24f);
                    fuse.transform.localScale = Vector3.one * 2.4f;
                    break;
                }
                case GameMode.Infection:
                    _back = new Color(0.1f, 0.2f, 0.08f);
                    Ground("Grass");
                    Arms(Monkey(Vector3.zero, 0, Green), new Vector3(-0.5f, 0, 0), 78f, new Vector3(-0.12f, -0.05f, 0.5f), new Vector3(0.12f, -0.02f, 0.5f), false);
                    Arms(Monkey(Vector3.zero, 0, Brown), new Vector3(0.5f, 0, -0.05f), 170f, new Vector3(-0.32f, 0.2f, 0.12f), new Vector3(0.34f, 0.24f, 0.1f), false);
                    Monkey(new Vector3(-0.95f, 0, 0.9f), 130f, Green);
                    eye = new Vector3(0, 0.8f, -2.5f); look = new Vector3(0, 0.45f, 0);
                    break;
            }
        }
    }
}
