using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    /// <summary>
    /// The platforms mod: close your fist in mid-air and there's something to hold on to under your hand until you let go.
    /// On PC and phones: hold jump in the air and you stand on one.
    /// </summary>
    public class Platforms : MonoBehaviour
    {
        PlayerRig _rig;
        readonly GameObject[] _made = new GameObject[2];

        public void Init(PlayerRig rig) => _rig = rig;

        void Update()
        {
            bool on = Mods.Platforms && !_rig.Dead && !_rig.Driving;
            if (_rig.InVR)
            {
                Hand(0, on && XRInputs.Grip(XRNode.LeftHand) > 0.5f && !_rig.LeftGrab.Holding && !_rig.Tools.HandBusy(XRNode.LeftHand), _rig.LeftHandVisual);
                Hand(1, on && XRInputs.Grip(XRNode.RightHand) > 0.5f && !_rig.RightGrab.Holding && !_rig.Tools.HandBusy(XRNode.RightHand), _rig.RightHandVisual);
                return;
            }
            Hand(1, false, null);
            bool want = on && Controls.JumpHeld && (_made[0] != null || !_rig.Grounded() && _rig.Body.linearVelocity.y < 0.5f);
            if (!want) { Remove(0); return; }
            if (_made[0] == null) _made[0] = Slab(_rig.transform.position + Vector3.down * 0.06f, new Vector3(1.1f, 0.06f, 1.1f));
        }

        void Hand(int i, bool want, Transform hand)
        {
            if (!want) { Remove(i); return; }
            if (_made[i] == null) _made[i] = Slab(hand.position + Vector3.down * 0.085f, new Vector3(0.32f, 0.04f, 0.32f));
        }

        void Remove(int i) { if (_made[i] != null) Destroy(_made[i]); _made[i] = null; }

        static GameObject Slab(Vector3 at, Vector3 size)
        {
            var go = Make.Box(GameMap.Loose, "Platform", at, size, "NeonBlue", 0f, true, 0.01f);
            go.layer = Layers.World;
            Sfx.Play(Sfx.Click, at, 0.5f);
            return go;
        }
    }
}
