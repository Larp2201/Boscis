using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Something you have to find: a fuse, a battery, a key. It floats and turns so you can see it from a few steps away; touch it and it's yours.</summary>
    public class Pickup : MonoBehaviour
    {
        public const byte Fuse = WayOut.Fuse;
        Transform _look;

        static string ModelOf(byte kind, out float size)
        {
            size = 1f;
            switch (kind)
            {
                case WayOut.Battery: return "CarBattery";
                case WayOut.Bottle: size = 1.35f; return "AlmondWater";
                case WayOut.Card: size = 2.2f; return "KeyCard";
                case WayOut.HotelKey: size = 1.7f; return "RoomKey";
                case WayOut.Invite: size = 1.5f; return "Invitation";
                default: size = 1.25f; return "BigFuse";
            }
        }

        public static GameObject Model(byte kind)
        {
            var go = new GameObject("Pickup");
            var look = new GameObject("Look").transform;
            look.SetParent(go.transform, false);
            float size;
            var what = Make.Model(ModelOf(kind, out size), look);
            if (what != null)
            {
                // The middle of it in the middle.
                foreach (var c in what.GetComponentsInChildren<Collider>()) Destroy(c);
                what.transform.localScale *= size;
                what.transform.position += look.position - Make.RenderBounds(what.transform).center;
            }
            Layers.SetRecursive(go, Layers.Actor);
            go.AddComponent<Pickup>()._look = look;
            return go;
        }

        void Update()
        {
            _look.localRotation = Quaternion.Euler(0, Time.time * 60f, 0);
            _look.localPosition = Vector3.up * Mathf.Sin(Time.time * 2f + transform.position.x) * 0.05f;
        }
    }
}
