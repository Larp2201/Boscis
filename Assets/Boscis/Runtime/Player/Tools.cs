using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    public enum ToolKind { Hands, Pickaxe, SpawnGun, Weapon }

    /// <summary>
    /// Your guns and tools, and the slots on your body they live in (<see cref="Inventory"/>: most modes one, PvP two, Sandbox four).
    /// VR: reach for your hip or over your shoulder and squeeze the grip to take something out; let go and it goes back by itself.
    ///     Let go of something loose next to an empty slot to keep it. B = next one, without holding the grip.
    /// PC: 1-4 = that slot (again: put it away), R = next, left click = use, Tab = spawn menu.
    /// </summary>
    public partial class ToolBelt : MonoBehaviour
    {
        public readonly Inventory Slots = new Inventory();
        /// <summary>A gun the game puts in your hand for a moment, outside your slots (Russian Roulette). Its trigger only does this.</summary>
        public WeaponId Loan { get; private set; }
        public System.Action Trigger;
        /// <summary>What's in your hand now.</summary>
        public ToolKind Current
        {
            get
            {
                if (Loan != WeaponId.None) return ToolKind.Weapon;
                if (_rig.Using(Ability.BananaGun)) return ToolKind.Weapon;
                if (_rig.PowerHands) return ToolKind.Hands; // put away until you land
                switch (Slots.Held.Kind)
                {
                    case PocketKind.Gun: return ToolKind.Weapon;
                    case PocketKind.Pickaxe: return ToolKind.Pickaxe;
                    case PocketKind.SpawnGun: return ToolKind.SpawnGun;
                    default: return ToolKind.Hands;
                }
            }
        }
        public WeaponId Gun => Slots.Held.Kind == PocketKind.Gun ? (WeaponId)Slots.Held.Variant : WeaponId.None;
        /// <summary>The gun you're really shooting: the Banana Gun ability swaps it for a while.</summary>
        public WeaponId Shooting => Loan != WeaponId.None ? Loan : _rig.Using(Ability.BananaGun) ? WeaponId.BananaGun : Gun;
        /// <summary>Where the barrel of the gun in your hand ends, and which way it points.</summary>
        public Vector3 MuzzlePoint => _model != null ? _model.transform.TransformPoint(Muzzle(Shooting)) : _rig.AimRay.origin;
        public Vector3 Barrel => _model != null ? _model.transform.forward : _rig.AimRay.direction;
        public bool HasPickaxe => Slots.Find(new Pocket(PocketKind.Pickaxe)) >= 0;
        public bool SpawnGunAllowed { get; private set; }
        public bool MenuOpen => _spawner.MenuOpen;
        /// <summary>0..1, how much the gun just kicked.</summary>
        public float Kick { get; private set; }
        /// <summary>It's in your left hand (VR only).</summary>
        public bool Left => _left && _rig.InVR;
        /// <summary>A pickaxe, a knife, a bat: held like a stick, not like a gun.</summary>
        public bool OnStick => Current == ToolKind.Pickaxe || Current == ToolKind.Weapon && Weapons.Get(Shooting) != null && Stick(Weapons.Get(Shooting));
        /// <summary>Held like a stick (a bat, a flag, a pint), not like a gun.</summary>
        public static bool Stick(Weapon w) => w.Melee || w.Id == WeaponId.Vape || w.Id == WeaponId.Beer || w.Show;

        /// <summary>Your other hand is on the barrel (VR): the gun turns slowly and kicks less.</summary>
        public bool Braced { get; private set; }
        Quaternion _braceTurn = Quaternion.identity;
        float _foreAt;

        /// <summary>How far along the gun a second hand fits: from, to. Nothing for a pistol.</summary>
        static Vector2 ForeRange(WeaponId w)
        {
            switch (Weapons.Plain(w))
            {
                case WeaponId.Sniper: return new Vector2(0.16f, 0.62f);
                case WeaponId.Rifle: return new Vector2(0.17f, 0.45f);
                case WeaponId.BoltRifle: return new Vector2(0.16f, 0.5f);
                case WeaponId.Shotgun: return new Vector2(0.17f, 0.40f);
                case WeaponId.Minigun: return new Vector2(0.10f, 0.40f);
                case WeaponId.Launcher: return new Vector2(0.12f, 0.36f);
                case WeaponId.Crossbow: return new Vector2(0.14f, 0.34f);
                case WeaponId.DrumGun: return new Vector2(0.16f, 0.36f);
                case WeaponId.LeverGun: return new Vector2(0.16f, 0.46f);
                case WeaponId.Smg: return new Vector2(0.12f, 0.24f);
                case WeaponId.Railgun: return new Vector2(0.16f, 0.6f);
                case WeaponId.Harpoon: return new Vector2(0.15f, 0.44f);
                case WeaponId.Flamer: return new Vector2(0.15f, 0.34f);
                case WeaponId.DoubleBarrel: return new Vector2(0.12f, 0.4f);
                case WeaponId.GoldCannon: return new Vector2(0.14f, 0.3f);
                case WeaponId.Chainsaw: return new Vector2(0.05f, 0.13f);
                default: return Vector2.zero;
            }
        }

        /// <summary>The free hand squeezes: is the barrel in it?</summary>
        bool Brace(bool left)
        {
            if (Current != ToolKind.Weapon || Loan != WeaponId.None || _model == null || left == Left) return false;
            var range = ForeRange(Shooting);
            if (range.y <= 0f) return false;
            Vector3 p = _model.transform.InverseTransformPoint(_rig.RealHand(left));
            float z = Mathf.Clamp(p.z, range.x, range.y);
            if ((p - new Vector3(0, 0.03f, z)).magnitude > 0.15f) return false;
            _foreAt = z;
            Braced = true;
            _braceTurn = Quaternion.identity;
            // The gun doesn't jump when you grab it: remember how it lay between your hands.
            Quaternion now = _model.transform.rotation;
            _braceTurn = Quaternion.Inverse(Between(now)) * now;
            XRInputs.Buzz(left ? XRNode.LeftHand : XRNode.RightHand, 0.4f, 0.05f);
            Sfx.Play(Sfx.Click, _model.transform.position, 0.3f);
            return true;
        }

        /// <summary>From the hand on the grip to the hand on the barrel.</summary>
        Quaternion Between(Quaternion wrist)
        {
            Vector3 d = _rig.RealHand(!Left) - _rig.RealHand(Left);
            return d.sqrMagnitude < 0.0025f ? wrist : Quaternion.LookRotation(d, wrist * Vector3.up);
        }

        /// <summary>Which way the gun points when both hands hold it.</summary>
        public Quaternion BothHands(Quaternion wrist) => Between(wrist) * _braceTurn;

        /// <summary>Where the hand on the barrel is, when the other one is here.</summary>
        public Vector3 Fore(Vector3 hand, Quaternion turn)
        {
            Quaternion q = Fist.Gun(turn, Left);
            return hand + turn * Fist.Palm + q * new Vector3(0, 0.02f, _foreAt);
        }

        void KeepBrace()
        {
            if (!Braced) return;
            var other = Left ? XRNode.RightHand : XRNode.LeftHand;
            if (!_rig.InVR || Current != ToolKind.Weapon || ForeRange(Shooting).y <= 0f || XRInputs.Grip(other) < 0.4f || _rig.Dead || (_rig.RealHand(!Left) - _rig.RealHand(Left)).magnitude > 1.1f) Braced = false;
        }

        public XRNode Node => Left ? XRNode.LeftHand : XRNode.RightHand;

        PlayerRig _rig;
        GameObject _model;
        Scope _scope;
        float _nextHole;
        Transform _spin;
        SpawnGun _spawner;
        Pockets _pockets;
        bool _left, _byGrip;            // in the left hand; taken out by squeezing (so letting go puts it back)
        ToolKind _shownKind;
        WeaponId _shownGun;
        readonly ButtonEdge _cycle = new ButtonEdge(), _use = new ButtonEdge(), _menu = new ButtonEdge(), _punchL = new ButtonEdge(), _punchR = new ButtonEdge();
        float _wait, _spinSpeed, _punchWait;
        Vector3 _lastPick;

        public void Init(PlayerRig rig)
        {
            _rig = rig;
            _spawner = gameObject.AddComponent<SpawnGun>();
            _spawner.Init(rig);
            _pockets = gameObject.AddComponent<Pockets>();
            _pockets.Init(rig, this);
        }

        public bool HandBusy(XRNode node) => Current != ToolKind.Hands && node == Node;

        // ---------------------------------------------------------------- what's in the slots

        public void CloseMenu() => _spawner.CloseMenu();

        /// <summary>A new map: empty slots, as many as this mode gives you.</summary>
        public void NewWorld(int slots, bool spawnGun, bool pickaxe)
        {
            _spawner.CloseMenu();
            Loan = WeaponId.None;
            Slots.Reset(slots);
            _left = _byGrip = false;
            SpawnGunAllowed = spawnGun;
            if (spawnGun) Slots.Put(new Pocket(PocketKind.SpawnGun));
            if (pickaxe) Slots.Put(new Pocket(PocketKind.Pickaxe));
            Changed();
        }

        /// <summary>In the lab you carry the guns you bought.</summary>
        public void LabGuns()
        {
            if (Game.Instance.World.Map != "hub") return;
            for (int i = 0; i < Slots.Count; i++) if (Slots[i].Kind == PocketKind.Gun && Slots[i].Variant != (int)WeaponId.Flashlight && !Save.Data.Guns.Contains(Slots[i].Variant)) Slots.TakeOut(i);
            foreach (int g in Save.Data.Guns) Slots.Put(new Pocket(PocketKind.Gun, g));
            Changed();
        }

        /// <summary>A flashlight from the rack at the mine.</summary>
        public void TakeLamp(bool left)
        {
            _lamp = true;
            int have = -1;
            for (int i = 0; i < Slots.Count; i++) if (Slots[i].Kind == PocketKind.Gun && Slots[i].Variant == (int)WeaponId.Flashlight) have = i;
            if (have < 0) have = Slots.Put(new Pocket(PocketKind.Gun, (int)WeaponId.Flashlight), swap: true);
            if (have >= 0 && Slots.Out != have) Draw(have, left, false);
            Changed();
        }

        /// <summary>The mode gives you a gun (or, with None, takes your guns away). <paramref name="also"/>: next to the one you have.</summary>
        public void Give(WeaponId w, bool also = false)
        {
            _wait = 0f;
            if (w == WeaponId.None) { Slots.ClearGuns(); Changed(); return; }
            if (Weapons.Get(w) == null) return;
            if (Slots.Count == 0) Slots.Reset(1); // chess pieces and dev tests get one anyway
            if (!also && !SpawnGunAllowed) Slots.ClearTools();
            // Sandbox with full hips: another gun makes room, never the spawn gun.
            for (int k = 0; SpawnGunAllowed && Slots.FirstFree < 0 && k < Slots.Count; k++) if (Slots[k].Kind == PocketKind.Gun) Slots.TakeOut(k);
            int i = Slots.Put(new Pocket(PocketKind.Gun, (int)w), swap: !also);
            if (i >= 0 && !also) Draw(i, false, false);
            Changed();
        }

        /// <summary>This gun is somebody else's now. False: you haven't got it.</summary>
        public bool Drop(WeaponId w)
        {
            int i = Slots.Find(new Pocket(PocketKind.Gun, (int)w));
            if (i < 0) return false;
            Slots.TakeOut(i);
            Changed();
            return true;
        }

        /// <summary>Puts a gun in this hand that isn't yours to keep. None: takes it back.</summary>
        public void Lend(WeaponId w, bool left)
        {
            if (w == Loan) return;
            Loan = w;
            if (w != WeaponId.None)
            {
                _left = left;
                (left && _rig.InVR ? _rig.LeftGrab : _rig.RightGrab).Drop();
                XRInputs.Buzz(Node, 0.6f, 0.07f);
            }
            Changed();
        }

        public void TurnDrum(float degrees) { if (_model != null) RouletteTable.TurnDrum(_model.transform, degrees); }

        /// <summary>The gun in your hand went off.</summary>
        public void Kicks() { Kick = 1f; XRInputs.Buzz(Node, 1f, 0.15f); }

        /// <summary>Off the rack at the mine.</summary>
        public void TakePickaxe(bool left)
        {
            int i = Slots.Put(new Pocket(PocketKind.Pickaxe), swap: true);
            if (i < 0) { Game.Instance.ShowHud("Your slot is full. Take out what's in it first", 2f); return; }
            Draw(i, left, false);
            Changed();
        }

        public void Holster()
        {
            if (Slots.Out < 0) return;
            Slots.Holster();
            _byGrip = false;
            _spawner.CloseMenu();
            Changed();
            Sfx.Play(Sfx.Step, _rig.BodyPosition, 0.25f);
        }

        void Draw(int slot, bool left, bool byGrip)
        {
            // No hand on that side: the other one takes it.
            if (!HasHand(left)) { if (_rig.InVR && HasHand(!left)) left = !left; else { Game.Instance.ShowHud("You need a hand for that!\nIt'll grow back", 1.5f); return; } }
            if (!Slots.Draw(slot)) return;
            _left = left;
            _byGrip = byGrip;
            (left && _rig.InVR ? _rig.LeftGrab : _rig.RightGrab).Drop();
            _spawner.CloseMenu();
            Changed();
            XRInputs.Buzz(Node, 0.5f, 0.06f);
            Sfx.Play(Sfx.Step, _rig.BodyPosition, 0.3f);
        }

        bool HasHand(bool left) => _rig.Avatar.Has(left && _rig.InVR ? BodyPart.LeftHand : BodyPart.RightHand);

        /// <summary>Take out a slot: guns and tools go in this hand, loose things too (the host brings those back to life).</summary>
        public void TakeOut(int slot, bool left, bool byGrip)
        {
            var p = Slots[slot];
            if (p.Empty) return;
            if (p.Tool) { Draw(slot, left, byGrip); return; }
            if (HandBusy(left ? XRNode.LeftHand : XRNode.RightHand)) Holster();
            var hand = left ? _rig.LeftGrab : _rig.RightGrab;
            hand.Drop();
            Slots.TakeOut(slot);
            Changed();
            hand.Expect(p.Kind == PocketKind.Part ? NetThing.Part : NetThing.Prop);
            Game.Instance.Do(new NetAct { Kind = ActKind.Unstow, A = (int)p.Kind, B = p.Variant, F = left ? 1 : 0, P = Num.N(hand.transform.position) });
        }

        /// <summary>Put what this hand holds away. The host takes it out of the world and tells us when it's in.</summary>
        public bool Stow(Grabber hand, int slot)
        {
            var t = hand.HeldThing;
            if (t == null || !Props.Fits(t) || !Slots[slot].Empty || slot < 0 || slot >= Slots.Count) return false;
            Game.Instance.Do(new NetAct { Kind = ActKind.Stow, A = t.Id, B = slot });
            return true;
        }

        /// <summary>The host put it away for us.</summary>
        public void Stowed(int slot, Pocket p)
        {
            if (!Slots.PutIn(slot, p) && Slots.Put(p) < 0)
            {
                Game.Instance.Do(new NetAct { Kind = ActKind.Unstow, A = (int)p.Kind, B = p.Variant, P = Num.N(_rig.RightHandVisual.position) });
                return;
            }
            Changed();
            Sfx.Play(Sfx.Step, _rig.BodyPosition, 0.4f);
            _rig.Buzz(0.4f, 0.05f);
        }

        void Changed()
        {
            ShowModel();
            _pockets.Refresh();
        }

        /// <summary>You bought or picked another pickaxe.</summary>
        public void Repaint() => Changed();

        public void DevMenu(int page) { DrawSpawnGun(); _spawner.ShowPage(page); }
        public void DevSpawn(int item) => _spawner.DevSelect((byte)item);

        void DrawSpawnGun()
        {
            if (Current == ToolKind.SpawnGun) return;
            int i = Slots.Put(new Pocket(PocketKind.SpawnGun), swap: true);
            if (i >= 0) Draw(i, false, false);
        }

        /// <summary>R, B or TOOL: the next thing you own, then empty hands.</summary>
        void Next()
        {
            if (!_rig.InVR && _rig.RightGrab.Holding)
            {
                if (Slots.FirstFree < 0 || !Stow(_rig.RightGrab, Slots.FirstFree)) Game.Instance.ShowHud(Slots.Count == 0 ? "No slots in this mode" : Slots.FirstFree < 0 ? "Your slots are full" : "That doesn't fit in a slot", 1.5f);
                return;
            }
            for (int i = Slots.Out + 1; i < Slots.Count; i++)
                if (!Slots[i].Empty && (Slots[i].Tool || !_rig.InVR)) { TakeOut(i, false, false); return; }
            if (Slots.Out >= 0) Holster();
            else if (Slots.Count > 0) Game.Instance.ShowHud(Game.Instance.World.Map == "hub" ? "Your slot is empty. There's a pickaxe at the mine!" : "Your slots are empty", 1.5f);
        }

        /// <summary>1-4 on the keyboard.</summary>
        void Number(int slot)
        {
            if (slot >= Slots.Count) return;
            if (Slots[slot].Empty)
            {
                if (_rig.RightGrab.Holding && !Stow(_rig.RightGrab, slot)) Game.Instance.ShowHud("That doesn't fit in a slot", 1.5f);
                else if (Slots.Out >= 0) Holster();
                return;
            }
            if (slot == Slots.Out) Holster(); else TakeOut(slot, false, false);
        }

        // ---------------------------------------------------------------- VR: hands and slots

        /// <summary>This hand just squeezed its grip. True = that was about a slot.</summary>
        public bool GripPressed(bool left)
        {
            if (Nock(left)) return true;
            if (Brace(left)) return true;
            Vector3 palm = (left ? _rig.LeftHandVisual : _rig.RightHandVisual).position;
            int slot = _pockets.Near(palm);
            bool busy = HandBusy(left ? XRNode.LeftHand : XRNode.RightHand);
            // The slots on your hips are right where the steering wheel is. Whoever drives means the wheel: a gun in the right hand would take the gas away.
            if (_rig.Steering && (!left || _rig.OnWheel(left, 0.12f) || slot < 0)) { if (busy) Holster(); return false; }
            // A tool in your hand and a car in front of it: put it away and get in.
            if (busy && slot < 0 && !_rig.Driving && Grabber.CarNear(palm) != null) { Holster(); return false; }
            if (slot < 0) return busy;
            if (busy) { if (slot == Slots.Out || Slots[slot].Empty) Holster(); else TakeOut(slot, left, true); return true; }
            if (Slots[slot].Empty || slot == Slots.Out) return false;
            TakeOut(slot, left, true);
            return true;
        }

        /// <summary>This hand let go. True = what it held is on its way into a slot.</summary>
        public bool GripReleased(bool left, Grabber hand)
        {
            if (HandBusy(left ? XRNode.LeftHand : XRNode.RightHand)) { if (Loan == WeaponId.IceCream || Loan == WeaponId.Snowball) LetFly(); else if (Loan != WeaponId.None) Lend(WeaponId.None, false); else if (_byGrip) Holster(); return false; }
            if (hand.HeldThing == null) return false;
            int slot = _pockets.Near(hand.transform.position);
            return slot >= 0 && Stow(hand, slot);
        }

        // ---------------------------------------------------------------- the thing in your hand

        void ShowModel()
        {
            if (_model != null) Destroy(_model);
            _model = null;
            _spin = null;
            _shownKind = Current;
            _shownGun = Shooting;
            var m = BuildTool(_shownKind, _shownGun, ShopCatalog.Get(Save.Data.Pickaxe));
            if (m == null) return;
            _model = m;
            _model.transform.SetParent(_rig.transform, false);
            _spin = Make.Find(m.transform, "Metal_Spin");
            _bow = m.GetComponentInChildren<BowString>();
            _pull = 0f;
            Layers.SetRecursive(_model, Layers.Player);
            _scope = _shownKind == ToolKind.Weapon && _shownGun == WeaponId.Sniper ? Scope.Create(_rig, _model) : null;
            _spawner.Dress(_shownKind == ToolKind.SpawnGun ? _model : null);
            PlaceTool();
        }

        /// <summary>The model of a gun or tool, held at its origin.</summary>
        public static GameObject BuildTool(ToolKind kind, WeaponId gun, ShopItem pickaxe)
        {
            string name = kind == ToolKind.Pickaxe ? "Pickaxe" : kind == ToolKind.SpawnGun ? "SpawnGun" : kind == ToolKind.Weapon && Weapons.Get(gun) != null ? Weapons.Get(gun).Model : null;
            if (name == null) return null;
            var go = new GameObject("Tool");
            if (Make.Model(name, go.transform, kind == ToolKind.Pickaxe ? PickPaint(pickaxe) : null) == null) { Destroy(go); return null; }
            if (kind == ToolKind.Weapon && gun == WeaponId.Bow) BowString.On(go.transform);
            if (kind == ToolKind.Weapon && Weapons.Get(gun).Show) Ultras.Dress(go, gun);
            return go;
        }

        /// <summary>The end of the barrel, from the grip.</summary>
        static Vector3 Muzzle(WeaponId w)
        {
            switch (Weapons.Plain(w))
            {
                case WeaponId.Pistol: return new Vector3(0, 0.053f, 0.22f);
                case WeaponId.Silenced: return new Vector3(0, 0.053f, 0.355f);
                case WeaponId.Taser: return new Vector3(0, 0.05f, 0.19f);
                case WeaponId.Revolver: return new Vector3(0, 0.068f, 0.28f);
                case WeaponId.Shotgun: return new Vector3(0, 0.06f, 0.49f);
                case WeaponId.Sniper: return new Vector3(0, 0.056f, 0.88f);
                case WeaponId.Minigun: return new Vector3(0, 0.062f, 0.66f);
                case WeaponId.Launcher: return new Vector3(0, 0.128f, 0.53f);
                case WeaponId.DrumGun: return new Vector3(0, 0.056f, 0.455f);
                case WeaponId.HandCannon: return new Vector3(0, 0.064f, 0.28f);
                case WeaponId.LeverGun: return new Vector3(0, 0.072f, 0.562f);
                case WeaponId.Smg: return new Vector3(0, 0.052f, 0.34f);
                case WeaponId.Rifle: return new Vector3(0, 0.056f, 0.62f);
                case WeaponId.BoltRifle: return new Vector3(0, 0.06f, 0.71f);
                case WeaponId.Bow: return new Vector3(0, 0.02f, 0.05f);
                case WeaponId.Shuriken: return new Vector3(0, 0.03f, 0.1f);
                case WeaponId.Crossbow: return new Vector3(0, 0.062f, 0.40f);
                case WeaponId.Chainsaw: return new Vector3(0, 0.011f, 0.53f);
                case WeaponId.Flamer: return new Vector3(0, 0.062f, 0.45f);
                case WeaponId.FreezeGun: return new Vector3(0, 0.06f, 0.31f);
                case WeaponId.Railgun: return new Vector3(0, 0.06f, 0.76f);
                case WeaponId.BlackHole: return new Vector3(0, 0.062f, 0.2f);
                case WeaponId.Harpoon: return new Vector3(0, 0.058f, 0.6f);
                case WeaponId.DoubleBarrel: return new Vector3(0, 0.058f, 0.51f);
                case WeaponId.GoldCannon: return new Vector3(0, 0.098f, 0.46f);
                case WeaponId.PlungerGun: return new Vector3(0, 0.06f, 0.4f);
                case WeaponId.Firework: return new Vector3(0, 0.07f, 0.34f);
                case WeaponId.Grenade: case WeaponId.StickyBomb: case WeaponId.Boomerang: return new Vector3(0, 0.03f, 0.08f);
                default: return new Vector3(0, 0.16f, 0.34f);
            }
        }

        /// <summary>Stone, iron, gold or crystal head.</summary>
        static Dictionary<string, Material> PickPaint(ShopItem p)
        {
            string head = p == null || p.Id == "PickWood" ? "Rock" : p.Id == "PickGold" ? "Gold" : p.Id == "PickCrystal" ? "Crystal" : null;
            return head == null ? null : new Dictionary<string, Material> { { "Metal", Palette.ModelMat(head) } };
        }

        /// <summary>After the hands moved: put the tool in the fist.</summary>
        public void PlaceTool()
        {
            _pockets.Place();
            if (OreSack.Mine != null) OreSack.Mine.Place();
            if (_model == null) return;
            // On a screen the gun would cover half the menu.
            bool show = (_rig.InVR || !MenuOpen) && !_away;
            if (_model.activeSelf != show) _model.SetActive(show);
            var hand = Left ? _rig.LeftHandVisual : _rig.RightHandVisual;
            var q = OnStick ? Fist.Stick(hand.rotation, Left)
                : _rig.InVR ? Quaternion.LookRotation(_rig.AimRay.direction, Fist.Gun(hand.rotation, Left) * Vector3.up) * Quaternion.Euler(-Kick * (Braced ? 3.5f : 9f), 0, 0) : Fist.Gun(hand.rotation, false);
            if (_drawing) q = Drawn(hand, q);
            _model.transform.SetPositionAndRotation(hand.position + hand.rotation * Fist.Palm, q);
            if (_bow != null) _bow.Pull(_pull, _drawing ? _rig.RealHand(!Left) : (Vector3?)null);
            if (_scope != null) _scope.Aim();
        }

        void Update()
        {
            bool vr = _rig.InVR;
            KeepBrace();
            _wait -= Time.deltaTime;
            _punchWait -= Time.deltaTime;
            Kick = Mathf.MoveTowards(Kick, 0f, Time.deltaTime * 7f);
            // The Banana Gun ability: a gun out of nowhere, gone when it runs out.
            if (_shownKind != Current || _shownGun != Shooting) { if (_rig.Using(Ability.BananaGun) && Slots.Out < 0) _left = false; Changed(); }
            Strange();
            if (_rig.Dead) return;
            if (Slots.Out >= 0 && !HasHand(_left)) Holster();

            if (vr)
            {
                if (_cycle.Pressed(XRInputs.Secondary(XRNode.RightHand)) && !_rig.Driving && Loan == WeaponId.None) Next();
                if (_menu.Pressed(XRInputs.Secondary(XRNode.LeftHand)) && SpawnGunAllowed) { DrawSpawnGun(); _spawner.ToggleMenu(); }
            }
            else if (Loan == WeaponId.None)
            {
                if (Controls.Number > 0) Number(Controls.Number - 1);
                if (Controls.NextTool) Next();
                if (Controls.Menu && SpawnGunAllowed) { DrawSpawnGun(); _spawner.ToggleMenu(); }
            }

            if (_rig.Driving && Current == ToolKind.Hands || _rig.Stunned) return;
            bool held = vr ? XRInputs.Trigger(Node) > 0.55f : Controls.UseHeld;
            bool use = vr ? _use.Pressed(held) : Controls.Use;
            if (!vr && use && _rig.RightGrab.Holding) return; // that click throws what you hold
            // VR: point at a button and pull the trigger, or poke it.
            if (vr) Dot();
            if (use && (Loan == WeaponId.None || WristMenu.IsOpen) && PressButton(_rig.AimRay, 7f)) return;
            if (_rig.PowerHands) { _spawner.Hologram(false); return; } // that trigger fires the laser
            _spawner.Hologram(Current == ToolKind.SpawnGun);

            switch (Current)
            {
                case ToolKind.Hands:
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
                    if (Shooting == WeaponId.Vape) Puff(held);
                    else if (Shooting == WeaponId.Beer) Sip(held);
                    else if (Weapons.Get(Shooting) != null && Weapons.Get(Shooting).Messy)
                    {
                        if (Creamy(Weapons.Get(Shooting))) break;
                        if (Loan == WeaponId.None) Shoot(use, held); else if (use && !vr) LetFly();
                    }
                    else if (Weapons.Get(Shooting) != null && Weapons.Get(Shooting).Show) { } // just hold it up
                    else if (Shooting == WeaponId.Flashlight) { if (use) { _lamp = !_lamp; Sfx.Play(Sfx.Torch, _rig.HeadPosition, 0.5f); } LampLook(); }
                    else if (Loan == WeaponId.None && OnStick) { if (vr) Swing(); else if ((use || held) && _wait <= 0f) Stab(); }
                    else if (Loan == WeaponId.None) Shoot(use, held);
                    else if (use && Trigger != null) Trigger();
                    break;
            }
            if (vr && Current != ToolKind.Hands) { if (Left) PunchVR(false, _punchR); else PunchVR(true, _punchL); }
        }

        // ---------------------------------------------------------------- a flashlight

        bool _lamp = true, _lampShown;
        GameObject _lampOn;
        /// <summary>The flashlight in your hand is on, and here's where it shines from (null: it isn't).</summary>
        public Transform Shining => _lamp && Current == ToolKind.Weapon && Shooting == WeaponId.Flashlight && _model != null && _model.activeInHierarchy && _rig.TorchAllowed && !_rig.Dead ? _model.transform : null;
        void LampLook()
        {
            bool on = Shining != null;
            if (_lampOn == _model && _lampShown == on || _model == null) return;
            _lampOn = _model;
            _lampShown = on;
            foreach (var r in _model.GetComponentsInChildren<Renderer>()) if (r.name.Contains("Lens")) r.sharedMaterial = Palette.ModelMat(on ? "Light" : "Glass");
        }

        // ---------------------------------------------------------------- guns

        void Shoot(bool pressed, bool held)
        {
            var w = Weapons.Get(Shooting);
            if (w == null) return;
            if (w.Id == WeaponId.Bow) { Draws(w, held); return; }
            if (Odd(w, pressed, held)) return;
            if (_spin != null)
            {
                _spinSpeed = Mathf.MoveTowards(_spinSpeed, held ? 1500f : 0f, Time.deltaTime * 2500f);
                _spin.Rotate(0, 0, _spinSpeed * Time.deltaTime, Space.Self);
            }
            if (_wait > 0f || !(w.Auto ? held : pressed) || _rig.Frozen && !Game.Instance.CanShootFrozen || _rig.Watching) return;
            if (_rig.InVR && !w.Melee && !_rig.Avatar.Has(FingerPart.Of(Left, 0))) { _wait = 0.4f; Sfx.Play(Sfx.Click, transform.position, 0.6f); Game.Instance.ShowHud("No trigger finger!", 1.2f); return; }
            _wait = w.Delay * (Mods.Endless ? 0.5f : 1f);
            Kick = Mathf.Min(1f, Kick + (w.Auto ? 0.3f : 1f));
            XRInputs.Buzz(Node, w.Auto ? 0.35f : 0.8f, 0.05f);

            if (w.Id == WeaponId.DoubleBarrel) Shell();
            Ray ray = _rig.AimRay;
            Vector3 muzzle = _model != null ? _model.transform.TransformPoint(Muzzle(w.Id)) : ray.origin;
            Vector3 end = ray.GetPoint(w.Range);
            if (w.Flies > 0f) { Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(muzzle), Q = Num.N(muzzle + (end - muzzle).normalized), F = w.Flies }); return; }
            var damage = new Dictionary<int, int>();
            var where = new Dictionary<int, Vector3>();
            var limbs = new Dictionary<int, int>();
            var holes = new Dictionary<int, string>();
            for (int i = 0; i < w.Pellets; i++)
            {
                Vector2 c = Random.insideUnitCircle * w.Spread;
                Vector3 dir = Quaternion.LookRotation(ray.direction) * Quaternion.Euler(c.x, c.y, 0) * Vector3.forward;
                RaycastHit hit;
                if (!Trace(ray.origin, dir, w.Range, out hit)) { if (i == 0) end = ray.origin + dir * w.Range; continue; }
                if (i == 0) end = hit.point;
                int id = TargetOf(hit.collider);
                // The boards in Siege.
                if (i == 0 && id < 0 && w.Splash <= 0f && WoodWall.All.Count > 0 && hit.collider.GetComponentInParent<WoodWall>() != null)
                    Game.Instance.Do(new NetAct { Kind = ActKind.Smash, A = (int)w.Id, B = 1, P = Num.N(hit.point), Q = Num.N(dir) });
                // Buildings that break: a chunk of the wall comes out.
                if (i == 0 && id < 0 && w.Splash <= 0f && Wrecks.Now != null && hit.collider.gameObject.layer == Layers.World)
                    Game.Instance.Do(new NetAct { Kind = ActKind.Smash, A = (int)w.Id, P = Num.N(hit.point), Q = Num.N(dir) });
                if (id >= 0) { int d; damage.TryGetValue(id, out d); damage[id] = d + w.Damage; where[id] = hit.point; int l = LimbAt(hit.collider); if (l >= 0) limbs[id] = l;
                    // Right through them. (Four holes from one shotgun shell will do, and a minigun doesn't need one for every bullet.)
                    string h;
                    if (!holes.TryGetValue(id, out h)) h = "";
                    if (i < 4 && (!w.Auto || Time.time > _nextHole)) { holes[id] = h + Holes.Aim(id, ray.origin, dir, w.Id); if (w.Auto) _nextHole = Time.time + 0.18f; }
                }
                else if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(dir * w.Damage * 0.12f, hit.point, ForceMode.Impulse);
            }
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(muzzle), Q = Num.N(end) });
            if (w.Splash > 0f) { Game.Instance.Do(new NetAct { Kind = ActKind.Explode, A = (int)w.Id, P = Num.N(end), F = Vector3.Distance(muzzle, end) / 38f }); return; }
            foreach (var kv in damage)
            {
                int l;
                string through;
                holes.TryGetValue(kv.Key, out through);
                Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = kv.Key, B = kv.Value, P = Num.N(where[kv.Key]), Q = Limb(limbs.TryGetValue(kv.Key, out l) ? l : -1), F = (int)w.Id, S = through });
            }
        }

        /// <summary>First thing a bullet meets that isn't yourself.</summary>
        public static bool Trace(Vector3 from, Vector3 dir, float range, out RaycastHit hit)
        {
            int me = Game.Instance.MyId;
            var car = Game.Instance.Player != null ? Game.Instance.Player.Car : null; // the bars round your own seat
            for (int i = 0; i < 10; i++)
            {
                if (!Physics.Raycast(from, dir, out hit, range, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return false;
                bool skip = TargetOf(hit.collider) == me && me >= 0 || hit.collider.isTrigger && TargetOf(hit.collider) < 0 || car != null && hit.collider.transform.IsChildOf(car.transform);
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
            return t != null && (t.Kind == NetThing.Runner || t.Kind == NetThing.Monster || t.Kind == NetThing.Corpse) ? t.Id : -1;
        }

        /// <summary>Which of a monster's limbs this is, or -1.</summary>
        static int LimbAt(Collider c) { var h = c.GetComponent<Hitbox>(); return h != null ? h.Limb : -1; }
        static System.Numerics.Vector3 Limb(int l) => new System.Numerics.Vector3(l + 1, 0, 0);

        // ---------------------------------------------------------------- hands

        static readonly Collider[] Near = new Collider[16];

        /// <summary>VR: a fist moving fast into somebody.</summary>
        void PunchVR(bool left, ButtonEdge edge)
        {
            if (_punchWait > 0f) return;
            if (HandBusy(left ? XRNode.LeftHand : XRNode.RightHand)) return;
            Vector3 v = _rig.HandVelocity(left) - _rig.Mover.Velocity;
            if (v.magnitude < 2.2f || !(left ? _rig.LeftFist : _rig.RightFist)) return;
            Vector3 at = (left ? _rig.LeftHandVisual : _rig.RightHandVisual).position;
            int n = Physics.OverlapSphereNonAlloc(at, 0.14f, Near, Layers.ActorMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                int id = TargetOf(Near[i]);
                if (id < 0 || id == Game.Instance.MyId) continue;
                Land(id, Mathf.Clamp(v.magnitude, 2f, 9f), at, left ? XRNode.LeftHand : XRNode.RightHand, LimbAt(Near[i]));
                return;
            }
        }

        void PunchAimed()
        {
            RaycastHit hit;
            if (!Physics.SphereCast(_rig.AimRay, 0.1f, out hit, 2.1f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            var cart = hit.collider.GetComponentInParent<MineCart>();
            if (cart != null) { if (Time.time - _rig.RightGrab.LastDrop > 0.25f) cart.Push(); return; }
            var rack = hit.collider.GetComponentInParent<PickRack>();
            if (rack != null) { rack.Take(false, hit.point); return; }
            var table = hit.collider.GetComponentInParent<RouletteTable>();
            if (table != null && table.Take(false)) return;
            int id = TargetOf(hit.collider);
            if (id >= 0 && id != Game.Instance.MyId && _punchWait <= 0f) Land(id, 5f, hit.point, XRNode.RightHand, LimbAt(hit.collider));
        }

        void Land(int id, float power, Vector3 at, XRNode hand, int limb = -1)
        {
            _punchWait = 0.35f;
            XRInputs.Buzz(hand, 0.8f, 0.09f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(at) });
            Game.Instance.Do(new NetAct { Kind = ActKind.Punch, A = id, F = power, P = Num.N(at), Q = Limb(limb) });
            if (Mods.Boom) Game.Instance.Do(new NetAct { Kind = ActKind.Slam, A = 1, P = Num.N(at) });
        }

        Transform _dot, _beam;
        /// <summary>VR: point at a board and a thin line runs from your hand to it, with a ring where you are. It fills up on something you can press.</summary>
        void Dot()
        {
            RaycastHit hit;
            var ray = _rig.AimRay;
            bool on = Physics.Raycast(ray, out hit, 7f, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            var button = on ? hit.collider.GetComponent<PokeButton>() : null;
            bool press = on && (button != null && button.enabled || hit.collider.GetComponent<Keyboard>() != null);
            on = press || on && hit.collider.GetComponentInParent<WorldBoard>() != null;
            if (press && button != null) { PokeButton.Aimed = button; PokeButton.AimedAt = Time.frameCount; }
            if (_dot == null)
            {
                if (!on) return;
                _dot = Make.Shape(PrimitiveType.Sphere, null, "Pointer", Vector3.zero, Vector3.one * 0.03f, "PointerDot").transform;
                _beam = Make.Shape(PrimitiveType.Cylinder, null, "PointerLine", Vector3.zero, Vector3.one * 0.003f, "PointerLine").transform;
                foreach (var t in new[] { _dot, _beam }) { DontDestroyOnLoad(t.gameObject); t.gameObject.layer = Layers.Player; }
            }
            if (_dot.gameObject.activeSelf != on) { _dot.gameObject.SetActive(on); _beam.gameObject.SetActive(on); }
            if (!on) return;
            _dot.position = hit.point;
            _dot.localScale = Vector3.one * ((press ? 0.02f : 0.011f) + hit.distance * (press ? 0.008f : 0.004f));
            Vector3 way = hit.point - ray.origin;
            _beam.position = ray.origin + way * 0.5f;
            _beam.rotation = Quaternion.FromToRotation(Vector3.up, way);
            _beam.localScale = new Vector3(press ? 0.005f : 0.003f, way.magnitude * 0.5f, press ? 0.005f : 0.003f);
        }

        /// <summary>PC: click/E on a board button you're looking at.</summary>
        bool PressButton(Ray ray, float range)
        {
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, range, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return false;
            var keys = hit.collider.GetComponent<Keyboard>();
            if (keys != null) { keys.PressAt(hit.point, XRNode.RightHand); return true; }
            var btn = hit.collider.GetComponent<PokeButton>();
            if (Barber.Seated) Debug.Log($"[Boscis] pressed at {hit.collider.name} at {hit.distance:0.00} m");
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
            var cart = hit.collider.GetComponentInParent<MineCart>();
            if (cart != null) { cart.Push(); return; }
            int id = TargetOf(hit.collider);
            if (id >= 0 && id != Game.Instance.MyId) Land(id, 6f, hit.point, Node, LimbAt(hit.collider));
        }

        /// <summary>PC and tests: hit what's in front of you.</summary>
        void Stab()
        {
            var w = Weapons.Get(Shooting);
            _wait = w.Delay;
            _rig.Punch();
            Sfx.Play(Sfx.Swish, _rig.HeadPosition, 0.5f);
            RaycastHit hit;
            if (!Physics.SphereCast(_rig.AimRay, 0.08f, out hit, w.Range, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            Strike(w, hit.collider, hit.point, 6f, w.Slices ? _across = 3 - _across : 0);
        }

        /// <summary>VR: the blade itself does it. The faster it goes, the harder.</summary>
        void Swing()
        {
            var w = Weapons.Get(Shooting);
            if (_model == null) return;
            Vector3 tip = _model.transform.TransformPoint(new Vector3(0, w.Reach, 0)), root = _model.transform.TransformPoint(new Vector3(0, 0.12f, 0));
            Vector3 vel = (tip - _lastPick) / Mathf.Max(Time.deltaTime, 1e-4f) - _rig.Mover.Velocity;
            _lastPick = tip;
            if (vel.magnitude > 5f && Time.time - _swished > 0.35f) { _swished = Time.time; Sfx.Play(Sfx.Swish, tip, Mathf.Clamp01(vel.magnitude * 0.05f)); }
            if (w.Id == WeaponId.WarHammer && Pounds(tip, vel)) return;
            if (_wait > 0f || vel.magnitude < (w.Sharp ? 1.6f : 2.4f)) return;
            int n = Physics.OverlapCapsuleNonAlloc(root, tip, w.Sharp ? 0.045f : 0.07f, Near, Layers.ActorMask, QueryTriggerInteraction.Collide);
            if (w.Slices && vel.magnitude > 3.2f) { Slice(w, root, tip, vel, n); return; }
            for (int i = 0; i < n; i++)
            {
                int id = TargetOf(Near[i]);
                if (id < 0 || id == Game.Instance.MyId) continue;
                _wait = w.Delay;
                Strike(w, Near[i], Near[i].ClosestPoint((root + tip * 2f) / 3f), vel.magnitude);
                return;
            }
        }
        float _swished;
        int _across = 1;
        readonly Dictionary<int, float> _cut = new Dictionary<int, float>();

        /// <summary>A sword doesn't stop at the first thing it meets: everybody on its way gets it, once a swing.</summary>
        void Slice(Weapon w, Vector3 root, Vector3 tip, Vector3 vel, int n)
        {
            Vector3 plane = Vector3.Cross((tip - root).normalized, vel.normalized);
            int slice = plane.magnitude < 0.35f ? 0 : Mathf.Abs(plane.normalized.y) > 0.6f ? 1 : 2; // along the blade: a stab
            for (int i = 0; i < n; i++)
            {
                int id = TargetOf(Near[i]);
                float last;
                if (id < 0 || id == Game.Instance.MyId || _cut.TryGetValue(id, out last) && Time.time - last < (Game.Instance.Mode.Breakable ? 0.16f : w.Delay)) continue;
                _cut[id] = Time.time;
                Strike(w, Near[i], Near[i].ClosestPoint((root + tip * 2f) / 3f), vel.magnitude, slice);
            }
        }

        void Strike(Weapon w, Collider c, Vector3 at, float speed, int slice = 0)
        {
            int id = TargetOf(c);
            if (id < 0 || id == Game.Instance.MyId) { Sfx.Play(w.Sharp ? Sfx.Clink : w.Blunt && w.Id != WeaponId.Bat ? Sfx.ByIndex(SoundOf(w)) : Sfx.Knock, at, 0.5f); if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) c.attachedRigidbody.AddForceAtPosition(_rig.AimRay.direction * 3f, at, ForceMode.Impulse); return; }
            XRInputs.Buzz(Node, 0.9f, 0.1f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = SoundOf(w), P = Num.N(at) });
            Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = id, B = Mathf.RoundToInt(w.Damage * Mathf.Clamp(speed / 5f, 0.6f, 1f)), P = Num.N(at), Q = Limb(LimbAt(c)) + new System.Numerics.Vector3(0, slice, 0), F = (int)w.Id });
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
                XRInputs.Buzz(Node, 0.8f, 0.08f);
                if (ore != null) ore.Hit(head, -vel.normalized); else Land(id, 6f, head, Node, LimbAt(Near[i]));
                return;
            }
        }
    }
}
