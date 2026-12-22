using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>Base for maps built from code: spawn points, story spots, lighting mood and the bot NavMesh.</summary>
    public abstract class GameMap : MonoBehaviour
    {
        public string Id { get; protected set; }
        public Pose Spawn { get; protected set; }
        public readonly List<Vector3> RunnerSpawns = new List<Vector3>();
        public readonly List<Vector3> MonsterSpawns = new List<Vector3>();
        /// <summary>Places for story items (pages, keys, bottles...).</summary>
        public readonly List<Vector3> ItemSpots = new List<Vector3>();
        /// <summary>The story exit (a door/car/sign you reach at the end).</summary>
        public Pose Exit { get; protected set; }
        public readonly Dictionary<string, Pose> BoardSpots = new Dictionary<string, Pose>();
        public bool AllowPickaxe { get; protected set; }
        /// <summary>King of the Hill moves between these.</summary>
        public readonly List<Vector3> HillSpots = new List<Vector3>();
        /// <summary>Ways up for the bots in Don't Splash, lowest step first.</summary>
        public readonly List<Vector3[]> ClimbPaths = new List<Vector3[]>();
        /// <summary>Russian Roulette chairs: feet position, facing the table.</summary>
        public readonly List<Pose> Seats = new List<Pose>();
        /// <summary>Sandbox: where the parked cars are. They're real ones there (Car.cs).</summary>
        public readonly List<Pose> Parking = new List<Pose>();
        /// <summary>Don't Splash: water height at the start and at the end.</summary>
        public float WaterFrom { get; protected set; } = -0.6f;
        public float WaterTo { get; protected set; } = 9f;
        /// <summary>Middle of the action; people face this way when a round starts.</summary>
        public Vector3 Centre { get; protected set; }
        /// <summary>Fall below this and you're put back on the map.</summary>
        public float FallY { get; protected set; } = -40f;
        /// <summary>1 = Earth.</summary>
        public float Gravity { get; protected set; } = 1f;

        // Mood
        protected Color Sky = new Color(0.55f, 0.78f, 0.95f);
        protected Color Ambient = new Color(0.62f, 0.62f, 0.68f);
        protected float SunIntensity = 1.05f;
        protected Color SunColor = new Color(1f, 0.96f, 0.88f);
        protected Vector3 SunAngles = new Vector3(55f, -35f, 0f);
        protected bool Fog;
        protected Color FogColor = new Color(0.55f, 0.58f, 0.64f);
        protected float FogStart = 10f, FogEnd = 60f;
        protected Color? Horizon, Below;
        protected float Clouds = 0.55f, Stars, SunSize = 0.9985f;
        /// <summary>Under a roof the sun would only make everything dark, so no sun shadows there.</summary>
        public bool Indoors { get; protected set; }

        protected Transform Geo;
        public Transform Dynamic { get; private set; }   // things that move or get interacted with (not static-batched)
        NavMeshSurface _surface;
        /// <summary>Turns the lights down, makes them flicker, brings them back.</summary>
        public MapLights Lights { get; private set; }

        public void Build()
        {
            Lights = gameObject.AddComponent<MapLights>();
            Lights.Init(this);
            Geo = new GameObject("Geometry").transform;
            Geo.SetParent(transform, false);
            Dynamic = new GameObject("Dynamic").transform;
            Dynamic.SetParent(transform, false);
            BuildGeometry();
            Settle();
            _surface = gameObject.AddComponent<NavMeshSurface>();
            _surface.collectObjects = CollectObjects.Children;
            _surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _surface.layerMask = Layers.WorldMask;
            _surface.BuildNavMesh();
            StaticBatchingUtility.Combine(Geo.gameObject);
            AfterBuild();
        }

        /// <summary>Things to find lie on whatever is really under them, and nobody starts inside the furniture.</summary>
        void Settle()
        {
            Physics.SyncTransforms();
            RaycastHit hit;
            for (int i = 0; i < ItemSpots.Count; i++)
                if (Physics.Raycast(ItemSpots[i] + Vector3.up * 0.45f, Vector3.down, out hit, 3f, Layers.WorldMask)) ItemSpots[i] = hit.point + Vector3.up * 0.04f;
            foreach (var list in new[] { RunnerSpawns, MonsterSpawns, HillSpots })
                for (int i = 0; i < list.Count; i++)
                    if (Physics.Raycast(list[i] + Vector3.up * 1.2f, Vector3.down, out hit, 4f, Layers.WorldMask)) list[i] = hit.point + Vector3.up * 0.02f;
            foreach (var list in new[] { RunnerSpawns, MonsterSpawns })
                for (int i = 0; i < list.Count; i++)
                {
                    Vector3 p = list[i];
                    for (int k = 0; k < 24 && Physics.CheckCapsule(list[i] + Vector3.up * 0.45f, list[i] + Vector3.up * 1.2f, 0.32f, Layers.WorldMask); k++)
                        list[i] = p + Quaternion.Euler(0, k * 45f, 0) * Vector3.forward * (0.6f + k / 8 * 0.6f);
                }
        }

        protected abstract void BuildGeometry();
        protected virtual void AfterBuild() { }

        public void ApplyMood(Camera cam, Light sun)
        {
            // How much of the daylight is left (scary rounds, blackouts).
            float day = Lights != null ? Lights.Day : 1f;
            System.Func<Color, float, Color> dark = (c, k) => new Color(c.r * k * Mathf.Lerp(0.8f, 1f, k), c.g * k * Mathf.Lerp(0.88f, 1f, k), c.b * k, c.a);
            Color sky = dark(Sky, day), fog = dark(FogColor, day), amb0 = dark(Ambient, day);
            if (cam != null) cam.backgroundColor = sky;
            if (_sky == null)
            {
                var shader = Resources.Load<Shader>("Shaders/Sky");
                if (shader != null && shader.isSupported) _sky = new Material(shader) { name = "Sky" };
            }
            if (_sky != null)
            {
                Color horizon = dark(Horizon ?? (Fog ? FogColor : Color.Lerp(Sky, Color.white, 0.55f)), day);
                _sky.SetColor("_Top", sky);
                _sky.SetColor("_Horizon", horizon);
                _sky.SetColor("_Bottom", Below.HasValue ? dark(Below.Value, day) : Color.Lerp(horizon, Color.black, 0.25f));
                _sky.SetColor("_SunColor", Color.Lerp(new Color(0.75f, 0.8f, 0.95f) * Mathf.Clamp01(day * 2f), SunColor, day));
                _sky.SetVector("_SunDir", Quaternion.Euler(SunAngles) * Vector3.back);
                _sky.SetFloat("_SunSize", SunSize);
                _sky.SetFloat("_Clouds", Clouds * Mathf.Clamp01(day * 1.2f));
                _sky.SetFloat("_Stars", Mathf.Max(Stars, Mathf.Clamp01(1f - day * 2.2f)));
                RenderSettings.skybox = _sky;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = amb0;
            // Changing ambientLight from code doesn't refresh the lighting probe URP reads, which left every face
            // that's away from the sun pitch black. Set the probe directly: soft light from the sky, a bit less from below.
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            Color amb = amb0.linear;
            sh.AddAmbientLight(amb * 1.5f);
            sh.AddDirectionalLight(Vector3.down, amb * 0.6f, 1f);    // light coming down from the sky (lights tops)
            RenderSettings.ambientProbe = sh;
            RenderSettings.ambientIntensity = 1f;
            // Scary rounds always have some mist to hide things in.
            bool mist = Lights != null && Lights.Mist;
            bool under = Lights != null && Lights.Under;
            RenderSettings.fog = Fog || mist || under;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = under ? new Color(0.012f, 0.011f, 0.016f) : fog;
            RenderSettings.fogStartDistance = under ? 6f : mist ? Mathf.Min(FogStart, 4f) : FogStart;
            RenderSettings.fogEndDistance = under ? 38f : mist ? Mathf.Min(FogEnd, 34f) : FogEnd;
            if (sun != null)
            {
                sun.intensity = SunIntensity * day;
                sun.color = Color.Lerp(new Color(0.62f, 0.72f, 1f), SunColor, day);
                sun.transform.rotation = Quaternion.Euler(SunAngles);
                sun.shadows = Save.Data.Shadows && !Indoors && StrongEnough ? LightShadows.Hard : LightShadows.None;
                sun.shadowStrength = 0.75f;
                sun.shadowBias = 0.05f;
                sun.shadowNormalBias = 0.6f;
            }
        }

        /// <summary>Underground?</summary>
        public virtual bool InCave(Vector3 at) => false;
        public float Brightness => Ambient.grayscale;
        Material _sky;

        /// <summary>Real sun shadows cost too much on a Quest 2, on phones and in a headset's web browser; those keep the soft spots under everyone.</summary>
        static bool StrongEnough
        {
            get
            {
                if (Controls.Phone) return false;
                bool vr = Game.Instance != null && Game.Instance.Player != null && Game.Instance.Player.InVR;
                if (Application.platform == RuntimePlatform.WebGLPlayer) return !vr;
                return !SystemInfo.graphicsDeviceName.Contains("650"); // Quest 2's chip
            }
        }

        void OnDestroy() { if (_sky != null) Destroy(_sky); }

        // ------------------------------------------------------------ building helpers

        /// <summary>A sloped slab you can walk and climb: its top runs from the middle of one edge to the middle of the other.</summary>
        protected GameObject Ramp(Vector3 from, Vector3 to, float width, string mat, float thick = 0.2f)
        {
            Vector3 d = to - from;
            var rot = Quaternion.LookRotation(d);
            var go = Make.Box(Geo, "Ramp", (from + to) * 0.5f - rot * Vector3.up * (thick * 0.5f), new Vector3(width, thick, d.magnitude + 0.12f), mat, 0f, true, 0.02f);
            go.transform.localRotation = rot;
            return go;
        }

        /// <summary>Flat floor piece given by the middle of its top.</summary>
        protected GameObject Platform(Vector3 top, float x, float z, string mat, float thick = 0.3f)
            => Box("Platform", top - new Vector3(x / 2, thick, z / 2), top + new Vector3(x / 2, 0, z / 2), mat);

        protected GameObject Round(string name, Vector3 center, float radius, float height, string mat, bool collider = true, bool walkable = false)
        {
            var go = Make.Shape(PrimitiveType.Cylinder, Geo, name, center, new Vector3(radius * 2, height / 2, radius * 2), mat, collider);
            if (collider && !walkable) NoNav(go);
            return go;
        }

        /// <summary>A model scaled up, with colliders that follow its shape (rocks, trees).</summary>
        protected GameObject Solid(string model, Vector3 pos, float yaw, float scale, bool walkable = false)
        {
            var h = Prop(model, pos, yaw, false);
            h.transform.localScale = Vector3.one * scale;
            foreach (var mf in h.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Leaf") || mf.name.StartsWith("Jungle")) continue;
                var c = mf.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = mf.sharedMesh;
                if (!walkable) NoNav(mf.gameObject);
            }
            return h;
        }

        /// <summary>Nobody gets past here, and nobody sees it.</summary>
        protected void Barrier(Vector3 min, Vector3 max)
        {
            var go = new GameObject("Barrier");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = (min + max) * 0.5f;
            go.AddComponent<BoxCollider>().size = max - min;
            NoNav(go);
        }

        protected void Fence(float x0, float x1, float z0, float z1, float y0, float y1)
        {
            Barrier(new Vector3(x0 - 1, y0, z0 - 1), new Vector3(x0, y1, z1 + 1));
            Barrier(new Vector3(x1, y0, z0 - 1), new Vector3(x1 + 1, y1, z1 + 1));
            Barrier(new Vector3(x0, y0, z0 - 1), new Vector3(x1, y1, z0));
            Barrier(new Vector3(x0, y0, z1), new Vector3(x1, y1, z1 + 1));
        }

        protected void Lamp(Vector3 pos, Color color, float range, float intensity)
        {
            var l = new GameObject("PointLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
            Lights.Add(l);
        }

        protected void Sign(string text, Vector3 pos, float yaw, float size, Color color)
        {
            var t = Make.Text(transform, text, pos, size, color);
            t.transform.localRotation = Quaternion.Euler(0, yaw + 180f, 0); // readable from the side the sign faces
        }

        /// <summary>Static rounded box from min to max corners.</summary>
        protected GameObject Box(string name, Vector3 min, Vector3 max, string mat, bool walkable = true, bool collider = true)
        {
            var go = Make.Box(Geo, name, (min + max) * 0.5f, max - min, mat, 0f, collider);
            if (!walkable) NoNav(go);
            return go;
        }

        /// <summary>Rotated box by centre/size/yaw.</summary>
        protected GameObject BoxAt(string name, Vector3 center, Vector3 size, float yaw, string mat, bool walkable = true, bool collider = true)
        {
            var go = Make.Box(Geo, name, center, size, mat, yaw, collider);
            if (!walkable) NoNav(go);
            return go;
        }

        protected GameObject Deco(string name, Vector3 center, Vector3 size, string mat, float yaw = 0f)
            => Make.Box(Geo, name, center, size, mat, yaw, collider: false, round: 0.01f);

        /// <summary>Only drawn when you're near: the looks of it, not the parts you can touch.</summary>
        protected static GameObject Small(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.GetComponent<Collider>() == null) r.gameObject.layer = Layers.Small;
            return go;
        }

        /// <summary>A model from Resources/Models placed in the map, with a box collider around it.</summary>
        protected GameObject Prop(string model, Vector3 pos, float yaw, bool collider = true, Transform parent = null, string recolor = null, Color? color = null)
        {
            var holder = new GameObject(model);
            holder.transform.SetParent(parent != null ? parent : Geo, false);
            holder.transform.localPosition = pos;
            holder.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Dictionary<string, Material> ov = null;
            if (recolor != null && color.HasValue) ov = new Dictionary<string, Material> { { recolor, Shared(recolor, color.Value) } };
            var m = Make.Model(model, holder.transform, ov);
            if (m == null) return holder;
            if (collider)
            {
                // As big as the model is in its own directions, however it's turned.
                Vector3 lo = Vector3.one * 1e6f, hi = Vector3.one * -1e6f;
                foreach (var f in holder.GetComponentsInChildren<MeshFilter>())
                    for (int i = 0; i < 8; i++)
                    {
                        var mb = f.sharedMesh.bounds;
                        Vector3 c = holder.transform.InverseTransformPoint(f.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                        lo = Vector3.Min(lo, c);
                        hi = Vector3.Max(hi, c);
                    }
                var box = holder.AddComponent<BoxCollider>();
                box.center = (lo + hi) * 0.5f;
                box.size = hi - lo;
            }
            return holder;
        }

        // One material per colour: sixty lockers of the same blue are drawn together.
        static readonly Dictionary<string, Material> Tints = new Dictionary<string, Material>();
        static Material Shared(string name, Color c)
        {
            string key = name + c.ToString();
            Material m;
            if (!Tints.TryGetValue(key, out m) || m == null) Tints[key] = m = Palette.Tinted(name, c);
            return m;
        }

        /// <summary>Scenery in most modes, a car you can drive in the Sandbox.</summary>
        protected void ParkedCar(Vector3 pos, float yaw, Color paint)
        {
            if (Game.Instance != null && Game.Instance.Playing == Core.GameMode.Sandbox) Parking.Add(new Pose(pos, Quaternion.Euler(0, yaw, 0)));
            else Prop("Car", pos, yaw, true, null, "Paint", paint);
        }

        /// <summary>Glowing light panel; with <paramref name="realLight"/> it also lights the area (use sparingly on Quest).</summary>
        protected void LightPanel(Vector3 pos, Vector3 size, Color color, bool realLight = false, float range = 8f, float intensity = 1.2f)
        {
            Deco("LightPanel", pos, size, "Light");
            if (!realLight) return;
            var l = new GameObject("PointLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = pos + Vector3.down * 0.3f;
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
            Lights.Add(l);
        }

        protected static void NoNav(GameObject go)
        {
            // Still blocks bots, but they never walk on top of it (wall tops, ceilings, roofs).
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // built-in "Not Walkable"
        }

        /// <summary>Wall along X (at fixed z) with door holes given as (centre x, width, height).</summary>
        protected void WallX(string name, float z, float x0, float x1, float h, string mat, params Vector3[] doors)
        {
            var cuts = new List<Vector3>(doors);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float t = 0.3f, cur = x0;
            foreach (var d in cuts)
            {
                float a = d.x - d.y / 2, b = d.x + d.y / 2;
                if (a > cur) Box(name, new Vector3(cur, 0, z - t / 2), new Vector3(a, h, z + t / 2), mat, false);
                if (d.z < h) Box(name + "_Lintel", new Vector3(a, d.z, z - t / 2), new Vector3(b, h, z + t / 2), mat, false);
                cur = b;
            }
            if (x1 > cur) Box(name, new Vector3(cur, 0, z - t / 2), new Vector3(x1, h, z + t / 2), mat, false);
        }

        /// <summary>Wall along Z (at fixed x) with door holes given as (centre z, width, height).</summary>
        protected void WallZ(string name, float x, float z0, float z1, float h, string mat, params Vector3[] doors)
        {
            var cuts = new List<Vector3>(doors);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            float t = 0.3f, cur = z0;
            foreach (var d in cuts)
            {
                float a = d.x - d.y / 2, b = d.x + d.y / 2;
                if (a > cur) Box(name, new Vector3(x - t / 2, 0, cur), new Vector3(x + t / 2, h, a), mat, false);
                if (d.z < h) Box(name + "_Lintel", new Vector3(x - t / 2, d.z, a), new Vector3(x + t / 2, h, b), mat, false);
                cur = b;
            }
            if (z1 > cur) Box(name, new Vector3(x - t / 2, 0, cur), new Vector3(x + t / 2, h, z1), mat, false);
        }

        // ------------------------------------------------------------ mines

        /// <summary>Two posts and a beam across a tunnel.</summary>
        protected void Timber(Vector3 at, float yaw, float half, float high)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            foreach (int s in new[] { -1, 1 }) BoxAt("Beam", at + q * new Vector3(s * half, high * 0.5f, 0), new Vector3(0.24f, high, 0.24f), yaw + s * 3f, "Wood", false);
            BoxAt("Beam", at + q * new Vector3(0, high + 0.02f, 0), new Vector3(half * 2 + 0.7f, 0.24f, 0.28f), yaw + 1.5f, "Wood", false);
        }

        protected void Rails(Vector3[] track)
        {
            float walked = 0f;
            for (int i = 0; i + 1 < track.Length; i++)
            {
                Vector3 a = track[i], d = track[i + 1] - a;
                float yaw = Quaternion.LookRotation(d).eulerAngles.y;
                var side = Vector3.Cross(Vector3.up, d.normalized) * 0.47f;
                foreach (int s in new[] { -1, 1 }) Deco("Rail", a + d * 0.5f + side * s + Vector3.up * 0.07f, new Vector3(0.08f, 0.12f, d.magnitude + 0.12f), "Rail", yaw);
                for (; walked < d.magnitude; walked += 0.8f) Deco("Sleeper", a + d.normalized * walked + Vector3.up * 0.03f, new Vector3(1.4f, 0.08f, 0.22f), "Wood", yaw);
                walked -= d.magnitude;
            }
        }

        /// <summary>A lantern on a rope from the roof of a cave.</summary>
        protected void Lantern(CaveMesh cave, Vector3 l)
        {
            float top = cave.Ceiling(l) + 0.1f;
            Deco("LanternRope", new Vector3(l.x, (top + l.y) * 0.5f, l.z), new Vector3(0.025f, top - l.y, 0.025f), "Rope");
            Deco("Lantern", l, new Vector3(0.2f, 0.28f, 0.2f), "NightGlow");
            Deco("LanternCap", l + Vector3.up * 0.17f, new Vector3(0.26f, 0.06f, 0.26f), "Rail");
            Deco("LanternCap", l + Vector3.down * 0.16f, new Vector3(0.26f, 0.05f, 0.26f), "Rail");
        }

        /// <summary>Crystals growing out of the ground.</summary>
        protected void Crystals(Vector3 c, System.Random rng)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f + (float)rng.NextDouble(), size = i == 0 ? 1f : 0.45f + (float)rng.NextDouble() * 0.3f;
                var g = Make.Box(Geo, "CrystalSpike", c + new Vector3(Mathf.Cos(a) * (i == 0 ? 0 : 0.26f), size * 0.42f, Mathf.Sin(a) * (i == 0 ? 0 : 0.26f)), new Vector3(0.2f * size + 0.05f, 1.15f * size, 0.2f * size + 0.05f), i % 3 == 1 ? "Glow" : "Crystal", 0f, true, 0.06f);
                g.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * (i == 0 ? 6 : 28), a * 40f, -Mathf.Cos(a) * (i == 0 ? 6 : 28));
                NoNav(g);
            }
        }

        /// <summary>A random point on the bot NavMesh near <paramref name="around"/>.</summary>
        public static bool NavPoint(Vector3 around, float radius, out Vector3 result)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(around, out hit, radius, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
            result = around;
            return false;
        }

        /// <summary>Where loose things (blood, ripped-off parts, ore) go so they're cleared with the map.</summary>
        public static Transform Loose => Game.Instance != null && Game.Instance.Map != null ? Game.Instance.Map.Dynamic : null;

        public static GameMap Create(string id)
        {
            var go = new GameObject("Map_" + id);
            GameMap map;
            switch (id)
            {
                case "school": map = go.AddComponent<SchoolMap>(); break;
                case "parkinglot": map = go.AddComponent<ParkingLotMap>(); break;
                case "backrooms": map = go.AddComponent<BackroomsMap>(); break;
                case "town": map = go.AddComponent<TownMap>(); break;
                case "mineshaft": map = go.AddComponent<MineshaftMap>(); break;
                case "mall": map = go.AddComponent<MallMap>(); break;
                case "moonbase": map = go.AddComponent<MoonBaseMap>(); break;
                case "treehouse": map = go.AddComponent<TreehouseMap>(); break;
                case "rooftops": map = go.AddComponent<RooftopsMap>(); break;
                case "pirateship": map = go.AddComponent<PirateShipMap>(); break;
                case "chessboard": map = go.AddComponent<ChessBoardMap>(); break;
                case "saloon": map = go.AddComponent<SaloonMap>(); break;
                default: map = go.AddComponent<HubMap>(); break;
            }
            map.Build();
            return map;
        }
    }
}
