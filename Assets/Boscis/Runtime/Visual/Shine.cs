using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Boscis
{
    /// <summary>
    /// What EPIC looks like: real materials that reflect the room (a picture of everything round you, taken now and then), light that spills over,
    /// film colours; and with ray tracing also mirrors in water and wet floors, light hanging in the air, and rain (Rain.cs). The shader's half: _RICH in Surface.shader.
    /// </summary>
    public sealed class Shine : MonoBehaviour
    {
        static readonly int EnvId = Shader.PropertyToID("_BoscisEnv"), RichId = Shader.PropertyToID("_BoscisRich"), PlaneId = Shader.PropertyToID("_BoscisPlane"), PlaneTexId = Shader.PropertyToID("_BoscisPlaneTex"),
            PlaneVpId = Shader.PropertyToID("_BoscisPlaneVP"), AirId = Shader.PropertyToID("_BoscisAir"), AirColId = Shader.PropertyToID("_BoscisAirCol"), GlowAtId = Shader.PropertyToID("_BoscisGlowAt"), GlowColId = Shader.PropertyToID("_BoscisGlowCol");
        const int Glows = 6;
        static Shine _me;

        Volume _post;
        VolumeProfile _film;
        Bloom _bloom;
        ColorAdjustments _colour;
        Tonemapping _tone;
        ReflectionProbe _probe;
        Vector3 _probeAt = Vector3.one * 9999f;
        float _probeAge, _look;
        Camera _under;
        RenderTexture _pool;
        float _plane = -999f;
        readonly Vector4[] _glowAt = new Vector4[Glows], _glowCol = new Vector4[Glows];
        readonly List<Light> _near = new List<Light>();
        static GameMap Map => Game.Instance != null ? Game.Instance.Map : null;

        /// <summary>For the playtest: what's on, and the height of the mirror on the ground.</summary>
        public static string Report => _me == null || !Pace.Look.Rich ? "off" : (_me._post != null && _me._post.enabled ? "film " : "") + (_me._under != null && _me._under.enabled ? "mirror" + Mathf.RoundToInt(_me._plane * 100f) + " " : "") + (_me._probe != null ? "probe " : "") + (Rain.Falling ? "rain" : "");

        /// <summary>The settings changed (Pace).</summary>
        public static void Refresh()
        {
            var look = Pace.Look;
            if (_me == null)
            {
                Shader.DisableKeyword("_RICH");
                if (!look.Rich && !look.Bloom && !look.Grade || Game.Instance == null) return;
                _me = Game.Instance.gameObject.AddComponent<Shine>();
            }
            _me.Fit();
        }

        /// <summary>Something to read from before there's a real picture: a shader that reads nothing at all can draw nonsense.</summary>
        void Awake()
        {
            var none = new Cubemap(4, TextureFormat.RGBA32, false) { name = "NoShine" };
            var grey = new Color[16];
            for (int i = 0; i < 16; i++) grey[i] = new Color(0.12f, 0.13f, 0.14f, 1f);
            for (int f = 0; f < 6; f++) none.SetPixels(grey, (CubemapFace)f);
            none.Apply();
            Shader.SetGlobalTexture(EnvId, none);
            Shader.SetGlobalTexture(PlaneTexId, Texture2D.blackTexture);
            Shader.SetGlobalTexture("_BoscisRoof", Texture2D.blackTexture);
            QualitySettings.realtimeReflectionProbes = true;
        }

        /// <summary>In the browser the eyes are drawn one after the other into one picture, and the last step of the film effects may throw
        /// away what's there already: on some machines one eye stays black. The app draws both eyes at once and can have them.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static readonly bool Films = false;
#else
        public static readonly bool Films = true;
#endif

        void Fit()
        {
            var look = Pace.Look;
            bool rich = look.Shine || look.Mirrors || look.Air || look.Rain;
            if (rich) Shader.EnableKeyword("_RICH"); else Shader.DisableKeyword("_RICH");
            Shader.SetGlobalVector(RichId, new Vector4(look.Shine ? 1f : 0f, look.Mirrors ? 1f : 0f, look.Air ? 1f : 0f, look.Rain ? 1f : 0f));
            Rain.Allow(look.Rain);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool film = Films && (look.Bloom || look.Grade);
            if (urp != null) urp.supportsHDR = film;
            var cam = Game.Instance.Player != null ? Game.Instance.Player.Camera : null;
            if (cam != null)
            {
                cam.allowHDR = film;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = film;
            }
            if (film && _post == null)
            {
                _film = ScriptableObject.CreateInstance<VolumeProfile>();
                _bloom = _film.Add<Bloom>(true);
                _bloom.threshold.Override(0.95f); _bloom.intensity.Override(0.9f); _bloom.scatter.Override(0.62f); _bloom.maxIterations.Override(5);
                _bloom.downscale.Override(BloomDownscaleMode.Quarter);
                _colour = _film.Add<ColorAdjustments>(true);
                _tone = _film.Add<Tonemapping>(true);
                _post = gameObject.AddComponent<Volume>();
                _post.isGlobal = true;
                _post.priority = 5f;
                _post.sharedProfile = _film;
            }
            if (_post != null)
            {
                _post.enabled = film;
                _bloom.active = look.Bloom;
                _tone.active = _colour.active = look.Grade;
                _tone.mode.Override(TonemappingMode.Neutral);
                _colour.contrast.Override(11f); _colour.saturation.Override(9f); _colour.postExposure.Override(0.16f); _colour.colorFilter.Override(new Color(1f, 0.985f, 0.955f));
            }
            if (!look.Shine && _probe != null) { Destroy(_probe.gameObject); _probe = null; }
            if (!look.Mirrors) DropPool();
            _probeAge = 99f;
        }

        void DropPool()
        {
            _plane = -999f;
            Shader.SetGlobalVector(PlaneId, new Vector4(-999f, 0, 0, 0));
            if (_under != null) { Destroy(_under.gameObject); _under = null; }
            if (_pool != null) { _pool.Release(); Destroy(_pool); _pool = null; }
        }

        void OnDestroy() { DropPool(); if (_me == this) _me = null; }

        void LateUpdate()
        {
            var g = Game.Instance;
            var look = Pace.Look;
            if (!look.Rich || g == null || g.Player == null || Map == null) return;
            Vector3 eye = g.Player.Camera.transform.position;
            if (look.Shine) Picture(eye);
            if (look.Mirrors) Pool(g.Player.Camera, eye);
            _look -= Time.deltaTime;
            if (_look > 0f) return;
            _look = 0.25f;
            if (look.Air) Air(eye);
        }

        /// <summary>A picture of everything round you, for things that shine. One side per frame, and only when you've moved on.</summary>
        void Picture(Vector3 eye)
        {
            _probeAge += Time.deltaTime;
            if (_probe == null)
            {
                var go = new GameObject("Shine");
                _probe = go.AddComponent<ReflectionProbe>();
                _probe.mode = ReflectionProbeMode.Realtime;
                _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                _probe.resolution = 128;
                _probe.hdr = false;
                _probe.shadowDistance = 0f;
                _probe.nearClipPlane = 0.2f;
                _probe.farClipPlane = 120f;
                _probe.size = Vector3.one * 0.1f; // nobody picks it up by standing in it: the shader asks for it by name
                _probe.cullingMask = 1 << Layers.World | 1 << Layers.Still;
            }
            if (_probeAge < 2.5f || _probeAge < 14f && (eye - _probeAt).sqrMagnitude < 25f) return;
            _probeAge = 0f;
            _probeAt = eye;
            _probe.transform.position = eye + Vector3.up * 0.3f;
            _probe.RenderProbe();
            Shader.SetGlobalTexture(EnvId, _probe.texture);
        }

        /// <summary>The flat thing that mirrors: the sea, or the ground you're on when it's wet or shiny.</summary>
        float Height(Vector3 eye)
        {
            if (Map.OpenSea.HasValue && eye.y > Map.OpenSea.Value) { RaycastHit under; if (!Physics.Raycast(eye, Vector3.down, out under, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || under.point.y < Map.OpenSea.Value + 1.4f) return Map.OpenSea.Value; }
            RaycastHit hit;
            if (Physics.Raycast(eye, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.98f) return hit.point.y;
            return _plane;
        }

        void Pool(Camera main, Vector3 eye)
        {
            if (_under == null)
            {
                _pool = Make.Picture("Pool", 512, 512);
                var go = new GameObject("PoolCamera");
                go.transform.SetParent(transform, false);
                _under = go.AddComponent<Camera>();
                _under.targetTexture = _pool;
                _under.stereoTargetEye = StereoTargetEyeMask.None;
                _under.cullingMask = 1 << Layers.World | 1 << Layers.Still | 1 << Layers.Actor | 1 << Layers.MirrorOnly;
                _under.allowHDR = false; _under.allowMSAA = false; _under.depth = -9;
                _under.clearFlags = CameraClearFlags.Skybox;
            }
            float y = Height(eye);
            if (Mathf.Abs(y - _plane) > 0.02f) _plane = y;
            bool on = _plane > -900f && eye.y > _plane + 0.03f && main.transform.forward.y < 0.75f && !Map.InCave(eye);
            _under.enabled = on;
            Shader.SetGlobalVector(PlaneId, new Vector4(on ? _plane : -999f, 0, 0, 0));
            if (!on) return;
            // Your eye, mirrored under the ground, looking at the mirrored place: what it sees through the ground is what the ground shows.
            Vector3 f = main.transform.forward, u = main.transform.up;
            f.y = -f.y; u.y = -u.y;
            _under.transform.SetPositionAndRotation(new Vector3(eye.x, 2f * _plane - eye.y, eye.z), Quaternion.LookRotation(f, Mathf.Abs(f.y) > 0.98f ? u : Vector3.up));
            _under.ResetProjectionMatrix();
            _under.fieldOfView = 112f; _under.aspect = 1f; _under.nearClipPlane = 0.05f; _under.farClipPlane = 140f;
            Matrix4x4 view = _under.worldToCameraMatrix;
            Vector3 p = view.MultiplyPoint(new Vector3(0, _plane + 0.02f, 0)), n = view.MultiplyVector(Vector3.up).normalized;
            _under.projectionMatrix = _under.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(p, n)));
            Shader.SetGlobalMatrix(PlaneVpId, _under.projectionMatrix * view);
            Shader.SetGlobalTexture(PlaneTexId, _pool);
        }

        /// <summary>The lamps nearest to you glow in the mist, and the sun shines through it.</summary>
        void Air(Vector3 eye)
        {
            _near.Clear();
            Map.Lights.Near(eye, 26f, Glows, _near);
            for (int i = 0; i < Glows; i++)
            {
                if (i >= _near.Count) { _glowAt[i] = _glowCol[i] = Vector4.zero; continue; }
                var l = _near[i];
                Vector3 at = l.transform.position;
                float fade = Mathf.Clamp01((26f - (at - eye).magnitude) / 8f);
                _glowAt[i] = new Vector4(at.x, at.y, at.z, Mathf.Clamp(l.range * 0.55f, 1.5f, 6f));
                Color c = l.color.linear * (l.intensity * fade * 0.05f);
                _glowCol[i] = new Vector4(c.r, c.g, c.b, 0);
            }
            Shader.SetGlobalVectorArray(GlowAtId, _glowAt);
            Shader.SetGlobalVectorArray(GlowColId, _glowCol);
            bool out_ = !Map.Indoors && !Map.InCave(eye);
            float thick = (out_ ? 0.0065f : 0.011f) + (Rain.Falling ? 0.006f : 0f);
            Color mist = out_ ? Color.Lerp(RenderSettings.fogColor.linear, Color.white, 0.15f) * 0.9f : RenderSettings.ambientLight.linear * 0.7f;
            Shader.SetGlobalVector(AirId, new Vector4(thick, _plane > -900f ? _plane : eye.y - 1f, out_ ? 1f : 0f, 0f));
            Shader.SetGlobalVector(AirColId, new Vector4(mist.r, mist.g, mist.b, 0));
        }
    }
}
