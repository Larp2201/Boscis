using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using Boscis.Core;
using UnityEngine.AI;

namespace Boscis
{
    /// <summary>Base for maps built from code: spawn points, story spots, lighting mood and the bot NavMesh.</summary>
    public abstract partial class GameMap : MonoBehaviour
    {
        public string Id { get; protected set; }
        public Pose Spawn { get; protected set; }
        public readonly List<Vector3> RunnerSpawns = new List<Vector3>();
        public readonly List<Vector3> MonsterSpawns = new List<Vector3>();
        /// <summary>Places for story items (pages, keys, bottles...).</summary>
        public readonly List<Vector3> ItemSpots = new List<Vector3>();
        /// <summary>The story exit (a door/car/sign you reach at the end).</summary>
        public Pose Exit { get; protected set; }
        /// <summary>Backrooms mode: a wall that isn't there, instead of a door.</summary>
        public Pose? Hole { get; protected set; }
        /// <summary>Backrooms mode: big switches on the walls you have to pull (PowerMap).</summary>
        public readonly List<Pose> Levers = new List<Pose>();
        /// <summary>What grows here instead of grass (Meadow.cs): the name of the model, or nothing.</summary>
        /// <summary>Its grass is greener than anywhere else.</summary>
        public bool Lush { get; protected set; }
        public string Crop { get; protected set; }
        public readonly Dictionary<string, Pose> BoardSpots = new Dictionary<string, Pose>();
        public bool AllowPickaxe { get; protected set; }
        /// <summary>King of the Hill moves between these.</summary>
        public readonly List<Vector3> HillSpots = new List<Vector3>();
        /// <summary>War: where the reds and the blues start. The flags are the hills.</summary>
        public readonly List<Vector3> Camps = new List<Vector3>();
        /// <summary>Ways up for the bots in Don't Splash, lowest step first.</summary>
        public readonly List<Vector3[]> ClimbPaths = new List<Vector3[]>();
        /// <summary>Russian Roulette chairs: feet position, facing the table.</summary>
        public readonly List<Pose> Seats = new List<Pose>();
        /// <summary>Sandbox: where the parked cars are. They're real ones there (Car.cs).</summary>
        public readonly List<Pose> Parking = new List<Pose>();
        public struct Parked { public SpawnItem Item; public Pose At; }
        /// <summary>Other things to ride that stand here in the Sandbox.</summary>
        public readonly List<Parked> Garage = new List<Parked>();
        /// <summary>Does it get dark here?</summary>
        public virtual bool Nights => false;
        /// <summary>Can you fly here? (Not over New York.)</summary>
        public virtual bool Planes => true;
        protected void Leave(SpawnItem item, Vector3 pos, float yaw) => Garage.Add(new Parked { Item = item, At = new Pose(pos, Quaternion.Euler(0, yaw, 0)) });
        /// <summary>A boat on the water: one you can drive where things can be driven, otherwise it only floats there.</summary>
        protected void Moor(SpawnItem boat, float x, float z, float yaw) { var at = new Vector3(x, OpenSea ?? 0f, z); if (Garaged) Leave(boat, at, yaw); else Prop(Rides.Get(boat).Model, at, yaw, false); }
        /// <summary>A bus stop: where people stand and wait.</summary>
        public struct Stop { public Vector3 Wait, Out; }
        public readonly List<Stop> Stops = new List<Stop>();
        /// <summary>A shelter with its open side towards the road; monkeys wait here for the bus.</summary>
        protected void BusStop(Vector3 at, float yaw) { NoNav(Prop("BusStop", at, yaw)); Stops.Add(new Stop { Wait = at + Quaternion.Euler(0, yaw, 0) * new Vector3(1.9f, 0.05f, 0.7f), Out = Quaternion.Euler(0, yaw, 0) * Vector3.forward }); }
        /// <summary>On before a map is built for a mode where you can take what's parked there.</summary>
        public static bool Garaged;
        /// <summary>A double-decker: one you can drive where things can be driven, otherwise it only stands there.</summary>
        protected void Decker(Vector3 at, float yaw) { if (Garaged) Leave(SpawnItem.Bus, at + Vector3.up * 0.06f, yaw); else NoNav(Prop("Bus", at, yaw)); }
        /// <summary>Don't Splash: water height at the start and at the end.</summary>
        /// <summary>Close your hand on the ground here and you have a snowball.</summary>
        public bool Snowy { get; protected set; }
        public float WaterFrom { get; protected set; } = -0.6f;
        public float WaterTo { get; protected set; } = 9f;
        /// <summary>Middle of the action; people face this way when a round starts.</summary>
        public Vector3 Centre { get; protected set; }
        /// <summary>Fall below this and you're put back on the map.</summary>
        public float FallY { get; protected set; } = -40f;
        /// <summary>How high the sea is, on maps where you can swim in it and boats float.</summary>
        public float? OpenSea { get; protected set; }
        /// <summary>...or you aren't: here falling off kills you.</summary>
        public bool Deadly { get; protected set; }
        /// <summary>A particle accelerator runs through here (Modes/Collider.cs).</summary>
        public TubeSpec Tube { get; protected set; }
        /// <summary>How far a plane may go: a circle round the middle of the map, and how high over it.</summary>
        public Vector3 Middle { get; private set; }
        public float Wide { get; private set; } = 60f;
        public float High { get; protected set; } = 55f;
        protected float PlaneRoom = 45f;
        /// <summary>How far you can see.</summary>
        protected float Far = 400f;
        void Measure()
        {
            var b = new Bounds(Spawn.position, Vector3.one * 10f);
            foreach (var s in RunnerSpawns) b.Encapsulate(s);
            foreach (var s in MonsterSpawns) b.Encapsulate(s);
            foreach (var s in ItemSpots) b.Encapsulate(s);
            Middle = new Vector3(b.center.x, Spawn.position.y, b.center.z);
            Wide = Mathf.Max(b.extents.x, b.extents.z) + PlaneRoom;
        }

