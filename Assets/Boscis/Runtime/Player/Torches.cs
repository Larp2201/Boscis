using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Everybody's head torch. There's no lamp to see on anyone's head, only the light it throws. The light is worked out in our own
    /// shader (Surface.shader), so it also shows in the mine, whose lamps are painted into the rock.
    /// Umbra swallows light: near it (and its trail) torches hardly reach anywhere.
    /// </summary>
    public class Torches : MonoBehaviour
    {
        struct Beam { public Vector3 At, Dir; public float Power, D; }
        readonly List<Beam> _beams = new List<Beam>();
        readonly Vector4[] _pos = new Vector4[4], _dir = new Vector4[4], _col = new Vector4[4];
        static readonly int Pos = Shader.PropertyToID("_BoscisTorchPos"), Dir = Shader.PropertyToID("_BoscisTorchDir"), Col = Shader.PropertyToID("_BoscisTorchColor"),
            Count = Shader.PropertyToID("_BoscisTorches"), GloomId = Shader.PropertyToID("_BoscisGloom");
        /// <summary>How far they shine. The one for a blackout is tiny, and nobody but you sees its light.</summary>
        public const float Reach = 24f, Tiny = 12f;
        static readonly Color Warm = new Color(1f, 0.95f, 0.82f);
        /// <summary>The light of the jump scare: 0..1.</summary>
        public static float Fright;
        /// <summary>How many beams are on, for the automatic playtest.</summary>
        public static int Lit { get; private set; }

        void LateUpdate()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            var cam = g.Player.Camera.transform;
            bool tiny = g.Playing == GameMode.Blackout;
            _beams.Clear();
            if (g.Player.Torch.On && !g.Player.Dead) Add(cam.position, cam.forward, cam.up, g.Player.Torch.Brightness * g.Player.TorchShake, cam.position);
            var held = tiny ? null : g.Player.Tools.Shining;
            if (held != null) InHand(held, cam.position);
            if (!tiny) foreach (var r in g.Net.Remotes)
                if (r != null && r.Here && (r.State.Doing & (ushort)Doing.Torch) != 0)
                {
                    var b = r.Avatar.Body;
                    var lamp = r.Lamp;
                    if (lamp != null) { InHand(lamp, cam.position); continue; }
                    var q = Num.U(r.State.HeadRot);
                    Add(b.position, q * Vector3.forward, q * Vector3.up, 1f, cam.position);
                }
            if (Fright > 0f) _beams.Add(new Beam { At = cam.position - cam.forward * 0.4f - cam.up * 0.5f, Dir = (cam.forward + cam.up * 0.35f).normalized, Power = 0.9f * Fright, D = -1f });
            _beams.Sort((a, b) => a.D.CompareTo(b.D));
            int n = Mathf.Min(4, _beams.Count);
            for (int i = 0; i < n; i++)
            {
                var b = _beams[i];
                float k = b.Power * FogBody.LightLeft(b.At);
                _pos[i] = new Vector4(b.At.x, b.At.y, b.At.z, (tiny ? Tiny : Reach) * Mathf.Lerp(0.18f, 1f, FogBody.LightLeft(b.At)));
                _dir[i] = new Vector4(b.Dir.x, b.Dir.y, b.Dir.z, tiny ? 0.74f : 0.8f);
                _col[i] = new Vector4(Warm.r, Warm.g, Warm.b, 0) * (tiny ? 1.25f : 2.1f) * k;
            }
            Shader.SetGlobalVectorArray(Pos, _pos);
            Shader.SetGlobalVectorArray(Dir, _dir);
            Shader.SetGlobalVectorArray(Col, _col);
            Shader.SetGlobalFloat(Count, n);
            Shader.SetGlobalVector(GloomId, FogBody.Gloom(cam.position));
            Lit = n;
        }

        /// <summary>One you hold: it shines where your fist points.</summary>
        void InHand(Transform t, Vector3 eye) => _beams.Add(new Beam { At = t.TransformPoint(0, 0.05f, 0.05f), Dir = t.forward, Power = 1.15f, D = (t.position - eye).sqrMagnitude });

        void Add(Vector3 at, Vector3 dir, Vector3 up, float power, Vector3 eye)
            => _beams.Add(new Beam { At = at + up * 0.12f, Dir = (dir - up * 0.05f).normalized, Power = power, D = (at - eye).sqrMagnitude });
    }
}
