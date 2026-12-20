using UnityEngine;

namespace Boscis
{
    /// <summary>Builds proboscis monkey visuals (body, hands, arms) from the Blender models.</summary>
    public static class MonkeyAvatar
    {
        // Shoulder points relative to the head centre, in the avatar's facing space (+Z forward).
        public static readonly Vector3 ShoulderLeft = new Vector3(-0.16f, -0.2f, -0.02f);
        public static readonly Vector3 ShoulderRight = new Vector3(0.16f, -0.2f, -0.02f);

        /// <summary>Monkey model with its head centre at the holder's origin, facing +Z.</summary>
        public static GameObject BuildModel(Transform holder, string furOverride)
        {
            var model = Make.Model("ProboscisMonkey", holder, furOverride);
            if (model == null) return Fallback(holder, furOverride ?? "Fur");
            Make.FaceForward(model, "Nose", "Eye_Body", "Belly_Body");
            return model;
        }

        /// <summary>Simple stand-in if the model is missing.</summary>
        static GameObject Fallback(Transform holder, string fur)
        {
            var root = new GameObject("ProboscisMonkey");
            root.transform.SetParent(holder, false);
            Make.Shape(PrimitiveType.Sphere, root.transform, "Fur_Head", Vector3.zero, Vector3.one * 0.26f, fur);
            Make.Shape(PrimitiveType.Sphere, root.transform, "Fur_Body", new Vector3(0, -0.34f, 0.02f), new Vector3(0.34f, 0.44f, 0.3f), fur);
            Make.Shape(PrimitiveType.Sphere, root.transform, "Belly_Body", new Vector3(0, -0.4f, 0.08f), new Vector3(0.25f, 0.28f, 0.2f), "Belly");
            Make.Shape(PrimitiveType.Sphere, root.transform, "Face_Body", new Vector3(0, -0.01f, 0.085f), new Vector3(0.19f, 0.17f, 0.12f), "Face");
            var nose = Make.Shape(PrimitiveType.Sphere, root.transform, "Nose", new Vector3(0, -0.09f, 0.18f), new Vector3(0.1f, 0.14f, 0.09f), "Nose");
            nose.name = "Nose";
            return root;
        }

        public static GameObject BuildHand(Transform parent, bool left)
        {
            var holder = new GameObject(left ? "LeftHand" : "RightHand");
            holder.transform.SetParent(parent, false);
            var model = Make.Model("MonkeyHand", holder.transform);
            if (model == null)
            {
                Make.Shape(PrimitiveType.Sphere, holder.transform, "Limb_Hand", Vector3.zero, new Vector3(0.08f, 0.05f, 0.11f), "Limb");
            }
            else
            {
                // Point the fingers (the part of the mesh furthest from the grip) along +Z.
                var mf = model.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                {
                    Vector3 far = Vector3.zero;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        Vector3 p = holder.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                        if (p.sqrMagnitude > far.sqrMagnitude) far = p;
                    }
                    if (far.sqrMagnitude > 1e-6f)
                        model.transform.localRotation = Quaternion.FromToRotation(far.normalized, Vector3.forward) * model.transform.localRotation;
                }
            }
            holder.transform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
            foreach (var c in holder.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return holder;
        }

        public static GameObject BuildArm(Transform parent)
        {
            var arm = Make.Shape(PrimitiveType.Cylinder, parent, "Arm", Vector3.zero, Vector3.one, "Limb");
            return arm;
        }

        /// <summary>Stretch a unit cylinder between shoulder and hand.</summary>
        public static void StretchArm(Transform arm, Vector3 from, Vector3 to, float thickness = 0.07f)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.001f) { arm.gameObject.SetActive(false); return; }
            arm.gameObject.SetActive(true);
            arm.position = (from + to) * 0.5f;
            arm.rotation = Quaternion.FromToRotation(Vector3.up, d / len);
            arm.localScale = new Vector3(thickness, len * 0.5f, thickness);
        }
    }
}