        /// <summary>On a very big map bots only need to know their way round part of it (or a coarser picture of it).</summary>
        protected Bounds? Roam, Roam2;
        protected float RoamDetail = 0.1667f;

        /// <summary>1 = Earth.</summary>
        public float Gravity { get; protected set; } = 1f;

        /// <summary>How tall the grass stands (1 = up to your wrist, 0 = none).</summary>
        protected float Blades = 1f;

        // Mood
        protected Color Sky = new Color(0.55f, 0.78f, 0.95f);
        /// <summary>The same for the lights: from in a cave the world outside keeps its own (MapLights).</summary>
        public Color Daylight => Ambient;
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
        /// <summary>How much grip tyres have here (1 = all of it).</summary>
        public float Slippery = 1f;
        /// <summary>Where the sun is.</summary>
        public Vector3 ToSun { get; private set; } = Vector3.up;
        /// <summary>Lower than this and you fell off.</summary>
        public float Drop = -60f;
        public Transform Dynamic { get; private set; }   // things that move or get interacted with (not static-batched)
        Walkable _walk, _walk2;
        /// <summary>Turns the lights down, makes them flicker, brings them back.</summary>
        public MapLights Lights { get; private set; }

        /// <summary>Holes in the walls, but nothing here ever comes down (New York).</summary>
        public virtual bool Stands => false;

        /// <summary>The floor breaks too, and whoever falls through it comes out of the ceiling somewhere else.</summary>
        public virtual bool Loops => false;

        public void Build() { foreach (var step in Steps()) { } }

        /// <summary>The same, one thing after another: gives back how far it is, 0 to 1.</summary>
        IEnumerable<float> Steps()
        {
            Lights = gameObject.AddComponent<MapLights>();
            Lights.Init(this);
            Geo = new GameObject("Geometry").transform;
            Geo.SetParent(transform, false);
            Dynamic = new GameObject("Dynamic").transform;
            Dynamic.SetParent(transform, false);
            yield return 0.02f;
            BuildGeometry();
            yield return 0.3f;
            Settle();
            _walk = new Walkable(transform, Roam, RoamDetail);
            if (Roam2.HasValue) { yield return 0.42f; _walk2 = new Walkable(transform, Roam2, RoamDetail); }
            if (Flood.Coming) Reef();
            yield return 0.5f;
            Join();
            Stills.Traced.Clear();
            Stills.Tracing = Game.Instance != null && this is PipesMap && Game.Instance.World.Mode == (int)GameMode.BeTheMonster;
            Stills.Merge(Geo, Lights.Painted());
            Stills.Tracing = false;
            yield return 0.65f;
            WoodWall.Forget();
            if (Stills.Keep) Wrecks.Create(this, Geo); else Wrecks.Forget();
            Stills.Kept.Clear();
            Measure();
            Life = Critters.Fill(this);
            if (!Indoors && Blades > 0f) Meadow.Create(this, Blades);
            Flood.Fill(this);
            foreach (float k in Finish()) yield return Mathf.Lerp(0.7f, 1f, k);
            Eggs.Hide(this);
        }

        /// <summary>Where the corals stand in a flood.</summary>
        public readonly List<Vector3> Reefs = new List<Vector3>();

