using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What an ability looks like on a monkey: the Jet's thruster and flame (and it flies like a missile), Ghost, and the Iron Boscis suit.
    /// Works for you, for other players and for models in the menu.
    /// </summary>
    public class AvatarEffects : MonoBehaviour
    {
        MonkeyAvatar _avatar;
        Doing _shown;
        AvatarPowers _powers;
        /// <summary>Standing on its head, for no reason at all.</summary>
        public bool Upside { get; private set; }
        GameObject _jet, _suit;
        Transform _flame, _core;
        readonly List<Transform> _jets = new List<Transform>();
        readonly Dictionary<Renderer, Material[]> _skin = new Dictionary<Renderer, Material[]>();
        AudioSource _roar;
        float _smoke;

        public bool Missile => (_shown & Doing.Jet) != 0;
        public bool Suited => (_shown & Doing.Iron) != 0;
        public bool Ghostly => (_shown & Doing.Ghost) != 0;

        public void Init(MonkeyAvatar avatar) { _avatar = avatar; }

        public void Show(Doing d)
        {
            AvatarPowers.Show(_avatar, ref _powers, d);
            Upside = (d & Doing.UpsideDown) != 0;
            d &= Doing.Jet | Doing.Iron | Doing.Ghost | Doing.Chute;
            if (d == _shown) return;
            var was = _shown;
            _shown = d;
            Unskin();
            if ((d & Doing.Jet) != 0) Jet(); else if (_jet != null) { Destroy(_jet); _jet = null; }
            if ((d & Doing.Iron) != 0) Suit(); else if (_suit != null) { Destroy(_suit); _suit = null; _jets.Clear(); }
            if ((d & Doing.Chute) != 0) Chute(); else if (_chute != null) { Destroy(_chute.gameObject); _chute = null; }
            Skin();
            if ((d & ~was & Doing.Iron) != 0) Gore.Dust(_avatar.Body.position, Vector3.up, 12);
        }

        Transform _chute;
        float _opened;
        void Chute()
        {
            if (_chute != null) return;
            _opened = Time.time;
            _chute = new GameObject("Parachute").transform;
            _chute.SetParent(GameMap.Loose, false);
            Make.Model("Parachute", _chute);
            Layers.SetRecursive(_chute.gameObject, Layers.Actor);
            Hang();
        }

        /// <summary>It hangs over you and swings a little, whatever you look at.</summary>
        void Hang()
        {
            if (_chute == null) return;
            float open = Mathf.Clamp01((Time.time - _opened) / 0.35f), t = Time.time;
            _chute.SetPositionAndRotation(_avatar.Body.position + Vector3.down * 0.12f, Quaternion.Euler(Mathf.Sin(t * 1.3f) * 5f, _avatar.Body.eulerAngles.y, Mathf.Sin(t * 1.7f) * 5f));
            _chute.localScale = new Vector3(Mathf.Lerp(0.15f, 1f, open), Mathf.Lerp(0.5f, 1f, open), Mathf.Lerp(0.15f, 1f, open));
        }

        /// <summary>The avatar put on something else: do the paint again.</summary>
        public void Repaint() { if (_shown == Doing.None) return; Unskin(); Skin(); }

        // ---------------------------------------------------------------- paint

        void Unskin()
        {
            if (_avatar.ShotThrough > 0) _avatar.Shot.Clear(); // the holes are cut into what it wears now
            foreach (var kv in _skin) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            _skin.Clear();
        }

        void Skin()
        {
            if (!Ghostly && !Suited) return;
            if (_avatar.ShotThrough > 0) _avatar.Shot.Clear();
            foreach (var r in _avatar.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<TextMesh>() != null || r.GetComponentInParent<WoundTag>(true) != null || r.GetComponentInParent<BlobShadow>(true) != null) continue;
                if (_jet != null && r.transform.IsChildOf(_jet.transform)) continue;
                var mats = r.sharedMaterials;
                if (Ghostly) { _skin[r] = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = Palette.ModelMat("Ghost"); r.sharedMaterials = mats; continue; }
                if (_suit != null && r.transform.IsChildOf(_suit.transform)) continue;
                // The suit covers fur in red, and hands, face and belly in gold.
                string part = r.gameObject.name.Split('_')[0], mesh = r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null ? r.GetComponent<MeshFilter>().sharedMesh.name.Split('_')[0] : "";
                string p = Palette.Entries.ContainsKey(part) ? part : mesh;
                string to = p == "Fur" ? "SuitRed" : p == "Limb" || p == "Face" || p == "Belly" || p == "Nose" ? "SuitGold" : p == "EyeWhite" ? "Reactor" : p == "Eye" ? "Reactor" : null;
                if (to == null) continue;
                _skin[r] = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Palette.ModelMat(to);
                r.sharedMaterials = mats;
            }
        }

        // ---------------------------------------------------------------- the thruster

        void Jet()
        {
            if (_jet != null) return;
            _jet = new GameObject("Jet");
            _jet.transform.SetParent(_avatar.Body, false);
            _jet.transform.localPosition = new Vector3(0, -0.53f, -0.03f);
            Make.Shape(PrimitiveType.Cylinder, _jet.transform, "Pipe", new Vector3(0, -0.03f, 0), new Vector3(0.15f, 0.05f, 0.15f), "Gunmetal");
            Make.Shape(PrimitiveType.Cylinder, _jet.transform, "Ring", new Vector3(0, -0.085f, 0), new Vector3(0.19f, 0.018f, 0.19f), "Metal");
            Make.Shape(PrimitiveType.Cylinder, _jet.transform, "Nozzle", new Vector3(0, -0.12f, 0), new Vector3(0.165f, 0.03f, 0.165f), "Black");
            for (int i = 0; i < 3; i++)
            {
                var fin = Make.Box(_jet.transform, "Fin", Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, -0.03f, 0.12f), new Vector3(0.014f, 0.12f, 0.1f), "Red", i * 120f, false, 0.005f);
                fin.transform.localRotation = Quaternion.Euler(0, i * 120f, 0);
            }
            _flame = Fire(_jet.transform, new Vector3(0, -0.15f, 0), 0.15f, "Flame");
            _core = Fire(_jet.transform, new Vector3(0, -0.15f, 0), 0.08f, "FlameCore");
            Layers.SetRecursive(_jet, _avatar.Body.gameObject.layer);
            _roar = _jet.AddComponent<AudioSource>();
            _roar.clip = Sfx.JetLoop;
            _roar.loop = true;
            _roar.spatialBlend = 1f;
            _roar.volume = 0.7f;
            _roar.maxDistance = 40f;
            _roar.Play();
        }

        /// <summary>A flame pointing down: a stretched ball with its tail away from the nozzle.</summary>
        static Transform Fire(Transform on, Vector3 at, float width, string mat)
        {
            var pivot = new GameObject("Fire").transform;
            pivot.SetParent(on, false);
            pivot.localPosition = at;
            Make.Shape(PrimitiveType.Sphere, pivot, "Hot", new Vector3(0, -0.5f, 0), new Vector3(1f, 1f, 1f), mat);
            pivot.localScale = new Vector3(width, 0.3f, width);
            return pivot;
        }

        void LateUpdate() => Hang();

        void Update()
        {
            if (_jet != null)
            {
                float f = 1f + 0.25f * Mathf.Sin(Time.time * 61f) + Random.Range(-0.1f, 0.1f);
                _flame.localScale = new Vector3(0.15f, 0.62f * f, 0.15f);
                _core.localScale = new Vector3(0.085f, 0.34f * f, 0.085f);
                _smoke -= Time.deltaTime;
                if (_smoke <= 0f) { _smoke = 0.05f; Gore.Dust(_jet.transform.position - _avatar.Body.up * 0.5f, -_avatar.Body.up, 2); }
            }
            foreach (var j in _jets) if (j != null) j.localScale = new Vector3(0.05f, 0.18f * (1f + 0.3f * Mathf.Sin(Time.time * 53f + j.localPosition.x * 90f)), 0.05f);
        }

        // ---------------------------------------------------------------- the suit

        void Suit()
        {
            if (_suit != null) return;
            _suit = new GameObject("IronSuit");
            _suit.transform.SetParent(_avatar.Body, false);
            Make.Model("IronSuit", _suit.transform);
            foreach (float x in new[] { -0.07f, 0.07f })
            {
                var fire = Fire(_suit.transform, new Vector3(x, -0.56f, 0.02f), 0.05f, "FlameCore");
                _jets.Add(fire);
            }
            Layers.SetRecursive(_suit, _avatar.Body.gameObject.layer);
        }

        void OnDestroy() { _skin.Clear(); if (_chute != null) Destroy(_chute.gameObject); }
    }
}
