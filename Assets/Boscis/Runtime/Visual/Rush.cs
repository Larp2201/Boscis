using UnityEngine;
using UnityEngine.Rendering.Universal;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Motion blur (settings: OFF, A BIT, LOTS): turn your head or go fast and the world smears a bit. Only drawn while there's something to smear.</summary>
    public sealed class Rush : MonoBehaviour
    {
        static Rush _now;
        /// <summary>How much of it there is right now, for the playtest.</summary>
        public static float Amount { get; private set; }
        public static float Most;
        static readonly int TurnId = Shader.PropertyToID("_RushTurn"), MoveId = Shader.PropertyToID("_RushMove");
        Material _mat;
        Renderer _glass;
        Quaternion _rot;
        Vector3 _pos;
        bool _known;

        public static void Refresh(PlayerRig rig)
        {
            bool on = Save.Data.MotionBlur > 0;
            if (rig == null || on == (_now != null)) return;
            var data = rig.Camera.GetUniversalAdditionalCameraData();
            data.requiresColorOption = on ? CameraOverrideOption.On : CameraOverrideOption.UsePipelineSettings;
            if (!on) { Destroy(_now.gameObject); _now = null; Amount = 0f; return; }
            _now = new GameObject("Rush").AddComponent<Rush>();
            _now.transform.SetParent(rig.Camera.transform, false);
        }

        void Awake()
        {
            var shader = Resources.Load<Shader>("Shaders/Rush");
            if (shader == null || !shader.isSupported) { Debug.LogWarning("[Boscis] no motion blur on this machine"); return; }
            _mat = new Material(shader) { name = "Rush" };
            var go = new GameObject("Glass") { layer = Layers.HudOnly };
            go.transform.SetParent(transform, false);
            var m = new Mesh { name = "Glass", vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            _glass = go.AddComponent<MeshRenderer>();
            _glass.sharedMaterial = _mat;
            _glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _glass.enabled = false;
            Application.onBeforeRender += Look;
        }

        void OnDestroy() { Application.onBeforeRender -= Look; if (_mat != null) Destroy(_mat); }

        void Look()
        {
            if (_glass == null) return;
            var t = transform;
            float dt = Mathf.Max(0.004f, Time.unscaledDeltaTime);
            var turn = Quaternion.Inverse(_rot) * t.rotation;           // from now to before, seen from the camera
            Vector3 move = Quaternion.Inverse(_rot) * (t.position - _pos);
            bool jump = !_known || move.sqrMagnitude > 9f;
            _rot = t.rotation; _pos = t.position; _known = true;
            float angle; Vector3 axis;
            turn.ToAngleAxis(out angle, out axis);
            if (angle > 180f) angle = 360f - angle;
            float fast = angle / dt / 160f + move.magnitude / dt / 9f;
            Amount = jump ? 0f : Mathf.Clamp01(fast - 0.25f);
            Most = Mathf.Max(Most, Amount);
            _glass.enabled = Amount > 0f;
            if (Amount <= 0f) return;
            // The shader thinks the way cameras do: forward is minus Z.
            var flip = Matrix4x4.Scale(new Vector3(1, 1, -1));
            _mat.SetMatrix(TurnId, flip * Matrix4x4.Rotate(turn) * flip);
            // The shutter's open for half a frame of film, however fast your headset is.
            float open = Mathf.Clamp(1f / 48f / dt, 0.4f, 2.2f) * (Save.Data.MotionBlur > 1 ? 1.5f : 0.75f) * Mathf.Clamp01(Amount * 3f);
            _mat.SetVector(MoveId, new Vector4(move.x, move.y, -move.z, open));
        }
    }
}