        /// <summary>Under water things start to grow: corals, kelp and rocks along the walls, a good way apart. You swim right through them.</summary>
        void Reef()
        {
            var rng = new System.Random(4711);
            var t = UnityEngine.AI.NavMesh.CalculateTriangulation();
            if (t.indices.Length < 3) return;
            // Pick spots by how much floor there is, not by how many triangles.
            var sum = new float[t.indices.Length / 3];
            float all = 0f;
            for (int i = 0; i < sum.Length; i++)
            {
                Vector3 a = t.vertices[t.indices[i * 3]], b = t.vertices[t.indices[i * 3 + 1]], c = t.vertices[t.indices[i * 3 + 2]];
                sum[i] = all += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            }
            int want = Mathf.Clamp((int)(all / 45f), 10, 42);
            string[] paints = { "#FF6A5E", "#FF9F45", "#B66BFF", "#FF5FA8", "#4FD6C4", "#FFD75E" };
            for (int tries = 0; tries < want * 12 && Reefs.Count < want; tries++)
            {
                int at = System.Array.BinarySearch(sum, (float)rng.NextDouble() * all);
                if (at < 0) at = ~at;
                at = Mathf.Min(at, sum.Length - 1) * 3;
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                Vector3 o = t.vertices[t.indices[at]], p = o + (t.vertices[t.indices[at + 1]] - o) * u + (t.vertices[t.indices[at + 2]] - o) * v;
                bool close = (p - Spawn.position).sqrMagnitude < 9f;
                foreach (var r in Reefs) close |= (r - p).sqrMagnitude < 25f;
                RaycastHit hit;
                if (close || !Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out hit, 1.4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.8f) continue;
                Reefs.Add(hit.point);
                int n = 3 + rng.Next(3);
                for (int k = 0; k < n; k++)
                {
                    float turn = (float)rng.NextDouble() * 360f, far = k == 0 ? 0f : 0.45f + (float)rng.NextDouble() * 0.75f;
                    Vector3 w = hit.point + Quaternion.Euler(0, turn, 0) * Vector3.forward * far + Vector3.up * 0.4f;
                    RaycastHit down;
                    if (!Physics.Raycast(w, Vector3.down, out down, 1f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || down.normal.y < 0.7f) continue;
                    string what = new[] { "CoralBrain", "CoralFan", "Kelp", "CoralTubes", "Kelp", "Boulder" }[(k + rng.Next(3)) % 6];
                    Color c;
                    ColorUtility.TryParseHtmlString(paints[rng.Next(paints.Length)], out c);
                    var g = Prop(what, transform.InverseTransformPoint(down.point) - Vector3.up * 0.03f, turn, false, null, what.StartsWith("Coral") ? "Coral" : null, what.StartsWith("Coral") ? c : (Color?)null);
                    g.transform.localScale = Vector3.one * (what == "Kelp" ? 0.9f + (float)rng.NextDouble() * 0.9f : what == "Boulder" ? 0.25f + (float)rng.NextDouble() * 0.3f : 0.7f + (float)rng.NextDouble() * 0.7f);
                }
            }
        }

        /// <summary>What comes after the walls stand: things that move. In pieces, when it's a lot.</summary>
        protected virtual IEnumerable<float> Finish() { AfterBuild(); yield return 1f; }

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
            foreach (var list in new[] { RunnerSpawns, MonsterSpawns, HillSpots })
                for (int i = 0; i < list.Count; i++)
                {
                    Vector3 p = list[i];
                    for (int k = 0; k < 24 && Physics.CheckCapsule(list[i] + Vector3.up * 0.45f, list[i] + Vector3.up * 1.2f, 0.32f, Layers.WorldMask); k++)
                        list[i] = p + Quaternion.Euler(0, k * 45f, 0) * Vector3.forward * (0.6f + k / 8 * 0.6f);
                }
        }

        /// <summary>You swim here from place to place, and what hunts you does too: nothing has to be joined up on foot.</summary>
        protected virtual bool Swum => false;

        /// <summary>Everybody has to be able to get to everybody: a place that isn't joined up with where you start isn't used.</summary>
        void Join()
        {
            if (Swum) return;
            var lists = new[] { RunnerSpawns, MonsterSpawns, HillSpots };
            var names = new[] { "runner", "monster", "hill" };
            for (int k = 0; k < lists.Length; k++)
                for (int i = lists[k].Count - 1; i >= 0; i--)
                {
                    if (Walkable.Joined(Spawn.position, lists[k][i])) continue;
                    Debug.LogWarning("[Boscis] CUTOFF " + Id + " " + names[k] + " spot " + lists[k][i].ToString("F1") + " can't be walked to from the start");
                    if (lists[k].Count > 1) lists[k].RemoveAt(i);
                }
        }

        /// <summary>The small animals.</summary>
        public Critters Life { get; private set; }
        /// <summary>Where bots with nothing to do like to be (Bots/Idle.cs).</summary>
        public readonly List<Pastime> Pastimes = new List<Pastime>();

