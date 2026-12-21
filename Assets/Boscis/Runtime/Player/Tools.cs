using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Boscis
{
    public enum ToolKind { Hands, Pickaxe, SpawnGun }

    /// <summary>
    /// What's in your right hand. PC: 1 = hands, 2 = pickaxe, 3 = spawn gun, left click = use, Q = spawn menu.
    /// VR: B cycles tools, trigger uses, Y opens the spawn menu. Maps decide which tools you're allowed.
    /// </summary>
    public class ToolBelt : MonoBehaviour
    {
        public ToolKind Current { get; private set; } = ToolKind.Hands;
        public bool PickaxeAllowed { get; set; }
        public bool GunAllowed { get; set; }
        public bool MenuOpen => _gun != null && _gun.MenuOpen;
        public SpawnGun Gun => _gun;

        PlayerRig _rig;
        GameObject _toolModel;
        SpawnGun _gun;
        readonly ButtonEdge _cycle = new ButtonEdge(), _use = new ButtonEdge(), _menu = new ButtonEdge();
        float _swing, _cooldown;
        Vector3 _lastHead;

        public void Init(PlayerRig rig)
        {
            _rig = rig;
            _gun = gameObject.AddComponent<SpawnGun>();
            _gun.Init(rig);
        }

        public bool HandBusy(XRNode node) => node == XRNode.RightHand && Current != ToolKind.Hands;

        public void SetAllowed(bool pickaxe, bool gun)
        {
            PickaxeAllowed = pickaxe;
            GunAllowed = gun;
            if ((Current == ToolKind.Pickaxe && !pickaxe) || (Current == ToolKind.SpawnGun && !gun)) Equip(ToolKind.Hands);
        }

        public void Equip(ToolKind kind)
        {
            if (kind == ToolKind.Pickaxe && !PickaxeAllowed) { Game.Instance?.ShowHud("No pickaxe here - go to the mine!", 2f); return; }
            if (kind == ToolKind.SpawnGun && !GunAllowed) { Game.Instance?.ShowHud("The spawn gun only works in Sandbox", 2f); return; }
            Current = kind;
            if (_toolModel != null) Destroy(_toolModel);
            _gun.CloseMenu();
            if (kind == ToolKind.Hands) return;
            _rig.RightGrab.Drop();
            _toolModel = Make.Model(kind == ToolKind.Pickaxe ? "Pickaxe" : "SpawnGun", _rig.RightHandVisual);
            if (_toolModel == null) return;
            foreach (var c in _toolModel.GetComponentsInChildren<Collider>()) Destroy(c);
            Layers.SetRecursive(_toolModel, Layers.Player);
            _toolModel.transform.localPosition = Vector3.zero;
            // Point the head/barrel forward: the farthest part of the mesh goes along the hand's +Z (up for the pickaxe).
            Orient.FarthestPointForward(_toolModel, _rig.RightHandVisual);
            if (kind == ToolKind.Pickaxe) _toolModel.transform.localRotation = Quaternion.Euler(-70f, 0, 0) * _toolModel.transform.localRotation;
        }

        void Update()
        {
            bool vr = _rig.InVR;
            // Switching tools
            if (vr)
            {
                if (_cycle.Pressed(XRInputs.Secondary(XRNode.RightHand)))
                {
                    var next = Current;
                    for (int i = 0; i < 3; i++)
                    {
                        next = (ToolKind)(((int)next + 1) % 3);
                        if (next == ToolKind.Hands || (next == ToolKind.Pickaxe && PickaxeAllowed) || (next == ToolKind.SpawnGun && GunAllowed)) break;
                    }
                    Equip(next);
                }
                if (Current == ToolKind.SpawnGun && _menu.Pressed(XRInputs.Secondary(XRNode.LeftHand))) _gun.ToggleMenu();
            }
            else if (!Computer.Typing)
            {
                if (Keys.Down(KeyCode.Alpha1)) Equip(ToolKind.Hands);
                if (Keys.Down(KeyCode.Alpha2)) Equip(ToolKind.Pickaxe);
                if (Keys.Down(KeyCode.Alpha3)) Equip(ToolKind.SpawnGun);
                if (Keys.Down(KeyCode.Q) || Keys.Down(KeyCode.Tab))
                {
                    if (Current != ToolKind.SpawnGun && GunAllowed) Equip(ToolKind.SpawnGun);
                    if (Current == ToolKind.SpawnGun) _gun.ToggleMenu();
                }
            }

            _cooldown -= Time.deltaTime;
            _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 4f);

            // Using
            bool use = vr ? _use.Pressed(XRInputs.Trigger(XRNode.RightHand) > 0.6f)
                          : (Keys.MouseDown(0) || Keys.Down(KeyCode.E)) && Cursor.lockState == CursorLockMode.Locked && !Computer.Typing;
            if (!vr && use && _rig.RightGrab.Held != null) use = false; // left click throws what you hold
            if (use && !vr && TryPressButton()) return;

            switch (Current)
            {
                case ToolKind.Hands:
                    if (use && !vr) { _rig.Punch(); TryPushCart(); }
                    break;
                case ToolKind.Pickaxe:
                    if (vr) PickaxeSwingVR();
                    else if (use && _cooldown <= 0f) { _cooldown = 0.35f; _rig.Punch(); PickaxeHitAimed(); }
                    break;
                case ToolKind.SpawnGun:
                    if (use) _gun.Fire(vr ? new Ray(_rig.RightHandVisual.position, _rig.RightHandVisual.forward) : _rig.AimRay);
                    break;
            }
        }

        /// <summary>PC: click/E on a board button you're looking at.</summary>
        bool TryPressButton()
        {
            RaycastHit hit;
            if (!Physics.Raycast(_rig.AimRay, out hit, 4f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return false;
            var btn = hit.collider.GetComponent<PokeButton>();
            if (btn == null || !btn.Interactable) return false;
            _rig.Punch();
            btn.Press(XRNode.RightHand);
            return true;
        }

        void TryPushCart()
        {
            RaycastHit hit;
            if (!Physics.Raycast(_rig.AimRay, out hit, 3f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            var cart = hit.collider.GetComponentInParent<MineCart>();
            if (cart != null) cart.Push();
        }

        void PickaxeHitAimed()
        {
            RaycastHit hit;
            if (!Physics.Raycast(_rig.AimRay, out hit, 2.8f, Layers.AllButPlayer, QueryTriggerInteraction.Collide)) return;
            var ore = hit.collider.GetComponentInParent<OreRock>();
            if (ore != null) ore.Hit(hit.point, hit.normal);
        }

        void PickaxeSwingVR()
        {
            if (_toolModel == null || _cooldown > 0f) return;
            // The pick head is ~0.45 m up the handle; hit when it moves fast into a rock.
            Vector3 head = _rig.RightHandVisual.TransformPoint(new Vector3(0, 0.1f, 0.45f));
            Vector3 vel = (head - _lastHead) / Mathf.Max(Time.deltaTime, 1e-4f);
            _lastHead = head;
            if (vel.magnitude < 2.2f) return;
            var hits = Physics.OverlapSphere(head, 0.12f, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                var ore = h.GetComponentInParent<OreRock>();
                if (ore == null) continue;
                ore.Hit(head, -vel.normalized);
                XRInputs.Buzz(XRNode.RightHand, 0.8f, 0.08f);
                _cooldown = 0.25f;
                return;
            }
        }
    }

    /// <summary>
    /// Bonelab-style spawn gun: open the menu, pick something, shoot to spawn it. Tools: weld two things together,
    /// spin (helicopter!), freeze, remove.
    /// </summary>
    public class SpawnGun : MonoBehaviour
    {
        public enum Item
        {
            Crate, Barrel, Cone, Ball, Car, Bench, Tree, Lamp, MonkeyBot, Brute, Crawler, Statue,
            Weld, Spin, Freeze, Remove,
        }

        public bool MenuOpen => _menu != null;
        public Item Selected { get; private set; } = Item.Crate;

        PlayerRig _rig;
        WorldBoard _menu;
        Rigidbody _weldFirst;
        static readonly Item[] Spawnables = { Item.Crate, Item.Barrel, Item.Cone, Item.Ball, Item.Car, Item.Bench, Item.Tree, Item.Lamp, Item.MonkeyBot, Item.Brute, Item.Crawler, Item.Statue };
        static readonly Item[] ToolItems = { Item.Weld, Item.Spin, Item.Freeze, Item.Remove };
        public static readonly List<GameObject> Spawned = new List<GameObject>();

        public void Init(PlayerRig rig) { _rig = rig; }

        public void ToggleMenu() { if (MenuOpen) CloseMenu(); else OpenMenu(); }

        public void CloseMenu()
        {
            if (_menu != null) Destroy(_menu.gameObject);
            _menu = null;
        }

        void OpenMenu()
        {
            // The menu floats in front of you (PC) or above your left hand (VR); you point and click / poke.
            Transform anchor = _rig.InVR ? _rig.LeftHandVisual : _rig.Camera.transform;
            Vector3 pos = _rig.InVR ? anchor.position + Vector3.up * 0.25f : anchor.TransformPoint(new Vector3(0, 0, 1.1f));
            Vector3 toCam = _rig.Camera.transform.position - pos;
            toCam.y = 0;
            var rot = Quaternion.LookRotation(toCam.sqrMagnitude > 0.001f ? toCam.normalized : -_rig.Camera.transform.forward);
            float scale = _rig.InVR ? 0.35f : 0.42f;
            _menu = WorldBoard.Create(new Pose(pos, rot), new Vector2(2.4f, 2.2f), "SPAWN GUN", solid: false);
            _menu.transform.localScale = Vector3.one * scale;
            _menu.transform.SetParent(_rig.InVR ? anchor : null, true);
            for (int i = 0; i < Spawnables.Length; i++)
            {
                var item = Spawnables[i];
                int col = i % 3, row = i / 3;
                var b = _menu.AddButton(Label(item), new Vector2(-0.75f + col * 0.75f, 0.7f - row * 0.32f), new Vector2(0.7f, 0.27f), () => Select(item));
                b.SetStyle(item == Selected ? "ButtonOn" : "Button");
            }
            for (int i = 0; i < ToolItems.Length; i++)
            {
                var item = ToolItems[i];
                var b = _menu.AddButton(Label(item), new Vector2(-0.84f + i * 0.56f, -0.6f), new Vector2(0.52f, 0.27f), () => Select(item));
                b.SetStyle(item == Selected ? "ButtonOn" : item == Item.Remove ? "ButtonRed" : "Button");
            }
            _menu.ContentLabel(_rig.InVR ? "Poke to pick, Y to close, trigger to shoot" : "Click to pick, Q to close, left click to shoot",
                               new Vector2(0, -0.92f), 0.07f, new Color(0.85f, 0.9f, 1f));
        }

        static string Label(Item i)
        {
            switch (i)
            {
                case Item.MonkeyBot: return "Monkey";
                case Item.Spin: return "Spin";
                default: return i.ToString();
            }
        }

        void Select(Item item)
        {
            Selected = item;
            _weldFirst = null;
            CloseMenu();
            Game.Instance?.ShowHud("Spawn gun: " + Label(item), 1.5f);
        }

        public void Fire(Ray ray)
        {
            if (MenuOpen) return;
            RaycastHit hit;
            bool got = Physics.Raycast(ray, out hit, 60f, Layers.AllButPlayer, QueryTriggerInteraction.Ignore);
            switch (Selected)
            {
                case Item.Weld: if (got) Weld(hit); return;
                case Item.Spin: if (got) Spin(hit); return;
                case Item.Freeze: if (got) Freeze(hit); return;
                case Item.Remove: if (got) Remove(hit); return;
            }
            Vector3 at = got ? hit.point + hit.normal * 0.05f : ray.GetPoint(6f);
            float yaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(ray.direction, Vector3.up).normalized + Vector3.forward * 1e-4f).eulerAngles.y + 180f;
            var go = SpawnItem(Selected, at, yaw);
            if (go != null) Spawned.Add(go);
        }

        public static GameObject SpawnItem(Item item, Vector3 at, float yaw)
        {
            switch (item)
            {
                case Item.MonkeyBot: return RunnerBot.Spawn(at, Random.Range(0, 100), wander: true).gameObject;
                case Item.Brute: return MonsterBot.Spawn(MonsterKind.Brute, at).gameObject;
                case Item.Crawler: return MonsterBot.Spawn(MonsterKind.Crawler, at).gameObject;
                case Item.Statue: return MonsterBot.Spawn(MonsterKind.Statue, at).gameObject;
            }
            string model; float mass;
            switch (item)
            {
                case Item.Crate: model = "Crate"; mass = 8; break;
                case Item.Barrel: model = "Barrel"; mass = 15; break;
                case Item.Cone: model = "Cone"; mass = 1; break;
                case Item.Car: model = "Car"; mass = 400; break;
                case Item.Bench: model = "Bench"; mass = 20; break;
                case Item.Tree: model = "Tree"; mass = 80; break;
                case Item.Lamp: model = "LampPost"; mass = 30; break;
                default: model = null; mass = 2; break;
            }
            GameObject go;
            if (model == null)
            {
                go = Make.Shape(PrimitiveType.Sphere, null, "Ball", at, Vector3.one * 0.5f, "Red", collider: true);
                go.transform.position = at + Vector3.up * 0.25f;
            }
            else
            {
                go = new GameObject(model);
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                var m = Make.Model(model, go.transform);
                if (m != null) Orient.UprightOnly(m);
                var b = Make.RenderBounds(go.transform);
                var box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(b.center);
                box.size = go.transform.InverseTransformVector(b.size);
                box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
            }
            Layers.SetRecursive(go, Layers.World);
            var g = Grabbable.MakeProp(go, mass);
            g.despawnAfter = 0f;
            return go;
        }

        static Rigidbody BodyOf(RaycastHit hit) => hit.collider.attachedRigidbody;

        static Rigidbody BodyOrRagdoll(RaycastHit hit)
        {
            var bot = hit.collider.GetComponentInParent<RunnerBot>();
            if (bot != null) return bot.MakeRagdoll();
            return BodyOf(hit);
        }

        void Weld(RaycastHit hit)
        {
            var body = BodyOrRagdoll(hit);
            if (_weldFirst == null)
            {
                if (body == null) { Game.Instance?.ShowHud("Weld: shoot something that moves first", 1.5f); return; }
                _weldFirst = body;
                Game.Instance?.ShowHud("Weld: now shoot what to stick it to", 2f);
                return;
            }
            if (body == _weldFirst) return;
            var joint = _weldFirst.gameObject.AddComponent<FixedJoint>();
            joint.connectedBody = body; // null = stuck to the world
            joint.breakForce = 4000f;
            Game.Instance?.ShowHud("Welded!", 1.2f);
            _weldFirst = null;
        }

        void Spin(RaycastHit hit)
        {
            var body = BodyOrRagdoll(hit);
            if (body == null) return;
            var motor = body.GetComponent<Motor>();
            if (motor != null) { Destroy(motor); Game.Instance?.ShowHud("Spin off", 1f); return; }
            motor = body.gameObject.AddComponent<Motor>();
            motor.Axis = body.transform.InverseTransformDirection(hit.normal);
            Game.Instance?.ShowHud("Spinning! Weld it to something for a helicopter", 2.5f);
        }

        void Freeze(RaycastHit hit)
        {
            var body = BodyOf(hit);
            if (body == null) return;
            body.isKinematic = !body.isKinematic;
            Game.Instance?.ShowHud(body.isKinematic ? "Frozen" : "Unfrozen", 1f);
        }

        void Remove(RaycastHit hit)
        {
            var go = hit.collider.attachedRigidbody != null ? hit.collider.attachedRigidbody.gameObject : null;
            var bot = hit.collider.GetComponentInParent<RunnerBot>();
            var mon = hit.collider.GetComponentInParent<MonsterBot>();
            if (bot != null) go = bot.gameObject;
            if (mon != null) go = mon.gameObject;
            if (go == null) return;
            Spawned.Remove(go);
            Destroy(go);
        }
    }

    /// <summary>The spin tool: spins a part fast; if it's welded to something it lifts it like a helicopter.</summary>
    public class Motor : MonoBehaviour
    {
        public Vector3 Axis = Vector3.up;
        Rigidbody _body;
        void Awake() { _body = GetComponent<Rigidbody>(); }
        void FixedUpdate()
        {
            if (_body == null || _body.isKinematic) return;
            Vector3 axis = transform.TransformDirection(Axis).normalized;
            _body.maxAngularVelocity = 60f;
            _body.angularVelocity = Vector3.Project(_body.angularVelocity, axis).normalized * 40f + (_body.angularVelocity - Vector3.Project(_body.angularVelocity, axis)) * 0.5f;
            if (_body.angularVelocity.sqrMagnitude < 1f) _body.angularVelocity = axis * 40f;
            if (GetComponent<FixedJoint>() != null)
            {
                // Lift whatever we're welded to (and ourselves) a bit more than gravity: it rises.
                float mass = _body.mass;
                var j = GetComponent<FixedJoint>();
                if (j.connectedBody != null) mass += j.connectedBody.mass;
                _body.AddForce(Vector3.up * mass * -Physics.gravity.y * 1.15f, ForceMode.Force);
            }
        }
    }
}
