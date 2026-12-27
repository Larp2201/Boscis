using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The little pictures on the lobby screen. Maps: photos taken in the game (Resources/Previews). Modes: a tiny scene built far
    /// up in the sky, photographed once, and taken down again. A bishop with a sniper rifle for Chess Battle, and so on.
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

        MonkeyAvatar Monkey(Vector3 at, float yaw, Color fur, string hat = "")
        {
            var m = MonkeyAvatar.Create(_set, false, Layers.Actor);
            m.SetLook(fur, hat, "", false);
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
            var g = ToolBelt.BuildTool(ToolKind.Weapon, gun, null);
            if (g == null) return;
            g.transform.SetParent(_set, false);
            g.transform.SetPositionAndRotation(r + Fist.HandFor(q, false) * Fist.Palm, Weapons.Get(gun).Melee ? q * Quaternion.Euler(35f, 0, 0) : q);
        }

        static MonkeyAvatar Soldier(MonkeyAvatar m, string hat, int side, bool banner = false) { m.Issue(new MonkeyAvatar.Uniform { Hat = hat, Coat = "SamuraiArmour", Banner = banner, Dye = WarView.Sides[side] }); return m; }
        static MonkeyAvatar Dressed(MonkeyAvatar m, Color coat) { m.Jacket("Puffer", coat); return m; }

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
                case GameMode.OpenWorld:
                    _back = new Color(0.35f, 0.65f, 0.95f); Ground("Grass");
                    Model("Palm", new Vector3(-1.5f, 0, 1.5f), 20f, 0.55f); Model("SnubVan", new Vector3(1.1f, 0, 1.4f), 235f, 0.55f);
                    Model("Piano", new Vector3(0.15f, 0.3f, -0.1f), 160f, 0.55f);
                    Monkey(new Vector3(-0.75f, 0, -0.1f), 100f, Gold, "HatCap"); Monkey(new Vector3(1.05f, 0, -0.1f), -95f, Brown, "HatCone");
                    eye = new Vector3(0, 0.75f, -2.8f); look = new Vector3(0, 0.5f, 0);
                    break;
                case GameMode.Duel:
                    _back = new Color(0.5f, 0.32f, 0.2f); Ground("Sand");
                    Armed(Monkey(Vector3.zero, 0, Red), new Vector3(-0.85f, 0, 0), 90f, WeaponId.Revolver);
                    Armed(Monkey(Vector3.zero, 0, Blue), new Vector3(0.85f, 0, 0), -90f, WeaponId.Revolver);
                    eye = new Vector3(0, 0.6f, -2.6f); look = new Vector3(0, 0.5f, 0);
                    break;
                case GameMode.GunGame:
                    _back = new Color(0.16f, 0.17f, 0.24f); Ground("Concrete");
                    Armed(Monkey(Vector3.zero, 0, Gold), new Vector3(0, 0, -0.35f), 150f, WeaponId.FryingPan);
                    Armed(Monkey(Vector3.zero, 0, Brown), new Vector3(-1.05f, 0, 0.6f), 120f, WeaponId.Minigun);
                    Armed(Monkey(Vector3.zero, 0, Green), new Vector3(1.05f, 0, 0.6f), -130f, WeaponId.Launcher);
                    eye = new Vector3(0.1f, 0.65f, -2.6f); look = new Vector3(0, 0.5f, 0);
                    break;
                case GameMode.Juggernaut:
                    _back = new Color(0.4f, 0.1f, 0.08f); Ground("Tarmac");
                    { var jug = new GameObject("Big").transform; jug.SetParent(_set, false); var big = Monkey(new Vector3(0, 0, 0.5f), 175f, Red, "HatCrown"); big.transform.localScale *= 1.6f; }
                    Armed(Monkey(Vector3.zero, 0, Brown), new Vector3(-1.0f, 0, -0.35f), 60f, WeaponId.Rifle);
                    Armed(Monkey(Vector3.zero, 0, Blue), new Vector3(1.0f, 0, -0.35f), -60f, WeaponId.Rifle);
                    eye = new Vector3(0, 0.6f, -3f); look = new Vector3(0, 0.75f, 0);
                    break;
                case GameMode.Band:
                    _back = new Color(0.10f, 0.02f, 0.03f); Ground("Deck");
                    for (int i = 0; i < 14; i++) Make.Box(_set, "Curtain", new Vector3(-1.95f + i * 0.3f, 1.3f, 1.9f + i % 2 * 0.08f), new Vector3(0.29f, 2.8f, 0.08f), "StageCurtain", 0f, false);
                    Model("MicStand", new Vector3(0, 0, -0.45f), 180f, 0.95f);
                    Monkey(Vector3.zero, 180f, Gold);
                    Armed(Monkey(Vector3.zero, 0, Brown), new Vector3(1.05f, 0, 1.35f), 215f, WeaponId.Pistol);
                    eye = new Vector3(-0.35f, 0.7f, -2.3f); look = new Vector3(0.25f, 0.75f, 0.4f);
                    break;
                case GameMode.Wilds:
                    _back = new Color(0.46f, 0.36f, 0.72f); Ground("Grass");
                    Model("AetherGate", new Vector3(0.9f, 0, 2.3f), 195f, 0.72f); Model("Tree", new Vector3(-1.5f, 0, 1.7f), 0, 0.55f); Model("OreGold", new Vector3(1.15f, 0, 0.25f), 40f, 0.5f); Model("OreIron", new Vector3(-1.05f, 0, 0.2f), 80f, 0.45f);
                    Armed(Monkey(Vector3.zero, 0, Brown), new Vector3(0, 0, -0.2f), 165f, WeaponId.WarHammer);
                    eye = new Vector3(0.1f, 0.7f, -2.6f); look = new Vector3(0, 0.7f, 0.3f);
                    break;
                case GameMode.Royale:
                    _back = new Color(0.45f, 0.68f, 0.92f); Ground("Grass");
                    Model("SupplyCrate", new Vector3(0.95f, 0, 0.7f), 200f, 0.75f); Model("Parachute", new Vector3(-0.9f, 1.15f, 1.9f), 0, 0.42f); Model("Medkit", new Vector3(-0.75f, 0, -0.4f), 160f, 0.8f);
                    Armed(Monkey(Vector3.zero, 0, Brown), new Vector3(0, 0, -0.2f), 165f, WeaponId.Rifle);
                    eye = new Vector3(0.1f, 0.65f, -2.5f); look = new Vector3(0, 0.65f, 0.3f);
                    break;
                case GameMode.Cabin:
                    _back = new Color(0.05f, 0.07f, 0.12f); Ground("Snow");
                    Model("LogCabin", new Vector3(1.6f, 0, 6.6f), 160f, 0.55f); Model("SnowPine", new Vector3(-2.4f, 0, 3.6f), 0, 0.42f);
                    Model("Krampus", new Vector3(0.1f, 0, 0.5f), 172f, 0.62f);
                    eye = new Vector3(-0.25f, 0.62f, -1.9f); look = new Vector3(0.1f, 0.88f, 0.5f);
                    break;
                case GameMode.Police:
                    _back = new Color(0.10f, 0.12f, 0.20f); Ground("Asphalt");
                    Model("PoliceCar", new Vector3(0.7f, 0, 2.0f), 205f, 0.62f); Model("WheelieBin", new Vector3(-0.95f, 0, 0.2f), 160f, 0.85f); Model("BlueBananas", new Vector3(0.85f, 0.05f, -0.45f), 20f, 0.8f);
                    Monkey(new Vector3(0, 0, -0.1f), 178f, Brown);
                    eye = new Vector3(0.05f, 0.8f, -2.5f); look = new Vector3(0, 0.6f, 0.3f);
                    break;
                case GameMode.Pirates:
                    _back = new Color(0.42f, 0.68f, 0.86f); Ground("Deck");
                    Model("ShipWheel", new Vector3(0, 0, 1.0f), 180f, 0.9f); Model("RumBarrel", new Vector3(-1.35f, 0, 0.6f), 0, 0.7f); Model("LootChest", new Vector3(0.75f, 0.21f, -0.55f), 200f, 1f);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), new Color(0.35f, 0.06f, 0.08f)), new Vector3(-0.15f, 0, 0.1f), 170f, WeaponId.Sword);
                    eye = new Vector3(0.1f, 0.75f, -2.3f); look = new Vector3(0, 0.62f, 0.3f);
                    break;
                case GameMode.Ultras:
                    _back = new Color(0.16f, 0.18f, 0.24f); Ground("Asphalt");
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), UltrasMode.Coats[0]), new Vector3(-0.85f, 0, 0), 120f, WeaponId.PyroBlue);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Gold), UltrasMode.Coats[1]), new Vector3(0.85f, 0, 0), -120f, WeaponId.PyroGreen);
                    eye = new Vector3(0, 0.65f, -2.5f); look = new Vector3(0, 0.7f, 0);
                    break;
                case GameMode.CaptureBanana:
                    _back = new Color(0.3f, 0.5f, 0.75f); Ground("Grass");
                    Model("Banana", new Vector3(0, 0.55f, 0), 30f, 4f);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), CaptureMode.Coats[0]), new Vector3(-0.95f, 0, 0), 90f, WeaponId.Smg);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Gold), CaptureMode.Coats[1]), new Vector3(0.95f, 0, 0), -90f, WeaponId.Smg);
                    eye = new Vector3(0, 0.65f, -2.6f); look = new Vector3(0, 0.55f, 0);
                    break;
                case GameMode.Snowball:
                    _back = new Color(0.62f, 0.74f, 0.9f); Ground("Snow");
                    Model("SnowWall", new Vector3(0, 0, 1.3f), 0f, 1f); Model("Snowman", new Vector3(0, 0, 0.35f), 180f, 0.75f);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), CaptureMode.Coats[0]), new Vector3(-1f, 0, 0), 110f, WeaponId.Snowball);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Gold), CaptureMode.Coats[1]), new Vector3(1f, 0, 0), -110f, WeaponId.Snowball);
                    eye = new Vector3(0, 0.75f, -2.6f); look = new Vector3(0, 0.6f, 0);
                    break;
                case GameMode.Talent:
                    _back = new Color(0.2f, 0.05f, 0.07f); Ground("Deck");
                    Model("DrapeBack", new Vector3(0, 0, 1.6f), 180f, 0.8f);
                    Armed(Monkey(Vector3.zero, 0, Brown), Vector3.zero, 180f, WeaponId.None); Model("MicStand", new Vector3(0, 0, -0.45f), 180f, 0.66f);
                    Model("MagicTable", new Vector3(0.8f, 0, 0), 160f, 0.55f); Model("Rabbit", new Vector3(-0.75f, 0.36f, -0.1f), 190f, 1f);
                    eye = new Vector3(0, 0.6f, -2.5f); look = new Vector3(0, 0.5f, 0);
                    break;
                case GameMode.HotPotato:
                    _back = new Color(0.85f, 0.45f, 0.12f); Ground("Plank");
                    Arms(Monkey(Vector3.zero, 0, Gold), Vector3.zero, 180f, new Vector3(-0.14f, 0.1f, 0.42f), new Vector3(0.14f, 0.1f, 0.42f), false);
                    Make.Shape(PrimitiveType.Sphere, _set, "Potato", new Vector3(0, 0.62f, -0.5f), new Vector3(0.24f, 0.32f, 0.22f), "Bark");
                    Make.Shape(PrimitiveType.Sphere, _set, "Spark", new Vector3(0, 0.83f, -0.5f), Vector3.one * 0.08f, "NeonOrange");
                    Monkey(new Vector3(-1.1f, 0, 0.9f), 215f, Blue); Monkey(new Vector3(1.1f, 0, 0.9f), 145f, Green);
                    eye = new Vector3(0, 0.75f, -2.5f); look = new Vector3(0, 0.55f, 0);
                    break;
                case GameMode.Heist:
                    _back = new Color(0.1f, 0.12f, 0.16f); Ground("Concrete");
                    Model("SnubVan", new Vector3(0.9f, 0, 1.6f), 200f, 0.6f);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), new Color(0.07f, 0.07f, 0.08f)), new Vector3(-0.7f, 0, -0.1f), 150f, WeaponId.Shotgun);
                    for (int i = 0; i < 3; i++) Make.Shape(PrimitiveType.Sphere, _set, "Bag", new Vector3(0.1f + i * 0.42f, 0.2f, -0.35f + i % 2 * 0.25f), new Vector3(0.42f, 0.42f, 0.38f), "Sack");
                    eye = new Vector3(0, 0.75f, -2.7f); look = new Vector3(0.1f, 0.5f, 0);
                    break;
                case GameMode.Sumo:
                    _back = new Color(0.95f, 0.72f, 0.55f); Ground("Dirt");
                    foreach (int s in new[] { -1, 1 }) Arms(Monkey(Vector3.zero, 0, s < 0 ? Brown : Gold), new Vector3(s * 0.42f, 0, 0), -s * 90f, new Vector3(-0.2f, 0.1f, 0.45f), new Vector3(0.2f, 0.1f, 0.45f), false);
                    for (int i = -6; i <= 6; i++) Make.Box(_set, "Rope", new Vector3(i * 0.28f, 0.04f, 0.9f - i * i * 0.012f), new Vector3(0.28f, 0.09f, 0.09f), i % 3 == 0 ? "White" : "Straw", 0f, false);
                    eye = new Vector3(0, 0.6f, -2.4f); look = new Vector3(0, 0.45f, 0);
                    break;
                case GameMode.Parkour:
                    _back = new Color(0.4f, 0.68f, 0.98f);
                    string[] step = { "Red", "Yellow", "Green", "Blue" };
                    for (int i = 0; i < 4; i++) Make.Box(_set, "Block", new Vector3(-1.4f + i * 0.95f, -0.15f + i * 0.28f, i * 0.2f), new Vector3(0.62f, 0.3f, 0.62f), step[i], i * 14f, false);
                    Arms(Monkey(Vector3.zero, 0, Brown), new Vector3(-0.15f, 0.45f, 0.1f), 70f, new Vector3(-0.35f, 0.3f, 0.35f), new Vector3(0.35f, 0.4f, 0.4f), false);
                    Model("Banana", new Vector3(1.45f, 1.0f, 0.6f), 30f, 3f);
                    eye = new Vector3(0, 0.9f, -2.8f); look = new Vector3(0, 0.55f, 0);
                    break;
                case GameMode.BossFight:
                    _back = new Color(0.22f, 0.03f, 0.05f); Ground("Tarmac");
                    Beast(MonsterKind.Brute, new Vector3(0, 0, 1.6f), 180f, 1.35f);
                    foreach (int s in new[] { -1, 1 }) Armed(Monkey(Vector3.zero, 0, s < 0 ? Blue : Gold), new Vector3(s * 0.85f, 0, -0.45f), -s * 25f, WeaponId.Rifle);
                    eye = new Vector3(0, 0.6f, -3.1f); look = new Vector3(0, 1.0f, 0);
                    break;
                case GameMode.General:
                    _back = new Color(0.16f, 0.11f, 0.08f); Ground("Plank");
                    Model("RealmTable", new Vector3(0, 0, 0.9f), 0f, 0.5f);
                    for (int i = 0; i < 9; i++) Model(i % 3 == 0 ? "TinHorse" : i % 3 == 1 ? "TinFoot" : "TinBows", new Vector3(-1.2f + i * 0.3f, 0.265f, 0.5f + (i * 7 % 4) * 0.22f), i < 5 ? 40f : 220f, 1.3f);
                    Monkey(new Vector3(0.2f, 0, 2.0f), 180f, Gold);
                    eye = new Vector3(0, 1.15f, -1.7f); look = new Vector3(0, 0.45f, 1.0f);
                    break;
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
                case GameMode.LastMonkey:
                    _back = new Color(0.4f, 0.16f, 0.6f); Ground("Grass");
                    Armed(Monkey(Vector3.zero, 0, Brown, "HatMiner"), new Vector3(0, 0, -0.2f), 165f, WeaponId.Rifle);
                    for (int i = 0; i < 9; i++) Make.Box(_set, "Wall", new Vector3(-2.4f + i * 0.6f, 1f, 1.7f), new Vector3(0.5f, 2.6f, 0.02f), "NeonPurple", 0f, false);
                    eye = new Vector3(0.2f, 0.6f, -2.3f); look = new Vector3(0, 0.55f, 0);
                    break;
                case GameMode.Derby:
                    _back = new Color(0.8f, 0.42f, 0.25f); Ground("Dirt");
                    Model("Car", new Vector3(-0.85f, 0, 0.5f), 70f, 0.5f); Model("Car", new Vector3(0.85f, 0.05f, 0.6f), -100f, 0.5f);
                    for (int i = 0; i < 7; i++) Make.Shape(PrimitiveType.Sphere, _set, "Spark", new Vector3(Mathf.Sin(i * 2.4f) * 0.25f, 0.4f + i * 0.06f, 0.3f), Vector3.one * (0.05f + i % 3 * 0.02f), "NeonOrange");
                    eye = new Vector3(0, 0.9f, -2.9f); look = new Vector3(0, 0.4f, 0);
                    break;
                case GameMode.Race:
                    _back = new Color(0.35f, 0.6f, 0.85f);
                    Ground("Tarmac");
                    for (int i = 0; i < 8; i++) Make.Box(_set, "Line", new Vector3(-1.05f + i * 0.3f, 0.005f, 0.95f), new Vector3(0.3f, 0.01f, 0.3f), i % 2 == 0 ? "White" : "Black", 0f, false, 0f);
                    Model("GoKart", new Vector3(-0.55f, 0, 0.2f), 200f, 0.62f);
                    Monkey(new Vector3(-0.57f, 0.08f, 0.32f), 200f, Red, "HatPropeller");
                    Model("GoKart", new Vector3(0.75f, 0, 0.75f), 190f, 0.62f);
                    Monkey(new Vector3(0.75f, 0.08f, 0.87f), 190f, Blue);
                    eye = new Vector3(0.1f, 0.75f, -2.6f); look = new Vector3(0.05f, 0.35f, 0);
                    break;
                case GameMode.Football:
                    _back = new Color(0.3f, 0.55f, 0.8f);
                    Ground("Turf");
                    foreach (float x in new[] { -1.15f, 1.15f }) Make.Shape(PrimitiveType.Cylinder, _set, "Post", new Vector3(x, 0.6f, 1.15f), new Vector3(0.06f, 0.6f, 0.06f), "White");
                    Make.Box(_set, "Bar", new Vector3(0, 1.2f, 1.15f), new Vector3(2.36f, 0.06f, 0.06f), "White", 0f, false);
                    Arms(Monkey(Vector3.zero, 0, Gold), new Vector3(0, 0, 0.9f), 180f, new Vector3(-0.4f, 0.1f, 0.1f), new Vector3(0.4f, 0.25f, 0.1f), false);
                    Model("Football", new Vector3(-0.35f, 0, -0.9f), 20f, 0.42f);
                    eye = new Vector3(-0.4f, 0.55f, -2.6f); look = new Vector3(0, 0.55f, 0);
                    break;
                case GameMode.War:
                    _back = new Color(0.62f, 0.68f, 0.78f);
                    Ground("Snow");
                    Armed(Soldier(Monkey(Vector3.zero, 0, Brown), "Kabuto", 0), new Vector3(-0.62f, 0, -0.35f), 62f, WeaponId.Katana);
                    Armed(Soldier(Monkey(Vector3.zero, 0, Gold), "Jingasa", 1), new Vector3(0.78f, 0, -0.1f), -72f, WeaponId.Spear);
                    Armed(Soldier(Monkey(Vector3.zero, 0, Brown), "Jingasa", 0, true), new Vector3(-1.15f, 0, 1.05f), 150f, WeaponId.Spear);
                    Armed(Soldier(Monkey(Vector3.zero, 0, Gold), "Kabuto", 1, true), new Vector3(1.35f, 0, 1.15f), 205f, WeaponId.Katana);
                    eye = new Vector3(0.05f, 0.62f, -2.7f); look = new Vector3(0.05f, 0.56f, 0);
                    break;
                case GameMode.Siege:
                    _back = new Color(0.16f, 0.2f, 0.26f);
                    Ground("Concrete");
                    Model("RaidBomb", new Vector3(0.15f, 0, 0.35f), 25f, 0.62f);
                    for (int i = 0; i < 6; i++) Make.Box(_set, "Board", new Vector3(-1.5f + i * 0.27f, 0.55f + (i > 3 ? -0.3f : i * 0.03f), 1.1f), new Vector3(0.25f, i > 3 ? 0.55f : 1.15f, 0.05f), "Plank", 0f, false);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), SiegeMode.Coats[0]), new Vector3(-0.75f, 0, -0.25f), 75f, WeaponId.Rifle);
                    Armed(Dressed(Monkey(Vector3.zero, 0, Gold), SiegeMode.Coats[1]), new Vector3(1.15f, 0, 0.3f), -80f, WeaponId.Shotgun);
                    eye = new Vector3(0.1f, 0.8f, -2.8f); look = new Vector3(0.05f, 0.45f, 0);
                    break;
                case GameMode.Agent:
                    _back = new Color(0.1f, 0.11f, 0.15f);
                    Ground("Tarmac");
                    foreach (int s in new[] { -1, 1 }) Monkey(new Vector3(s * 1.05f, 0, 0.9f), 180f - s * 25f, s < 0 ? Gold : Blue, s < 0 ? "HatParty" : "HatCowboy");
                    Armed(Dressed(Monkey(Vector3.zero, 0, Brown), new Color(0.05f, 0.05f, 0.06f)), new Vector3(0.05f, 0, -0.55f), 125f, WeaponId.Silenced);
                    eye = new Vector3(0.1f, 0.7f, -2.7f); look = new Vector3(0.1f, 0.45f, 0);
                    break;
                case GameMode.Helper:
                    _back = new Color(0.2f, 0.04f, 0.1f);
                    Ground("Tarmac");
                    Beast(MonsterKind.Brute, new Vector3(0.5f, 0, 0.8f), 200f, 0.85f);
                    Armed(Monkey(Vector3.zero, 0, Red), new Vector3(-0.6f, 0, -0.4f), 130f, WeaponId.Taser);
                    eye = new Vector3(-0.1f, 0.85f, -3.0f); look = new Vector3(0, 0.7f, 0);
                    break;
                case GameMode.Skiing:
                {
                    _back = new Color(0.45f, 0.68f, 0.95f);
                    var slope = Make.Box(_set, "Slope", new Vector3(0, -0.4f, 0.6f), new Vector3(6f, 0.5f, 6f), "Snow", 0f, false);
                    slope.transform.localRotation = Quaternion.Euler(0, 0, -16f);
                    Arms(Monkey(Vector3.zero, 0, Brown, "HatBeanie"), new Vector3(0, -0.05f, 0), 130f, new Vector3(-0.3f, -0.35f, 0.25f), new Vector3(0.3f, -0.35f, 0.25f), true);
                    foreach (float z in new[] { -0.22f, 0.3f }) Make.Box(_set, "Ski", new Vector3(0.15f, 0.0f, z), new Vector3(1.7f, 0.03f, 0.13f), "Red", 0f, false).transform.localRotation = Quaternion.Euler(0, 0, -16f);
                    eye = new Vector3(0.3f, 0.75f, -2.7f); look = new Vector3(0, 0.3f, 0);
                    break;
                }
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
                    var fuse = StoryItem.Model(StoryItem.Fuse);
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
                case GameMode.PvP:
                    _back = new Color(0.32f, 0.14f, 0.08f);
                    Ground("Concrete");
                    Armed(Monkey(Vector3.zero, 0, Red), new Vector3(-0.8f, 0, 0), 90f, WeaponId.Shotgun);
                    Armed(Monkey(Vector3.zero, 0, Blue), new Vector3(0.8f, 0, 0), -90f, WeaponId.Pistol);
                    eye = new Vector3(0, 0.75f, -2.7f); look = new Vector3(0, 0.42f, 0);
                    break;
                case GameMode.PvE:
                    _back = new Color(0.14f, 0.1f, 0.24f);
                    Ground("Grass");
                    Armed(Monkey(Vector3.zero, 0, Brown), new Vector3(0, 0, -0.75f), 20f, WeaponId.Minigun);
                    Beast(MonsterKind.Brute, new Vector3(0.1f, 0, 1.3f), 180f, 0.75f);
                    Beast(MonsterKind.Statue, new Vector3(-1.0f, 0, 0.9f), 150f, 0.72f);
                    Beast(MonsterKind.Wilt, new Vector3(1.15f, 0, 0.9f), 210f, 0.65f);
                    eye = new Vector3(-0.5f, 1.05f, -3.0f); look = new Vector3(0, 0.6f, 0);
                    break;
                case GameMode.ChessBattle:
                {
                    _back = new Color(0.12f, 0.15f, 0.22f);
                    for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++) Make.Box(_set, "Square", new Vector3(x * 0.55f, -0.05f, z * 0.55f), new Vector3(0.55f, 0.1f, 0.55f), (x + z) % 2 == 0 ? "PieceLight" : "PieceDark", 0f, false, 0f);
                    Model("PieceBishop", new Vector3(-0.15f, 0, 0), 0f, 1.25f);
                    var gun = Make.Model("Sniper", _set);
                    if (gun != null) { gun.transform.localPosition = new Vector3(0.1f, 0.62f, -0.36f); gun.transform.localRotation = Quaternion.Euler(-6f, 75f, 0) * gun.transform.localRotation; gun.transform.localScale *= 1.15f; }
                    // Its two little hands.
                    foreach (float x in new[] { -0.08f, 0.32f }) Make.Shape(PrimitiveType.Sphere, _set, "Hand", new Vector3(x, 0.6f, -0.38f), new Vector3(0.12f, 0.12f, 0.12f), "PieceLight");
                    Model("PiecePawn", new Vector3(0.95f, 0, 0.75f), 0f, 0.7f);
                    Model("PieceRook", new Vector3(-1.15f, 0, 0.75f), 0f, 0.9f);
                    eye = new Vector3(0.15f, 1.0f, -2.9f); look = new Vector3(0, 0.6f, 0);
                    break;
                }
                case GameMode.DontSplash:
                    _back = new Color(0.45f, 0.72f, 0.9f);
                    Make.Shape(PrimitiveType.Cylinder, _set, "Sea", new Vector3(0, 0, 0), new Vector3(9f, 0.04f, 9f), "Water");
                    Make.Shape(PrimitiveType.Cylinder, _set, "Deep", new Vector3(0, -0.4f, 0), new Vector3(9f, 0.04f, 9f), "Blue");
                    Model("Crate", new Vector3(0.1f, -0.35f, 0), 18f, 0.75f);
                    Arms(Monkey(Vector3.zero, 0, Brown), new Vector3(0.1f, 0.4f, 0), 180f, new Vector3(-0.42f, 0.14f, 0f), new Vector3(0.42f, 0.2f, 0f), false);
                    Model("Barrel", new Vector3(-1.1f, -0.4f, 0.7f), 0f, 0.75f);
                    eye = new Vector3(0.2f, 1.15f, -3.0f); look = new Vector3(0, 0.5f, 0);
                    break;
                case GameMode.RussianRoulette:
                    _back = new Color(0.25f, 0.13f, 0.07f);
                    Make.Shape(PrimitiveType.Cylinder, _set, "Table", new Vector3(0, -0.08f, 0), new Vector3(3f, 0.08f, 3f), "Wood");
                    Make.Shape(PrimitiveType.Cylinder, _set, "Felt", new Vector3(0, 0.005f, 0), new Vector3(2.7f, 0.01f, 2.7f), "Green");
                    foreach (int s in new[] { -1, 0, 1 }) Monkey(new Vector3(s * 1.05f, -0.1f, 1.45f - Mathf.Abs(s) * 0.4f), 180f + s * 32f, s < 0 ? Red : s > 0 ? Blue : Brown);
                    var six = Make.Model("Revolver", _set);
                    if (six != null) { six.transform.localPosition = new Vector3(0.35f, 0.12f, -0.75f); six.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.75f, 0, 0.6f), new Vector3(-0.6f, 0, -0.75f)) * six.transform.localRotation; six.transform.localScale *= 3.6f; }
                    eye = new Vector3(0, 1.35f, -2.5f); look = new Vector3(0, 0.3f, 0);
                    break;
                case GameMode.HideAndSeek:
                    _back = new Color(0.17f, 0.25f, 0.2f);
                    Ground("Grass");
                    Model("Crate", new Vector3(-0.45f, 0, -0.2f), 14f, 0.62f);
                    Monkey(new Vector3(-0.47f, 0.13f, 0.35f), 180f, Brown);
                    Monkey(new Vector3(0.85f, 0, 0.3f), 100f, Blue);
                    Model("Barrel", new Vector3(0.35f, 0, 1.1f), 0f, 0.7f);
                    eye = new Vector3(0, 0.95f, -2.7f); look = new Vector3(0, 0.42f, 0);
                    break;
                case GameMode.KingOfTheHill:
                    _back = new Color(0.35f, 0.3f, 0.12f);
                    Ground("Grass");
                    Make.Shape(PrimitiveType.Cylinder, _set, "Hill", new Vector3(0, 0.14f, 0), new Vector3(1.5f, 0.14f, 1.5f), "Rock");
                    Make.Shape(PrimitiveType.Cylinder, _set, "Hill", new Vector3(0, 0.35f, 0), new Vector3(0.95f, 0.08f, 0.95f), "Gold");
                    Make.Shape(PrimitiveType.Cylinder, _set, "Glow", new Vector3(0, 0.95f, 0), new Vector3(1.25f, 0.62f, 1.25f), "Zone");
                    Arms(Monkey(Vector3.zero, 0, Gold, "HatCrown"), new Vector3(0, 0.43f, 0), 180f, new Vector3(-0.35f, 0.3f, 0f), new Vector3(0.35f, 0.3f, 0f), true);
                    foreach (int s in new[] { -1, 1 }) Monkey(new Vector3(s * 1.15f, 0, -0.1f), -s * 70f, s < 0 ? Red : Blue);
                    eye = new Vector3(0, 1.2f, -3.3f); look = new Vector3(0, 0.66f, 0);
                    break;
                case GameMode.Sandbox:
                    _back = new Color(0.3f, 0.55f, 0.75f);
                    Ground("Grass");
                    Model("Buggy", new Vector3(-0.55f, 0, 0.6f), 145f, 0.8f);
                    Model("Crate", new Vector3(0.75f, 0, 0.45f), 12f, 0.45f);
                    Model("Crate", new Vector3(0.78f, 0.45f, 0.45f), 34f, 0.4f);
                    var sg = Make.Model("SpawnGun", _set);
                    if (sg != null) { sg.transform.localPosition = new Vector3(0.1f, 0.42f, -1.0f); sg.transform.localRotation = Quaternion.Euler(-14f, 40f, 0) * sg.transform.localRotation; sg.transform.localScale *= 1.4f; }
                    break;
                case GameMode.Story:
                    _back = new Color(0.05f, 0.06f, 0.09f);
                    Ground("Tarmac");
                    Beast(MonsterKind.Hollow, new Vector3(0.3f, 0, 1.2f), 185f, 0.8f, 0f);
                    Monkey(new Vector3(-0.3f, 0, -0.7f), 15f, Brown);
                    eye = new Vector3(-0.2f, 0.9f, -3.0f); look = new Vector3(0, 0.8f, 0);
                    break;
            }
        }
    }
}