        protected abstract void BuildGeometry();
        protected virtual void AfterBuild() { }

        public void ApplyMood(Camera cam, Light sun)
        {
            // How much of the daylight is left (scary rounds, blackouts).
            float day = Lights != null ? Lights.Day : 1f;
            bool black = Lights != null && Lights.Black;
            System.Func<Color, float, Color> dark = (c, k) => new Color(c.r * k * Mathf.Lerp(0.8f, 1f, k), c.g * k * Mathf.Lerp(0.88f, 1f, k), c.b * k, c.a);
            Color sky = dark(Sky, day), fog = dark(FogColor, day), amb0 = dark(Ambient, day);
            float dusk = Lights != null && Lights.Cycle ? Lights.Dusk : 0f;
            Color glow = new Color(1f, 0.46f, 0.2f) * Mathf.Lerp(0.45f, 1f, day);
            sky = Color.Lerp(sky, new Color(0.36f, 0.3f, 0.5f), dusk * 0.5f);
            fog = Color.Lerp(fog, glow, dusk * 0.6f);
            amb0 = Color.Lerp(amb0, amb0 * new Color(1.12f, 0.92f, 0.86f), dusk);
            // The sun sinks (or comes up) and the shadows get long.
            if (Flood.On || Flood.Coming)
            {
                sky = dark(Flood.Deep, day);
                fog = dark(Color.Lerp(Flood.Deep, FogColor, 0.12f), day);
                amb0 = Color.Lerp(amb0, dark(Flood.Bright, day) * 0.75f, 0.42f);
            }
            float grey = Rain.Much;
            if (grey > 0f)
            {
                Color cloud = dark(new Color(0.44f, 0.49f, 0.54f), day);
                sky = Color.Lerp(sky, cloud, grey * 0.8f);
                fog = Color.Lerp(fog, dark(new Color(0.53f, 0.58f, 0.62f), day), grey * 0.75f);
                amb0 = Color.Lerp(amb0, amb0 * new Color(0.8f, 0.86f, 0.92f), grey);
            }
            Vector3 angles = SunAngles;
            if (dusk > 0f) angles.x = Mathf.Lerp(SunAngles.x, 7f, dusk);
            if (cam != null) { cam.backgroundColor = sky; if (cam.GetComponentInParent<PlayerRig>() != null) cam.farClipPlane = Lights != null && Lights.Under ? Mathf.Min(Far, Lights.See + 14f) : Far; }
            if (_sky == null)
            {
                var shader = Resources.Load<Shader>("Shaders/Sky");
                if (shader != null && shader.isSupported) _sky = new Material(shader) { name = "Sky" };
            }
            if (_sky != null)
            {
                Color horizon = dark(Horizon ?? (Fog ? FogColor : Color.Lerp(Sky, Color.white, 0.55f)), day);
                horizon = Color.Lerp(horizon, glow, dusk * 0.85f);
                if (Flood.Coming) horizon = fog;
                horizon = Color.Lerp(horizon, fog, grey * 0.9f);
                _sky.SetColor("_Top", sky);
                _sky.SetColor("_Horizon", horizon);
                _sky.SetColor("_Bottom", Below.HasValue ? dark(Below.Value, day) : Color.Lerp(horizon, Color.black, 0.25f));
                _sky.SetColor("_SunColor", Color.Lerp(new Color(0.75f, 0.8f, 0.95f) * Mathf.Clamp01(day * 2f), SunColor, day));
                _sky.SetVector("_SunDir", Quaternion.Euler(angles) * Vector3.back);
                _sky.SetFloat("_SunSize", SunSize);
                _sky.SetFloat("_Clouds", Mathf.Max(Clouds, grey) * Mathf.Clamp01(day * 1.2f));
                _sky.SetFloat("_Stars", black ? 0f : Mathf.Max(Stars, Mathf.Clamp01(1f - day * 2.2f)));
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
            RenderSettings.fogColor = black ? Color.black : under ? Lights.Dark : fog;
            RenderSettings.fogStartDistance = black ? 0.8f : under ? 6f : mist ? Mathf.Min(FogStart, 4f) : FogStart;
            RenderSettings.fogEndDistance = black ? Torches.Tiny + 0.5f : under ? Lights.See : mist ? Mathf.Min(FogEnd, 34f) : FogEnd;
            var g = Game.Instance;
            if (!black && g != null && g.Voted(LobbyRules.Fog))
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, dark(new Color(0.62f, 0.64f, 0.68f), day), 0.55f);
                RenderSettings.fogStartDistance = 0.4f;
                RenderSettings.fogEndDistance = 9.5f;
                if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
                if (_sky != null) foreach (var part in new[] { "_Top", "_Horizon", "_Bottom" }) _sky.SetColor(part, RenderSettings.fogColor);
                if (_sky != null) { _sky.SetFloat("_Stars", 0f); _sky.SetFloat("_Clouds", 0f); }
            }
            if (!black && Flood.Coming)
            {
                RenderSettings.fog = true;
                if (under) RenderSettings.fogColor = Color.Lerp(Lights.Dark, Flood.Deep * 0.35f, 0.6f);
                RenderSettings.fogStartDistance = Mathf.Min(RenderSettings.fogStartDistance, 1f);
                RenderSettings.fogEndDistance = Mathf.Min(RenderSettings.fogEndDistance, 36f);
            }
            if (sun != null)
            {
                sun.intensity = SunIntensity * day;
                sun.color = Color.Lerp(Color.Lerp(new Color(0.62f, 0.72f, 1f), SunColor, day), new Color(1f, 0.6f, 0.35f), dusk * 0.8f);
                sun.transform.rotation = Quaternion.Euler(angles);
                ToSun = -sun.transform.forward;
                sun.shadows = Pace.Look.Shadows && !Indoors ? LightShadows.Hard : LightShadows.None;
                sun.shadowStrength = 0.75f;
                sun.shadowBias = 0.05f;
                sun.shadowNormalBias = 0.6f;
            }
        }

