using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    public enum ToolKind { Hands, Pickaxe, SpawnGun, Weapon }

    /// <summary>
    /// What's in your right hand. PC: 1 = hands, 2 = pickaxe, 3 = spawn gun, R = next, left click = use, Tab = spawn menu.
    /// VR: B = next tool, trigger = use, Y = spawn menu. The map decides which tools you may use; modes hand out guns.
    /// </summary>
    public class ToolBelt : MonoBehaviour
    {
        public ToolKind Current { get; private set; } = ToolKind.Hands;
        public WeaponId Gun { get; private set; }
        public bool PickaxeAllowed { get; private set; }
        public bool GunAllowed { get; private set; }
        public bool MenuOpen => _spawner.MenuOpen;
        /// <summary>0..1, how much the gun just kicked.</summary>
        public float Kick { get; private set; }
        /// <summary>The gun you're really shooting: the Banana Gun ability swaps it for a while.</summary>
        public WeaponId Shooting => _rig.Using(Ability.BananaGun) ? WeaponId.BananaGun : Gun;

        PlayerRig _rig;
        GameObject _model;
        Transform _spin;
        SpawnGun _spawner;
        WeaponId _shown = (WeaponId)255;
        readonly ButtonEdge _cycle = new ButtonEdge(), _use = new ButtonEdge(), _menu = new ButtonEdge(), _punchL = new ButtonEdge(), _punchR = new ButtonEdge();
        float _wait, _spinSpeed, _punchWait;
        Vector3 _lastPick;

        public void Init(PlayerRig rig)
        {
            _rig = rig;
            _spawner = gameObject.AddComponent<SpawnGun>();
            _spawner.Init(rig);
        }

        public bool HandBusy(XRNode node) => node == XRNode.RightHand && Current != ToolKind.Hands;

        public void SetAllowed(bool pickaxe, bool gun)
        {
            PickaxeAllowed = pickaxe;
            GunAllowed = gun;
            if (!Allowed(Current)) Equip(ToolKind.Hands);
        }

        public void DevMenu(int page) { Equip(ToolKind.SpawnGun); _spawner.ShowPage(page); }

        bool Allowed(ToolKind k) => k == ToolKind.Hands || (k == ToolKind.Pickaxe && PickaxeAllowed) || (k == ToolKind.SpawnGun && GunAllowed) || (k == ToolKind.Weapon && Shooting != WeaponId.None);

        /// <summary>The mode gives you a gun, or takes it away.</summary>
        public void Give(WeaponId w)
        {
            Gun = w;
            _wait = 0f;
            Equip(w == WeaponId.None ? ToolKind.Hands : ToolKind.Weapon);
        }

        public void Equip(ToolKind kind)
        {
            if (!Allowed(kind))
            {
                if (kind == ToolKind.Pickaxe) Game.Instance.ShowHud("No pickaxe here - go to the mine!", 2f);
                if (kind == ToolKind.SpawnGun) Game.Instance.ShowHud("The spawn gun only works in Sandbox", 2f);
                return;
            }
            Current = kind;
            if (kind != ToolKind.Hands) _rig.RightGrab.Drop();
            _spawner.CloseMenu();
            ShowModel();
        }

        void ShowModel()
        {
            if (_model != null) Destroy(_model);
            _model = null;
            _spin = null;
            _shown = Shooting;
            string name = Current == ToolKind.Pickaxe ? "Pickaxe" : Current == ToolKind.SpawnGun ? "SpawnGun" : Current == ToolKind.Weapon && Weapons.Get(Shooting) != null ? Weapons.Get(Shooting).Model : null;
            if (name == null) return;
            _model = new GameObject("Tool");
            _model.transform.SetParent(_rig.transform, false);
            var m = Make.Model(name, _model.transform);
            if (m != null) _spin = Make.Find(m.transform, "Metal_Spin");
            Layers.SetRecursive(_model, Layers.Player);
            PlaceTool();
        }

        /// <summary>After the hands moved: put the tool in the fist.</summary>
        public void PlaceTool()
        {
            if (_model == null) return;
            var hand = _rig.RightHandVisual;
            var q = Current == ToolKind.Pickaxe ? Fist.Stick(hand.rotation, false)
                : _rig.InVR ? Quaternion.LookRotation(_rig.AimRay.direction, Fist.Gun(hand.rotation, false) * Vector3.up) * Quaternion.Euler(-Kick * 9f, 0, 0) : Fist.Gun(hand.rotation, false);
            _model.transform.SetPositionAndRotation(hand.position, q);
        }

        void Next()
        {
            var next = Current;
            for (int i = 0; i < 4; i++)
            {
                next = (ToolKind)(((int)next + 1) % 4);
                if (Allowed(next)) break;
            }
            Equip(next);
        }

        void Update()
        {
            bool vr = _rig.InVR;
            _wait -= Time.deltaTime;
            _punchWait -= Time.deltaTime;
            Kick = Mathf.MoveTowards(Kick, 0f, Time.deltaTime * 7f);
            if (_rig.Dead) return;

            // The Banana Gun ability: a gun out of nowhere, gone when it runs out.
            if (_rig.Using(Ability.BananaGun) && _shown != WeaponId.BananaGun) { Current = ToolKind.Weapon; ShowModel(); }
            else if (Current == ToolKind.Weapon && _shown != Shooting) { if (Gun == WeaponId.None) Equip(ToolKind.Hands); else ShowModel(); }

            if (vr)
            {
                if (_cycle.Pressed(XRInputs.Secondary(XRNode.RightHand))) Next();
                if (_menu.Pressed(XRInputs.Secondary(XRNode.LeftHand)) && GunAllowed) { if (Current != ToolKind.SpawnGun) Equip(ToolKind.SpawnGun); _spawner.ToggleMenu(); }
            }
            else
            {
                if (Controls.Number == 1) Equip(ToolKind.Hands);
                if (Controls.Number == 2) Equip(Gun == WeaponId.None ? ToolKind.Pickaxe : ToolKind.Weapon);
                if (Controls.Number == 3) Equip(ToolKind.SpawnGun);
                if (Controls.NextTool) Next();
                if (Controls.Menu && GunAllowed) { if (Current != ToolKind.SpawnGun) Equip(ToolKind.SpawnGun); _spawner.ToggleMenu(); }
            }

            Ray tap;
            if (!vr && Controls.Tap(out tap) && PressButton(tap, 6f)) return;
            bool held = vr ? XRInputs.Trigger(XRNode.RightHand) > 0.55f : Controls.UseHeld;
            bool use = vr ? _use.Pressed(held) : Controls.Use;
            if (!vr && use && _rig.RightGrab.Holding) return; // that click throws what you hold
            if (use && !vr && PressButton(_rig.AimRay, 4.5f)) return;

            switch (Current)
            {
                case ToolKind.Hands:
                    if (use && _rig.AsMonster == MonsterKind.Wilt)
                    {
                        Game.Instance.Do(new NetAct { Kind = ActKind.Vine, Q = Num.N(_rig.AimRay.direction) });
                        break;
                    }
                    if (vr) { PunchVR(true, _punchL); PunchVR(false, _punchR); }
                    else if (use) { _rig.Punch(); PunchAimed(); }
                    break;
                case ToolKind.Pickaxe:
                    if (vr) PickaxeSwingVR();
                    else if ((use || held) && _wait <= 0f) { _wait = 0.38f; _rig.Punch(); PickaxeHitAimed(); }
                    break;
                case ToolKind.SpawnGun:
                    if (use) _spawner.Fire(_rig.AimRay);
                    break;
                case ToolKind.Weapon:
                    Shoot(use, held);
                    break;
            }
        }

        // ---------------------------------------------------------------- guns

        void Shoot(bool pressed, bool held)
        {
            var w = Weapons.Get(Shooting);
            if (w == null) return;
            if (_spin != null)
            {
                _spinSpeed = Mathf.MoveTowards(_spinSpeed, held ? 1500f : 0f, Time.deltaTime * 2500f);
                _spin.Rotate(0, 0, _spinSpeed * Time.deltaTime, Space.Self);
            }
            if (_wait > 0f || !(w.Auto ? held : pressed) || _rig.Frozen && !Game.Instance.CanShootFrozen) return;
            _wait = w.Delay;
            Kick = Mathf.Min(1f, Kick + (w.Auto ? 0.3f : 1f));
            XRInputs.Buzz(XRNode.RightHand, w.Auto ? 0.35f : 0.8f, 0.05f);

            Ray ray = _rig.AimRay;
            Vector3 muzzle = _model != null ? _model.transform.TransformPoint(new Vector3(0, 0.05f, w.Id == WeaponId.Pistol || w.Id == WeaponId.Revolver ? 0.22f : 0.55f)) : ray.origin;
            Vector3 end = ray.GetPoint(w.Range);
            var damage = new Dictionary<int, int>();
            var where = new Dictionary<int, Vector3>();
            for (int i = 0; i < w.Pellets; i++)
            {
                Vector2 c = Random.insideUnitCircle * w.Spread;
                Vector3 dir = Quaternion.LookRotation(ray.direction) * Quaternion.Euler(c.x, c.y, 0) * Vector3.forward;
                RaycastHit hit;
                if (!Trace(ray.origin, dir, w.Range, out hit)) { if (i == 0) end = ray.origin + dir * w.Range; continue; }
                if (i == 0) end = hit.point;
                int id = TargetOf(hit.collider);
                if (id >= 0) { int d; damage.TryGetValue(id, out d); damage[id] = d + w.Damage; where[id] = hit.point; }
                else if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(dir * w.Damage * 0.12f, hit.point, ForceMode.Impulse);
            }
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(muzzle), Q = Num.N(end) });
            if (w.Splash > 0f) { Game.Instance.Do(new NetAct { Kind = ActKind.Explode, A = (int)w.Id, P = Num.N(end), F = Vector3.Distance(muzzle, end) / 38f }); return; }
            foreach (var kv in damage)
                Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = kv.Key, B = kv.Value, P = Num.N(where[kv.Key]), F = (int)w.Id });
        }

        /// <summary>First thing a bullet meets that isn't yourself.</summary>
        static bool Trace(Vector3 from, Vector3 dir, float range, out RaycastHit hit)
        {
            int me = Game.Instance.MyId;
            for (int i = 0; i < 4; i++)
            {
                if (!Physics.Raycast(from, dir, out hit, range, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return false;
                bool skip = TargetOf(hit.collider) == me && me >= 0 || hit.collider.isTrigger && TargetOf(hit.collider) < 0;
                if (!skip) return true;
                from = hit.point + dir * 0.02f;
                range -= hit.distance;
            }
            hit = default(RaycastHit);
            return false;
        }

        /// <summary>Whose body is this? -1 = nobody's.</summary>
        public static int TargetOf(Collider c)
        {
            var h = c.GetComponent<Hitbox>();
            if (h != null) return h.TargetId;
            var r = c.GetComponent<RipSpot>();
            if (r != null) return r.TargetId;
            var t = c.GetComponentInParent<NetThing>();
            return t != null && (t.Kind == NetThing.Runner || t.Kind == NetThing.Monster) ? t.Id : -1;
        }

        // ---------------------------------------------------------------- hands

        static readonly Collider[] Near = new Collider[16];

        /// <summary>VR: a fist moving fast into somebody.</summary>
        void PunchVR(bool left, ButtonEdge edge)
        {
            if (_punchWait > 0f) return;
            Vector3 v = _rig.HandVelocity(left) - _rig.Mover.Velocity;
            if (v.magnitude < 2.2f || !(left ? _rig.LeftFist : _rig.RightFist)) return;
            Vector3 at = (left ? _rig.LeftHandVisual : _rig.RightHandVisual).position;
            int n = Physics.OverlapSphereNonAlloc(at, 0.14f, Near, Layers.ActorMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                int id = TargetOf(Near[i]);
                if (id < 0 || id == Game.Instance.MyId) continue;
                Land(id, Mathf.Clamp(v.magnitude, 2f, 9f), at, left ? XRNode.LeftHand : XRNode.RightHand);
                return;
            }
        }

        void PunchAimed()
        {
            RaycastHit hit;
            if (!Physics.SphereCast(_rig.AimRay, 0.1f, out hit, 2.1f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            var cart = hit.collider.GetComponentInParent<MineCart>();
            if (cart != null) { if (Time.time - _rig.RightGrab.LastDrop > 0.25f) cart.Push(); return; }
            int id = TargetOf(hit.collider);
            if (id >= 0 && id != Game.Instance.MyId && _punchWait <= 0f) Land(id, 5f, hit.point, XRNode.RightHand);
        }

        void Land(int id, float power, Vector3 at, XRNode hand)
        {
            _punchWait = 0.35f;
            XRInputs.Buzz(hand, 0.8f, 0.09f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(at) });
            Game.Instance.Do(new NetAct { Kind = ActKind.Punch, A = id, F = power, P = Num.N(at) });
        }

        /// <summary>PC: click/E on a board button you're looking at. Phone: tap it.</summary>
        bool PressButton(Ray ray, float range)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, range, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return false;
            var btn = hit.collider.GetComponent<PokeButton>();
            if (btn == null || !btn.Interactable) return false;
            _rig.Punch();
            btn.Press(XRNode.RightHand);
            return true;
        }

        // ---------------------------------------------------------------- pickaxe

        void PickaxeHitAimed()
        {
            RaycastHit hit;
            if (!Physics.Raycast(_rig.AimRay, out hit, 2.8f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            var ore = hit.collider.GetComponentInParent<OreRock>();
            if (ore != null) { ore.Hit(hit.point, hit.normal); return; }
            int id = TargetOf(hit.collider);
            if (id >= 0 && id != Game.Instance.MyId) Land(id, 6f, hit.point, XRNode.RightHand);
        }

        void PickaxeSwingVR()
        {
            if (_model == null) return;
            // The pick's head is 55 cm up the handle; it counts when it moves fast into a rock.
            Vector3 head = _model.transform.TransformPoint(new Vector3(0, 0.55f, 0.1f));
            Vector3 vel = (head - _lastPick) / Mathf.Max(Time.deltaTime, 1e-4f) - _rig.Mover.Velocity;
            _lastPick = head;
            if (_wait > 0f || vel.magnitude < 2f) return;
            int n = Physics.OverlapSphereNonAlloc(head, 0.16f, Near, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var ore = Near[i].GetComponentInParent<OreRock>();
                int id = TargetOf(Near[i]);
                if (ore == null && (id < 0 || id == Game.Instance.MyId)) continue;
                _wait = 0.25f;
                XRInputs.Buzz(XRNode.RightHand, 0.8f, 0.08f);
                if (ore != null) ore.Hit(head, -vel.normalized); else Land(id, 6f, head, XRNode.RightHand);
                return;
            }
        }
    }

    public enum SandTool : byte { Weld = 100, Spin, Freeze, Explode, Remove, Lift, BeMonster, BeMonkey, Clear }

    /// <summary>The spawn gun in your hand: pick something in the menu, shoot to make it. The host does the actual work (Sandbox.cs).</summary>
    public class SpawnGun : MonoBehaviour
    {
        public bool MenuOpen => _menu != null;
        PlayerRig _rig;
        WorldBoard _menu;
        byte _selected = (byte)SpawnItem.Crate;
        int _page;
        static readonly SpawnItem[] Things = { SpawnItem.Crate, SpawnItem.Barrel, SpawnItem.Cone, SpawnItem.Ball, SpawnItem.Car, SpawnItem.Bench, SpawnItem.Tree, SpawnItem.Lamp, SpawnItem.Boulder, SpawnItem.Table, SpawnItem.Banana, SpawnItem.Plank, SpawnItem.Bomb, SpawnItem.Cannon, SpawnItem.Fern, SpawnItem.Balloon };
        static readonly SpawnItem[] Alive = { SpawnItem.Monkey, SpawnItem.Brute, SpawnItem.Crawler, SpawnItem.Statue, SpawnItem.Mimic, SpawnItem.Wilt, SpawnItem.OreGolem, SpawnItem.Swarm, SpawnItem.BunBun, SpawnItem.Hollow };
        static readonly SandTool[] ToolList = { SandTool.Weld, SandTool.Spin, SandTool.Freeze, SandTool.Lift, SandTool.Explode, SandTool.Remove, SandTool.BeMonster, SandTool.BeMonkey, SandTool.Clear };

        public void Init(PlayerRig rig) { _rig = rig; }
        public void ToggleMenu() { if (MenuOpen) CloseMenu(); else OpenMenu(); }

        public void CloseMenu()
        {
            if (_menu != null) Destroy(_menu.gameObject);
            _menu = null;
        }

        public void ShowPage(int page) { _page = page; CloseMenu(); OpenMenu(); }

        void OpenMenu()
        {
            // Floats in front of you: point and click, tap, or poke.
            var cam = _rig.Camera.transform;
            Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 pos = _rig.InVR ? cam.position + f * 0.52f + Vector3.down * 0.12f : cam.TransformPoint(new Vector3(0, 0, 1.15f));
            var rot = _rig.InVR ? Quaternion.LookRotation(-f) : Quaternion.LookRotation(-cam.forward, cam.up);
            Game.Instance.ShowHud("", 0.01f); // no hint across the buttons
            _menu = WorldBoard.Create(new Pose(pos, rot), new Vector2(2.7f, 2.2f), "SPAWN GUN", solid: false);
            _menu.transform.localScale = Vector3.one * (_rig.InVR ? 0.24f : 0.42f);
            Fill();
        }

        void Fill()
        {
            _menu.Clear();
            string[] pages = { "THINGS", "ALIVE", "TOOLS", "GUNS" };
            for (int i = 0; i < pages.Length; i++)
            {
                int p = i;
                _menu.AddButton(pages[i], new Vector2(-0.96f + i * 0.64f, 0.66f), new Vector2(0.6f, 0.26f), () => { _page = p; Fill(); }).SetStyle(i == _page ? "ButtonOn" : "ButtonOff");
            }
            if (_page == 3) { FillGuns(); return; }
            int n = _page == 0 ? Things.Length : _page == 1 ? Alive.Length : ToolList.Length;
            for (int i = 0; i < n; i++)
            {
                byte id = _page == 0 ? (byte)Things[i] : _page == 1 ? (byte)Alive[i] : (byte)ToolList[i];
                var b = _menu.AddButton(Label(id), new Vector2(-0.86f + (i % 3) * 0.86f, 0.36f - (i / 3) * 0.265f), new Vector2(0.8f, 0.23f), () => Select(id));
                b.SetStyle(id == _selected ? "ButtonOn" : id == (byte)SandTool.Remove || id == (byte)SandTool.Clear ? "ButtonRed" : "Button");
            }
        }

        /// <summary>Take any gun you like. R (PC), B (VR) or TOOL (phone) switches between it, your hands and the spawn gun.</summary>
        void FillGuns()
        {
            for (int i = 0; i <= Weapons.All.Count; i++)
            {
                var w = i < Weapons.All.Count ? Weapons.All[i] : null;
                var id = w != null ? w.Id : WeaponId.None;
                _menu.AddButton(w != null ? w.Name : "No gun", new Vector2(-0.86f + (i % 3) * 0.86f, 0.3f - (i / 3) * 0.36f), new Vector2(0.8f, 0.3f), () =>
                {
                    CloseMenu();
                    _rig.Tools.Give(id);
                    if (w == null) return;
                    Sfx.Play(Sfx.Step, _rig.HeadPosition, 0.5f);
                    Game.Instance.ShowHud(w.Name + (w.Auto ? "\nHold to keep shooting" : ""), 1.5f);
                }).SetStyle(w == null ? "ButtonRed" : id == _rig.Tools.Gun ? "ButtonOn" : "Button");
            }
        }

        static string Label(byte id)
        {
            switch ((SandTool)id)
            {
                case SandTool.BeMonster: return "Be a monster";
                case SandTool.BeMonkey: return "Be a monkey";
                case SandTool.Clear: return "Clear all";
                case SandTool.Lift: return "Balloon";
            }
            return id >= 100 ? ((SandTool)id).ToString() : Props.Label((SpawnItem)id);
        }

        void Select(byte id)
        {
            CloseMenu();
            if (id == (byte)SandTool.BeMonster || id == (byte)SandTool.BeMonkey || id == (byte)SandTool.Clear)
            {
                Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = id, B = -1 });
                return;
            }
            _selected = id;
            Game.Instance.ShowHud("Spawn gun: " + Label(id), 1.5f);
        }

        public void Fire(Ray ray)
        {
            if (MenuOpen) return;
            RaycastHit hit;
            bool got = Physics.Raycast(ray, out hit, 60f, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = 0, B = Game.Instance.MyId, P = Num.N(ray.origin + ray.direction * 0.4f + Vector3.down * 0.05f), Q = Num.N(got ? hit.point : ray.GetPoint(6f)) });
            if (_selected >= 100)
            {
                if (!got) return;
                var t = hit.collider.GetComponentInParent<NetThing>();
                Game.Instance.Do(new NetAct { Kind = ActKind.Tool, A = _selected, B = t != null ? t.Id : -1, P = Num.N(hit.point), Q = Num.N(hit.normal) });
                return;
            }
            Vector3 at = got ? hit.point + hit.normal * 0.06f : ray.GetPoint(6f);
            Vector3 flat = Vector3.ProjectOnPlane(ray.direction, Vector3.up);
            float yaw = (flat.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(flat).eulerAngles.y : 0f) + 180f;
            Game.Instance.Do(new NetAct { Kind = ActKind.Spawn, A = _selected, P = Num.N(at), F = yaw });
        }
    }
}
