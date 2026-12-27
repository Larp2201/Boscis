using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Keeps the game smooth. Starts with what this machine should manage and, on AUTO, turns things down when frames come too slowly:
    /// 0 = everything (bumpy textures, sun shadows), 1 = without those (headsets start here), 2 and 3 = a smaller picture and less far away.
    /// The wrist menu can force FAST or PRETTY.
    /// </summary>
    public class Pace : MonoBehaviour
    {
        public static int Level { get; private set; }
        public static float Fps { get; private set; } = 72f;
        /// <summary>What's switched on right now.</summary>
        public static Core.Look Look { get; private set; }
        /// <summary>The headset: what you said, or else what its chip says.</summary>
        public static Headset On
        {
            get
            {
                string chip = SystemInfo.graphicsDeviceName;
                if (Application.platform == RuntimePlatform.Android && chip.Contains("650")) return Save.Data.Headset == (int)Headset.Pico4 ? Headset.Pico4 : Headset.Quest2; // whatever you say: that's its chip
                if (Save.Data.Headset > 0) return (Headset)Mathf.Clamp(Save.Data.Headset, 0, Core.Look.Headsets.Length - 1);
                if (!VR && Application.platform != RuntimePlatform.Android) return Headset.Pc;
                return chip.Contains("650") ? Headset.Quest2 : chip.Contains("740") ? Headset.Quest3 : Headset.Unknown;
            }
        }
        public static Core.Style Style { get { var s = (Style)Mathf.Clamp(Save.Data.Graphics, 0, 5); return Core.Look.Can(s, On) ? s : Core.Style.Epic; } }

        static readonly int Fine = Shader.PropertyToID("_BoscisFine");
        static readonly float[] Sharp = { 1f, 1f, 0.85f, 0.7f }, SmallFar = { 34f, 28f, 22f, 16f };
        static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();
        static Pace _me;
        float _time, _slow, _quiet = 4f, _look;
        int _frames;
        bool _vr;
        TextMesh _text;

        static bool VR => Game.Instance != null && Game.Instance.Player != null && Game.Instance.Player.InVR;
        static bool Browser => Application.platform == RuntimePlatform.WebGLPlayer;

        void Awake() { _me = this; }
        void Start() => Restart();

        static int Usual
        {
            get
            {
                var style = Style;
                if (style == Core.Style.Own) return 2 - Core.Look.Open(Save.Data.OwnLook).Far;
                if (style != Core.Style.Auto) return 2 - Core.Look.Of(style, On).Far;
                if (VR || Application.platform == RuntimePlatform.Android) return On == Headset.Quest2 || On == Headset.Pico4 ? 2 : On == Headset.Pc || On == Headset.PcStrong ? 0 : 1;
                return 0;
            }
        }

        /// <summary>The settings changed, or the headset went on or off.</summary>
        public static void Restart() => Set(Usual);

        /// <summary>A new map: building it takes a moment that doesn't count, and maybe this one is lighter.</summary>
        public static void NewMap()
        {
            if (_me == null) return;
            _me._quiet = 5f;
            _me._slow = 0f;
            if (Level > Usual) Set(Level - 1);
        }

        static void Set(int level)
        {
            Level = Mathf.Clamp(level, 0, 3);
            var style = Style;
            var look = style == Core.Style.Own ? Core.Look.Open(Save.Data.OwnLook) : Core.Look.Of(style, On);
            if (style == Core.Style.Auto) look = new Core.Look { Sharp = Mathf.RoundToInt(Sharp[Level] * 100f), Grass = 3 - Level, Far = Mathf.Max(0, 2 - Level), Bumps = Level == 0, Shadows = Level == 0 && Save.Data.Shadows };
            if (On == Headset.Quest2 || On == Headset.Pico4) look.Mirrors = look.Air = look.Rain = false;
            Look = look;
            Shader.SetGlobalFloat(Fine, look.Bumps ? 1f : 0f);
            Shine.Refresh();
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            // In a browser's headset the picture's size is fixed when VR starts (WebXR settings); scaling it there would only add work.
            float sharp = Browser && VR ? 1f : look.Sharp * 0.01f;
            if (urp != null && Mathf.Abs(urp.renderScale - sharp) > 0.01f) urp.renderScale = sharp;
            SubsystemManager.GetSubsystems(Displays);
            foreach (var d in Displays)
            {
                if (!d.running) continue;
                // Less detail at the edge of your view, where the lenses blur it anyway.
                float edge = Level == 0 ? 0.5f : 1f;
                d.foveatedRenderingLevel = edge;
            }
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            var cam = g.Player.Camera;
            var far = new float[32];
            far[Layers.Small] = far[Layers.StillSmall] = SmallFar[Level];
            cam.layerCullDistances = far;
            g.ApplyMood();
        }

        void Update()
        {
            if (VR != _vr) { _vr = VR; _quiet = 3f; Restart(); }
            float dt = Time.unscaledDeltaTime;
            _quiet -= dt;
            _time += dt;
            _frames++;
            if (_time < 1.5f) return;
            Fps = _frames / _time;
            _time = 0f;
            _frames = 0;
            Show();
            if (Save.Data.Graphics != 0 || _quiet > 0f || Level >= 3) return;
            float want = 60f;
            if (VR)
            {
                want = 72f;
                SubsystemManager.GetSubsystems(Displays);
                float hz;
                foreach (var d in Displays) if (d.running && d.TryGetDisplayRefreshRate(out hz) && hz > 50f) want = hz;
            }
            _slow = Fps < want * 0.86f ? _slow + 1f : Mathf.Max(0f, _slow - 0.5f);
            if (_slow < 3f) return;
            _slow = 0f;
            _quiet = 3f;
            Set(Level + 1);
        }

        void Show()
        {
            var g = Game.Instance;
            bool on = Save.Data.ShowFps && g != null && g.Player != null;
            if (_text == null)
            {
                if (!on) return;
                _text = Make.Text(g.Player.Camera.transform, "", new Vector3(-0.16f, 0.12f, 0.6f), 0.013f, new Color(0.6f, 1f, 0.6f, 0.9f));
                _text.gameObject.layer = Layers.HudOnly;
                Make.AlwaysOnTop(_text);
            }
            _text.text = on ? Mathf.RoundToInt(Fps) + " fps" : "";
        }
    }
}
