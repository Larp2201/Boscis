using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// A proboscis monkey body (head centre at the holder's origin, facing +Z): fur colour, hat, glasses and
    /// VIP badge. Used for you, for bots and for other players online.
    /// </summary>
    public class MonkeyLook : MonoBehaviour
    {
        public static readonly Vector3 ShoulderLeft = new Vector3(-0.15f, -0.22f, -0.03f);
        public static readonly Vector3 ShoulderRight = new Vector3(0.15f, -0.22f, -0.03f);

        public Material FurMaterial { get; private set; }
        public Transform Nose { get; private set; }
        public GameObject Model { get; private set; }

        Transform _hatSlot, _faceSlot, _badgeSlot;
        GameObject _hat, _face, _badge;
        string _hatId, _faceId;
        bool _local;

        public static MonkeyLook Build(Transform holder, bool local, string furName = "Fur")
        {
            var look = holder.gameObject.AddComponent<MonkeyLook>();
            look._local = local;
            look.FurMaterial = new Material(Palette.Mat(furName));
            var overrides = new Dictionary<string, Material> { { "Fur", look.FurMaterial } };
            look.Model = Make.Model("ProboscisMonkey", holder, overrides);
            if (look.Model == null) look.Model = Fallback(holder, look.FurMaterial);
            Orient.FaceForward(look.Model, "Nose", "Eye_Body", "Belly_Body");
            look.Nose = Make.Find(look.Model.transform, "Nose");
            foreach (var c in look.Model.GetComponentsInChildren<Collider>()) Destroy(c);
            if (local)
                foreach (var r in look.Model.GetComponentsInChildren<Renderer>())
                {
                    string n = r.gameObject.name;
                    if (n.StartsWith("Face") || n.StartsWith("Eye") || n == "Nose") r.enabled = false;
                }

            look._hatSlot = Slot(holder, "HatSlot", new Vector3(0, 0.115f, 0.01f));
            look._faceSlot = Slot(holder, "FaceSlot", new Vector3(0, 0.03f, 0.14f));
            look._badgeSlot = Slot(holder, "BadgeSlot", new Vector3(0.07f, -0.27f, 0.155f));
            return look;
        }

        static Transform Slot(Transform holder, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(holder, false);
            t.localPosition = pos;
            return t;
        }

        static GameObject Fallback(Transform holder, Material fur)
        {
            var root = new GameObject("ProboscisMonkey");
            root.transform.SetParent(holder, false);
            var head = Make.Shape(PrimitiveType.Sphere, root.transform, "Fur_Head", Vector3.zero, Vector3.one * 0.25f, "Fur");
            head.GetComponent<Renderer>().sharedMaterial = fur;
            var body = Make.Shape(PrimitiveType.Sphere, root.transform, "Fur_Body", new Vector3(0, -0.34f, 0.02f), new Vector3(0.34f, 0.44f, 0.3f), "Fur");
            body.GetComponent<Renderer>().sharedMaterial = fur;
            Make.Shape(PrimitiveType.Sphere, root.transform, "Belly_Body", new Vector3(0, -0.4f, 0.08f), new Vector3(0.25f, 0.28f, 0.2f), "Belly");
            Make.Shape(PrimitiveType.Sphere, root.transform, "Eye_Body", new Vector3(0, 0.03f, 0.12f), new Vector3(0.1f, 0.03f, 0.02f), "Eye");
            Make.Shape(PrimitiveType.Sphere, root.transform, "Nose", new Vector3(0, -0.09f, 0.18f), new Vector3(0.1f, 0.14f, 0.09f), "Nose");
            return root;
        }

        public void Apply(Color fur, string hat, string face, bool vip)
        {
            FurMaterial.SetColor("_BaseColor", fur);
            if (_hatId != hat) { _hatId = hat; Swap(ref _hat, hat, _hatSlot); }
            if (_faceId != face) { _faceId = face; Swap(ref _face, face, _faceSlot); }
            if (vip && _badge == null)
            {
                _badge = Make.Model("VipBadge", _badgeSlot);
                if (_badge != null) Orient.FaceForwardFlat(_badge);
            }
            else if (!vip && _badge != null) { Destroy(_badge); _badge = null; }
            if (_local)
            {
                // Don't let your own hat/glasses sit in front of your eyes.
                if (_face != null) foreach (var r in _face.GetComponentsInChildren<Renderer>()) r.enabled = false;
                if (_hat != null) foreach (var r in _hat.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        static void Swap(ref GameObject current, string id, Transform slot)
        {
            if (current != null) Destroy(current);
            current = string.IsNullOrEmpty(id) ? null : Make.Model(id, slot);
            if (current == null) return;
            foreach (var c in current.GetComponentsInChildren<Collider>()) Destroy(c);
            Orient.UprightOnly(current);
            if (id == "HatPropeller") current.AddComponent<Spinner>().Target = Make.Find(current.transform, "Yellow_Prop");
        }

        public static GameObject BuildHand(Transform parent, bool left)
        {
            var holder = new GameObject(left ? "LeftHand" : "RightHand");
            holder.transform.SetParent(parent, false);
            var model = Make.Model("MonkeyHand", holder.transform);
            if (model == null)
                Make.Shape(PrimitiveType.Sphere, holder.transform, "Limb_Hand", Vector3.zero, new Vector3(0.08f, 0.05f, 0.11f), "Limb");
            else
                Orient.FarthestPointForward(model, holder.transform);
            holder.transform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
            foreach (var c in holder.GetComponentsInChildren<Collider>()) Destroy(c);
            return holder;
        }

        public static GameObject BuildArm(Transform parent)
        {
            var arm = new GameObject("Arm");
            arm.transform.SetParent(parent, false);
            arm.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Capsule.fbx");
            arm.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat("Fur");
            return arm;
        }

        /// <summary>Stretch a capsule from shoulder to hand (a slightly bent-looking monkey arm).</summary>
        public static void StretchArm(Transform arm, Vector3 from, Vector3 to, float thickness = 0.075f)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.001f) { arm.gameObject.SetActive(false); return; }
            arm.gameObject.SetActive(true);
            arm.position = (from + to) * 0.5f;
            arm.rotation = Quaternion.FromToRotation(Vector3.up, d / len);
            arm.localScale = new Vector3(thickness, len * 0.5f + thickness * 0.25f, thickness);
        }
    }

    /// <summary>Turns models so their front faces +Z and top faces +Y, whatever the FBX import did.</summary>
    public static class Orient
    {
        /// <summary>Centre of a part's mesh, in the given space.</summary>
        static bool PartCenter(Transform root, string part, Transform space, out Vector3 local)
        {
            local = Vector3.zero;
            var t = Make.Find(root, part);
            if (t == null) return false;
            var mf = t.GetComponent<MeshFilter>();
            Vector3 world = mf != null && mf.sharedMesh != null ? t.TransformPoint(mf.sharedMesh.bounds.center) : t.position;
            local = space.InverseTransformPoint(world);
            return true;
        }

        public static void FaceForward(GameObject model, string frontPart, string topPart, string bottomPart)
        {
            var root = model.transform;
            var space = root.parent;
            if (space == null) return;
            Vector3 top, bottom, front;
            if (PartCenter(root, topPart, space, out top) && PartCenter(root, bottomPart, space, out bottom))
            {
                Vector3 up = top - bottom;
                if (up.sqrMagnitude > 1e-8f && Vector3.Angle(up, Vector3.up) > 1f)
                    root.localRotation = Quaternion.FromToRotation(up.normalized, Vector3.up) * root.localRotation;
            }
            if (!PartCenter(root, frontPart, space, out front)) return;
            Vector3 fwd = front - root.localPosition;
            fwd.y = 0;
            if (fwd.sqrMagnitude < 1e-8f) return;
            float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            root.localRotation = Quaternion.Euler(0f, -yaw, 0f) * root.localRotation;
        }

        /// <summary>For models with no "front part": undo any import tilt so the model's bounds are tallest in Y.</summary>
        public static void UprightOnly(GameObject model)
        {
            // Our FBX export already gives Y-up; only fix the common 90° X tilt if it shows up.
            var b = Make.RenderBounds(model.transform);
            var parent = model.transform.parent;
            if (parent == null) return;
            Vector3 size = parent.InverseTransformVector(b.size);
            if (Mathf.Abs(size.z) > Mathf.Abs(size.y) * 2.5f && Mathf.Abs(size.x) < Mathf.Abs(size.z))
                model.transform.localRotation = Quaternion.Euler(-90f, 0, 0) * model.transform.localRotation;
        }

        /// <summary>Badges and flat things: make the thin side face +Z.</summary>
        public static void FaceForwardFlat(GameObject model)
        {
            var parent = model.transform.parent;
            if (parent == null) return;
            Vector3 size = parent.InverseTransformVector(Make.RenderBounds(model.transform).size);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            if (size.y < size.z && size.y < size.x) model.transform.localRotation = Quaternion.Euler(90f, 0, 0) * model.transform.localRotation;
            else if (size.x < size.z && size.x < size.y) model.transform.localRotation = Quaternion.Euler(0, 90f, 0) * model.transform.localRotation;
        }

        /// <summary>Point the part of the mesh furthest from the origin (fingers, gun barrel) along +Z.</summary>
        public static void FarthestPointForward(GameObject model, Transform space)
        {
            Vector3 far = Vector3.zero;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    Vector3 p = space.InverseTransformPoint(mf.transform.TransformPoint(v));
                    if (p.sqrMagnitude > far.sqrMagnitude) far = p;
                }
            }
            if (far.sqrMagnitude > 1e-6f)
                model.transform.localRotation = Quaternion.FromToRotation(far.normalized, Vector3.forward) * model.transform.localRotation;
        }
    }

    /// <summary>Spins a part (propeller hats, sandbox "spin" tool).</summary>
    public class Spinner : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Axis = Vector3.up;
        public float Speed = 720f;
        void Update() { if (Target != null) Target.Rotate(Axis, Speed * Time.deltaTime, Space.Self); }
    }
}
