using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum BodyPart { Nose, LeftArm, RightArm }

    /// <summary>
    /// A whole proboscis monkey: body, two-part arms with elbows, open hands and fists, hat, glasses, badge, name.
    /// Used for you, for other players and for bots. Everything is placed from one head and two hands (<see cref="Pose"/>).
    /// Models face +Z, stand along +Y; the hand model is a right hand with the palm down and the fingers along +Z.
    /// </summary>
    public class MonkeyAvatar : MonoBehaviour
    {
        public static readonly Vector3 ShoulderLeft = new Vector3(-0.125f, -0.205f, -0.04f);
        public static readonly Vector3 ShoulderRight = new Vector3(0.125f, -0.205f, -0.04f);
        /// <summary>From the eyes down to the bottom of the belly.</summary>
        public const float BodyLength = 0.57f;
        const float ArmLength = 0.66f, WristBack = 0.085f;

        public int TargetId { get; private set; } = -1;
        public string HatId => _hatId;
        public string FaceId => _faceId;
        public Material Fur { get; private set; }
        public Transform Body { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }
        public Transform Nose { get; private set; }
        public MonsterVisual Monster { get; private set; }
        public MonsterKind? AsMonster { get; private set; }

        sealed class Arm
        {
            public bool Left;
            public Transform Upper, Lower, Hand, Open, Fist;
            public bool Missing;
            public float Grow = 1f;
        }

        Arm _left, _right;
        Transform _hatSlot, _faceSlot, _badgeSlot, _root;
        GameObject _hat, _face, _badge, _maw, _disguise, _crown;
        string _hatId = "", _faceId = "";
        int _disguiseKind = -1, _crownKind = -1;
        TextMesh _name;
        Color _furColor = Color.white;
        Color? _tint;
        float _flash, _noseBack = -1f;
        bool _own, _dead;
        BlobShadow _shadow;
        Vector3 _lastHead;
        float _monsterSpeed;

        public static MonkeyAvatar Create(Transform parent, bool own, int layer)
        {
            var go = new GameObject("Monkey");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<MonkeyAvatar>();
            a.Build(own, layer);
            return a;
        }

        void Build(bool own, int layer)
        {
            _own = own;
            _root = transform;
            Fur = new Material(Palette.ModelMat("Fur"));
            var paint = new Dictionary<string, Material> { { "Fur", Fur } };
            Body = new GameObject("Body").transform;
            Body.SetParent(_root, false);
            var model = Make.Model("ProboscisMonkey", Body, paint);
            if (model != null) Nose = Make.Find(model.transform, "Nose");
            _hatSlot = Slot("Hat", new Vector3(0, 0.112f, -0.012f));
            _faceSlot = Slot("Face", new Vector3(0, 0.026f, 0.128f));
            _badgeSlot = Slot("Badge", new Vector3(0.075f, -0.30f, 0.135f));
            _left = BuildArm(true, paint);
            _right = BuildArm(false, paint);
            LeftHand = _left.Hand;
            RightHand = _right.Hand;
            Layers.SetRecursive(gameObject, layer);
            if (!own)
            {
                _name = Make.Text(Body, "", new Vector3(0, 0.36f, 0), 0.085f, Color.white);
                _name.gameObject.AddComponent<FaceCamera>();
                _shadow = Make.Shadow(Body, 0.3f);
            }
            Pose(new Vector3(0, 0.95f, 0), Quaternion.identity, new Vector3(-0.25f, 0.5f, 0.15f), Quaternion.identity, new Vector3(0.25f, 0.5f, 0.15f), Quaternion.identity, false, false);
        }

        Transform Slot(string name, Vector3 pos)
        {
            var t = new GameObject(name + "Slot").transform;
            t.SetParent(Body, false);
            t.localPosition = pos;
            return t;
        }

        Arm BuildArm(bool left, Dictionary<string, Material> paint)
        {
            var arm = new Arm { Left = left };
            arm.Upper = Segment(paint);
            arm.Lower = Segment(paint);
            arm.Hand = new GameObject(left ? "LeftHand" : "RightHand").transform;
            arm.Hand.SetParent(_root, false);
            arm.Open = Side(Make.Model("HandOpen", arm.Hand, paint), left);
            arm.Fist = Side(Make.Model("HandFist", arm.Hand, paint), left);
            if (arm.Fist != null) arm.Fist.gameObject.SetActive(false);
            return arm;
        }

        /// <summary>The model is a right hand; mirror it for the left.</summary>
        static Transform Side(GameObject model, bool left)
        {
            if (model == null) return null;
            if (!left) return model.transform;
            var flip = new GameObject("Mirrored").transform;
            flip.SetParent(model.transform.parent, false);
            flip.localScale = new Vector3(-1f, 1f, 1f);
            model.transform.SetParent(flip, false);
            return flip;
        }

        Transform Segment(Dictionary<string, Material> paint)
        {
            var holder = new GameObject("Arm").transform;
            holder.SetParent(_root, false);
            var m = Make.Model("ArmSeg", holder, paint);
            // The segment runs along the model's up axis from 0 to 1; turn it so it runs along the holder's +Z.
            if (m != null) m.transform.localRotation = Quaternion.Euler(90f, 0, 0) * m.transform.localRotation;
            return holder;
        }

        // ---------------------------------------------------------------- looks

        public void SetLook(Color fur, string hat, string face, bool vip)
        {
            _furColor = fur;
            ApplyFur();
            Wear(ref _hat, ref _hatId, hat ?? "", _hatSlot);
            Wear(ref _face, ref _faceId, face ?? "", _faceSlot);
            if (vip && _badge == null) { _badge = Make.Model("VipBadge", _badgeSlot); Relayer(_badge); }
            else if (!vip && _badge != null) { Destroy(_badge); _badge = null; }
        }

        public void SetName(string text, Color color)
        {
            if (_name == null) return;
            if (_name.text != text) _name.text = text;
            _name.color = color;
        }

        /// <summary>Infected green, seeker red, team colours... null = your own fur.</summary>
        public void SetTint(Color? tint)
        {
            if (Nullable.Equals(_tint, tint)) return;
            _tint = tint;
            ApplyFur();
        }

        static class Nullable { public static bool Equals(Color? a, Color? b) => a.HasValue == b.HasValue && (!a.HasValue || a.Value == b.Value); }

        void ApplyFur()
        {
            Color c = _tint.HasValue ? Color.Lerp(_furColor, _tint.Value, 0.82f) : _furColor;
            if (_flash > 0f) c = Color.Lerp(c, new Color(1f, 0.25f, 0.2f), Mathf.Clamp01(_flash * 4f));
            Fur.SetColor("_BaseColor", c);
        }

        void Wear(ref GameObject current, ref string id, string want, Transform slot)
        {
            if (id == want) return;
            id = want;
            if (current != null) Destroy(current);
            current = string.IsNullOrEmpty(want) || ShopCatalog.Get(want) == null ? null : Make.Model(want, slot);
            Relayer(current);
            if (current != null && want == "HatPropeller") current.AddComponent<Spinner>().Target = Make.Find(current.transform, "Yellow_Prop");
        }

        void Relayer(GameObject go) { if (go != null) Layers.SetRecursive(go, Body.gameObject.layer); }

        /// <summary>Your own body only shows in mirrors, but you do see your arms and hands.</summary>
        public void OwnLayers(int body, int arms)
        {
            Layers.SetRecursive(Body.gameObject, body);
            foreach (var a in new[] { _left, _right })
            {
                Layers.SetRecursive(a.Upper.gameObject, arms);
                Layers.SetRecursive(a.Lower.gameObject, arms);
                Layers.SetRecursive(a.Hand.gameObject, arms);
            }
        }

        // ---------------------------------------------------------------- hits and ripping

        /// <summary>Makes this monkey shootable and rippable. <paramref name="id"/> is the actor's id.</summary>
        public void MakeTarget(int id)
        {
            TargetId = id;
            var body = new GameObject("HitBody") { layer = Layers.Actor };
            body.transform.SetParent(Body, false);
            var cap = body.AddComponent<CapsuleCollider>();
            cap.isTrigger = true;
            cap.center = new Vector3(0, -0.24f, 0);
            cap.height = 0.74f;
            cap.radius = 0.19f;
            body.AddComponent<Hitbox>().TargetId = id;
            if (Nose != null) Part(Nose, new Vector3(0, -0.075f, 0.15f), 0.075f, BodyPart.Nose, id);
            Part(_left.Lower, new Vector3(0, 0, 0.12f), 0.09f, BodyPart.LeftArm, id);
            Part(_right.Lower, new Vector3(0, 0, 0.12f), 0.09f, BodyPart.RightArm, id);
        }

        void Part(Transform on, Vector3 at, float radius, BodyPart part, int id)
        {
            var go = new GameObject("Rip_" + part) { layer = Layers.Actor };
            go.transform.SetParent(part == BodyPart.Nose ? Body : on, false);
            go.transform.localPosition = at;
            var c = go.AddComponent<SphereCollider>();
            c.isTrigger = true;
            c.radius = radius;
            var r = go.AddComponent<RipSpot>();
            r.TargetId = id;
            r.Part = part;
        }

        public bool Has(BodyPart p) => p == BodyPart.Nose ? Nose != null && Nose.gameObject.activeSelf : p == BodyPart.LeftArm ? !_left.Missing : !_right.Missing;

        public Vector3 PartPosition(BodyPart p)
            => p == BodyPart.Nose ? Body.TransformPoint(new Vector3(0, -0.06f, 0.15f)) : Body.TransformPoint(p == BodyPart.LeftArm ? ShoulderLeft : ShoulderRight);

        /// <summary>Your own part that one of your hands is touching: the other arm, or your nose.</summary>
        public BodyPart? OwnPartAt(Vector3 palm, bool leftHand)
        {
            var other = leftHand ? _right : _left;
            if (!other.Missing)
            {
                Vector3 a = other.Lower.position, b = other.Hand.position, d = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(palm - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                if ((a + d * t - palm).sqrMagnitude < 0.13f * 0.13f) return leftHand ? BodyPart.RightArm : BodyPart.LeftArm;
            }
            if (Has(BodyPart.Nose) && (PartPosition(BodyPart.Nose) - palm).sqrMagnitude < 0.12f * 0.12f) return BodyPart.Nose;
            return null;
        }

        /// <summary>Takes a part off this monkey (blood and a stump); it grows back after a while.</summary>
        public void LosePart(BodyPart p, float growBack = 25f)
        {
            if (!Has(p)) return;
            Vector3 at = PartPosition(p);
            Vector3 dir = p == BodyPart.Nose ? Body.forward : p == BodyPart.LeftArm ? -Body.right : Body.right;
            Gore.Wound(Body, at, dir, p == BodyPart.Nose ? 0.035f : 0.05f);
            Gore.Burst(at, dir, p == BodyPart.Nose ? 45 : 70);
            Sfx.Play(Sfx.Splat, at);
            if (p == BodyPart.Nose) { Nose.gameObject.SetActive(false); _noseBack = growBack; }
            else
            {
                var arm = p == BodyPart.LeftArm ? _left : _right;
                arm.Missing = true;
                arm.Grow = -growBack;
                ShowArm(arm, false);
            }
        }

        public void Heal()
        {
            if (Nose != null) { Nose.gameObject.SetActive(true); Nose.localScale = Vector3.one; }
            _noseBack = -1f;
            foreach (var a in new[] { _left, _right }) { a.Missing = false; a.Grow = 1f; ShowArm(a, true); }
            foreach (var w in GetComponentsInChildren<WoundTag>()) Destroy(w.gameObject);
        }

        void ShowArm(Arm a, bool on)
        {
            on &= !HideMonkey;
            a.Upper.gameObject.SetActive(on);
            a.Lower.gameObject.SetActive(on);
            a.Hand.gameObject.SetActive(on || _own);
            if (_own) foreach (var r in a.Hand.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Limb") || r.name.StartsWith("Fur_Cuff") || r.name.StartsWith("Eye_Nails")) r.enabled = on;
        }

        public void Flash() { _flash = 0.25f; ApplyFur(); }

        // ---------------------------------------------------------------- costumes: monster, prop, chess piece, dead

        bool HideMonkey => (Monster != null && AsMonster != MonsterKind.Mimic) || _disguiseKind >= 0 || _dead;

        /// <summary>From the scoreboard: 0 monkey, 1 + monster, 50 + prop disguise, 100 + chess piece on your head.</summary>
        public void SetCostume(byte look, bool dead)
        {
            MonsterKind? monster = look >= 1 && look < 50 ? (MonsterKind)(look - 1) : (MonsterKind?)null;
            int prop = look >= 50 && look < 100 ? look - 50 : -1;
            int piece = look >= 100 ? look - 100 : -1;
            if (_dead == dead && AsMonster == monster && _disguiseKind == prop && _crownKind == piece) return;
            _dead = dead;
            if (AsMonster != monster)
            {
                AsMonster = monster;
                if (Monster != null) Destroy(Monster.gameObject);
                Monster = null;
                if (monster.HasValue && monster.Value != MonsterKind.Mimic)
                {
                    Monster = MonsterVisual.Create(_root, monster.Value);
                    Layers.SetRecursive(Monster.gameObject, _own ? Layers.MirrorOnly : Layers.Actor);
                }
            }
            if (_disguiseKind != prop)
            {
                _disguiseKind = prop;
                if (_disguise != null) Destroy(_disguise);
                _disguise = null;
                if (prop >= 0)
                {
                    _disguise = new GameObject("Disguise");
                    _disguise.transform.SetParent(_root, false);
                    Make.Model(Disguises[prop % Disguises.Length], _disguise.transform);
                    Layers.SetRecursive(_disguise, _own ? Layers.Player : Layers.Actor);
                }
            }
            if (_crownKind != piece)
            {
                _crownKind = piece;
                if (_crown != null) Destroy(_crown);
                _crown = null;
                if (piece >= 0)
                {
                    bool white = piece < 10;
                    _crown = Make.Model("Piece" + (Piece)(piece % 10), _hatSlot, new Dictionary<string, Material> { { "Piece", Palette.ModelMat(white ? "PieceLight" : "PieceDark") } });
                    if (_crown != null) { _crown.transform.localScale = Vector3.one * 0.42f; Relayer(_crown); }
                }
            }
            bool show = !HideMonkey;
            foreach (Transform t in Body) if (t.name != "HitBody" && !t.name.StartsWith("Rip_") && t.GetComponent<TextMesh>() == null && t.GetComponent<BlobShadow>() == null) t.gameObject.SetActive(show);
            if (_name != null) _name.gameObject.SetActive(!_dead && (_disguiseKind < 0));
            ShowArm(_left, show && !_left.Missing);
            ShowArm(_right, show && !_right.Missing);
            if (_hat != null) _hat.SetActive(_crown == null);
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (c.isTrigger) c.enabled = !_dead;
            if (_shadow != null) _shadow.gameObject.SetActive(!_dead);
        }

        public static readonly string[] Disguises = { "Crate", "Barrel", "Cone", "Boulder" };

        /// <summary>The Mimic's real face opens when it's about to bite.</summary>
        public void ShowMaw(bool on)
        {
            if (on && _maw == null)
            {
                _maw = Make.Model("MimicMaw", Body);
                Relayer(_maw);
                Sfx.Play(Sfx.Growl, Body.position);
            }
            if (_maw != null) _maw.SetActive(on);
            if (Nose != null && _noseBack < 0f) Nose.gameObject.SetActive(!on);
        }

        // ---------------------------------------------------------------- pose

        /// <summary>Put the head and hands here (world space). Rotations of the hands: fingers +Z, back of the hand +Y.</summary>
        public void Pose(Vector3 head, Quaternion headRot, Vector3 left, Quaternion leftRot, Vector3 right, Quaternion rightRot, bool leftFist, bool rightFist)
        {
            // The body hangs under the head: it turns with it and leans a little when you look up or down.
            Vector3 f = headRot * Vector3.forward;
            Vector3 flat = new Vector3(f.x, 0, f.z);
            if (flat.sqrMagnitude < 0.02f) flat = headRot * (f.y > 0 ? Vector3.down : Vector3.up);
            flat.y = 0;
            var yaw = Quaternion.LookRotation(flat.sqrMagnitude > 1e-5f ? flat.normalized : Vector3.forward);
            float pitch = Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 r = headRot * Vector3.right;
            float roll = Mathf.Asin(Mathf.Clamp(r.y, -1f, 1f)) * Mathf.Rad2Deg;
            Body.SetPositionAndRotation(head, yaw * Quaternion.Euler(-pitch * 0.38f, 0, roll * 0.5f));
            Limb(_left, ShoulderLeft, left, leftRot, leftFist);
            Limb(_right, ShoulderRight, right, rightRot, rightFist);

            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 v = (head - _lastHead) / dt;
            v.y = 0;
            _monsterSpeed = Mathf.Lerp(_monsterSpeed, Mathf.Min(8f, v.magnitude), 0.15f);
            _lastHead = head;
            if (Monster != null) Stand(Monster.transform, head, yaw, true);
            if (_disguise != null) Stand(_disguise.transform, head, yaw, true);
            if (Monster != null) Monster.Animate(_monsterSpeed, false);
        }

        /// <summary>Knocked out: the body goes where the physics goes, arms dangling.</summary>
        public void PoseLimp(Vector3 head, Quaternion body, Vector3 left, Vector3 right)
        {
            Body.SetPositionAndRotation(head, body);
            Limb(_left, ShoulderLeft, left, Quaternion.LookRotation(Vector3.down, body * Vector3.left), false);
            Limb(_right, ShoulderRight, right, Quaternion.LookRotation(Vector3.down, body * Vector3.right), false);
        }

        /// <summary>Costumes stand on the floor under your head.</summary>
        void Stand(Transform t, Vector3 head, Quaternion yaw, bool ground)
        {
            RaycastHit hit;
            Vector3 feet = head + Vector3.down * 0.95f;
            if (Physics.Raycast(head, Vector3.down, out hit, 2.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) feet = hit.point;
            t.SetPositionAndRotation(feet, yaw);
        }

        void Limb(Arm a, Vector3 shoulderLocal, Vector3 palm, Quaternion rot, bool fist)
        {
            if (a.Missing && !_own) return;
            a.Hand.SetPositionAndRotation(palm, rot);
            if (a.Open != null && a.Fist != null && a.Fist.gameObject.activeSelf != fist)
            {
                a.Fist.gameObject.SetActive(fist);
                a.Open.gameObject.SetActive(!fist);
            }
            if (a.Missing) return;
            Vector3 s = Body.TransformPoint(shoulderLocal);
            Vector3 w = palm - rot * Vector3.forward * WristBack * Mathf.Abs(a.Hand.lossyScale.y);
            Vector3 d = w - s;
            float dist = Mathf.Max(0.02f, d.magnitude);
            // Long monkey arms: they bend at the elbow when the hand is close and stretch when it's far.
            // Only part of the spare length goes into the bend, or the elbows would stick out like chicken wings.
            float half = Mathf.Max(Mathf.Lerp(dist, ArmLength, 0.55f), dist * 1.015f) * 0.5f;
            float bend = Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
            Vector3 dir = d / dist;
            Vector3 pole = Body.TransformDirection(new Vector3(a.Left ? -0.45f : 0.45f, -0.8f, -0.4f));
            pole = Vector3.ProjectOnPlane(pole, dir);
            pole = pole.sqrMagnitude > 1e-5f ? pole.normalized : Vector3.down;
            Vector3 elbow = (s + w) * 0.5f + pole * bend;
            Bone(a.Upper, s, elbow, 0.105f);
            Bone(a.Lower, elbow, w, 0.088f);
        }

        static void Bone(Transform t, Vector3 from, Vector3 to, float thick)
        {
            Vector3 d = to - from;
            float len = Mathf.Max(0.01f, d.magnitude);
            t.position = from;
            t.rotation = Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.98f ? Vector3.forward : Vector3.up);
            // World thickness, whatever the avatar's own scale is.
            t.localScale = new Vector3(thick, thick, len + 0.015f);
        }

        void Update()
        {
            if (_flash > 0f) { _flash -= Time.deltaTime; ApplyFur(); }
            if (_noseBack > 0f)
            {
                _noseBack -= Time.deltaTime;
                if (_noseBack <= 0f) { _noseBack = -1f; Nose.gameObject.SetActive(!HideMonkey); ClearWounds(); }
            }
            foreach (var a in new[] { _left, _right })
            {
                if (!a.Missing) continue;
                a.Grow += Time.deltaTime;
                if (a.Grow < 0f) continue;
                a.Missing = false;
                a.Grow = 1f;
                ShowArm(a, true);
                ClearWounds();
            }
        }

        void ClearWounds() { foreach (var w in GetComponentsInChildren<WoundTag>()) Destroy(w.gameObject); }
        void OnDestroy() { if (Fur != null) Destroy(Fur); }
    }

    /// <summary>Marks a collider that bullets and punches can hit.</summary>
    public class Hitbox : MonoBehaviour { public int TargetId = -1; }

    /// <summary>A nose or arm you can grab and tear off.</summary>
    public class RipSpot : MonoBehaviour { public int TargetId = -1; public BodyPart Part; }

    /// <summary>Marks blood/stump pieces so they can be cleaned up when the part grows back.</summary>
    public class WoundTag : MonoBehaviour { }
}
