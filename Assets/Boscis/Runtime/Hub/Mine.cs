using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The mine: break ore rocks with the pickaxe, put the chunks in the cart, push the cart. It rolls into the
    /// dark tunnel, comes back empty and pays you bananas. Mining gives XP; levels make rocks break faster.
    /// </summary>
    public class Mine : MonoBehaviour
    {
        HubMap _map;
        TextMesh _stats;
        readonly System.Random _rng = new System.Random();

        public void Init(HubMap map)
        {
            _map = map;
            for (int i = 0; i < map.OreSpots.Count; i++)
            {
                float depth = Mathf.InverseLerp(-30f, -60f, map.OreSpots[i].z);
                OreRock.Spawn(transform, map.OreSpots[i], Mining.Roll(_rng, depth), depth);
            }
            MineCart.Spawn(transform, map.Track);

            if (map.BoardSpots.TryGetValue("minesign", out var sign))
            {
                var b = WorldBoard.Create(sign, new Vector2(4.2f, 0.8f), "THE MINE", true, transform);
                b.ContentLabel("Press 2 (PC) or B (VR) for your pickaxe", new Vector2(0, -0.17f), 0.07f, Color.white);
            }
            if (map.BoardSpots.TryGetValue("minestats", out var st))
            {
                var b = WorldBoard.Create(st, new Vector2(2.6f, 1.3f), "MINING", true, transform);
                _stats = b.ContentLabel("", new Vector2(0, -0.1f), 0.075f, Color.white);
                b.ContentLabel("Rocks -> chunks -> cart -> push it!", new Vector2(0, -0.5f), 0.06f, new Color(1f, 0.85f, 0.3f));
            }
        }

        void Update()
        {
            if (_stats == null) return;
            int xp = Save.Data.MiningXp;
            int level = Mining.Level(xp);
            int need = 0, left = xp, step = 100;
            while (left >= step) { left -= step; step += 100; }
            need = step - left;
            _stats.text = $"Level {level}   ({need} XP to next)\nBananas: {Save.Data.Bananas}";
        }
    }

    public class OreRock : MonoBehaviour
    {
        public string Ore { get; private set; }
        int _hits;
        float _shake;
        Transform _model;
        Vector3 _home;
        float _depth;
        Transform _parent;

        public static OreRock Spawn(Transform parent, Vector3 at, string ore, float depth)
        {
            var go = new GameObject("Ore_" + ore);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var rock = go.AddComponent<OreRock>();
            rock.Ore = ore;
            rock._home = at;
            rock._depth = depth;
            rock._parent = parent;
            var ov = new Dictionary<string, Material> { { "Glow", Palette.Mat(ore == "Crystal" ? "Crystal" : ore) }, { "Rock", Palette.Mat("CaveRock") } };
            var m = Make.Model("OreRock", go.transform, ov);
            if (m == null) m = Make.Shape(PrimitiveType.Sphere, go.transform, "Rock", Vector3.up * 0.35f, new Vector3(1.1f, 0.8f, 0.9f), "CaveRock");
            rock._model = m.transform;
            float s = ore == "Crystal" ? 1.25f : ore == "Gold" ? 1.1f : 1f;
            go.transform.localScale = Vector3.one * s;
            var col = go.AddComponent<SphereCollider>();
            col.center = Vector3.up * 0.4f;
            col.radius = 0.6f;
            go.layer = Layers.World;
            return rock;
        }

        public void Hit(Vector3 point, Vector3 normal)
        {
            _hits++;
            _shake = 0.25f;
            Sfx.Play(Sfx.Hit, point, 0.8f);
            Gore.Dust(point, normal, 14);
            Game.Instance.Do(new NetAct { Kind = ActKind.MinedNear, P = Num.N(point) }); // golems hear this
            int level = Mining.Level(Save.Data.MiningXp);
            if (_hits < Mining.HitsToBreak(Ore, level)) return;

            // Break: drop chunks, come back later.
            int chunks = Ore == "Copper" ? 3 : 2;
            for (int i = 0; i < chunks; i++) OreChunk.Spawn(Ore, transform.position + Vector3.up * 0.7f + Random.insideUnitSphere * 0.25f);
            Save.Profile.AddMiningXp(Mining.Xp(Ore));
            Game.Instance.ShowHud($"{Ore}! " + (Game.Instance.Player.InVR ? "Grab it" : Controls.Phone ? "GRAB it" : "Right-click to pick it up") + " and put it in the cart", 3f);
            Game.Instance.Quest(QuestKind.MineOre);
            int now = Mining.Level(Save.Data.MiningXp);
            if (now > level)
            {
                string news = $"MINING LEVEL {now}!";
                foreach (var a in Abilities.All) if (Abilities.UnlockLevel(a) == now) news += $"\nNew ability: {Abilities.Name(a)}. Pick it in the hub!";
                Game.Instance.ShowHud(news, 4f);
                Sfx.Play(Sfx.Win, point);
            }
            var parent = _parent;
            var home = _home;
            var depth = _depth;
            Game.Instance.StartCoroutine(Respawn(parent, home, depth));
            Destroy(gameObject);
        }

        static IEnumerator Respawn(Transform parent, Vector3 home, float depth)
        {
            yield return new WaitForSeconds(25f);
            if (parent != null) Spawn(parent, home, Mining.Roll(new System.Random(), depth), depth);
        }

        void Update()
        {
            if (_shake <= 0f || _model == null) return;
            _shake -= Time.deltaTime;
            _model.localPosition = Random.insideUnitSphere * 0.04f * (_shake / 0.25f);
        }
    }

    /// <summary>A chunk of ore you carry to the cart.</summary>
    public class OreChunk : MonoBehaviour
    {
        public string Ore { get; private set; }

        public static OreChunk Spawn(string ore, Vector3 at)
        {
            var go = Make.Shape(PrimitiveType.Sphere, null, "Chunk_" + ore, at, new Vector3(0.22f, 0.17f, 0.2f), ore == "Crystal" ? "Crystal" : ore, collider: true);
            go.transform.rotation = Random.rotation;
            go.layer = Layers.World;
            go.transform.SetParent(GameMap.Loose, true); // cleaned up when you leave the hub
            var g = Grabbable.MakeProp(go, 0.8f);
            g.despawnAfter = 240f;
            g.Body.angularDamping = 6f; // round things would roll to the other end of the mine
            g.Body.linearDamping = 0.5f;
            g.Body.linearVelocity = Random.insideUnitSphere * 2f + Vector3.up * 2f;
            var c = go.AddComponent<OreChunk>();
            c.Ore = ore;
            return c;
        }
    }

    public class MineCart : MonoBehaviour
    {
        enum State { Waiting, Going, InDark, Returning }

        Vector3[] _track;
        State _state = State.Waiting;
        int _seg;
        float _t, _wait;
        readonly List<OreChunk> _load = new List<OreChunk>();
        TextMesh _label;
        Vector3 _lastL, _lastR;

        public static MineCart Spawn(Transform parent, Vector3[] track)
        {
            var go = new GameObject("MineCart");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = track[0];
            go.transform.localRotation = Quaternion.LookRotation(track[1] - track[0]);
            var cart = go.AddComponent<MineCart>();
            cart._track = track;
            var m = Make.Model("MineCart", go.transform);
            if (m == null) Make.Box(go.transform, "Tub", new Vector3(0, 0.55f, 0), new Vector3(0.9f, 0.6f, 1.3f), "Metal");
            // Solid sides (so chunks stay in) and a floor; the inside is a "load zone".
            var floor = go.AddComponent<BoxCollider>();
            floor.center = new Vector3(0, 0.3f, 0);
            floor.size = new Vector3(0.9f, 0.1f, 1.3f);
            var wallCenters = new[] { new Vector3(0.45f, 0.6f, 0), new Vector3(-0.45f, 0.6f, 0), new Vector3(0, 0.6f, 0.65f), new Vector3(0, 0.6f, -0.65f) };
            var wallSizes = new[] { new Vector3(0.05f, 0.6f, 1.3f), new Vector3(0.05f, 0.6f, 1.3f), new Vector3(0.9f, 0.6f, 0.05f), new Vector3(0.9f, 0.6f, 0.05f) };
            for (int i = 0; i < 4; i++)
            {
                var w = go.AddComponent<BoxCollider>();
                w.center = wallCenters[i];
                w.size = wallSizes[i];
            }
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            go.layer = Layers.World;
            cart._label = Make.Text(go.transform, "PUSH ME", new Vector3(0, 1.5f, 0), 0.18f, new Color(1f, 0.85f, 0.3f));
            cart._label.gameObject.AddComponent<FaceCamera>();
            return cart;
        }

        /// <summary>Drops a chunk in from above.</summary>
        public bool Load(Grabbable chunk)
        {
            if (_state != State.Waiting) return false;
            Vector3 at = transform.position + new Vector3(Random.Range(-0.15f, 0.15f), 0.75f, 0) + transform.forward * Random.Range(-0.35f, 0.35f);
            chunk.transform.position = at;
            chunk.Body.position = at;
            chunk.Body.linearVelocity = Vector3.down * 0.5f;
            Game.Instance.ShowHud("In the cart! Put in more, or push it", 2f);
            return true;
        }

        public void Push()
        {
            if (_state != State.Waiting) return;
            _load.Clear();
            var hits = Physics.OverlapBox(transform.position + transform.up * 0.6f, new Vector3(0.42f, 0.35f, 0.62f), transform.rotation, Layers.AllButPlayer, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var chunk = h.GetComponent<OreChunk>();
                if (chunk == null || _load.Contains(chunk)) continue;
                var g = chunk.GetComponent<Grabbable>();
                if (g != null && g.HeldBy != null) g.HeldBy.Drop();
                if (g != null) { g.Body.isKinematic = true; g.despawnAfter = 0f; }
                chunk.transform.SetParent(transform, true);
                _load.Add(chunk);
            }
            if (_load.Count == 0) { Game.Instance?.ShowHud("The cart is empty - put ore chunks in it first", 2f); return; }
            _state = State.Going;
            _seg = 0;
            _t = 0f;
            Sfx.Play(Sfx.Rumble, transform.position, 0.8f);
            _label.text = "";
        }

        void Update()
        {
            if (_state == State.Waiting)
            {
                _label.text = "PUSH ME";
                VRPushCheck();
                return;
            }
            const float speed = 3.2f;
            if (_state == State.InDark)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f) { Sell(); _state = State.Returning; _seg = _track.Length - 2; _t = 1f; }
                return;
            }
            Vector3 a = _track[_seg], b = _track[_seg + 1];
            float len = Mathf.Max(0.01f, (b - a).magnitude);
            _t += (_state == State.Going ? 1f : -1f) * speed * Time.deltaTime / len;
            if (_state == State.Going && _t >= 1f)
            {
                if (_seg + 2 < _track.Length) { _seg++; _t = 0f; }
                else { _t = 1f; _state = State.InDark; _wait = 2f; }
            }
            else if (_state == State.Returning && _t <= 0f)
            {
                if (_seg > 0) { _seg--; _t = 1f; }
                else { _t = 0f; _state = State.Waiting; }
            }
            transform.localPosition = Vector3.Lerp(a, b, Mathf.Clamp01(_t));
        }

        void VRPushCheck()
        {
            var p = Game.Instance != null ? Game.Instance.Player : null;
            if (p == null || !p.InVR) return;
            Vector3 dir = transform.forward;
            foreach (var hand in new[] { p.LeftHandVisual, p.RightHandVisual })
            {
                Vector3 prev = hand == p.LeftHandVisual ? _lastL : _lastR;
                Vector3 v = (hand.position - prev) / Mathf.Max(Time.deltaTime, 1e-4f);
                if (hand == p.LeftHandVisual) _lastL = hand.position; else _lastR = hand.position;
                if ((hand.position - (transform.position + Vector3.up * 0.6f)).magnitude < 0.9f && Vector3.Dot(v, dir) > 1.2f)
                {
                    XRInputs.Buzz(hand == p.LeftHandVisual ? XRNode.LeftHand : XRNode.RightHand, 0.6f, 0.1f);
                    Push();
                    return;
                }
            }
        }

        void Sell()
        {
            int bananas = 0;
            foreach (var c in _load)
            {
                if (c == null) continue;
                bananas += Mining.Value(c.Ore);
                Destroy(c.gameObject);
            }
            _load.Clear();
            if (bananas <= 0) return;
            Save.Profile.AddBananas(bananas);
            Game.Instance.Quest(QuestKind.SellCart);
            Sfx.Play(Sfx.Coin, Game.Instance.Player.HeadPosition, 1f);
            Game.Instance?.ShowHud($"The cart came back: +{bananas} bananas!", 3f);
        }
    }
}
