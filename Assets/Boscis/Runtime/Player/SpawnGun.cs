using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum SandTool : byte { Weld = 100, Spin, Freeze, Explode, Remove, Lift, BeMonster, BeMonkey, Clear } // (things start again at 140)

    /// <summary>
    /// The spawn gun in your hand. Its little screen says what's loaded, a tiny copy of it floats at the muzzle, and a hologram
    /// shows where it will appear. Pick something in the menu, pull the trigger. The host does the actual work (Sandbox.cs).
    /// </summary>
    public class SpawnGun : MonoBehaviour
    {
        public bool MenuOpen => _menu != null;
        PlayerRig _rig;
        WorldBoard _menu;
        byte _selected = (byte)SpawnItem.Crate;
        int _page;
        TextMesh _screen;
        Transform _mini;
        GameObject _ghost;
        int _ghostOf = -1;
        float _flash;
        static readonly string[] Pages = { "THINGS", "RIDES", "ALIVE", "TOOLS", "GUNS", "BECOME" };
        static readonly SpawnItem[] Things = { SpawnItem.Crate, SpawnItem.Barrel, SpawnItem.Cone, SpawnItem.Ball, SpawnItem.Bench, SpawnItem.Tree, SpawnItem.Lamp, SpawnItem.Boulder, SpawnItem.Table, SpawnItem.Banana, SpawnItem.Plank, SpawnItem.Bomb, SpawnItem.Cannon, SpawnItem.Fern, SpawnItem.Balloon,
            SpawnItem.Trampoline, SpawnItem.SpeedPad, SpawnItem.Doorway, SpawnItem.Booster, SpawnItem.BigFan, SpawnItem.MagnetBall, SpawnItem.Dynamite, SpawnItem.Fireworks, SpawnItem.DiscoBall, SpawnItem.SmokeMachine, SpawnItem.Ramp,
            SpawnItem.BowlingBall, SpawnItem.Pin, SpawnItem.Domino, SpawnItem.BeachBall, SpawnItem.JellyCube, SpawnItem.GlassPane, SpawnItem.BigDuck, SpawnItem.Snowman, SpawnItem.Piano, SpawnItem.Fridge, SpawnItem.Toilet, SpawnItem.Sofa, SpawnItem.Vending,
            SpawnItem.Gnome, SpawnItem.RubberDuck, SpawnItem.Toaster, SpawnItem.HotPotato, SpawnItem.MoneyBag, SpawnItem.BananaMoon, SpawnItem.BarberChair, SpawnItem.DrumKit, SpawnItem.Jukebox, SpawnItem.LootChest, SpawnItem.Booth, SpawnItem.Tent, SpawnItem.Mannequin,
            SpawnItem.Tyre, SpawnItem.Pallet, SpawnItem.Wheelchair, SpawnItem.OldTelly, SpawnItem.TallClock, SpawnItem.Cooker, SpawnItem.Boombox, SpawnItem.StrawberryCake, SpawnItem.Plunger, SpawnItem.Microwave, SpawnItem.SchoolDesk, SpawnItem.HospitalBed, SpawnItem.PicnicTable, SpawnItem.AngryGnome };
        static readonly SpawnItem[] Drive = { SpawnItem.Car, SpawnItem.Supercar, SpawnItem.Jeep, SpawnItem.GoKart, SpawnItem.Skateboard, SpawnItem.Ebike, SpawnItem.Escooter, SpawnItem.Plane, SpawnItem.Bomber, SpawnItem.Horse, SpawnItem.Tank, SpawnItem.MonsterTruck, SpawnItem.Quad, SpawnItem.Bus, SpawnItem.Ufo, SpawnItem.Speedboat, SpawnItem.Jetski, SpawnItem.Dinghy, SpawnItem.Swan };
        static readonly SpawnItem[] Alive = { SpawnItem.Monkey, SpawnItem.Brute, SpawnItem.Crawler, SpawnItem.Statue, SpawnItem.Mimic, SpawnItem.Wilt, SpawnItem.OreGolem, SpawnItem.Swarm, SpawnItem.BunBun, SpawnItem.Gnash, SpawnItem.Umbra, SpawnItem.Hollow, SpawnItem.Sporeback, SpawnItem.Shard, SpawnItem.Cinder,
            SpawnItem.Stitches, SpawnItem.Longneck, SpawnItem.Clown, SpawnItem.Diver, SpawnItem.Conductor, SpawnItem.Bacteria, SpawnItem.Partygoer, SpawnItem.Wyrm, SpawnItem.Lurch, SpawnItem.Warden, SpawnItem.Krampus, SpawnItem.Wendigo };
        static readonly SandTool[] ToolList = { SandTool.Weld, SandTool.Spin, SandTool.Freeze, SandTool.Lift, SandTool.Explode, SandTool.Remove, SandTool.Clear };

        public void Init(PlayerRig rig) { _rig = rig; }
        public void ToggleMenu() { if (MenuOpen) CloseMenu(); else OpenMenu(); }

        public void CloseMenu()
        {
            if (_menu != null) _menu.Shut();
            _menu = null;
            _side = null;
        }

        public void ShowPage(int page) { _page = Mathf.Clamp(page, 0, Pages.Length - 1); CloseMenu(); OpenMenu(); }
        public void DevSelect(byte id) => Select(id);

        void OpenMenu()
        {
            // Floats in front of you: point and click, tap, or poke.
            var cam = _rig.Camera.transform;
            Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 pos = _rig.InVR ? cam.position + f * 0.5f + Vector3.down * 0.1f : cam.TransformPoint(new Vector3(0, 0, 1.15f));
            var rot = _rig.InVR ? Quaternion.LookRotation(-f) : Quaternion.LookRotation(-cam.forward, cam.up);
            Game.Instance.ShowHud("", 0.01f); // no hint across the buttons
            _menu = WorldBoard.Create(new Pose(pos, rot), new Vector2(2.9f, 2.2f), "", solid: false);
            _menu.transform.localScale = Vector3.one * (_rig.InVR ? 0.24f : 0.4f);
            _menu.transform.position += _menu.transform.rotation * new Vector3(0.86f * _menu.transform.localScale.x, 0, 0); // room for the panel beside it
            if (_rig.InVR) _menu.Light.From(_rig.Tools.Left ? _rig.LeftHandVisual : _rig.RightHandVisual, new Vector3(0, 0.02f, 0.16f));
            Sfx.Play(Sfx.Power, pos, 0.16f);
            _look = _selected;
            Fill();
        }

        void Fill()
        {
            _menu.Clear();
            for (int i = 0; i < Pages.Length; i++)
            {
                int p = i;
                _menu.AddButton(Pages[i], new Vector2(-1.15f + i * 0.46f, 0.8f), new Vector2(0.44f, 0.26f), () => { _page = p; _look = -1; _sheet = 0; Fill(); }).SetStyle(i == _page ? "ButtonOn" : "ButtonOff");
            }
            if (_page == 4) FillGuns(); else if (_page == 5) FillMonsters(); else FillThings();
            Layers.SetRecursive(_menu.gameObject, Layers.Actor);
            Looks.Lit(_menu.gameObject);
        }

        SidePanel _side;
        int _look = -1; // what the panel beside the menu shows

        void FillThings()
        {
            bool flies = Game.Instance.Map == null || Game.Instance.Map.Planes;
            int n = _page == 0 ? Things.Length : _page == 1 ? Drive.Length - (flies ? 0 : 2) : _page == 2 ? Alive.Length : ToolList.Length;
            const int per = 15;
            int pages = n > 18 || _page == 0 || _page == 2 ? (n + per - 1) / per : 1, first = 0;
            if (pages > 1)
            {
                _sheet = (_sheet % pages + pages) % pages;
                first = _sheet * per;
                n = Mathf.Min(n, first + per);
                _menu.AddButton("<", new Vector2(-0.92f, -0.92f), new Vector2(0.84f, 0.2f), () => { _sheet--; Fill(); }).SetStyle("Yellow");
                _menu.ContentLabel($"{_sheet + 1} / {pages}", new Vector2(0, -0.92f), 0.08f, Color.white);
                _menu.AddButton(">", new Vector2(0.92f, -0.92f), new Vector2(0.84f, 0.2f), () => { _sheet++; Fill(); }).SetStyle("Yellow");
            }
            for (int i = first; i < n; i++)
            {
                byte id = _page == 0 ? (byte)Things[i] : _page == 1 ? (byte)Drive[i] : _page == 2 ? (byte)Alive[i] : (byte)ToolList[i];
                var b = _menu.AddButton(Label(id), At(i - first), new Vector2(0.84f, 0.22f), () => { _look = id; Fill(); });
                b.SetStyle(id == _look ? "Yellow" : id == _selected ? "ButtonOn" : id == (byte)SandTool.Remove || id == (byte)SandTool.Clear ? "ButtonRed" : "Button");
            }
            if (_look < 0) _look = _page == 0 ? (int)Things[0] : _page == 1 ? (int)Drive[0] : _page == 2 ? (int)Alive[0] : (int)ToolList[0];
            byte show = (byte)_look;
            bool tool = IsTool(show);
            _side = SidePanel.Open(_menu, _side, Label(show).ToUpperInvariant(), Tell(show), tool ? Props.Picture(PocketKind.SpawnGun, 0, 0.45f) : Looks.Thing((SpawnItem)show, 0.95f),
                show == (byte)SandTool.Clear ? "CLEAR ALL" : show == _selected ? "LOADED" : "SELECT", show == _selected ? "ButtonOn" : "Yellow", () => Select(show));
        }

        static string Tell(byte id)
        {
            switch ((SandTool)id)
            {
                case SandTool.Weld: return "Shoot two things to stick them together.";
                case SandTool.Spin: return "Whatever you shoot starts spinning.";
                case SandTool.Freeze: return "Stops it dead in the air. Again to let go.";
                case SandTool.Lift: return "Ties balloons to it. Up it goes.";
                case SandTool.Explode: return "BOOM. Yes, also with monkeys.";
                case SandTool.Remove: return "Makes it disappear.";
                case SandTool.Clear: return "Everything anybody spawned is gone.";
            }
            var i = (SpawnItem)id;
            if (i == SpawnItem.Monkey) return "A friend. Or something to test guns on.";
            if (Props.IsAlive(i)) { var m = Monsters.Get((MonsterKind)(i - SpawnItem.Brute)); return m.Tip + "\n" + m.Perk + ": " + m.PerkTip; }
            if (Rides.Is(i)) return Rides.Get(i).Tip;
            switch (i)
            {
                case SpawnItem.Bomb: return "Drop it, or throw it. Then run.";
                case SpawnItem.Cannon: return "Loud, heavy, and it shoots.";
                case SpawnItem.Banana: return "Slippery and delicious.";
                case SpawnItem.Balloon: return "Weld it to something and it floats away.";
                case SpawnItem.Trampoline: return "The harder you land, the higher you go.";
                case SpawnItem.SpeedPad: return "Get on it. Hold on to your hat.";
                case SpawnItem.Doorway: return "Put down two. In one, out of the other.";
                case SpawnItem.Booster: return "A rocket. Weld it to something, stand back.";
                case SpawnItem.BigFan: return "Blows everything away. You too.";
                case SpawnItem.MagnetBall: return "Everything loose comes to it.";
                case SpawnItem.Dynamite: return "Shoot it, or throw it hard.";
                case SpawnItem.Fireworks: return "It lights itself after three seconds.";
                case SpawnItem.DiscoBall: return "Party. Hangs there by itself.";
                case SpawnItem.SmokeMachine: return "Goes well with the disco ball.";
                case SpawnItem.GlassPane: return "It won't last long.";
                case SpawnItem.Domino: return "Eight in a row. Push the first one.";
                case SpawnItem.Pin: return "Bowling ball not included.";
                case SpawnItem.BigDuck: return "Quack.";
                case SpawnItem.Snowman: return "He has seen things.";
                case SpawnItem.Gnome: return "Don't take your eyes off it.";
                case SpawnItem.RubberDuck: return "Quack, but small.";
                case SpawnItem.Toaster: return "It believes in you.";
                case SpawnItem.HotPotato: return "Not for you.";
                case SpawnItem.MoneyBag: return "It isn't yours. Yet.";
                case SpawnItem.BananaMoon: return "It fell down.";
                case SpawnItem.BarberChair: return "No barber included.";
                case SpawnItem.DrumKit: return "Your neighbours will love it.";
                case SpawnItem.Jukebox: return "Older than you.";
                case SpawnItem.LootChest: return "There's nothing in it. Or is there?";
                case SpawnItem.Booth: return "Everybody wins. Sometimes.";
                case SpawnItem.Tent: return "Home.";
                case SpawnItem.Mannequin: return "It didn't move. Did it?";
                case SpawnItem.Tyre: return "It rolls. Downhill it doesn't stop.";
                case SpawnItem.Pallet: return "Half of all raft building.";
                case SpawnItem.Wheelchair: return "Put somebody in it. Find a hill.";
                case SpawnItem.OldTelly: return "Four channels, all snow.";
                case SpawnItem.TallClock: return "It's always ten to two.";
                case SpawnItem.Cooker: return "Still warm.";
                case SpawnItem.Boombox: return "No batteries. Sing.";
                case SpawnItem.StrawberryCake: return "It's real. Throw it.";
                case SpawnItem.Plunger: return "Don't ask where it's been.";
                case SpawnItem.Microwave: return "Ding.";
                case SpawnItem.SchoolDesk: return "There's gum under it.";
                case SpawnItem.HospitalBed: return "It slides.";
                case SpawnItem.PicnicTable: return "Seats eight, or one Brute.";
                case SpawnItem.AngryGnome: return "He's not lost. He's looking for you.";
            }
            return "Grab it, throw it, weld it to something.";
        }

        static Vector2 At(int i, float row = 0.25f) => new Vector2(-0.92f + (i % 3) * 0.92f, 0.48f - (i / 3) * row);

        int _sheet;

        /// <summary>Take any gun you like: it goes in a free slot and into your hand.</summary>
        void FillGuns()
        {
            if (_look < 0 || _look > Weapons.All.Count) _look = 0;
            const int per = 15;
            int pages = (Weapons.All.Count + per) / per;
            _sheet = (_sheet + pages) % pages;
            _menu.AddButton("<", new Vector2(-0.92f, -0.92f), new Vector2(0.84f, 0.2f), () => { _sheet--; Fill(); }).SetStyle("Yellow");
            _menu.ContentLabel($"{_sheet + 1} / {pages}", new Vector2(0, -0.92f), 0.08f, Color.white);
            _menu.AddButton(">", new Vector2(0.92f, -0.92f), new Vector2(0.84f, 0.2f), () => { _sheet++; Fill(); }).SetStyle("Yellow");
            for (int i = _sheet * per; i <= Mathf.Min(Weapons.All.Count, _sheet * per + per - 1); i++)
            {
                int index = i;
                var g = i < Weapons.All.Count ? Weapons.All[i] : null;
                _menu.AddButton(g != null ? g.Name : "No guns", At(i % per, 0.27f), new Vector2(0.84f, 0.24f), () => { _look = index; Fill(); })
                    .SetStyle(i == _look ? "Yellow" : g == null ? "ButtonRed" : _rig.Tools.Slots.Find(new Pocket(PocketKind.Gun, (int)g.Id)) >= 0 ? "ButtonOn" : "Button");
            }
            var w = _look < Weapons.All.Count ? Weapons.All[_look] : null;
            var id = w != null ? w.Id : WeaponId.None;
            _side = SidePanel.Open(_menu, _side, w != null ? w.Name.ToUpperInvariant() : "NO GUNS", w == null ? "Empties your slots." : (w.Id == WeaponId.Vape || w.Id == WeaponId.Beer ? "Put it to your mouth." : w.Show ? "Hold it up." : w.Shines ? "Trigger: on and off." : w.Thrown ? "Pull the trigger, throw, let go." : w.Id == WeaponId.Railgun ? "Hold the trigger until it goes." : w.Melee ? "Swing it. Faster hurts more." : w.Auto ? "Hold to keep shooting." : w.Id == WeaponId.Sniper ? "Grab the barrel to hold it still." : "One shot at a time.") + "\nDamage " + w.Damage, w != null ? Looks.Gun(id, 0.95f) : null,
                w != null ? "TAKE IT" : "PUT THEM AWAY", "Yellow", () =>
                {
                    CloseMenu();
                    _rig.Tools.Give(id);
                    if (w == null) return;
                    Sfx.Play(Sfx.Step, _rig.HeadPosition, 0.5f);
                    Game.Instance.ShowHud(w.Name + (w.Auto ? "\nHold to keep shooting" : ""), 1.5f);
                });
        }

        /// <summary>Turn into a monster you own, or back into a monkey.</summary>
        void FillMonsters()
        {
            var kinds = new List<MonsterKind>();
            foreach (var k in Monsters.Pickable) if (k != MonsterKind.Umbra || Save.Profile.Has(k)) kinds.Add(k);
            if (_look < 0 || _look > kinds.Count) _look = _rig.AsMonster.HasValue ? kinds.Count : Mathf.Max(0, kinds.IndexOf((MonsterKind)Save.Data.Monster));
            // More than fits: twelve on a page, and MONKEY AGAIN always last.
            const int per = 11;
            int pages = (kinds.Count + per - 1) / per;
            _sheet = (_sheet % pages + pages) % pages;
            _menu.AddButton("<", new Vector2(-0.92f, -0.8f), new Vector2(0.84f, 0.2f), () => { _sheet--; Fill(); }).SetStyle("Yellow");
            _menu.ContentLabel($"{_sheet + 1} / {pages}", new Vector2(0, -0.8f), 0.08f, Color.white);
            _menu.AddButton(">", new Vector2(0.92f, -0.8f), new Vector2(0.84f, 0.2f), () => { _sheet++; Fill(); }).SetStyle("Yellow");
            for (int i = 0; i <= kinds.Count; i++)
            {
                int index = i;
                bool back = i == kinds.Count;
                if (!back && i / per != _sheet) continue;
                _menu.AddButton(back ? "MONKEY AGAIN" : Monsters.Get(kinds[i]).Name, At(back ? per : i % per, 0.33f), new Vector2(0.84f, 0.27f), () => { _look = index; Fill(); })
                    .SetStyle(i == _look ? "Yellow" : back ? "ButtonOn" : !Save.Profile.Has(kinds[i]) ? "ButtonOff" : _rig.AsMonster == kinds[i] ? "ButtonOn" : "Button");
            }
            _menu.ContentLabel("Grab a monkey with one hand and pull with the other", new Vector2(0, -0.98f), 0.075f, new Color(0.85f, 0.9f, 1f));
            bool monkey = _look == kinds.Count;
            var kind = monkey ? MonsterKind.Brute : kinds[_look];
            var info = Monsters.Get(kind);
            bool have = monkey || Save.Profile.Has(kind);
            _side = SidePanel.Open(_menu, _side, monkey ? "MONKEY" : info.Name.ToUpperInvariant(), monkey ? "Back to being yourself." : info.Perk + ": " + info.PerkTip, monkey ? Looks.Monkey(Save.PlayerColor, 0.9f, Save.Data.Hat, Save.Data.Face) : Looks.Monster(kind, 0.95f),
                have ? "BECOME IT" : ShopCatalog.For(kind).Price + " COINS IN THE SHOP", have ? "Yellow" : "ButtonOff", () =>
                {
                    if (!have) { Game.Instance.ShowHud(info.Name + " is locked.\nBuy it in the shop at the hub!", 2.5f); return; }
                    CloseMenu();
                    Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = monkey ? (int)SandTool.BeMonkey : (int)SandTool.BeMonster, B = (int)kind });
                });
        }

        static bool IsTool(int id) => id >= (int)SandTool.Weld && id <= (int)SandTool.Clear;
        static string Label(byte id)
        {
            switch ((SandTool)id)
            {
                case SandTool.Clear: return "Clear all";
                case SandTool.Lift: return "Balloon";
            }
            return IsTool(id) ? ((SandTool)id).ToString() : Props.Label((SpawnItem)id);
        }

        void Select(byte id)
        {
            CloseMenu();
            if (id == (byte)SandTool.Clear) { Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = id, B = -1 }); return; }
            _selected = id;
            Game.Instance.ShowHud("Spawn gun: " + Label(id) + (!IsTool(id) && Rides.Is((SpawnItem)id) ? "\n" + (_rig.InVR ? "Grab it to get on" : "F to get on") : ""), 2f);
            Redress();
        }

        // ---------------------------------------------------------------- how it looks

        /// <summary>The gun's model was just made: put the words on its screen and the thing in its muzzle.</summary>
        public void Dress(GameObject gun) { _gun = gun; Redress(); }
        GameObject _gun;

        void Redress()
        {
            if (_gun == null) { _screen = null; return; }
            if (_screen == null || !_screen.transform.IsChildOf(_gun.transform))
            {
                _screen = Make.Text(_gun.transform, "", new Vector3(0, 0.1525f, 0.0105f), 0.017f, new Color(0.45f, 0.95f, 1f));
                _screen.transform.localRotation = Quaternion.Euler(24f, 0, 0);
            }
            string text = Label(_selected).ToUpperInvariant();
            _screen.text = text.Replace(' ', '\n');
            _screen.transform.localScale = Vector3.one * Mathf.Min(1f, 7.5f / Mathf.Max(4, text.IndexOf(' ') > 0 ? Mathf.Max(text.IndexOf(' '), text.Length - text.IndexOf(' ') - 1) : text.Length));
            if (_mini != null) Destroy(_mini.gameObject);
            _mini = new GameObject("Mini").transform;
            _mini.SetParent(_gun.transform, false);
            _mini.localPosition = new Vector3(0, 0.066f, 0.335f);
            var pic = Shape(_selected, 0.045f);
            if (pic != null) { pic.transform.SetParent(_mini, false); Paint(pic); }
            Layers.SetRecursive(_gun, Layers.Player);
        }

        /// <summary>A copy of the thing to look at; live ones are only an outline of a monkey-sized somebody.</summary>
        static GameObject Shape(byte id, float size)
        {
            if (IsTool(id)) return null;
            var item = (SpawnItem)id;
            if (!Props.IsAlive(item)) return Props.Picture(PocketKind.Prop, id, size);
            var go = new GameObject("Picture");
            float k = Mathf.Min(1f, size / 0.6f);
            Make.Shape(PrimitiveType.Capsule, go.transform, "Body", new Vector3(0, -0.12f * k, 0), new Vector3(0.36f, 0.34f, 0.32f) * k, "Ghost");
            Make.Shape(PrimitiveType.Sphere, go.transform, "Head", new Vector3(0, 0.35f * k, 0), new Vector3(0.3f, 0.32f, 0.3f) * k, "Ghost");
            return go;
        }

        static void Paint(GameObject go)
        {
            var ghost = Palette.ModelMat("Ghost");
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) m[i] = ghost;
                r.sharedMaterials = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Every frame: the see-through copy where the thing will appear.</summary>
        public void Hologram(bool on)
        {
            on &= !MenuOpen && _gun != null;
            if (_mini != null) _mini.localRotation = Quaternion.Euler(15f, Time.time * 90f, 0);
            _flash -= Time.deltaTime;
            RaycastHit hit;
            var ray = _rig.AimRay;
            if (!on || IsTool(_selected) || _flash > 0f || !Physics.Raycast(ray, out hit, 25f, Layers.AllButPlayer, QueryTriggerInteraction.Ignore)) { if (_ghost != null) _ghost.SetActive(false); return; }
            if (_ghost == null || _ghostOf != _selected)
            {
                if (_ghost != null) Destroy(_ghost);
                _ghostOf = _selected;
                _ghost = Shape(_selected, 9f);
                if (_ghost == null) return;
                Paint(_ghost);
                Layers.SetRecursive(_ghost, Layers.Player);
                _ghost.transform.SetParent(_rig.transform.parent, false);
                var b = Make.RenderBounds(_ghost.transform);
                _lift = b.extents.y;
            }
            _ghost.SetActive(true);
            _ghost.transform.SetPositionAndRotation(hit.point + hit.normal * 0.06f + Vector3.up * _lift, Quaternion.Euler(0, Yaw(ray), 0));
        }
        float _lift;

        static float Yaw(Ray ray)
        {
            Vector3 flat = Vector3.ProjectOnPlane(ray.direction, Vector3.up);
            return (flat.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(flat).eulerAngles.y : 0f) + 180f;
        }

        // ---------------------------------------------------------------- pulling the trigger

        public void Fire(Ray ray)
        {
            if (MenuOpen) return;
            _flash = 0.25f;
            RaycastHit hit;
            bool got = Physics.Raycast(ray, out hit, 60f, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            Vector3 muzzle = _gun != null ? _gun.transform.TransformPoint(new Vector3(0, 0.066f, 0.34f)) : ray.origin + ray.direction * 0.4f;
            UnityEngine.XR.XRNode hand = _rig.Tools.Node;
            XRInputs.Buzz(hand, 0.6f, 0.08f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = 0, B = Game.Instance.MyId, P = Num.N(muzzle), Q = Num.N(got ? hit.point : ray.GetPoint(6f)) });
            if (IsTool(_selected))
            {
                if (!got) return;
                var t = hit.collider.GetComponentInParent<NetThing>();
                Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = _selected, B = t != null ? t.Id : -1, P = Num.N(hit.point), Q = Num.N(hit.normal) });
                return;
            }
            Vector3 at = got ? hit.point + hit.normal * 0.06f : ray.GetPoint(6f);
            Game.Instance.Do(new NetAct { Kind = ActKind.Spawn, A = _selected, P = Num.N(at), F = Yaw(ray) });
        }
    }
}
