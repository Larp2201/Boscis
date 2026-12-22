using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum SandTool : byte { Weld = 100, Spin, Freeze, Explode, Remove, Lift, BeMonster, BeMonkey, Clear }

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
        static readonly string[] Pages = { "THINGS", "ALIVE", "TOOLS", "GUNS", "BECOME" };
        static readonly SpawnItem[] Things = { SpawnItem.Crate, SpawnItem.Barrel, SpawnItem.Cone, SpawnItem.Ball, SpawnItem.Car, SpawnItem.Bench, SpawnItem.Tree, SpawnItem.Lamp, SpawnItem.Boulder, SpawnItem.Table, SpawnItem.Banana, SpawnItem.Plank, SpawnItem.Bomb, SpawnItem.Cannon, SpawnItem.Fern, SpawnItem.Balloon };
        static readonly SpawnItem[] Alive = { SpawnItem.Monkey, SpawnItem.Brute, SpawnItem.Crawler, SpawnItem.Statue, SpawnItem.Mimic, SpawnItem.Wilt, SpawnItem.OreGolem, SpawnItem.Swarm, SpawnItem.BunBun, SpawnItem.Hollow };
        static readonly SandTool[] ToolList = { SandTool.Weld, SandTool.Spin, SandTool.Freeze, SandTool.Lift, SandTool.Explode, SandTool.Remove, SandTool.Clear };

        public void Init(PlayerRig rig) { _rig = rig; }
        public void ToggleMenu() { if (MenuOpen) CloseMenu(); else OpenMenu(); }

        public void CloseMenu()
        {
            if (_menu != null) Destroy(_menu.gameObject);
            _menu = null;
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
            _menu = WorldBoard.Create(new Pose(pos, rot), new Vector2(2.9f, 2.2f), "SPAWN GUN", solid: false);
            _menu.transform.localScale = Vector3.one * (_rig.InVR ? 0.24f : 0.42f);
            Fill();
        }

        void Fill()
        {
            _menu.Clear();
            for (int i = 0; i < Pages.Length; i++)
            {
                int p = i;
                _menu.AddButton(Pages[i], new Vector2(-1.12f + i * 0.56f, 0.66f), new Vector2(0.53f, 0.26f), () => { _page = p; Fill(); }).SetStyle(i == _page ? "ButtonOn" : "ButtonOff");
            }
            if (_page == 3) { FillGuns(); return; }
            if (_page == 4) { FillMonsters(); return; }
            int n = _page == 0 ? Things.Length : _page == 1 ? Alive.Length : ToolList.Length;
            for (int i = 0; i < n; i++)
            {
                byte id = _page == 0 ? (byte)Things[i] : _page == 1 ? (byte)Alive[i] : (byte)ToolList[i];
                var b = _menu.AddButton(Label(id), At(i), new Vector2(0.84f, 0.23f), () => Select(id));
                b.SetStyle(id == _selected ? "ButtonOn" : id == (byte)SandTool.Remove || id == (byte)SandTool.Clear ? "ButtonRed" : "Button");
            }
        }

        static Vector2 At(int i, float row = 0.265f) => new Vector2(-0.92f + (i % 3) * 0.92f, 0.36f - (i / 3) * row);

        /// <summary>Take any gun you like: it goes in a free slot and into your hand.</summary>
        void FillGuns()
        {
            for (int i = 0; i <= Weapons.All.Count; i++)
            {
                var w = i < Weapons.All.Count ? Weapons.All[i] : null;
                var id = w != null ? w.Id : WeaponId.None;
                _menu.AddButton(w != null ? w.Name : "No guns", At(i, 0.36f), new Vector2(0.84f, 0.3f), () =>
                {
                    CloseMenu();
                    _rig.Tools.Give(id);
                    if (w == null) return;
                    Sfx.Play(Sfx.Step, _rig.HeadPosition, 0.5f);
                    Game.Instance.ShowHud(w.Name + (w.Auto ? "\nHold to keep shooting" : ""), 1.5f);
                }).SetStyle(w == null ? "ButtonRed" : _rig.Tools.Slots.Find(new Pocket(PocketKind.Gun, (int)id)) >= 0 ? "ButtonOn" : "Button");
            }
        }

        /// <summary>Turn into a monster you own, or back into a monkey.</summary>
        void FillMonsters()
        {
            for (int i = 0; i <= Monsters.Pickable.Length; i++)
            {
                bool monkey = i == Monsters.Pickable.Length;
                var kind = monkey ? MonsterKind.Brute : Monsters.Pickable[i];
                bool have = monkey || Save.Profile.Has(kind);
                var item = monkey ? null : ShopCatalog.For(kind);
                string name = monkey ? "MONKEY AGAIN" : Monsters.Get(kind).Name + (have || item == null ? "" : "\n" + item.Price + " coins");
                _menu.AddButton(name, At(i, 0.36f), new Vector2(0.84f, 0.3f), () =>
                {
                    if (!have) { Game.Instance.ShowHud(Monsters.Get(kind).Name + " is locked.\nBuy it in the shop at the hub!", 2.5f); return; }
                    CloseMenu();
                    Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = monkey ? (int)SandTool.BeMonkey : (int)SandTool.BeMonster, B = (int)kind });
                }).SetStyle(monkey ? "Yellow" : !have ? "ButtonOff" : _rig.AsMonster == kind ? "ButtonOn" : "Button");
            }
            _menu.ContentLabel("Touch a monkey while you're a monster and it's dinner", new Vector2(0, -0.98f), 0.075f, new Color(0.85f, 0.9f, 1f));
        }

        static string Label(byte id)
        {
            switch ((SandTool)id)
            {
                case SandTool.Clear: return "Clear all";
                case SandTool.Lift: return "Balloon";
            }
            return id >= 100 ? ((SandTool)id).ToString() : Props.Label((SpawnItem)id);
        }

        void Select(byte id)
        {
            CloseMenu();
            if (id == (byte)SandTool.Clear) { Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = id, B = -1 }); return; }
            _selected = id;
            Game.Instance.ShowHud("Spawn gun: " + Label(id) + (id == (byte)SpawnItem.Car ? "\n" + (_rig.InVR ? "Grab the steering wheel to drive it" : Controls.Phone ? "GRAB it to get in" : "F to get in") : ""), 2f);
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
            if (id >= 100) return null;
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
            if (!on || _selected >= 100 || _flash > 0f || !Physics.Raycast(ray, out hit, 25f, Layers.AllButPlayer, QueryTriggerInteraction.Ignore)) { if (_ghost != null) _ghost.SetActive(false); return; }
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
            if (_selected >= 100)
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