        /// <summary>Where to run to when you want to be there: on a map that goes round, the nearest one of all the places that look like it.</summary>
        public virtual Vector3 Nearest(Vector3 from, Vector3 to) => to;
        /// <summary>Underground?</summary>
        public virtual bool InCave(Vector3 at) => false;
        /// <summary>It can rain here (when rain is switched on).</summary>
        public virtual bool Rains => !Indoors && Gravity >= 0.95f && System.Array.IndexOf(Dry, Id) < 0;
        static readonly string[] Dry = { "hub", "egypt", "mountain", "snowforts", "war_japan", "war_desert", "warroom", "cabin", "station", "moonbase", "saloon", "train", "volcano", "collider", "skycourse" };
        /// <summary>One of the four deep ones, or null.</summary>
        public virtual CaveZone CaveAt(Vector3 at) => null;
        /// <summary>Where the cave ends (which way is out, and how far along it): from inside, what's past it stays as light as it is.</summary>
        public virtual Vector4? CaveMouth => null;
        /// <summary>Inside solid rock: nobody belongs there (PlayerRig.OutOfRock).</summary>
        public virtual bool InRock(Vector3 at) => false;
        public float Brightness => Ambient.grayscale;
        Material _sky;

        void OnDestroy()
        {
            if (_sky != null) Destroy(_sky);
        }

        /// <summary>The next map is built in the same frame, before this one is really gone: take the walking grid away at once, or the new map's
        /// places get looked up on this one's and seem cut off.</summary>
        void OnDisable()
        {
            if (_walk != null) _walk.Remove();
            if (_walk2 != null) _walk2.Remove();
            _walk = null;
        }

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

        /// <summary>A model scaled up (rocks, trees).</summary>
        protected GameObject Solid(string model, Vector3 pos, float yaw, float scale, bool walkable = false)
        {
            var h = Prop(model, pos, yaw);
            h.transform.localScale = Vector3.one * scale;
            if (!walkable) NoNav(h);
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

        /// <summary>A model from Resources/Models placed in the map. What you can touch is the model itself (but not its leaves).</summary>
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
            if (model == "Piano") holder.AddComponent<Ivory>();
            Touchy.On(holder, model);
            if (collider)
            {
                var shell = Shapes.Shell(model, holder.transform);
                if (shell != null) holder.AddComponent<MeshCollider>().sharedMesh = shell;
            }
            return holder;
        }

        // One material per colour: sixty lockers of the same blue are drawn together.
        static readonly Dictionary<string, Material> Tints = new Dictionary<string, Material>();
        public static Material Shared(string name, Color c)
        {
            string key = name + c.ToString();
            Material m;
            if (!Tints.TryGetValue(key, out m) || m == null) Tints[key] = m = Palette.Tinted(name, c);
            return m;
        }

