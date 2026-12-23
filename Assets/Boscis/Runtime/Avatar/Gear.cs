using System.Collections.Generic;
using UnityEngine;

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
        string _jacketId = "";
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

        /// <summary>A shirt or a jacket: "" takes it off. The sleeves go over the arms.</summary>
        public void Jacket(string model, Color colour, bool sleeves = true)
        {
            string id = string.IsNullOrEmpty(model) ? "" : model + (Color32)colour;
            if (id == _jacketId) return;
            _jacketId = id;
            if (_jacket != null) Destroy(_jacket);
            _jacket = null;
            Material sleeve = Fur;
            if (id != "")
            {
                _jacket = Make.Model(model, Body, new Dictionary<string, Material> { { "Paint", Dye(colour) } });
                Relayer(_jacket);
                if (sleeves) sleeve = model == "Puffer" ? Palette.ModelMat("Rubber") : Dye(colour);
            }
            foreach (var a in new[] { _left, _right })
                foreach (var seg in new[] { a.Upper, a.Lower })
                    foreach (var r in seg.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("Fur") || r.name == "ArmSeg") r.sharedMaterial = sleeve;
            Refresh();
        }
    }
}
