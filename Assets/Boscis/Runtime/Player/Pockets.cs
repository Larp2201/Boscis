using System.Text;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The slots of your inventory, on your body: right hip, left hip, over the right shoulder, over the left one.
    /// In VR you see what hangs there, and a ring lights up when a hand gets close. On a screen there's a row at the bottom.
    /// </summary>
    public class Pockets : MonoBehaviour
    {
        const float Reach = 0.17f;
        static readonly Vector3[] Spots = { new Vector3(0.21f, -0.40f, 0.07f), new Vector3(-0.21f, -0.40f, 0.07f), new Vector3(0.19f, -0.10f, -0.09f), new Vector3(-0.19f, -0.10f, -0.09f) };

        PlayerRig _rig;
        ToolBelt _belt;
        readonly GameObject[] _models = new GameObject[Inventory.Most];
        readonly GameObject[] _rings = new GameObject[Inventory.Most];
        readonly Renderer[] _ringLooks = new Renderer[Inventory.Most];
        TextMesh _bar;
        string _barText = "";
        int _nearL = -1, _nearR = -1;
        bool _madeForVR;

        public void Init(PlayerRig rig, ToolBelt belt)
        {
            _rig = rig;
            _belt = belt;
            for (int i = 0; i < Inventory.Most; i++)
            {
                _rings[i] = new GameObject("Slot" + i);
                _rings[i].transform.SetParent(rig.transform, false);
                var disc = Make.Shape(PrimitiveType.Sphere, _rings[i].transform, "Ring", Vector3.zero, Vector3.one * 0.15f, "Ghost");
                _ringLooks[i] = disc.GetComponent<Renderer>();
                Layers.SetRecursive(_rings[i], Layers.Player);
            }
            _bar = Make.Text(rig.Camera.transform, "", new Vector3(0, -0.4f, 0.9f), 0.026f, Color.white);
            _bar.gameObject.layer = Layers.HudOnly;
            _bar.richText = true;
            Make.AlwaysOnTop(_bar);
        }

        /// <summary>What's in the slots changed.</summary>
        public void Refresh()
        {
            var s = _belt.Slots;
            for (int i = 0; i < Inventory.Most; i++)
            {
                if (_models[i] != null) Destroy(_models[i]);
                _models[i] = null;
                if (i >= s.Count || i == s.Out || s[i].Empty) continue;
                var p = s[i];
                var m = Props.Picture(p.Kind, p.Variant, p.Tool ? 0.24f : 0.11f);
                if (m == null) continue;
                m.transform.SetParent(_rig.transform, false);
                // On a screen only mirrors show it: it would float next to your invisible body.
                Layers.SetRecursive(m, _rig.InVR ? Layers.Player : Layers.MirrorOnly);
                _models[i] = m;
            }
            var b = new StringBuilder();
            for (int i = 0; i < s.Count; i++)
            {
                if (i > 0) b.Append("     ");
                bool on = i == s.Out;
                b.Append(on ? "<color=#FFD94D>" : s[i].Empty ? "<color=#9AA3B5>" : "<color=#FFFFFF>");
                b.Append(i + 1).Append(' ');
                b.Append(Label(s[i])).Append("</color>");
            }
            bool any = false;
            for (int i = 0; i < s.Count; i++) any |= !s[i].Empty;
            _barText = any ? b.ToString() : "";
            Place();
        }

        public static string Label(Pocket p)
        {
            switch (p.Kind)
            {
                case PocketKind.Gun: var w = Weapons.Get((WeaponId)p.Variant); return w != null ? w.Name : "Gun";
                case PocketKind.SpawnGun: return "Spawn gun";
                case PocketKind.Pickaxe: return "Pickaxe";
                case PocketKind.Prop: return Props.Label((SpawnItem)p.Variant);
                case PocketKind.Part:
                    if (Limbs.IsPiece((ushort)p.Variant)) return MonsterPiece.Label((ushort)p.Variant);
                    switch ((Props.Piece)(p.Variant & 7))
                    {
                        case Props.Piece.Nose: return "Nose";
                        case Props.Piece.Hand: return Props.IsFinger((ushort)p.Variant) ? "Finger" : "Hand";
                        case Props.Piece.Head: return "Head";
                        default: return "Arm";
                    }
                default: return "-";
            }
        }

        Vector3 Spot(int i) => _rig.Avatar.Body.TransformPoint(Spots[i]);

        /// <summary>The slot this hand is at, or -1.</summary>
        public int Near(Vector3 palm)
        {
            int best = -1;
            float bestD = Reach * Reach;
            for (int i = 0; i < _belt.Slots.Count; i++)
            {
                float d = (Spot(i) - palm).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>After you moved: everything stays on your body.</summary>
        public void Place()
        {
            if (_bar == null) return;
            bool vr = _rig.InVR, show = !_rig.Dead && !_rig.Driving;
            if (vr != _madeForVR) { _madeForVR = vr; Refresh(); return; } // headset on or off
            var body = _rig.Avatar.Body.rotation;
            int count = _belt.Slots.Count;
            int l = vr && show ? Near(_rig.LeftHandVisual.position) : -1, r = vr && show ? Near(_rig.RightHandVisual.position) : -1;
            if (l >= 0 && l != _nearL) XRInputs.Buzz(XRNode.LeftHand, 0.2f, 0.03f);
            if (r >= 0 && r != _nearR) XRInputs.Buzz(XRNode.RightHand, 0.2f, 0.03f);
            _nearL = l;
            _nearR = r;
            for (int i = 0; i < Inventory.Most; i++)
            {
                bool lit = i == l || i == r;
                // An empty slot shows itself when you're holding something that could go in, or reach for it.
                bool ring = vr && show && i < count && (lit || i != _belt.Slots.Out && _belt.Slots[i].Empty && (_rig.LeftGrab.HeldThing != null && Props.Fits(_rig.LeftGrab.HeldThing) || _rig.RightGrab.HeldThing != null && Props.Fits(_rig.RightGrab.HeldThing)));
                if (_rings[i].activeSelf != ring) _rings[i].SetActive(ring);
                if (ring)
                {
                    _rings[i].transform.position = Spot(i);
                    _rings[i].transform.localScale = Vector3.one * (lit ? 1.15f : 0.8f);
                }
                if (_models[i] == null) continue;
                if (_models[i].activeSelf != show) _models[i].SetActive(show);
                // Guns hang down at the hips and stick up behind the shoulders.
                _models[i].transform.SetPositionAndRotation(Spot(i), body * (_belt.Slots[i].Kind == PocketKind.Pickaxe ? Quaternion.Euler(i < 2 ? 160f : 20f, 90f, 0) : Quaternion.Euler(i < 2 ? 78f : -72f, i % 2 == 0 ? 8f : -8f, 0)));
            }
            string want = vr || !show || _belt.MenuOpen ? "" : _barText;
            if (_bar.text != want) _bar.text = want;
            if (vr) return;
            const float z = 0.9f;
            float h = Mathf.Tan(_rig.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * z;
            _bar.transform.localPosition = new Vector3(0, -h + 0.045f, z);
        }
    }
}
