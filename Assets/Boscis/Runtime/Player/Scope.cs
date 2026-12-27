using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The sniper's scope. Bring it up to your eye (either one) and you look through it: a second camera sits on the line the bullet takes and
    /// sees a small piece of the world, and the glass shows that piece where you're looking (Shaders/Scope). It only runs while an eye is behind the glass.
    /// </summary>
    public class Scope : MonoBehaviour
    {
        /// <summary>The middle of the eyepiece, seen from the grip (tools/blender/make_props.py: Sniper), and the size of the glass.</summary>
        static readonly Vector3 Eyepiece = new Vector3(0, 0.120f, -0.0575f); // the eyepiece is closed at -0.056: the glass has to be in front of that
        const float Glass = 0.0292f, Magnifies = 5f, HalfAnEye = 0.032f;

        /// <summary>You're looking through it now.</summary>
        public static bool On { get; private set; }

        PlayerRig _rig;
        Camera _cam;
        RenderTexture _rt;
        Material _mat;
        float _shown;

        public static Scope Create(PlayerRig rig, GameObject gun)
        {
            var s = gun.AddComponent<Scope>();
            s._rig = rig;
            return s;
        }

        void Start()
        {
            _mat = new Material(Resources.Load<Shader>("Shaders/Scope")) { name = "Scope" };
            const int n = 40;
            var v = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var t = new int[n * 3];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                uv[i + 1] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                v[i + 1] = uv[i + 1] * Glass;
                t[i * 3 + 1] = i + 1;
                t[i * 3 + 2] = (i + 1) % n + 1;
            }
            var mesh = new Mesh { name = "ScopeGlass", vertices = v, uv = uv, triangles = t };
            mesh.RecalculateBounds();
            var go = new GameObject("ScopeGlass") { layer = Layers.Player };
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Eyepiece;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void MakeCamera()
        {
            _rt = Make.Picture("Scope", 640, 640);
            _mat.SetTexture("_MainTex", _rt);
            _cam = new GameObject("ScopeCamera").AddComponent<Camera>();
            _cam.transform.SetParent(_rig.transform, false);
            _cam.targetTexture = _rt;
            _cam.stereoTargetEye = StereoTargetEyeMask.None;
            _cam.cullingMask = ~((1 << Layers.HudOnly) | (1 << Layers.Player) | (1 << Layers.MirrorOnly));
            var far = new float[32];
            far[Layers.Small] = far[Layers.StillSmall] = 90f; // it brings them closer, so you'd miss them
            _cam.layerCullDistances = far;
            _cam.clearFlags = CameraClearFlags.Skybox;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 320f;
            _cam.aspect = 1f;
            _cam.allowHDR = false;
            _cam.depth = -9;
        }

        /// <summary>After the gun is in your hand, right before the frame is drawn.</summary>
        public void Aim()
        {
            if (_mat == null) return;
            var head = _rig.Camera.transform;
            float best = float.MaxValue, near = 0.15f, off = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 e = transform.InverseTransformPoint(head.position + head.right * (HalfAnEye * side)) - Eyepiece;
                float back = -e.z, aside = new Vector2(e.x, e.y).magnitude;
                // Behind the glass, and close enough to its middle to see something in it.
                float slack = On ? 1.35f : 1f;
                if (back < 0.015f || back > 0.45f * slack || aside > (Glass * 0.9f + back * 0.22f) * slack || aside >= best) continue;
                best = aside; near = back; off = aside;
            }
            On = best < 1f && Vector3.Dot(head.forward, transform.forward) > 0.7f && isActiveAndEnabled;
            _shown = Mathf.MoveTowards(_shown, On ? 1f : 0f, Time.deltaTime * 9f);
            _mat.SetFloat("_On", _shown);
            if (_shown <= 0f) { if (_cam != null) _cam.enabled = false; return; }
            if (_cam == null) MakeCamera();
            // As much of the world as fits in the glass from where your eye is, and a bit more for when it moves.
            float wide = Mathf.Clamp((Glass + Mathf.Min(off, Glass) * 0.7f) / near * 1.25f, 0.12f, 0.75f);
            _mat.SetFloat("_Wide", wide);
            var ray = _rig.AimRay;
            _cam.enabled = true;
            Afar.Zoom(3f);
            _cam.fieldOfView = 2f * Mathf.Atan(wide / Magnifies) * Mathf.Rad2Deg;
            _cam.transform.SetPositionAndRotation(ray.origin, Quaternion.LookRotation(ray.direction, transform.up));
            _cam.backgroundColor = _rig.Camera.backgroundColor;
        }

        void OnDisable() { On = false; if (_cam != null) _cam.enabled = false; }

        void OnDestroy()
        {
            On = false;
            if (_cam != null) Destroy(_cam.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_mat != null) Destroy(_mat);
        }
    }
}
