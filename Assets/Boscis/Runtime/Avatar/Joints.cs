using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Knees, ankles, elbows and wrists. A monster's limb is one piece of mesh on one joint (<see cref="Anatomy"/>): here it gets bones inside,
    /// so that it bends in the middle, and legs reach for the ground: a foot that's down stays where it is while the body goes over it.
    /// </summary>
    public sealed class Joints
    {
        /// <summary>Where a limb bends, standing still, seen from the model's own origin (left ones; right ones are the mirror image).</summary>
        sealed class Bend { public Vector3 Mid, End, Tip; public float Soft; }

        static readonly Dictionary<int, Bend> All = new Dictionary<int, Bend>();
        static int Key(MonsterKind k, Limb l) => (int)k * 16 + (int)l;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Pair(MonsterKind k, Limb left, Vector3 mid, Vector3 end, Vector3 tip, float soft)
        {
            All[Key(k, left)] = new Bend { Mid = mid, End = end, Tip = tip, Soft = soft };
            var m = V(-1f, 1f, 1f);
            All[Key(k, (Limb)((int)left + 1))] = new Bend { Mid = Vector3.Scale(mid, m), End = Vector3.Scale(end, m), Tip = Vector3.Scale(tip, m), Soft = soft };
        }

        // Measured on the models (tools/blender/make_characters.py: Blender's x, y, z is -x, -z, y here).
        static void Fill()
        {
            Pair(MonsterKind.Brute, Limb.LegL, V(-0.27f, 0.52f, 0.06f), V(-0.27f, 0.13f, -0.05f), V(-0.27f, 0.04f, 0.3f), 0.11f);
            Pair(MonsterKind.Brute, Limb.ArmL, V(-0.78f, 1.08f, 0.08f), V(-0.82f, 0.52f, 0.26f), V(-0.83f, 0.2f, 0.42f), 0.11f);
            Pair(MonsterKind.Gnash, Limb.LegL, V(-0.2f, 0.52f, 0.1f), V(-0.19f, 0.24f, -0.14f), V(-0.18f, 0.03f, 0.12f), 0.055f);
            Pair(MonsterKind.Gnash, Limb.ArmL, V(-0.44f, 1.04f, -0.1f), V(-0.43f, 0.5f, 0.23f), V(-0.43f, 0.15f, 0.38f), 0.055f);
            Pair(MonsterKind.Hollow, Limb.LegL, V(-0.185f, 0.8f, 0.17f), V(-0.175f, 0.33f, -0.17f), V(-0.175f, 0.03f, 0.2f), 0.055f);
            Pair(MonsterKind.Hollow, Limb.ArmL, V(-0.475f, 1.61f, -0.11f), V(-0.5f, 0.78f, 0.25f), V(-0.5f, 0.2f, 0.37f), 0.05f);
            Pair(MonsterKind.OreGolem, Limb.LegL, V(-0.26f, 0.39f, 0.04f), V(-0.27f, 0.1f, 0.0f), V(-0.27f, 0.02f, 0.28f), 0.02f);
            Pair(MonsterKind.OreGolem, Limb.ArmL, V(-0.7f, 1.16f, 0.02f), V(-0.72f, 0.72f, 0.12f), V(-0.72f, 0.2f, 0.32f), 0.02f);
            Pair(MonsterKind.Wilt, Limb.ArmL, V(-0.35f, 1.55f, 0.02f), V(-0.6f, 1.25f, 0.2f), V(-0.45f, 0.8f, 0.62f), 0.08f);
            for (int i = 0; i < 3; i++)
            {
                float z = i == 0 ? 0.464f : i == 1 ? -0.02f : -0.504f, foot = i == 0 ? 0.6f : i == 1 ? -0.02f : -0.63f, end = i == 0 ? 0.56f : i == 1 ? -0.02f : -0.6f;
                Pair(MonsterKind.Crawler, (Limb)((int)Limb.LegL + i * 2), V(-0.6f, 1.06f, z), V(-0.8f, 0.62f, end), V(-0.94f, 0.02f, foot), 0.05f);
            }
            Pair(MonsterKind.Sporeback, Limb.LegL, V(-0.33f, 0.44f, 0.12f), V(-0.32f, 0.16f, -0.06f), V(-0.32f, 0.04f, 0.26f), 0.09f);
            Pair(MonsterKind.Sporeback, Limb.ArmL, V(-0.78f, 0.98f, -0.06f), V(-0.8f, 0.44f, 0.26f), V(-0.8f, 0.12f, 0.46f), 0.09f);
            Pair(MonsterKind.Shard, Limb.LegL, V(-0.2f, 0.66f, 0.2f), V(-0.2f, 0.36f, -0.16f), V(-0.2f, 0.02f, 0.06f), 0.015f);
            Pair(MonsterKind.Shard, Limb.ArmL, V(-0.56f, 1.3f, -0.14f), V(-0.56f, 0.86f, 0.24f), V(-0.55f, 0.18f, 0.62f), 0.015f);
            Pair(MonsterKind.Cinder, Limb.LegL, V(-0.34f, 0.5f, 0.12f), V(-0.35f, 0.14f, -0.04f), V(-0.35f, 0.03f, 0.3f), 0.05f);
            Pair(MonsterKind.Cinder, Limb.ArmL, V(-0.86f, 1.2f, -0.04f), V(-0.88f, 0.62f, 0.26f), V(-0.88f, 0.16f, 0.46f), 0.05f);
            Pair(MonsterKind.Stitches, Limb.ArmL, V(-0.47f, 1.06f, -0.1f), V(-0.5f, 0.66f, 0.14f), V(-0.5f, 0.34f, 0.3f), 0.07f);
            Pair(MonsterKind.Stitches, Limb.LegL, V(-0.21f, 0.47f, 0.07f), V(-0.2f, 0.13f, -0.05f), V(-0.2f, 0.05f, 0.2f), 0.07f);
            Pair(MonsterKind.Longneck, Limb.ArmL, V(-0.37f, 1.06f, -0.16f), V(-0.38f, 0.56f, 0.1f), V(-0.38f, 0.12f, 0.24f), 0.045f);
            Pair(MonsterKind.Longneck, Limb.LegL, V(-0.17f, 0.6f, 0.1f), V(-0.16f, 0.28f, -0.14f), V(-0.16f, 0.03f, 0.12f), 0.045f);
            Pair(MonsterKind.Clown, Limb.ArmL, V(-0.5f, 1.12f, -0.1f), V(-0.53f, 0.74f, 0.12f), V(-0.53f, 0.42f, 0.28f), 0.09f);
            Pair(MonsterKind.Clown, Limb.LegL, V(-0.21f, 0.47f, 0.06f), V(-0.21f, 0.16f, -0.04f), V(-0.23f, 0.06f, 0.3f), 0.09f);
            Pair(MonsterKind.Diver, Limb.ArmL, V(-0.51f, 1.07f, -0.09f), V(-0.54f, 0.68f, 0.14f), V(-0.54f, 0.38f, 0.3f), 0.085f);
            Pair(MonsterKind.Diver, Limb.LegL, V(-0.21f, 0.5f, 0.07f), V(-0.21f, 0.19f, -0.04f), V(-0.21f, 0.06f, 0.2f), 0.085f);
            Pair(MonsterKind.Conductor, Limb.ArmL, V(-0.36f, 1.32f, -0.13f), V(-0.37f, 0.86f, 0.1f), V(-0.37f, 0.48f, 0.24f), 0.05f);
            Pair(MonsterKind.Conductor, Limb.LegL, V(-0.15f, 0.6f, 0.06f), V(-0.15f, 0.17f, -0.07f), V(-0.15f, 0.05f, 0.18f), 0.05f);
            Pair(MonsterKind.Bacteria, Limb.ArmL, V(-0.55f, 1.56f, -0.14f), V(-0.58f, 0.88f, 0.08f), V(-0.6f, 0.2f, 0.26f), 0.035f);
            Pair(MonsterKind.Bacteria, Limb.LegL, V(-0.24f, 0.78f, 0.12f), V(-0.22f, 0.3f, -0.13f), V(-0.22f, 0.03f, 0.14f), 0.035f);
            Pair(MonsterKind.Partygoer, Limb.ArmL, V(-0.5f, 1.296f, -0.09f), V(-0.6f, 0.976f, 0.03f), V(-0.63f, 0.616f, 0.13f), 0.055f);
            Pair(MonsterKind.Partygoer, Limb.LegL, V(-0.185f, 0.63f, 0.05f), V(-0.2f, 0.2f, -0.035f), V(-0.21f, 0.05f, 0.12f), 0.055f);
            Pair(MonsterKind.Lurch, Limb.ArmL, V(-0.52f, 1.22f, -0.16f), V(-0.53f, 0.68f, 0.12f), V(-0.53f, 0.22f, 0.3f), 0.055f);
            Pair(MonsterKind.Lurch, Limb.LegL, V(-0.22f, 0.6f, 0.12f), V(-0.21f, 0.26f, -0.18f), V(-0.21f, 0.03f, 0.14f), 0.055f);
            Pair(MonsterKind.Wendigo, Limb.ArmL, V(-0.5f, 1.46f, -0.2f), V(-0.52f, 0.9f, 0.12f), V(-0.52f, 0.42f, 0.4f), 0.045f);
            Pair(MonsterKind.Wendigo, Limb.LegL, V(-0.2f, 0.72f, 0.16f), V(-0.19f, 0.34f, -0.2f), V(-0.19f, 0.03f, 0.14f), 0.045f);
            Pair(MonsterKind.Krampus, Limb.ArmL, V(-0.56f, 1.36f, -0.12f), V(-0.57f, 0.92f, 0.16f), V(-0.57f, 0.58f, 0.36f), 0.06f);
            Pair(MonsterKind.Krampus, Limb.LegL, V(-0.24f, 0.64f, 0.16f), V(-0.23f, 0.3f, -0.14f), V(-0.23f, 0.05f, 0.04f), 0.06f);
            Pair(MonsterKind.Warden, Limb.ArmL, V(-0.72f, 1.78f, -0.14f), V(-0.76f, 1.18f, 0.16f), V(-0.76f, 0.62f, 0.38f), 0.04f);
            Pair(MonsterKind.Warden, Limb.LegL, V(-0.27f, 0.74f, 0.12f), V(-0.27f, 0.22f, -0.08f), V(-0.27f, 0.05f, 0.24f), 0.04f);
        }

        /// <summary>One limb with bones in it, or null if it doesn't bend. <paramref name="on"/>: the joint it already hangs on.</summary>
        public static Joints Make(MonsterKind kind, Limb limb, Transform model, Transform on, Vector3 root, List<MeshFilter> meshes)
        {
            if (All.Count == 0) Fill();
            Bend b;
            if (!All.TryGetValue(Key(kind, limb), out b)) return null;
            var j = new Joints { _on = on, _model = model, _a = b.Mid - root, _b = b.End - b.Mid, _root = root, Tip = b.Tip };
            j._c = b.Tip - b.End;
            j._axis = Vector3.Cross(j._a, j._b).normalized;
            if (j._axis.sqrMagnitude < 0.5f) j._axis = Vector3.right;
            j._mid = Bone("Knee", on, b.Mid - root);
            j._end = Bone("Ankle", j._mid, b.End - b.Mid);
            foreach (var f in meshes)
            {
                var r = f.GetComponent<MeshRenderer>();
                if (r == null || f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
                string key = kind + "|" + limb + "|" + f.name;
                Mesh m;
                var bones = new[] { on, j._mid, j._end };
                if (!Skins.TryGetValue(key, out m) || m == null) Skins[key] = m = Skin(f.sharedMesh, model.worldToLocalMatrix * f.transform.localToWorldMatrix, root, b, f.transform, bones);
                var go = new GameObject("Skin_" + f.name) { layer = f.gameObject.layer };
                go.transform.SetParent(f.transform, false);
                var s = go.AddComponent<SkinnedMeshRenderer>();
                s.sharedMesh = m;
                s.bones = bones;
                s.sharedMaterials = r.sharedMaterials;
                s.quality = SkinQuality.Bone2;
                s.shadowCastingMode = r.shadowCastingMode;
                var box = f.sharedMesh.bounds;
                box.Expand(box.size.magnitude * 0.8f);
                s.localBounds = box;
                r.enabled = false;
            }
            return j;
        }

        static readonly Dictionary<string, Mesh> Skins = new Dictionary<string, Mesh>();

        static Transform Bone(string name, Transform on, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(on, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>The same mesh, with every corner told which bones it follows.</summary>
        static Mesh Skin(Mesh from, Matrix4x4 toModel, Vector3 root, Bend b, Transform part, Transform[] bones)
        {
            var m = Object.Instantiate(from);
            m.name = from.name;
            var v = from.vertices;
            var w = new BoneWeight[v.Length];
            var line = new[] { root, b.Mid, b.End, b.Tip };
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = toModel.MultiplyPoint3x4(v[i]);
                int near = 0;
                float best = float.MaxValue;
                for (int s = 0; s < 3; s++)
                {
                    Vector3 d = line[s + 1] - line[s];
                    float t = Mathf.Clamp01(Vector3.Dot(p - line[s], d) / Mathf.Max(1e-6f, d.sqrMagnitude)), far = (p - line[s] - d * t).sqrMagnitude;
                    if (far < best) { best = far; near = s; }
                }
                // Close to a bend it follows both bones a bit.
                int other = near;
                float share = 0f;
                for (int k = 1; k < 3; k++)
                {
                    if (near != k - 1 && near != k) continue;
                    Vector3 through = ((line[k] - line[k - 1]).normalized + (line[k + 1] - line[k]).normalized).normalized;
                    float d = Vector3.Dot(p - line[k], through);
                    if (Mathf.Abs(d) > b.Soft || (p - line[k]).magnitude > b.Soft * 4f) continue;
                    float past = Mathf.SmoothStep(0f, 1f, 0.5f + 0.5f * d / b.Soft);
                    other = near == k ? k - 1 : k;
                    share = near == k ? 1f - past : past;
                }
                w[i] = new BoneWeight { boneIndex0 = near, weight0 = 1f - share, boneIndex1 = other, weight1 = share };
            }
            m.boneWeights = w;
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * part.localToWorldMatrix;
            m.bindposes = bind;
            return m;
        }

        Transform _on, _model, _mid, _end;
        Vector3 _a, _b, _c, _axis, _root;
        /// <summary>The far end, standing still, in the model's space.</summary>
        public Vector3 Tip;
        /// <summary>From hip to ankle when it's straight.</summary>
        public float Length => _a.magnitude + _b.magnitude;
        public Vector3 Ankle => _root + _a + _b;

        /// <summary>
        /// Puts the ankle there (in the world) and the foot flat, tipped by <paramref name="pitch"/> degrees. <paramref name="stand"/>: which way the
        /// whole monster faces. The knee goes the way it's built to go.
        /// </summary>
        public void Reach(Vector3 ankle, Quaternion stand, float pitch)
        {
            float size = Mathf.Abs(_model.lossyScale.y), l1 = _a.magnitude * size, l2 = _b.magnitude * size;
            Vector3 hip = _on.position, to = ankle - hip;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.01f * size, (l1 + l2) * 0.998f);
            if (to.sqrMagnitude < 1e-6f) return;
            Vector3 dir = to.normalized, axis = Vector3.ProjectOnPlane(_model.rotation * _axis, dir).normalized;
            float bend = Mathf.Acos(Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2f * l1 * d), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 a = Quaternion.AngleAxis(-bend, axis) * dir, b = (hip + dir * d - (hip + a * l1)).normalized;
            _on.rotation = Quaternion.LookRotation(a, axis) * Quaternion.Inverse(Quaternion.LookRotation(_a, _axis));
            _mid.rotation = Quaternion.LookRotation(b, axis) * Quaternion.Inverse(Quaternion.LookRotation(_b, _axis));
            _end.rotation = stand * Quaternion.Euler(pitch, 0, 0);
        }

        /// <summary>For arms: how many degrees more (or less) the elbow and the wrist are bent than on the model.</summary>
        public void Flex(float elbow, float wrist)
        {
            _mid.localRotation = Quaternion.AngleAxis(elbow, _axis);
            _end.localRotation = Quaternion.AngleAxis(wrist, _axis);
        }

        /// <summary>Goes limp, or straight when somebody pulls at it.</summary>
        public void Ease(float elbow, float wrist, float k)
        {
            _mid.localRotation = Quaternion.Slerp(_mid.localRotation, Quaternion.AngleAxis(elbow, _axis), k);
            _end.localRotation = Quaternion.Slerp(_end.localRotation, Quaternion.AngleAxis(wrist, _axis), k);
        }
    }
}
