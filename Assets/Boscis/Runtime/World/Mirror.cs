using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// A real mirror: a second camera sits at your eye's reflection behind the glass and looks through the glass
    /// as if it were a window, so you see yourself (body, hat, glasses, badge) the right way round.
    /// Your own body is on a layer only mirrors draw, so you don't see it in first person.
    /// </summary>
    public class Mirror : MonoBehaviour
    {
        Camera _cam;
        RenderTexture _rt;
        Vector2 _size;

        /// <summary>A mirror whose glass is centred on <paramref name="center"/> and faces along <paramref name="facingYaw"/>.</summary>
        public static Mirror Create(Transform parent, Vector3 center, Vector2 size, float facingYaw)
        {
            var go = new GameObject("Mirror");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0, facingYaw, 0);
            var m = go.AddComponent<Mirror>();
            m.Build(size);
            return m;
        }

        void Build(Vector2 size)
        {
            _size = size;
            Make.Box(transform, "MirrorFrame", new Vector3(0, 0, -0.03f), new Vector3(size.x + 0.18f, size.y + 0.18f, 0.05f), "Wood", 0f, collider: false);
            Make.Box(transform, "MirrorTop", new Vector3(0, size.y / 2 + 0.16f, -0.02f), new Vector3(size.x * 0.5f, 0.12f, 0.07f), "Yellow", 0f, collider: false);

            int w = 640, h = Mathf.Clamp(Mathf.RoundToInt(640 * size.y / size.x), 256, 1024);
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "MirrorRT", antiAliasing = 2 };

            // The glass: a flat quad on the mirror plane, UVs matching the camera's view through it.
            var glass = new GameObject("MirrorGlass");
            glass.transform.SetParent(transform, false);
            float hx = size.x / 2, hy = size.y / 2;
            var mesh = new Mesh { name = "MirrorGlass" };
            mesh.vertices = new[] { new Vector3(-hx, -hy, 0), new Vector3(hx, -hy, 0), new Vector3(hx, hy, 0), new Vector3(-hx, hy, 0) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.triangles = new[] { 2, 3, 0, 0, 1, 2 }; // front face toward +Z (where the viewer stands)
            mesh.RecalculateBounds();
            glass.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mat = new Material(Palette.Mat("Screen"));
            mat.SetTexture("_BaseMap", _rt);
            mat.SetColor("_BaseColor", new Color(0.93f, 0.96f, 1f));
            mat.mainTexture = _rt;
            var r = glass.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var camGo = new GameObject("MirrorCamera");
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.targetTexture = _rt;
            _cam.stereoTargetEye = StereoTargetEyeMask.None;
            _cam.cullingMask = ~(1 << Layers.HudOnly);
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;
            _cam.depth = -10;
            _cam.enabled = false;

            Application.onBeforeRender += Aim;
        }

        void OnDestroy()
        {
            Application.onBeforeRender -= Aim;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        void LateUpdate() => Aim();

        /// <summary>Put the camera at your eye's reflection and make its view exactly the glass rectangle.</summary>
        void Aim()
        {
            if (_cam == null) return;
            var game = Game.Instance;
            var main = game != null && game.Player != null ? game.Player.Camera : null;
            if (main == null) { _cam.enabled = false; return; }

            Vector3 eye = main.transform.position;
            Vector3 n = transform.forward, p0 = transform.position;
            float dist = Vector3.Dot(eye - p0, n);
            bool show = dist > 0.05f && (eye - p0).sqrMagnitude < 18f * 18f && isActiveAndEnabled;
            _cam.enabled = show;
            if (!show) return;

            Vector3 reflected = eye - 2f * dist * n;
            _cam.transform.SetPositionAndRotation(reflected, transform.rotation);
            _cam.backgroundColor = main.backgroundColor;

            Vector3 local = transform.InverseTransformPoint(reflected); // z = -dist
            float d = -local.z;
            float near = Mathf.Max(0.01f, d - 0.005f);                  // clip at the glass so the wall behind doesn't block
            float k = near / d;
            float l = (-_size.x / 2 - local.x) * k, rr = (_size.x / 2 - local.x) * k;
            float b = (-_size.y / 2 - local.y) * k, t = (_size.y / 2 - local.y) * k;
            _cam.nearClipPlane = near;
            _cam.farClipPlane = 150f;
            _cam.projectionMatrix = Matrix4x4.Frustum(l, rr, b, t, near, 150f);
        }
    }
}
