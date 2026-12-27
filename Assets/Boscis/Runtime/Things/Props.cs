using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum SpawnItem : byte
    {
        Crate, Barrel, Cone, Ball, Car, Bench, Tree, Lamp, Boulder, Table, Banana, Plank, Bomb, Cannon, Fern, Balloon,
        GoKart, Skateboard, Ebike, Escooter, Plane, Football, Bomber, AirBomb, Supercar, Jeep, Horse,
        Trampoline, SpeedPad, BigFan, MagnetBall, Booster, Doorway, BeachBall, BowlingBall, Pin, Domino, DiscoBall, Fireworks, SmokeMachine,
        Monkey = 40, Brute, Crawler, Statue, Mimic, Wilt, OreGolem, Swarm, BunBun, Hollow, Gnash, Umbra, Sporeback, Shard, Cinder,
        Stitches, Longneck, Clown, Diver, Conductor, Bacteria, Partygoer, Wyrm, Lurch, Warden, Krampus, Wendigo, Drone, // (the last one isn't alive: the Drone ability's)
        Ramp = 70, GlassPane, Snowman, BigDuck, JellyCube, Piano, Dynamite, Fridge, Toilet, Sofa, Vending, Tank, MonsterTruck, Quad, Bus, Ufo, Airliner,
        Gnome, RubberDuck, Toaster, HotPotato, MoneyBag, BananaMoon, BarberChair, DrumKit, Jukebox, LootChest, Booth, Tent, Mannequin, // the last one is 99: from 100 on they are tools
        Tyre = 140, Pallet, Wheelchair, OldTelly, TallClock, Cooker, Boombox, StrawberryCake, Plunger, Microwave, SchoolDesk, HospitalBed, PicnicTable, AngryGnome, // (and things again)
        Speedboat = 160, Jetski, Dinghy, Swan,
    }

    /// <summary>What each spawnable thing looks like and weighs.</summary>
    public static class Props
    {
        public static bool IsAlive(SpawnItem i) => i >= SpawnItem.Monkey && i < SpawnItem.Drone;
        public static string Label(SpawnItem i)
        {
            if (i == SpawnItem.Monkey) return "Monkey";
            if (i > SpawnItem.Monkey && i < SpawnItem.Drone) return Monsters.Get((MonsterKind)(i - SpawnItem.Brute)).Name;
            switch (i)
            {
                case SpawnItem.SpeedPad: return "Speed pad";
                case SpawnItem.BigFan: return "Big fan";
                case SpawnItem.MagnetBall: return "Magnet";
                case SpawnItem.Doorway: return "Portal";
                case SpawnItem.BeachBall: return "Beach ball";
                case SpawnItem.BowlingBall: return "Bowling ball";
                case SpawnItem.Pin: return "Ten pins";
                case SpawnItem.Domino: return "Dominoes";
                case SpawnItem.DiscoBall: return "Disco ball";
                case SpawnItem.SmokeMachine: return "Smoke machine";
                case SpawnItem.GlassPane: return "Window pane";
                case SpawnItem.BigDuck: return "Massive duck";
                case SpawnItem.JellyCube: return "Jelly cube";
                case SpawnItem.Gnome: return "Garden gnome";
                case SpawnItem.RubberDuck: return "Rubber duck";
                case SpawnItem.Toaster: return "Toaster";
                case SpawnItem.HotPotato: return "Hot potato";
                case SpawnItem.MoneyBag: return "Money bag";
                case SpawnItem.BananaMoon: return "Banana moon";
                case SpawnItem.BarberChair: return "Barber's chair";
                case SpawnItem.DrumKit: return "Drum kit";
                case SpawnItem.Jukebox: return "Jukebox";
                case SpawnItem.LootChest: return "Chest";
                case SpawnItem.Booth: return "Fair stall";
                case SpawnItem.Tent: return "Tent";
                case SpawnItem.Mannequin: return "Mannequin";
                case SpawnItem.OldTelly: return "Old telly";
                case SpawnItem.TallClock: return "Grandfather clock";
                case SpawnItem.StrawberryCake: return "Cake";
                case SpawnItem.SchoolDesk: return "School desk";
                case SpawnItem.HospitalBed: return "Hospital bed";
                case SpawnItem.PicnicTable: return "Picnic table";
                case SpawnItem.AngryGnome: return "Angry gnome";
            }
            return Rides.Is(i) ? Rides.Get(i).Name : i.ToString();
        }

        static PhysicsMaterial _rubber;
        static PhysicsMaterial Rubber => _rubber != null ? _rubber : _rubber = new PhysicsMaterial("Rubber") { bounciness = 0.78f, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.6f, staticFriction = 0.6f };

        /// <summary>A loose prop with colliders and physics, not registered with anyone yet.</summary>
        public static GameObject Build(SpawnItem item, Vector3 at, float yaw)
        {
            var go = new GameObject(item.ToString());
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            if (Rides.Is(item))
            {
                Car.Dress(go, item);
                Layers.SetRecursive(go, Layers.World);
                go.transform.Find("Door").gameObject.layer = Layers.Actor;
                Grabbable.Physical(go, Rides.Get(item).Mass);
                return go;
            }
            string model; float mass, scale = 1f, round = 0f, lift = 0f;
            switch (item)
            {
                case SpawnItem.Crate: model = "Crate"; mass = 8; break;
                case SpawnItem.Barrel: model = "Barrel"; mass = 12; break;
                case SpawnItem.Cone: model = "Cone"; mass = 1; break;
                case SpawnItem.Bench: model = "Bench"; mass = 15; break;
                case SpawnItem.Tree: model = "Tree"; mass = 40; break;
                case SpawnItem.Lamp: model = "LampPost"; mass = 20; break;
                case SpawnItem.Boulder: model = "Boulder"; mass = 30; break;
                case SpawnItem.Table: model = "Table"; mass = 12; break;
                case SpawnItem.Banana: model = "Banana"; mass = 1; scale = 2.5f; break;
                case SpawnItem.Cannon: model = "RouletteCannon"; mass = 40; break;
                case SpawnItem.Fern: model = "Fern"; mass = 3; break;
                case SpawnItem.AirBomb: model = "AirBomb"; mass = 25; break;
                case SpawnItem.Trampoline: model = "Trampoline"; mass = 25; break;
                case SpawnItem.SpeedPad: model = "SpeedPad"; mass = 30; break;
                case SpawnItem.BigFan: model = "BigFan"; mass = 45; break;
                case SpawnItem.MagnetBall: model = "MagnetBall"; mass = 40; round = 0.32f; break;
                case SpawnItem.Booster: model = "Booster"; mass = 3; break;
                case SpawnItem.Doorway: model = "Doorway"; mass = 60; break;
                case SpawnItem.BeachBall: model = "BeachBall"; mass = 0.35f; round = 0.36f; break;
                case SpawnItem.BowlingBall: model = "BowlingBall"; mass = 7; round = 0.16f; break;
                case SpawnItem.Pin: model = "Pin"; mass = 0.7f; break;
                case SpawnItem.DiscoBall: model = "DiscoBall"; mass = 4; round = 0.34f; break;
                case SpawnItem.Fireworks: model = "FireworkBox"; mass = 8; break;
                case SpawnItem.SmokeMachine: model = "SmokeMachine"; mass = 6; break;
                case SpawnItem.Ramp: model = "Ramp"; mass = 60; break;
                case SpawnItem.Snowman: model = "Snowman"; mass = 10; break;
                case SpawnItem.BigDuck: model = "HatDuck"; mass = 5; scale = 6f; lift = 0.18f; break;
                case SpawnItem.Piano: model = "Piano"; mass = 70; break;
                case SpawnItem.Dynamite: model = "Dynamite"; mass = 2; break;
                case SpawnItem.Fridge: model = "Fridge"; mass = 40; break;
                case SpawnItem.Toilet: model = "Toilet"; mass = 15; break;
                case SpawnItem.Sofa: model = "HomeSofa"; mass = 30; break;
                case SpawnItem.Vending: model = "Vending"; mass = 60; break;
                case SpawnItem.Gnome: model = "Gnome"; mass = 6; break;
                case SpawnItem.RubberDuck: model = "Duck"; mass = 1; break;
                case SpawnItem.Toaster: model = "Toaster"; mass = 3; break;
                case SpawnItem.HotPotato: model = "HotPotato"; mass = 1; break;
                case SpawnItem.MoneyBag: model = "MoneyBag"; mass = 4; break;
                case SpawnItem.BananaMoon: model = "BananaMoon"; mass = 20; break;
                case SpawnItem.BarberChair: model = "BarberChair"; mass = 45; break;
                case SpawnItem.DrumKit: model = "DrumKit"; mass = 35; break;
                case SpawnItem.Jukebox: model = "Jukebox"; mass = 60; break;
                case SpawnItem.LootChest: model = "LootChest"; mass = 25; break;
                case SpawnItem.Booth: model = "Booth"; mass = 90; break;
                case SpawnItem.Tent: model = "Tent"; mass = 12; break;
                case SpawnItem.Mannequin: model = "Mannequin"; mass = 9; break;
                case SpawnItem.Tyre: model = "KitTyre"; mass = 9; break;
                case SpawnItem.Pallet: model = "KitPallet"; mass = 14; break;
                case SpawnItem.Wheelchair: model = "KitWheelchair"; mass = 13; break;
                case SpawnItem.OldTelly: model = "KitTelly"; mass = 22; break;
                case SpawnItem.TallClock: model = "KitTallClock"; mass = 38; break;
                case SpawnItem.Cooker: model = "KitStove"; mass = 40; break;
                case SpawnItem.Boombox: model = "KitBoombox"; mass = 4; break;
                case SpawnItem.StrawberryCake: model = "KitCake"; mass = 2; break;
                case SpawnItem.Plunger: model = "KitPlunger"; mass = 1; break;
                case SpawnItem.Microwave: model = "KitMicrowave"; mass = 9; break;
                case SpawnItem.SchoolDesk: model = "KitDesk"; mass = 14; break;
                case SpawnItem.HospitalBed: model = "KitBed"; mass = 34; break;
                case SpawnItem.PicnicTable: model = "KitPicnic"; mass = 45; break;
                case SpawnItem.AngryGnome: model = "KitGnome"; mass = 6; break;
                default: model = null; mass = 3; break;
            }
            if (model != null)
            {
                var m = Make.Model(model, go.transform);
                if (m != null) { m.transform.localScale *= scale; m.transform.localPosition += Vector3.up * lift; }
                // What you touch is what you see. A fern is all leaves: your hand goes into it before it feels anything.
                if (item == SpawnItem.Doorway) Frame(go);
                else if (round > 0f)
                {
                    var s = go.AddComponent<SphereCollider>();
                    s.radius = round; s.center = new Vector3(0, round, 0);
                    if (item == SpawnItem.BeachBall) s.sharedMaterial = Rubber;
                }
                else if (lift > 0f || item == SpawnItem.Dynamite || item == SpawnItem.Piano || item == SpawnItem.Vending || item == SpawnItem.Sofa) AddBox(go);
                else if (!Shapes.Fit(go, model, item == SpawnItem.Fern ? 0.6f : scale)) AddBox(go);
            }
            else if (item == SpawnItem.Plank)
            {
                var p = Make.Box(go.transform, "Plank", new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.12f, 3f), "Plank");
                p.layer = Layers.World;
                mass = 5;
            }
            else if (item == SpawnItem.Domino)
            {
                var d = Make.Box(go.transform, "Domino", new Vector3(0, 0.6f, 0), new Vector3(0.6f, 1.2f, 0.16f), "White");
                d.layer = Layers.World;
                Make.Box(go.transform, "Line", new Vector3(0, 0.6f, 0), new Vector3(0.52f, 0.02f, 0.166f), "Black");
                int n = Mathf.Abs(Mathf.RoundToInt(at.x * 7f + at.z * 13f));
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i < 1 + (n + side * 2) % 5; i++)
                    {
                        Vector3 dot = new Vector3((i % 2 - 0.5f) * 0.24f, 0.3f + side * 0.6f + (i / 2 - 0.5f) * 0.2f, 0);
                        foreach (int z in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, go.transform, "Dot", dot + new Vector3(0, 0, z * 0.08f), new Vector3(0.09f, 0.09f, 0.012f), "Black");
                    }
                mass = 6;
            }
            else if (item == SpawnItem.GlassPane)
            {
                var p = Make.Box(go.transform, "Glass", new Vector3(0, 1f, 0), new Vector3(1.4f, 1.9f, 0.03f), "Glass");
                p.layer = Layers.World;
                foreach (int s in new[] { -1, 1 }) { Make.Box(go.transform, "Post", new Vector3(s * 0.73f, 1f, 0), new Vector3(0.06f, 2f, 0.08f), "Metal"); Make.Box(go.transform, "Foot", new Vector3(s * 0.73f, 0.03f, 0), new Vector3(0.08f, 0.06f, 0.6f), "Metal"); }
                Make.Box(go.transform, "Rail", new Vector3(0, 1.98f, 0), new Vector3(1.5f, 0.05f, 0.08f), "Metal");
                mass = 12;
            }
            else if (item == SpawnItem.JellyCube)
            {
                var j = Make.Box(go.transform, "Jelly", new Vector3(0, 0.45f, 0), Vector3.one * 0.9f, "Jelly");
                j.layer = Layers.World;
                j.GetComponent<Collider>().sharedMaterial = Rubber;
                mass = 5;
            }
            else if (item == SpawnItem.Balloon)
            {
                Make.Shape(PrimitiveType.Sphere, go.transform, "Balloon", Vector3.zero, new Vector3(0.55f, 0.66f, 0.55f), "NeonPink", true);
                Make.Shape(PrimitiveType.Sphere, go.transform, "Knot", new Vector3(0, -0.34f, 0), Vector3.one * 0.07f, "NeonPink");
                Make.Shape(PrimitiveType.Cylinder, go.transform, "String", new Vector3(0, -0.75f, 0), new Vector3(0.012f, 0.4f, 0.012f), "White");
                mass = 0.3f;
            }
            else
            {
                var ball = Make.Shape(PrimitiveType.Sphere, go.transform, "Ball", new Vector3(0, 0.25f, 0), Vector3.one * 0.5f, item == SpawnItem.Bomb ? "Black" : "Red", true);
                if (item == SpawnItem.Football)
                {
                    ball.GetComponent<MeshRenderer>().enabled = false;
                    ball.transform.localPosition = new Vector3(0, StadiumMap.Ball, 0);
                    ball.transform.localScale = Vector3.one * StadiumMap.Ball * 2f;
                    var skin = Make.Model("Football", go.transform);
                    if (skin != null) skin.transform.localPosition += new Vector3(0, StadiumMap.Ball, 0);
                    mass = 0.45f;
                }
                if (item == SpawnItem.Ball || item == SpawnItem.Football) ball.GetComponent<Collider>().sharedMaterial = Rubber;
                if (item == SpawnItem.Bomb)
                {
                    Make.Shape(PrimitiveType.Cylinder, ball.transform, "Fuse", new Vector3(0, 0.56f, 0), new Vector3(0.12f, 0.1f, 0.12f), "Rope");
                    Make.Shape(PrimitiveType.Sphere, ball.transform, "Spark", new Vector3(0, 0.7f, 0), Vector3.one * 0.14f, "NightGlow");
                }
            }
            Layers.SetRecursive(go, Layers.World);
            Grabbable.Physical(go, mass);
            if (Gizmo.Does(item)) go.AddComponent<Gizmo>().Kind = item;
            if (item == SpawnItem.BeachBall) go.GetComponent<Rigidbody>().linearDamping = 0.5f;
            return go;
        }

        /// <summary>A portal is a hole: only the frame is solid.</summary>
        static void Frame(GameObject go)
        {
            foreach (var b in new[] { new Bounds(new Vector3(0, 0.06f, 0), new Vector3(1.15f, 0.12f, 0.75f)), new Bounds(new Vector3(-0.68f, 1f, 0), new Vector3(0.14f, 1.5f, 0.16f)),
                new Bounds(new Vector3(0.68f, 1f, 0), new Vector3(0.14f, 1.5f, 0.16f)), new Bounds(new Vector3(0, 1.92f, 0), new Vector3(1f, 0.15f, 0.16f)) })
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = b.center; c.size = b.size;
            }
        }

        /// <summary>Small enough to hang on your hip?</summary>
        public static bool Fits(NetThing t)
        {
            if (t == null || t.Fuse > 0f) return false;
            if (t.Kind == NetThing.Prop) return FitsProp((SpawnItem)t.Variant);
            return t.Kind == NetThing.Part && FitsPart(t.Variant);
        }
        public static bool FitsProp(SpawnItem i) => i == SpawnItem.Plunger || i == SpawnItem.StrawberryCake || i == SpawnItem.RubberDuck || i == SpawnItem.HotPotato || i == SpawnItem.MoneyBag || i == SpawnItem.Ball || i == SpawnItem.Football || i == SpawnItem.Banana || i == SpawnItem.Bomb || i == SpawnItem.Cone || i == SpawnItem.Fern || i == SpawnItem.Crate || i == SpawnItem.Plank || i == SpawnItem.BowlingBall || i == SpawnItem.BeachBall || i == SpawnItem.Pin || i == SpawnItem.Dynamite || i == SpawnItem.Booster;
        public static Piece PieceOf(ushort variant) => (Piece)(variant & 7);
        public static bool FitsPart(ushort variant) { if (Limbs.IsPiece(variant)) return MonsterPiece.Pocket(variant); var p = (Piece)(variant & 7); return p != Piece.Bottom && p != Piece.Top; }

        /// <summary>Only what it looks like, no weight and nothing to bump into, shrunk to fit in a ball of this size.</summary>
        public static GameObject Picture(PocketKind kind, ushort variant, float size)
        {
            GameObject go;
            if (kind == PocketKind.Prop) go = Build((SpawnItem)variant, Vector3.zero, 0f);
            else if (kind == PocketKind.Part) go = BuildPart(variant);
            else go = ToolBelt.BuildTool(kind == PocketKind.Gun ? ToolKind.Weapon : kind == PocketKind.SpawnGun ? ToolKind.SpawnGun : ToolKind.Pickaxe, (WeaponId)variant, ShopCatalog.Get(Save.Data.Pickaxe));
            if (go == null) return null;
            foreach (var c in go.GetComponentsInChildren<Car>()) Object.DestroyImmediate(c);
            foreach (var g in go.GetComponentsInChildren<Gizmo>()) Object.DestroyImmediate(g);
            foreach (var d in go.GetComponentsInChildren<Dripper>()) Object.DestroyImmediate(d);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var b in go.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(b);
            var bounds = Make.RenderBounds(go.transform);
            var holder = new GameObject("Picture");
            go.transform.SetParent(holder.transform, false);
            float k = Mathf.Min(1f, size / Mathf.Max(0.01f, bounds.extents.magnitude));
            go.transform.localScale = Vector3.one * k;
            go.transform.localPosition = -(bounds.center - go.transform.position) * k;
            return holder;
        }

        static void AddBox(GameObject go)
        {
            Quaternion was = go.transform.rotation;
            go.transform.rotation = Quaternion.identity;
            var b = Make.RenderBounds(go.transform);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            box.size = b.size;
            go.transform.rotation = was;
        }

        /// <summary>The kinds of piece somebody can come apart into. Top = everything above the waist, when both halves drop.</summary>
        public enum Piece : byte { Nose, Arm, Hand, Head, Bottom, Stump, Top, Side }

        public static bool IsArm(ushort variant) => Limbs.IsPiece(variant) ? MonsterPiece.Long(variant) : (Piece)(variant & 7) == Piece.Arm || (Piece)(variant & 7) == Piece.Stump;

        /// <summary>Something that came off somebody. The lowest three bits say what, the rest is the fur colour.</summary>
        public static GameObject BuildPart(ushort variant) => BuildPart(variant, Vector3.zero, Quaternion.identity);

        /// <summary>Put in its place before it gets its physics: a body that's moved afterwards jumps back to where it was made.</summary>
        public static GameObject BuildPart(ushort variant, Vector3 at, Quaternion turn)
        {
            float mass = 1.2f;
            if (Limbs.IsPiece(variant))
            {
                var limb = MonsterPiece.Build(variant, out mass);
                Layers.SetRecursive(limb, Layers.World);
                limb.transform.SetPositionAndRotation(at, turn);
                Grabbable.Physical(limb, mass);
                return limb;
            }
            var go = new GameObject("RippedPart");
            var paint = new Dictionary<string, Material> { { "Fur", Palette.Tinted("Fur", PartColor(variant)) } };
            var kind = (Piece)(variant & 7);
            if (IsFinger(variant))
            {
                // The first one of a hand, with the hand taken away.
                var rig = HandRig.Build(Make.Model("Hand", go.transform, paint));
                if (rig != null)
                {
                    rig.Set(new Curl(0.25f, 0.3f, 0.2f), true);
                    Vector3 a = rig.Knuckle(0), b = rig.Tip(0);
                    var one = Make.Find(go.transform, "Limb_Index1");
                    var turned = new GameObject("Finger").transform;
                    turned.SetParent(go.transform, false);
                    turned.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(b - a, Vector3.up));
                    var model = go.transform.GetChild(0);
                    one.SetParent(turned, true);
                    Object.DestroyImmediate(model.gameObject);
                    turned.localPosition = Vector3.zero;
                    turned.localRotation = Quaternion.identity;
                    Torn(go, new Vector3(0, 0, -(b - a).magnitude * 0.5f), Vector3.back, new Vector2(0.015f, 0.015f), paint["Fur"], "Stump", FingerPart.Of(true, 0));
                }
                var tube = go.AddComponent<CapsuleCollider>();
                tube.direction = 2;
                tube.radius = 0.016f;
                tube.height = 0.1f;
                Layers.SetRecursive(go, Layers.World);
                go.transform.SetPositionAndRotation(at, turn);
                Grabbable.Physical(go, 0.12f);
                return go;
            }
            switch (kind)
            {
                case Piece.Nose:
                {
                    // The very nose that was in the middle of the face.
                    var face = new GameObject("Body").transform;
                    face.SetParent(go.transform, false);
                    face.localPosition = new Vector3(0, 0.055f, -0.146f);
                    var m = Make.Model("ProboscisMonkey", face, paint);
                    if (m != null) foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true)) if (r.name != "Nose") Object.DestroyImmediate(r.gameObject);
                    Torn(go, new Vector3(0, 0.06f, -0.046f), Vector3.back, new Vector2(0.018f, 0.027f), null, "Stump", BodyPart.Nose);
                    var c = go.AddComponent<CapsuleCollider>();
                    c.radius = 0.045f;
                    c.height = 0.17f;
                    mass = 0.3f;
                    break;
                }
                case Piece.Hand:
                {
                    var rig = HandRig.Build(Make.Model("Hand", go.transform, paint));
                    if (rig != null) rig.Set(new Curl(0.3f, 0.45f, 0.2f), true);
                    Torn(go, new Vector3(0, 0, -0.092f), Vector3.back, new Vector2(0.036f, 0.034f), paint["Fur"]);
                    var c = go.AddComponent<BoxCollider>();
                    c.center = new Vector3(0, -0.005f, 0);
                    c.size = new Vector3(0.1f, 0.05f, 0.2f);
                    mass = 0.4f;
                    break;
                }
                case Piece.Head:
                    Slab(go.transform, paint, BodySlicer.Neck, BodySlicer.All, 0.02f);
                    go.AddComponent<SphereCollider>().radius = 0.14f;
                    if (Save.Gore) Torn(go, new Vector3(0.003f, BodySlicer.Neck - 0.02f, -0.015f), Vector3.down, new Vector2(0.15f, 0.11f), paint["Fur"]);
                    mass = 2f;
                    break;
                case Piece.Side:
                {
                    // The right half, arm and all.
                    var body = Slab(go.transform, paint, -BodySlicer.All, BodySlicer.All, BodySlicer.Middle, 1);
                    if (body != null && Save.Gore)
                    {
                        var open = Gore.Bit(body, "Split", Vector3.zero, Quaternion.identity, 1f, Inside.Flesh, paint["Fur"]);
                        open.transform.localScale = new Vector3(-1f, 1f, 1f);
                        open.AddComponent<Dripper>();
                    }
                    if (body != null)
                    {
                        var seg = Make.Model("ArmSeg", body, paint);
                        if (seg != null)
                        {
                            seg.transform.localPosition = MonkeyAvatar.ShoulderRight;
                            seg.transform.localRotation = Quaternion.Euler(0, 0, -168f) * seg.transform.localRotation;
                            seg.transform.localScale = Vector3.Scale(seg.transform.localScale, new Vector3(0.095f, 0.46f, 0.095f));
                        }
                        var palm = new GameObject("Hand").transform;
                        palm.SetParent(body, false);
                        palm.localPosition = MonkeyAvatar.ShoulderRight + new Vector3(0.1f, -0.53f, 0f);
                        palm.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.right);
                        var rig = HandRig.Build(Make.Model("Hand", palm, paint));
                        if (rig != null) rig.Set(new Curl(0.3f, 0.45f, 0.2f), true);
                    }
                    var c = go.AddComponent<CapsuleCollider>();
                    c.center = new Vector3(0.07f, 0f, 0f);
                    c.radius = 0.11f;
                    c.height = 0.68f;
                    mass = 5f;
                    break;
                }
                case Piece.Bottom:
                case Piece.Top:
                {
                    bool top = kind == Piece.Top;
                    float mid = top ? -0.12f : -0.45f;
                    if (top) Slab(go.transform, paint, BodySlicer.Waist, BodySlicer.All, mid); else Slab(go.transform, paint, -BodySlicer.All, BodySlicer.Waist, mid);
                    if (Save.Gore) Torn(go, new Vector3(0, BodySlicer.Waist - mid, 0), top ? Vector3.down : Vector3.up, new Vector2(0.144f, 0.152f), paint["Fur"], "Waist");
                    var c = go.AddComponent<CapsuleCollider>();
                    c.radius = top ? 0.15f : 0.13f;
                    c.height = top ? 0.5f : 0.28f;
                    mass = top ? 5f : 4f;
                    break;
                }
                default:
                {
                    var arm = Make.Model("ArmSeg", go.transform, paint);
                    if (arm != null)
                    {
                        arm.transform.localPosition = new Vector3(0, -0.02f, 0);
                        arm.transform.localScale = Vector3.Scale(arm.transform.localScale, new Vector3(0.09f, 0.42f, 0.09f));
                    }
                    if (kind == Piece.Arm)
                    {
                        var hand = new GameObject("Hand").transform;
                        hand.SetParent(go.transform, false);
                        var rig = HandRig.Build(Make.Model("Hand", hand, paint));
                        if (rig != null) rig.Set(new Curl(0.3f, 0.45f, 0.2f), true);
                        hand.localPosition = new Vector3(0, 0.48f, 0);
                        hand.localRotation = Quaternion.Euler(-90f, 0, 0);
                    }
                    else Torn(go, new Vector3(0, 0.395f, 0), Vector3.up, new Vector2(0.041f, 0.041f), paint["Fur"]);
                    Torn(go, new Vector3(0, -0.015f, 0), Vector3.down, new Vector2(0.045f, 0.045f), paint["Fur"]);
                    var c = go.AddComponent<CapsuleCollider>();
                    bool whole = kind == Piece.Arm;
                    c.center = new Vector3(0, whole ? 0.27f : 0.19f, 0);
                    c.height = whole ? 0.68f : 0.48f;
                    c.radius = 0.055f;
                    break;
                }
            }
            Layers.SetRecursive(go, Layers.World);
            go.transform.SetPositionAndRotation(at, turn);
            Grabbable.Physical(go, mass);
            return go;
        }

        /// <summary>Where it was torn off (just a plain dark end with gore switched off).</summary>
        static void Torn(GameObject go, Vector3 at, Vector3 outward, Vector2 wide, Material skin, string model = "Stump", BodyPart part = BodyPart.LeftArm)
        {
            if (Save.Gore) Gore.Wound(go.transform, go.transform.position + at, outward, wide, part, skin, model);
            else Make.Shape(PrimitiveType.Sphere, go.transform, "Stump", at, Vector3.one * (wide.x + wide.y), "Leather");
        }

        /// <summary>A slice of a whole monkey, from one height to another, with <paramref name="mid"/> in the middle.</summary>
        static Transform Slab(Transform parent, Dictionary<string, Material> paint, float lo, float hi, float mid, int half = 0)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(parent, false);
            body.localPosition = new Vector3(0, -mid, 0);
            var m = Make.Model("ProboscisMonkey", body, paint);
            if (m == null) return null;
            var face = Face.Build(m, null, Feeling.Dead);
            if (face != null) { face.Show(hi > BodySlicer.Neck); face.Half(half); }
            new BodySlicer(body, m).Keep(lo, hi, half);
            return body;
        }

        public static ushort PartVariant(Piece p, Color fur)
        {
            int r = Mathf.RoundToInt(Mathf.Clamp01(fur.r) * 15), g = Mathf.RoundToInt(Mathf.Clamp01(fur.g) * 15), b = Mathf.RoundToInt(Mathf.Clamp01(fur.b) * 15);
            return (ushort)((int)p | r << 3 | g << 7 | b << 11 | (p == Piece.Side ? Limbs.HalfMonkey : 0));
        }
        /// <summary>A finger: a hand with the highest bit on.</summary>
        public static ushort FingerVariant(Color fur) => (ushort)(PartVariant(Piece.Hand, fur) | Limbs.HalfMonkey);
        public static bool IsFinger(ushort v) => (v & 7) == (int)Piece.Hand && (v & Limbs.HalfMonkey) != 0;
        public static Color PartColor(ushort v) => new Color((v >> 3 & 15) / 15f, (v >> 7 & 15) / 15f, (v >> 11 & 15) / 15f);
    }
}
