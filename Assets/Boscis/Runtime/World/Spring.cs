using UnityEngine;

namespace Boscis
{
    /// <summary>The water that jumps out of the top of a fountain. You hear it before you see it.</summary>
    public class Spring : MonoBehaviour
    {
        const float Seen = 28f;
        float _owed;

        public static void Create(Transform parent, Vector3 mouth)
        {
            var go = new GameObject("Spring");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = mouth;
            go.AddComponent<Spring>();
            Sfx.Looped(go, Sfx.Brook, 0.35f, false).maxDistance = 16f;
        }

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || (g.Player.HeadPosition - transform.position).sqrMagnitude > Seen * Seen) return;
            _owed = Mathf.Min(_owed + Time.deltaTime * 55f, 12f);
            for (; _owed >= 1f; _owed -= 1f)
            {
                // Straight up in the middle, and some of it over the edge of the upper bowl.
                Vector2 out2 = Random.insideUnitCircle;
                bool edge = Random.value < 0.45f;
                Gore.Water(transform.position + new Vector3(out2.x, 0, out2.y) * 0.03f + (edge ? new Vector3(out2.x, 0, out2.y).normalized * 0.94f + Vector3.down * 0.34f : Vector3.zero),
                           edge ? new Vector3(out2.x, 0, out2.y).normalized * 0.35f : new Vector3(out2.x * 0.6f, Random.Range(2.7f, 3.6f), out2.y * 0.6f), edge ? 0.45f : 0.75f);
            }
        }
    }
}
