using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What abilities and mods change about somebody's monkey: its size, a head like a balloon, wings, a bubble, colours, a trail, a disco, standing on its head.
    /// AvatarEffects puts it on when it's needed.
    /// </summary>
    public class AvatarPowers : MonoBehaviour
    {
        const Doing Mine = Doing.Giant | Doing.Tiny | Doing.Wings | Doing.Bubble | Doing.BigHead | Doing.Rainbow | Doing.Trail | Doing.Disco | Doing.UpsideDown;
        MonkeyAvatar _av;
        Doing _shown;
        Transform _wings, _bubble, _ball, _big;
        readonly Transform[] _wing = new Transform[2];
        readonly TrailRenderer[] _trails = new TrailRenderer[2];
        readonly List<KeyValuePair<Transform, Transform>> _moved = new List<KeyValuePair<Transform, Transform>>();
        readonly List<Vat> _heads = new List<Vat>();
        sealed class Vat { public MeshFilter Of; public Mesh Was, Now; }
        Vector3 _was;
        float _beat;

        public static void Show(MonkeyAvatar av, ref AvatarPowers p, Doing d)
        {
            d &= Mine;
            if (p == null)
            {
                if (d == Doing.None) return;
                p = av.gameObject.AddComponent<AvatarPowers>();
                p._av = av;
            }
            if (d == p._shown) return;
            var was = p._shown;
            p._shown = d;
            var t = av.transform;
            t.localScale = Vector3.one * ((d & Doing.Giant) != 0 ? 2.3f : (d & Doing.Tiny) != 0 ? 0.42f : 1f);
            p.Wing((d & Doing.Wings) != 0);
            p.Bubble((d & Doing.Bubble) != 0);
            p.Head((d & Doing.BigHead) != 0);
            p.Trail((d & Doing.Trail) != 0);
            p.Disco((d & Doing.Disco) != 0);
            if ((was & Doing.Rainbow) != 0 && (d & Doing.Rainbow) == 0) av.Repaint();
            const Doing size = Doing.Giant | Doing.Tiny;
            if ((was & size) != (d & size)) Gore.Dust(av.Body.position, Vector3.up, 16);
        }

        static void Kill(ref Transform t) { if (t != null) Destroy(t.gameObject); t = null; }

        void Wing(bool on)
        {
            if (!on) { Kill(ref _wings); return; }
            if (_wings != null) return;
            _wings = new GameObject("Wings").transform;
            _wings.SetParent(_av.Body, false);
            _wings.localPosition = new Vector3(0, -0.17f, -0.13f);
            for (int i = 0; i < 2; i++)
            {
                _wing[i] = new GameObject("Wing").transform;
                _wing[i].SetParent(_wings, false);
                _wing[i].localPosition = new Vector3(i == 0 ? -0.05f : 0.05f, 0, 0);
                _wing[i].localScale = new Vector3(i == 0 ? -1f : 1f, 1f, 1f);
                Make.Model("Wing", _wing[i]);
            }
            Layers.SetRecursive(_wings.gameObject, _av.Body.gameObject.layer);
        }

        void Bubble(bool on)
        {
            if (!on) { if (_bubble != null) Sfx.Play(Sfx.Pop, _av.Body.position); Kill(ref _bubble); return; }
            if (_bubble != null) return;
            _bubble = Gadgets.Bit(PrimitiveType.Sphere, _av.Body, new Vector3(0, -0.25f, 0), Vector3.one * 1.5f, "ClearIce");
            _bubble.gameObject.layer = _av.Body.gameObject.layer;
            Sfx.Play(Sfx.Power, _av.Body.position, 0.5f);
        }

        /// <summary>Everything above the neck, nearly twice the size. The fur is one mesh, so its top half gets blown up.</summary>
        void Head(bool on)
        {
            const float Big = 1.85f, Neck = -0.13f;
            if (!on)
            {
                foreach (var v in _heads) { if (v.Of != null && v.Of.sharedMesh == v.Now) v.Of.sharedMesh = v.Was; Destroy(v.Now); }
                _heads.Clear();
                foreach (var kv in _moved) if (kv.Key != null && kv.Value != null) kv.Key.SetParent(kv.Value, false);
                _moved.Clear();
                Kill(ref _big);
                return;
            }
            if (_big != null || _av.Body.childCount == 0) return;
            var model = _av.Body.GetChild(0);
            _big = new GameObject("BigHead").transform;
            var up = new List<Transform>();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || f.GetComponentInParent<WoundTag>(true) != null) continue;
                bool body = f.name.EndsWith("_Body") && !f.name.StartsWith("Eye") && f.sharedMesh.isReadable;
                if (!body) { up.Add(f.transform); continue; }
                var m = Instantiate(f.sharedMesh);
                var vs = m.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    Vector3 p = _av.Body.InverseTransformPoint(f.transform.TransformPoint(vs[i]));
                    float k = Mathf.Lerp(1f, Big, Mathf.SmoothStep(0f, 1f, (p.y - Neck + 0.03f) / 0.07f));
                    p = new Vector3(p.x * k, Neck + (p.y - Neck) * (p.y > Neck ? k : 1f), p.z * k);
                    vs[i] = f.transform.InverseTransformPoint(_av.Body.TransformPoint(p));
                }
                m.vertices = vs;
                m.RecalculateBounds();
                _heads.Add(new Vat { Of = f, Was = f.sharedMesh, Now = m });
                f.sharedMesh = m;
            }
            // The eyes, the nose, the hat: all on one hook that's bigger.
            _big.SetParent(model, false);
            _big.position = _av.Body.TransformPoint(new Vector3(0, Neck, 0));
            _big.rotation = model.rotation;
            var hook = new GameObject("Hook").transform;
            hook.SetParent(_big, false);
            hook.SetPositionAndRotation(model.position, model.rotation);
            _big.localScale = Vector3.one * Big;
            foreach (var t in up) if (t.parent == model) { _moved.Add(new KeyValuePair<Transform, Transform>(t, model)); t.SetParent(hook, false); }
            foreach (Transform t in _av.Body)
                if (t.name == "HatSlot" || t.name == "FaceSlot") _moved.Add(new KeyValuePair<Transform, Transform>(t, _av.Body));
            foreach (var kv in _moved)
                if (kv.Value == _av.Body)
                {
                    // Where the slot was, but blown up from the neck.
                    var local = new Vector3(kv.Key.localPosition.x, kv.Key.localPosition.y, kv.Key.localPosition.z);
                    var side = new GameObject("Slot").transform;
                    side.SetParent(_big, false);
                    side.SetPositionAndRotation(_av.Body.position, _av.Body.rotation);
                    side.position = _big.position + _av.Body.TransformVector(new Vector3(0, -Neck, 0)) * Big;
                    side.localScale = Vector3.one / Mathf.Max(0.001f, model.localScale.x);
                    kv.Key.SetParent(side, false);
                    kv.Key.localPosition = local;
                }
        }

        void Trail(bool on)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!on) { if (_trails[i] != null) Destroy(_trails[i].gameObject); _trails[i] = null; continue; }
                if (_trails[i] != null) continue;
                var go = new GameObject("Trail") { layer = Layers.Actor };
                go.transform.SetParent(i == 0 ? _av.LeftHand : _av.RightHand, false);
                var t = _trails[i] = go.AddComponent<TrailRenderer>();
                t.sharedMaterial = Palette.Mat(i == 0 ? "NeonPink" : "NeonBlue");
                t.time = 0.7f;
                t.widthCurve = AnimationCurve.Linear(0f, 0.07f, 1f, 0f);
                t.minVertexDistance = 0.05f;
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void Disco(bool on)
        {
            if (!on) { Kill(ref _ball); return; }
            if (_ball != null) return;
            _ball = new GameObject("DiscoBall").transform;
            _ball.SetParent(_av.transform, false);
            Gadgets.Bit(PrimitiveType.Sphere, _ball, Vector3.zero, Vector3.one * 0.2f, "Metal");
            string[] mats = { "NeonPink", "NeonBlue", "NeonGreen", "Yellow", "NeonPurple", "NeonOrange" };
            for (int i = 0; i < 6; i++)
            {
                var ray = new GameObject("Ray").transform;
                ray.SetParent(_ball, false);
                ray.localRotation = Quaternion.Euler(28f + i % 3 * 14f, i * 60f, 0);
                Gadgets.Bit(PrimitiveType.Cylinder, ray, new Vector3(0, 0, 1.1f), new Vector3(0.018f, 1f, 0.018f), mats[i]).localRotation = Quaternion.Euler(90f, 0, 0);
            }
        }

        void LateUpdate()
        {
            float t = Time.time;
            if (_wings != null)
            {
                float rise = (_av.Body.position.y - _was.y) / Mathf.Max(0.001f, Time.deltaTime);
                _was = _av.Body.position;
                _beat = Mathf.Lerp(_beat, rise > 0.6f ? 1f : 0.18f, 1f - Mathf.Exp(-6f * Time.deltaTime));
                float a = Mathf.Sin(t * Mathf.Lerp(2.5f, 13f, _beat)) * Mathf.Lerp(8f, 42f, _beat);
                _wing[0].localRotation = Quaternion.Euler(0, 18f, -a - 8f);
                _wing[1].localRotation = Quaternion.Euler(0, -18f, a + 8f);
            }
            if (_bubble != null) _bubble.localScale = new Vector3(1.5f + 0.05f * Mathf.Sin(t * 5f), 1.6f + 0.05f * Mathf.Cos(t * 6f), 1.5f + 0.05f * Mathf.Sin(t * 4f + 1f));
            if ((_shown & Doing.Rainbow) != 0) _av.Fur.SetColor("_BaseColor", Color.HSVToRGB(Mathf.Repeat(t * 0.35f, 1f), 0.75f, 0.95f));
            if (_ball != null) _ball.SetPositionAndRotation(_av.Body.position + Vector3.up * 0.85f * _av.transform.localScale.x, Quaternion.Euler(0, t * 70f, 0));
        }

        void OnDestroy() { foreach (var v in _heads) Destroy(v.Now); }
    }
}