        /// <summary>Hills: a smooth piece of ground, in tiles so only what you look at is drawn.</summary>
        protected void Land(System.Func<float, float, float> high, float x0, float x1, float z0, float z1, float step, string mat, System.Func<float, float, float> tone = null, System.Func<float, float, bool> hole = null)
        {
            const int N = 40;
            int nx = Mathf.CeilToInt((x1 - x0) / step), nz = Mathf.CeilToInt((z1 - z0) / step);
            for (int bx = 0; bx < nx; bx += N)
                for (int bz = 0; bz < nz; bz += N)
                {
                    int w = Mathf.Min(N, nx - bx), d = Mathf.Min(N, nz - bz);
                    var v = new List<Vector3>();
                    var nn = new List<Vector3>();
                    var c = new List<Color32>();
                    var uv = new List<Vector2>(); // in metres: without it the ground is one flat colour
                    var t = new List<int>();
                    for (int k = 0; k <= d; k++)
                        for (int i = 0; i <= w; i++)
                        {
                            float x = x0 + (bx + i) * step, z = z0 + (bz + k) * step, e = step * 0.5f;
                            v.Add(new Vector3(x, high(x, z), z));
                            uv.Add(new Vector2(x, z));
                            nn.Add(new Vector3(high(x - e, z) - high(x + e, z), step, high(x, z - e) - high(x, z + e)).normalized);
                            byte g = (byte)(255f * Mathf.Clamp01(tone == null ? 1f : tone(x, z)));
                            c.Add(new Color32(g, g, g, 255));
                        }
                    for (int k = 0; k < d; k++)
                        for (int i = 0; i < w; i++)
                        {
                            int a = k * (w + 1) + i, b = a + 1, e = a + w + 1, f = e + 1;
                            if (hole != null && hole(x0 + (bx + i + 0.5f) * step, z0 + (bz + k + 0.5f) * step)) continue;
                            if ((i + k) % 2 == 0) t.AddRange(new[] { a, e, f, a, f, b }); else t.AddRange(new[] { a, e, b, b, e, f });
                        }
                    var m = new Mesh { name = "Land" };
                    m.SetVertices(v);
                    m.SetNormals(nn);
                    m.SetColors(c);
                    m.SetUVs(0, uv);
                    m.SetTriangles(t, 0);
                    m.RecalculateBounds();
                    var go = new GameObject("Land") { layer = Layers.World };
                    go.transform.SetParent(Geo, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = Palette.Mat(mat);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    go.AddComponent<MeshCollider>().sharedMesh = m;
                }
        }

        /// <summary>Where the picture goes on a mesh that's made here: in metres, from the side it faces most. Without this it's one flat colour.</summary>
        public static List<Vector2> Metres(IList<Vector3> v, Vector3[] n)
        {
            var uv = new List<Vector2>(v.Count);
            for (int i = 0; i < v.Count; i++)
            {
                float x = Mathf.Abs(n[i].x), y = Mathf.Abs(n[i].y), z = Mathf.Abs(n[i].z);
                uv.Add(y >= x && y >= z ? new Vector2(v[i].x, v[i].z) : x > z ? new Vector2(v[i].z, v[i].y) : new Vector2(v[i].x, v[i].y));
            }
            return uv;
        }

        /// <summary>A shape of your own making, solid, flat or smooth: corners, and three of them for every triangle (clockwise from outside).</summary>
        protected GameObject Piece(string name, IList<Vector3> corners, IList<int> triangles, string mat, bool collider = true, bool smooth = false, Transform parent = null)
        {
            var m = new Mesh { name = name };
            var v = new List<Vector3>();
            var t = new List<int>();
            if (smooth) { v.AddRange(corners); t.AddRange(triangles); }
            else foreach (int i in triangles) { t.Add(v.Count); v.Add(corners[i]); }
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.SetUVs(0, Metres(v, m.normals));
            var go = new GameObject(name) { layer = Layers.World };
            go.transform.SetParent(parent != null ? parent : Geo, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat(mat);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = m;
            return go;
        }

        /// <summary>
        /// Pushes an outline (x = along, y = up, going round clockwise when you look along +Z) out sideways: ramps, steps, roofs, kerbs.
        /// <paramref name="yaw"/> turns it; its middle is at <paramref name="pos"/>.
        /// </summary>
        protected GameObject Extrude(string name, Vector2[] outline, Vector3 pos, float yaw, float width, string mat, bool collider = true)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var v = new List<Vector3>();
            var t = new List<int>();
            int n = outline.Length;
            float turn = 0f;
            for (int i = 0; i < n; i++) { Vector2 a = outline[i], b = outline[(i + 1) % n]; turn += a.x * b.y - b.x * a.y; }
            foreach (float z in new[] { -width / 2f, width / 2f }) foreach (var p in outline) v.Add(pos + q * new Vector3(p.x, p.y, z));
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (turn < 0f) t.AddRange(new[] { i, j + n, j, i, i + n, j + n }); else t.AddRange(new[] { i, j, j + n, i, j + n, i + n });
            }
            // The two ends: cut off one ear after the other.
            var left = Enumerable.Range(0, n).ToList();
            while (left.Count > 2)
            {
                int ear = -1;
                for (int k = 0; k < left.Count && ear < 0; k++)
                {
                    int ia = left[(k + left.Count - 1) % left.Count], ib = left[k], ic = left[(k + 1) % left.Count];
                    if (Side(outline[ia], outline[ib], outline[ic]) * turn <= 0f) continue;
                    bool free = true;
                    foreach (int o in left)
                        if (o != ia && o != ib && o != ic && Side(outline[ia], outline[ib], outline[o]) * turn > 0f && Side(outline[ib], outline[ic], outline[o]) * turn > 0f && Side(outline[ic], outline[ia], outline[o]) * turn > 0f) { free = false; break; }
                    if (free) ear = k;
                }
                if (ear < 0) ear = 0;
                int a = left[(ear + left.Count - 1) % left.Count], b = left[ear], c = left[(ear + 1) % left.Count];
                if (turn < 0f) { t.AddRange(new[] { a, b, c }); t.AddRange(new[] { a + n, c + n, b + n }); }
                else { t.AddRange(new[] { a, c, b }); t.AddRange(new[] { a + n, b + n, c + n }); }
                left.RemoveAt(ear);
            }
            return Piece(name, v, t, mat, collider);
        }
        static float Side(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        /// <summary>A pipe on posts, or the metal edge of something: skateboards slide along it.</summary>
        protected void Grind(Vector3 a, Vector3 b, float posts = 0f, float thick = 0.06f)
        {
            Vector3 d = b - a;
            var pipe = Make.Shape(PrimitiveType.Cylinder, Geo, "Rail", (a + b) * 0.5f, new Vector3(thick, d.magnitude * 0.5f, thick), "Metal", true);
            pipe.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            NoNav(pipe);
            if (posts > 0f)
                foreach (float f in new[] { 0.06f, 0.94f })
                {
                    Vector3 p = a + d * f;
                    NoNav(Make.Shape(PrimitiveType.Cylinder, Geo, "RailPost", p - Vector3.up * posts * 0.5f, new Vector3(thick * 0.9f, posts * 0.5f, thick * 0.9f), "Metal", true));
                }
            var r = new GameObject("Grind").AddComponent<Rail>();
            r.transform.SetParent(transform, false);
            r.A = transform.TransformPoint(a + Vector3.up * thick * 0.5f);
            r.B = transform.TransformPoint(b + Vector3.up * thick * 0.5f);
        }

        /// <summary>A quarter pipe: its foot is at <paramref name="pos"/> and it goes up along the way it's turned (+X), with a deck behind it and a pipe on the edge.</summary>
        protected void Quarter(Vector3 pos, float yaw, float width, float high, float round, float deck, string mat)
        {
            var line = new List<Vector2> { new Vector2(0, -0.12f) };
            float most = Mathf.Acos(Mathf.Clamp(1f - high / round, -1f, 1f));
            for (int i = 0; i <= 14; i++) { float a = most * i / 14f; line.Add(new Vector2(Mathf.Sin(a) * round, (1f - Mathf.Cos(a)) * round)); }
            float x = line[line.Count - 1].x;
            line.Add(new Vector2(x + deck, high));
            line.Add(new Vector2(x + deck, -0.12f));
            Extrude("Quarter", line.ToArray(), pos, yaw, width, mat);
            var q = Quaternion.Euler(0, yaw, 0);
            Grind(pos + q * new Vector3(x, high, -width / 2f), pos + q * new Vector3(x, high, width / 2f));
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

        /// <summary>Bots work out their way as if this isn't there: for a model that lies on top of the boxes they walk on.</summary>
        public static void Unseen(GameObject go)
        {
            var mod = go.GetComponent<NavMeshModifier>();
            if (mod == null) mod = go.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
        }

        public static GameObject NoNav(GameObject go)
        {
            // Still blocks bots, but they never walk on top of it (wall tops, ceilings, roofs).
            if (go.GetComponent<NavMeshModifier>() != null) return go;
            var mod = go.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // built-in "Not Walkable"
            return go;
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
            Prop("MineLamp", l, l.x * 50f, false).transform.localScale = Vector3.one * 1.15f;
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

        public static GameMap Create(string id) { var map = Start(id); map.Build(); return map; }
        /// <summary>Built bit by bit: go on until it's done, and there's your map.</summary>
        public static IEnumerator<float> CreateSlowly(string id, out GameMap map) { map = Start(id); return map.Steps().GetEnumerator(); }

        static GameMap Start(string id)
        {
            var go = new GameObject("Map_" + id);
            GameMap map;
            switch (id)
            {
                case "school": map = go.AddComponent<SchoolMap>(); break;
                case "parkinglot": map = go.AddComponent<ParkingLotMap>(); break;
                case "backrooms": map = go.AddComponent<BackroomsMap>(); break;
                case "backrooms_pool": map = go.AddComponent<PoolroomsMap>(); break;
                case "backrooms_pipes": map = go.AddComponent<PipesMap>(); break;
                case "backrooms_party": map = go.AddComponent<PartyLevelMap>(); break;
                case "backrooms_run": map = go.AddComponent<CheatedMap>(); break;
                case "backrooms_zone": map = go.AddComponent<ZoneMap>(); break;
                case "backrooms_power": map = go.AddComponent<PowerMap>(); break;
                case "backrooms_office": map = go.AddComponent<OfficeMap>(); break;
                case "backrooms_hotel": map = go.AddComponent<HotelMap>(); break;
                case "backrooms_dark": map = go.AddComponent<LightsOutMap>(); break;
                case "backrooms_ocean": map = go.AddComponent<DarkSeaMap>(); break;
                case "backrooms_suburbs": map = go.AddComponent<SuburbsMap>(); break;
                case "backrooms_dream": map = go.AddComponent<DreamMap>(); break;
                case "backrooms_garage": map = go.AddComponent<GarageMap>(); break;
                case "backrooms_wheat": map = go.AddComponent<WheatMap>(); break;
                case "town": map = go.AddComponent<TownMap>(); break;
                case "mineshaft": map = go.AddComponent<MineshaftMap>(); break;
                case "mall": map = go.AddComponent<MallMap>(); break;
                case "moonbase": map = go.AddComponent<MoonBaseMap>(); break;
                case "treehouse": map = go.AddComponent<TreehouseMap>(); break;
                case "rooftops": map = go.AddComponent<RooftopsMap>(); break;
                case "pirateship": map = go.AddComponent<PirateShipMap>(); break;
                case "chessboard": map = go.AddComponent<ChessBoardMap>(); break;
                case "paris": map = go.AddComponent<ParisMap>(); break;
                case "newyork": map = go.AddComponent<NewYorkMap>(); break;
                case "glasgow": map = go.AddComponent<GlasgowMap>(); break;
                case "egypt": map = go.AddComponent<EgyptMap>(); break;
                case "war_japan": map = go.AddComponent<ShrineMap>(); break;
                case "war_trench": map = go.AddComponent<TrenchMap>(); break;
                case "war_castle": map = go.AddComponent<TwoCastlesMap>(); break;
                case "war_beach": map = go.AddComponent<LandingMap>(); break;
                case "war_desert": map = go.AddComponent<DustTownMap>(); break;
                case "warroom": map = go.AddComponent<WarRoomMap>(); break;
                case "war_ancient": map = go.AddComponent<LegionMap>(); break;
                case "stadium": map = go.AddComponent<StadiumMap>(); break;
                case "mountain": map = go.AddComponent<MountainMap>(); break;
                case "raceway": map = go.AddComponent<RacewayMap>(); break;
                case "raceway_neon": map = go.AddComponent<NeonCityMap>(); break;
                case "raceway_jungle": map = go.AddComponent<JungleRunMap>(); break;
                case "raceway_ice": map = go.AddComponent<IceRingMap>(); break;
                case "hospital": map = go.AddComponent<HospitalMap>(); break;
                case "train": map = go.AddComponent<TrainMap>(); break;
                case "volcano": map = go.AddComponent<TempleMap>(); break;
                case "waterpark": map = go.AddComponent<WaterParkMap>(); break;
                case "themepark": map = go.AddComponent<ThemeParkMap>(); break;
                case "station": map = go.AddComponent<StationMap>(); break;
                case "airport": map = go.AddComponent<AirportMap>(); break;
                case "airfield": map = go.AddComponent<AirfieldMap>(); break;
                case "island": map = go.AddComponent<IslandMap>(); break;
                case "arena_dojo": map = go.AddComponent<DojoMap>(); break;
                case "arena_pit": map = go.AddComponent<PitMap>(); break;
                case "arena_yard": map = go.AddComponent<YardMap>(); break;
                case "club": map = go.AddComponent<ClubMap>(); break;
                case "wilds": map = go.AddComponent<WildsMap>(); break;
                case "cabin": map = go.AddComponent<CabinMap>(); break;
                case "highseas": map = go.AddComponent<SeaMap>(); break;
                case "sumo": map = go.AddComponent<SumoMap>(); break;
                case "skycourse": map = go.AddComponent<SkyCourseMap>(); break;
                case "beach": map = go.AddComponent<BeachMap>(); break;
                case "snowforts": map = go.AddComponent<SnowFortsMap>(); break;
                case "collider": map = go.AddComponent<ColliderMap>(); break;
                case "watertowers": map = go.AddComponent<WaterTowersMap>(); break;
                case "derby": map = go.AddComponent<DerbyMap>(); break;
                case "saloon": map = go.AddComponent<SaloonMap>(); break;
                default: map = go.AddComponent<HubMap>(); break;
            }
            return map;
        }
    }
}
