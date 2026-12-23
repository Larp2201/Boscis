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
            Sleeved(own != null ? own.Model : _kit, dyed ? c : Color.clear);
        }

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
                sleeve = puffer ? colour.a < 0.5f ? Palette.ModelMat("Rubber") : Quilt(colour) : Dye(colour);
                _jacket = Make.Model(model, Body, new Dictionary<string, Material> { { puffer ? "Rubber" : "Paint", sleeve } });
                Relayer(_jacket);
            }
            foreach (var a in new[] { _left, _right })
                foreach (var seg in new[] { a.Upper, a.Lower })
                    foreach (var r in seg.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("Fur") || r.name == "ArmSeg") r.sharedMaterial = sleeve;
            Refresh();
        }
    }
}
