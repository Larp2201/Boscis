using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What's at the end of your arms.</summary>
    public enum Footwear : byte { None, Boots, Skis }

    /// <summary>Clothes that change what a monkey is made of: boots or skis where its hands were, shirts and jackets. Models: tools/blender/make_gear.py.</summary>
    public partial class MonkeyAvatar
    {
        public Footwear Shoes { get; private set; }
        readonly GameObject[] _shoes = new GameObject[2];
        GameObject _jacket;
        string _jacketId = "", _kit = "", _coatId = "";
        Color _kitColour;
        static readonly Dictionary<Color32, Material> Dyes = new Dictionary<Color32, Material>();

        /// <summary>Plain cloth in this colour.</summary>
        public static Material Dye(Color c)
        {
            Material m;
            Color32 k = c;
            if (!Dyes.TryGetValue(k, out m) || m == null) Dyes[k] = m = Palette.Tinted("Paint", c);
            return m;
        }

        // ---------------------------------------------------------------- what an army gives you

        public struct Uniform { public string Hat, Coat; public bool Shield, Banner; public Color Dye; }
        /// <summary>What it was given to wear, or nothing.</summary>
        public Uniform? Issued { get; private set; }
        GameObject _helmet, _shield, _flag;

        /// <summary>A helmet, armour, a shield and a banner in the colour of its side. null: its own clothes again.</summary>
        public void Issue(Uniform? what)
        {
            if (!what.HasValue && !Issued.HasValue) return;
            if (what.HasValue && Issued.HasValue)
            {
                var a = Issued.Value; var b = what.Value;
                if (a.Hat == b.Hat && a.Coat == b.Coat && a.Shield == b.Shield && a.Banner == b.Banner && a.Dye == b.Dye) return;
            }
            Issued = what;
            foreach (var go in new[] { _helmet, _shield, _flag }) if (go != null) { go.SetActive(false); Destroy(go); }
            _helmet = _shield = _flag = null;
            var u = what ?? new Uniform();
            var paint = new Dictionary<string, Material> { { "Paint", Dye(u.Dye) } };
            if (!string.IsNullOrEmpty(u.Hat)) { _helmet = Make.Model(u.Hat, _hatSlot, paint); Relayer(_helmet); }
            if (_hat != null) _hat.SetActive(_crown == null && _helmet == null);
            if (u.Banner)
            {
                _flag = new GameObject("Banner");
                _flag.transform.SetParent(Body, false);
                Make.Model("BackBanner", _flag.transform, paint);
                Relayer(_flag);
            }
            if (u.Shield)
            {
                // On the back of the left hand.
                _shield = new GameObject("Shield");
                _shield.transform.SetParent(_left.Hand, false);
                _shield.transform.localPosition = new Vector3(-0.02f, 0.06f, -0.06f);
                _shield.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back);
                Make.Model("Shield", _shield.transform, paint);
                Layers.SetRecursive(_shield, _left.Hand.gameObject.layer);
                if (Far) Unseen(_shield, true);
            }
            Jacket(u.Coat ?? "", u.Dye);
        }

        // ---------------------------------------------------------------- far away

        /// <summary>So far away that Horde draws it, with all the others in one go. What you can hit stays where it was.</summary>
        public bool Far { get; private set; }
        float _farCheck;
        public void Distant(bool far)
        {
            if (far == Far) { if (far && Time.time > _farCheck) { _farCheck = Time.time + 1.5f; Unseen(gameObject, true); } return; }
            Far = far;
            _farCheck = Time.time + 1.5f;
            Unseen(gameObject, far);
            if (Looks != null) Looks.enabled = !far;
        }
        static void Unseen(GameObject go, bool on) { foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = on; }
        /// <summary>What colour it is from a distance.</summary>
        public Color Coloured => Issued.HasValue ? Issued.Value.Dye : _kit != "" ? _kitColour : _furColor;

        static readonly Dictionary<Color32, Material> Hides = new Dictionary<Color32, Material>();
        /// <summary>Fur in this colour, for animals.</summary>
        public static Material Hide(Color c)
        {
            Material m;
            Color32 k = c;
            if (!Hides.TryGetValue(k, out m) || m == null) { Hides[k] = m = new Material(Palette.ModelMat("Fur")); m.SetColor("_BaseColor", c); }
            return m;
        }

        /// <summary>The round is over: hands again, and your own clothes.</summary>
        public void Undress() { PutOn(Footwear.None, Color.white); Jacket("", Color.white); Issue(null); }

        /// <summary>Boots or skis instead of hands, in this colour. None: hands again.</summary>
        public void PutOn(Footwear what, Color colour)
        {
            if (what == Shoes) return;
            Shoes = what;
            for (int i = 0; i < 2; i++)
            {
                if (_shoes[i] != null) Destroy(_shoes[i]);
                _shoes[i] = null;
                if (what == Footwear.None) continue;
                var arm = i == 0 ? _left : _right;
                var holder = new GameObject("Shoe") { layer = arm.Hand.gameObject.layer };
                holder.transform.SetParent(arm.Hand, false);
                Side(Make.Model(what == Footwear.Boots ? "Boot" : "Ski", holder.transform, new Dictionary<string, Material> { { "Paint", Dye(colour) } }), i == 0);
                Layers.SetRecursive(holder, arm.Hand.gameObject.layer);
                _shoes[i] = holder;
            }
            Refresh();
        }

        /// <summary>Something from the shop, in its own colour.</summary>
        public static GameObject Clothing(ShopItem item, Transform slot)
        {
            if (item == null) return null;
            Color c;
            Dictionary<string, Material> paint = null;
            if (Colour(item, out c)) paint = item.Model == "Puffer" ? new Dictionary<string, Material> { { "Rubber", Quilt(c) } } : new Dictionary<string, Material> { { "Paint", Dye(c) } };
            return Make.Model(item.Model ?? item.Id, slot, paint);
        }

        public static bool Colour(ShopItem item, out Color c) { c = Color.white; return !string.IsNullOrEmpty(item.Paint) && ColorUtility.TryParseHtmlString("#" + item.Paint, out c); }

        static readonly Dictionary<Color32, Material> Quilts = new Dictionary<Color32, Material>();
        static Material Quilt(Color c)
        {
            Material m;
            Color32 k = c;
            if (!Quilts.TryGetValue(k, out m) || m == null) Quilts[k] = m = Palette.Tinted("Rubber", c);
            return m;
        }

        /// <summary>A team shirt over whatever it's wearing; "" = its own clothes again.</summary>
        public void Jacket(string model, Color colour)
        {
            _kit = model ?? "";
            _kitColour = colour;
            Coat();
        }

        /// <summary>The kit if there is one, or else its own jacket.</summary>
        void Coat()
        {
            var own = _kit == "" ? ShopCatalog.Get(_coatId) : null;
            Color c = _kitColour;
            bool dyed = own == null || Colour(own, out c);
            Sleeved(own != null ? own.Model ?? own.Id : _kit, dyed ? c : Color.clear);
        }

        /// <summary>No sleeves on these: your own fur.</summary>
        static readonly HashSet<string> Bare = new HashSet<string> { "Cape", "Poncho", "Dungarees", "HiVis" };

        /// <summary>The sleeves go over the arms. No colour (clear): as it was made.</summary>
        void Sleeved(string model, Color colour)
        {
            string id = string.IsNullOrEmpty(model) ? "" : model + (Color32)colour;
            if (id == _jacketId) return;
            _jacketId = id;
            if (_jacket != null) Destroy(_jacket);
            _jacket = null;
            Material sleeve = Fur;
            if (id != "")
            {
                bool puffer = model == "Puffer";
                sleeve = puffer ? colour.a < 0.5f ? Palette.ModelMat("Rubber") : Quilt(colour) : model == "SpaceSuit" ? Palette.ModelMat("White") : colour.a < 0.5f || Bare.Contains(model) ? Fur : Dye(colour);
                _jacket = Make.Model(model, Body, new Dictionary<string, Material> { { puffer ? "Rubber" : "Paint", colour.a > 0.5f && !puffer ? Dye(colour) : sleeve } });
                Relayer(_jacket);
            }
            foreach (var a in new[] { _left, _right })
                foreach (var seg in new[] { a.Upper, a.Lower })
                    foreach (var r in seg.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("Fur") || r.name == "ArmSeg") r.sharedMaterial = sleeve;
            Refresh();
        }
    }
}
