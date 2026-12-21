using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum SpawnItem : byte
    {
        Crate, Barrel, Cone, Ball, Car, Bench, Tree, Lamp, Boulder, Table, Banana, Plank, Bomb, Cannon, Fern, Balloon,
        Monkey = 40, Brute, Crawler, Statue, Mimic, Wilt, OreGolem, Swarm, BunBun, Hollow,
    }

    /// <summary>What each spawnable thing looks like and weighs.</summary>
    public static class Props
    {
        public static bool IsAlive(SpawnItem i) => i >= SpawnItem.Monkey;
        public static string Label(SpawnItem i)
        {
            if (i == SpawnItem.Monkey) return "Monkey";
            if (i > SpawnItem.Monkey) return Monsters.Get((MonsterKind)(i - SpawnItem.Brute)).Name;
            return i.ToString();
        }

        /// <summary>A loose prop with colliders and physics, not registered with anyone yet.</summary>
        public static GameObject Build(SpawnItem item, Vector3 at, float yaw)
        {
            var go = new GameObject(item.ToString());
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            string model; float mass, scale = 1f;
            switch (item)
            {
                case SpawnItem.Crate: model = "Crate"; mass = 8; break;
                case SpawnItem.Barrel: model = "Barrel"; mass = 12; break;
                case SpawnItem.Cone: model = "Cone"; mass = 1; break;
                case SpawnItem.Car: model = "Car"; mass = 120; break;
                case SpawnItem.Bench: model = "Bench"; mass = 15; break;
                case SpawnItem.Tree: model = "Tree"; mass = 40; break;
                case SpawnItem.Lamp: model = "LampPost"; mass = 20; break;
                case SpawnItem.Boulder: model = "Boulder"; mass = 30; break;
                case SpawnItem.Table: model = "Table"; mass = 12; break;
                case SpawnItem.Banana: model = "Banana"; mass = 1; scale = 2.5f; break;
                case SpawnItem.Cannon: model = "RouletteCannon"; mass = 40; break;
                case SpawnItem.Fern: model = "Fern"; mass = 3; break;
                default: model = null; mass = 3; break;
            }
            if (model != null)
            {
                var m = Make.Model(model, go.transform);
                if (m != null) m.transform.localScale *= scale;
                AddBox(go);
            }
            else if (item == SpawnItem.Plank)
            {
                var p = Make.Box(go.transform, "Plank", new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.12f, 3f), "Plank");
                p.layer = Layers.World;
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
                if (item == SpawnItem.Bomb)
                {
                    Make.Shape(PrimitiveType.Cylinder, ball.transform, "Fuse", new Vector3(0, 0.56f, 0), new Vector3(0.12f, 0.1f, 0.12f), "Rope");
                    Make.Shape(PrimitiveType.Sphere, ball.transform, "Spark", new Vector3(0, 0.7f, 0), Vector3.one * 0.14f, "NightGlow");
                }
            }
            Layers.SetRecursive(go, Layers.World);
            Grabbable.Physical(go, mass);
            return go;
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

        /// <summary>A nose (0) or an arm (1+) that came off somebody. The upper bits are the fur colour.</summary>
        public static GameObject BuildPart(byte variant)
        {
            var go = new GameObject("RippedPart");
            var fur = Palette.Tinted("Fur", PartColor(variant));
            var paint = new Dictionary<string, Material> { { "Fur", fur } };
            if ((variant & 1) == 0)
            {
                var face = Palette.ModelMat("Nose");
                Make.Shape(PrimitiveType.Capsule, go.transform, "Nose", Vector3.zero, new Vector3(0.075f, 0.085f, 0.07f), "Nose").GetComponent<Renderer>().sharedMaterial = face;
                Make.Shape(PrimitiveType.Sphere, go.transform, "Tip", new Vector3(0, -0.075f, 0.012f), new Vector3(0.1f, 0.09f, 0.095f), "Nose").GetComponent<Renderer>().sharedMaterial = face;
                Make.Shape(PrimitiveType.Sphere, go.transform, "Stump", new Vector3(0, 0.075f, -0.01f), new Vector3(0.06f, 0.03f, 0.06f), "Blood");
                var c = go.AddComponent<SphereCollider>();
                c.radius = 0.075f;
            }
            else
            {
                var arm = Make.Model("ArmSeg", go.transform, paint);
                if (arm != null)
                {
                    arm.transform.localPosition = new Vector3(0, -0.02f, 0);
                    arm.transform.localScale = Vector3.Scale(arm.transform.localScale, new Vector3(0.09f, 0.42f, 0.09f));
                }
                var hand = Make.Model("HandOpen", go.transform, paint);
                if (hand != null) { hand.transform.localPosition = new Vector3(0, 0.48f, 0); hand.transform.localRotation = Quaternion.Euler(-90f, 0, 0) * hand.transform.localRotation; }
                Make.Shape(PrimitiveType.Sphere, go.transform, "Stump", new Vector3(0, -0.02f, 0), new Vector3(0.07f, 0.04f, 0.07f), "Blood");
                Make.Shape(PrimitiveType.Cylinder, go.transform, "Bone", new Vector3(0, -0.045f, 0), new Vector3(0.022f, 0.03f, 0.022f), "Bone");
                var c = go.AddComponent<CapsuleCollider>();
                c.center = new Vector3(0, 0.27f, 0);
                c.height = 0.68f;
                c.radius = 0.055f;
            }
            Layers.SetRecursive(go, Layers.World);
            Grabbable.Physical(go, (variant & 1) == 0 ? 0.3f : 1.2f);
            if (Save.Gore) go.AddComponent<Dripper>();
            return go;
        }

        public static byte PartVariant(BodyPart p, Color fur)
        {
            int r = Mathf.RoundToInt(fur.r * 3), g = Mathf.RoundToInt(fur.g * 3), b = Mathf.RoundToInt(fur.b * 3);
            return (byte)((p == BodyPart.Nose ? 0 : 1) | r << 1 | g << 3 | b << 5);
        }
        static Color PartColor(byte v) => new Color((v >> 1 & 3) / 3f, (v >> 3 & 3) / 3f, (v >> 5 & 3) / 3f);
    }
}
