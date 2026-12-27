using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The bundle on the stage in the shopping centre: dummies wearing it, the bike and the scooter beside them, all turning round
    /// slowly. The board in front gives you the lot, puts it on, and asks which ride your Getaway ability brings.
    /// </summary>
    public class Bundle : MonoBehaviour
    {
        WorldBoard _board;
        Transform _show;
        string _shown = "";
        float _wait;
        static Game G => Game.Instance;
        static readonly Color Soft = new Color(0.85f, 0.9f, 1f), Pink = new Color(1f, 0.45f, 0.75f);

        public static Bundle Build(HubMap map, Transform parent)
        {
            var b = new GameObject("Bundle").AddComponent<Bundle>();
            b.transform.SetParent(parent, false);
            b._show = new GameObject("Show").transform;
            b._show.SetParent(b.transform, false);
            b._show.SetPositionAndRotation(map.Stage.position, map.Stage.rotation);
            b.Dummy(new Vector3(0, 0, 0.95f), 0f, new Color(0.33f, 0.2f, 0.12f), "", "Balaclava", WeaponId.Knife);
            b.Dummy(new Vector3(-1.05f, 0, 0.2f), -24f, new Color(0.5f, 0.3f, 0.16f), "GoggleBlack", "", WeaponId.None);
            b.Dummy(new Vector3(1.05f, 0, 0.2f), 24f, new Color(0.24f, 0.15f, 0.1f), "GoggleWhite", "Balaclava", WeaponId.None);
            b.Dummy(new Vector3(0, 0, -0.9f), 180f, new Color(0.42f, 0.26f, 0.15f), "GoggleGrey", "", WeaponId.None);
            b.Ride("Ebike", new Vector3(-1.75f, 0, -0.7f), -150f);
            b.Ride("Escooter", new Vector3(1.8f, 0, -0.7f), 150f);
            var sign = WorldBoard.Create(map.BoardSpots["bundlesign"], new Vector2(5.2f, 1.2f), "", true, b.transform);
            sign.ContentLabel("ROADMAN BUNDLE", new Vector2(0, 0.14f), 0.42f, Color.white);
            sign.ContentLabel("FREE FOR NOW", new Vector2(0, -0.32f), 0.24f, Pink);
            b._board = WorldBoard.Create(map.BoardSpots["bundle"], new Vector2(2.9f, 2.3f), "ROADMAN BUNDLE", true, b.transform);
            b.Fill();
            return b;
        }

        /// <summary>Somebody in the clothes, standing still.</summary>
        void Dummy(Vector3 at, float yaw, Color fur, string hat, string face, WeaponId holds)
        {
            var spot = new GameObject("Dummy").transform;
            spot.SetParent(_show, false);
            spot.localPosition = at;
            spot.localRotation = Quaternion.Euler(0, yaw, 0);
            var m = MonkeyAvatar.Create(spot, false, Layers.Actor);
            m.SetLook(fur, hat, face, false, "PufferBlack");
            var q = spot.rotation;
            Vector3 h = spot.position + Vector3.up * MonkeyAvatar.BodyLength;
            if (holds == WeaponId.None) Looks.Stand(m, spot.position, q);
            else
            {
                Vector3 r = h + q * new Vector3(0.24f, -0.2f, 0.34f);
                m.Pose(h, q, h + q * new Vector3(-0.28f, -0.5f, 0.12f), q * Quaternion.Euler(20f, 0, 0), r, Fist.HandFor(q, false), Curl.Fist, Curl.OnGun(0f));
                var knife = ToolBelt.BuildTool(ToolKind.Weapon, holds, null);
                if (knife != null)
                {
                    knife.transform.SetParent(spot, false);
                    knife.transform.SetPositionAndRotation(r + Fist.HandFor(q, false) * Fist.Palm, q * Quaternion.Euler(-35f, 0, 0));
                }
            }
            m.enabled = false;
            Looks.Tame(spot.gameObject);
        }

        void Ride(string model, Vector3 at, float yaw)
        {
            var spot = new GameObject(model).transform;
            spot.SetParent(_show, false);
            spot.localPosition = at;
            spot.localRotation = Quaternion.Euler(0, yaw, 0);
            var m = Make.Model(model, spot);
            if (m == null) return;
            // Wheels on the floor, whatever its middle is.
            m.transform.position += Vector3.up * (spot.position.y - Make.RenderBounds(m.transform).min.y);
        }

        void Fill()
        {
            var p = Save.Profile;
            bool mine = p.HasBundle(ShopCatalog.Roadman);
            _board.Clear();
            _board.ContentLabel("MONKEREX puffer jacket\nBalaclava with a hole for your nose\nGoggle beanie: black, white and grey\nA scouse trim\nA knife (for the lab)\nGetaway: your own ride for 20 seconds", new Vector2(0, 0.42f), 0.084f, Soft);
            if (!mine)
            {
                _board.AddButton("GET IT ALL: FREE", new Vector2(0, -0.62f), new Vector2(2.3f, 0.42f), Take).SetStyle("Yellow");
                return;
            }
            bool on = Clothes.All(id => p.Using(ShopCatalog.Get(id)));
            _board.AddButton(on ? "TAKE IT OFF" : "PUT IT ON", new Vector2(0, -0.36f), new Vector2(2.3f, 0.34f), () => { if (on) Off(); else Wear(); }).SetStyle(on ? "ButtonOn" : "Yellow");
            _board.ContentLabel("Getaway brings you", new Vector2(0, -0.66f), 0.08f, Soft);
            bool scooter = p.Data.RideScooter;
            _board.AddButton("AN E-BIKE", new Vector2(-0.62f, -0.9f), new Vector2(1.14f, 0.28f), () => Bring(false)).SetStyle(scooter ? "Button" : "ButtonOn");
            _board.AddButton("A SCOOTER", new Vector2(0.62f, -0.9f), new Vector2(1.14f, 0.28f), () => Bring(true)).SetStyle(scooter ? "ButtonOn" : "Button");
        }

        void Take()
        {
            if (!Save.Profile.Claim(ShopCatalog.Roadman)) return;
            Sfx.Play(Sfx.Win, _board.transform.position);
            G.ShowHud("THE ROADMAN BUNDLE IS YOURS!\nIt's all in the shops and on your watch", 3f);
        }

        /// <summary>The whole outfit, with the knife in your pocket and the ride ready.</summary>
        void Wear()
        {
            var p = Save.Profile;
            foreach (var id in new[] { "PufferBlack", "Balaclava", "GoggleBlack", "AbilityRide", "GunKnife" })
                if (!p.Using(ShopCatalog.Get(id))) p.ToggleEquip(id);
            G.SendPicks();
            G.Player.Tools.LabGuns();
        }

        static readonly string[] Clothes = { "PufferBlack", "Balaclava", "GoggleBlack" };
        /// <summary>Your own fur again, and the knife back in the drawer.</summary>
        void Off()
        {
            var p = Save.Profile;
            foreach (var id in Clothes.Concat(new[] { "GunKnife" })) if (p.Using(ShopCatalog.Get(id))) p.ToggleEquip(id);
            G.SendPicks();
            G.Player.Tools.LabGuns();
        }

        void Bring(bool scooter)
        {
            Save.Data.RideScooter = scooter;
            Save.Profile.Touch();
        }

        void Update()
        {
            if (G == null || G.Player == null) return;
            bool near = (_show.position - G.Player.HeadPosition).sqrMagnitude < 34f * 34f;
            if (_show.gameObject.activeSelf != near) _show.gameObject.SetActive(near);
            if (near) _show.Rotate(0, 9f * Time.deltaTime, 0, Space.World);
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = 0.25f;
            string now = Save.Data.Owned.Count + "|" + Save.Data.RideScooter + Save.Data.Jacket + Save.Data.Hat + Save.Data.Face;
            if (now == _shown) return;
            _shown = now;
            Fill();
        }
    }

    /// <summary>Somebody behind a counter. Looks at whoever comes in, and has something to say about it.</summary>
    public class Keeper : MonoBehaviour
    {
        MonkeyAvatar _av;
        Acting _acts;
        int _seed;
        float _say = 3f, _act;
        bool _was;
        Gesture _does;
        static Game G => Game.Instance;

        public static Keeper Create(Transform parent, Pose at, int seed, string hat, string face, string jacket)
        {
            var k = new GameObject("Keeper").AddComponent<Keeper>();
            k.transform.SetParent(parent, false);
            k.transform.SetPositionAndRotation(at.position, at.rotation);
            k._seed = seed;
            k._av = MonkeyAvatar.Create(k.transform, false, Layers.Actor);
            k._av.SetLook(Color.HSVToRGB(0.03f + seed * 0.011f % 0.08f, 0.5f, 0.4f + seed * 0.13f % 0.4f), hat, face, false, jacket);
            k._acts = new Acting(seed);
            k._home = at.rotation;
            return k;
        }
        Quaternion _home;
        /// <summary>Somebody points a gun at it.</summary>
        public bool Afraid;
        public MonkeyAvatar Avatar => _av;

        void Update()
        {
            if (G == null || G.Player == null) return;
            Vector3 to = G.Player.HeadPosition - transform.position;
            bool close = to.sqrMagnitude < 30f * 30f && Mathf.Abs(to.x) < 40f;
            if (_av.gameObject.activeSelf != close) _av.gameObject.SetActive(close);
            if (!close) { _was = false; return; }
            to.y = 0;
            bool here = to.sqrMagnitude < 6.5f * 6.5f;
            transform.rotation = Quaternion.Slerp(transform.rotation, here && to.sqrMagnitude > 0.05f ? Quaternion.LookRotation(to) : _home, 1f - Mathf.Exp(-3f * Time.deltaTime));
            _say -= Time.deltaTime;
            _act -= Time.deltaTime;
            if (here && !_was && _say <= 0f) { _say = 16f; Speech.Aloud(_av, Line.Shop, Random.Range(0, 99), _seed); _does = Gesture.Wave; _act = 1.8f; }
            _was = here;
            if (_act <= 0f)
            {
                _act = Random.Range(3f, 8f);
                var all = new[] { Gesture.None, Gesture.None, Gesture.Nose, Gesture.Scratch, Gesture.Think, Gesture.Eat };
                _does = all[Random.Range(0, all.Length)];
            }
            _acts.Animate(_av, transform, 0f, false, false, Afraid ? Gesture.Beg : _does);
        }
    }
}
