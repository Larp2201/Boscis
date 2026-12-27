using UnityEngine;

namespace Boscis
{
    /// <summary>The landscape beside the desert train: everything under this slides backwards and comes round again.</summary>
    public class Rolling : MonoBehaviour
    {
        public float Speed = 14f, Half = 150f;

        void Update()
        {
            float d = Speed * Time.deltaTime;
            for (int i = 0; i < transform.childCount; i++)
            {
                var t = transform.GetChild(i);
                Vector3 p = t.localPosition;
                p.z -= d;
                if (p.z < -Half) p.z += Half * 2f;
                t.localPosition = p;
            }
        }
    }
}
