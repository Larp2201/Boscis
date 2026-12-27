using UnityEngine;

namespace Boscis
{
    /// <summary>Snow, rain or ash in the air round your head, and shells far away. Only looks.</summary>
    public class Weather : MonoBehaviour
    {
        public enum Kind { Snow, Rain, Ash }
        public Kind What;
        public float Much = 60f;
        public bool Shells;
        public Vector3[] Fires = new Vector3[0];
        float _owed, _shell = 5f, _fire;

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || g.Player.Watching) return;
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            Vector3 eye = g.Player.HeadPosition, f = g.Player.Camera.transform.forward;
            f.y = 0;
            _owed = Mathf.Min(12f, _owed + dt * Much * (Pace.Level >= 2 ? 0.5f : 1f));
            while (_owed >= 1f)
            {
                _owed -= 1f;
                Vector2 r = Random.insideUnitCircle * 7f;
                Vector3 at = eye + f.normalized * 3.5f + new Vector3(r.x, Random.Range(0.4f, 4f), r.y);
                if (What == Kind.Snow) Gore.Flake(at, new Vector3(-0.5f, -1.15f, 0.15f), 3.6f);
                else if (What == Kind.Rain) Gore.Flake(at + Vector3.up * 2f, new Vector3(-0.6f, -8.5f, 0f), 0.8f);
                else Gore.Flake(at, new Vector3(0.5f, -0.2f, 0.1f), 3f);
            }
            _fire -= dt;
            if (_fire <= 0f)
            {
                _fire = 0.07f;
                foreach (var p in Fires) if ((p - eye).sqrMagnitude < 2500f) Gore.Flame(p + Random.insideUnitSphere * 0.25f, Vector3.up * 0.9f, 0.7f, 0.5f);
            }
            if (!Shells) return;
            _shell -= dt;
            if (_shell > 0f) return;
            _shell = Random.Range(3.5f, 11f);
            Vector3 far = Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * Random.Range(75f, 100f);
            Sfx.Play(Sfx.Boom, eye + far.normalized * 14f, Random.Range(0.12f, 0.35f));
            RaycastHit hit;
            if (Physics.Raycast(far + Vector3.up * 60f, Vector3.down, out hit, 120f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Gore.Dust(hit.point, Vector3.up * 5f, 12);
        }
    }
}
