using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Everything that comes off. Half = from the waist down.</summary>
    public enum BodyPart { Nose, LeftArm, RightArm, LeftHand, RightHand, Head, Half, Side }

    /// <summary>
    /// A whole proboscis monkey: body, two-part arms with elbows, hands with three fingers, hat, glasses, badge, name.
    /// Used for you, for other players and for bots. Everything is placed from one head and two hands (<see cref="Pose"/>).
    /// Models face +Z, stand along +Y; the hand model is a right hand with the palm down and the fingers along +Z.
    /// </summary>
    public partial class MonkeyAvatar : MonoBehaviour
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
        /// <summary>Eyes, brows, mouth: how it feels.</summary>
        public Face Looks { get; private set; }
        public bool Own => _own;
        /// <summary>The colour of its fur.</summary>
        public Color Hue => _furColor;
        public MonsterVisual Monster { get; private set; }
        public MonsterKind? AsMonster { get; private set; }

        sealed class Arm
        {
            public bool Left;
            public Transform Upper, Lower, Hand;
            public HandRig Fingers, Plain;         // Plain: its monkey fingers, while it's a monster's hand
            public readonly List<GameObject> Paw = new List<GameObject>(); // what a monster has instead; only you see it on yourself
            public CapsuleCollider ArmCap;
            public Vector3 Pull, Spring; // somebody's pulling on it: how far it has come along
            public float PullAt = -9f;
            public GameObject ArmSpot, HandSpot; // where you can take hold of it to rip it off
            public readonly Dictionary<Renderer, Material[]> Paint = new Dictionary<Renderer, Material[]>(); // its monkey colours, while it's a monster's arm
        }

        Arm _left, _right;
        /// <summary>Where a finger ends (0 = first, 1 = second, 2 = thumb).</summary>
        public Vector3 Fingertip(bool left, int finger)
        {
            var a = left ? _left : _right;
            if (a.Fingers == null || Monster != null && a.Plain == null) return a.Hand.position + a.Hand.forward * 0.1f + a.Hand.right * ((finger == 1 ? 0.02f : -0.02f) * (left ? -1f : 1f));
            return a.Fingers.Tip(finger);
        }
        Transform _hatSlot, _faceSlot, _badgeSlot, _root;
        GameObject _hat, _face, _badge, _maw, _disguise, _crown;
        string _hatId = "", _faceId = "";
        int _disguiseKind = -1, _crownKind = -1;
        TextMesh _name;
        Color _furColor = Color.white;
        Color? _tint;
        float _flash;
        /// <summary>Seconds until each part has grown back; 0 = it's there.</summary>
        readonly float[] _gone = new float[FingerPart.End];
        BodySlicer _slicer;
        GameObject _noseSpot, _headSpot, _halfSpot, _hitBody;
        bool _own, _dead, _lying;
        BlobShadow _shadow;
        Vector3 _lastHead;
        float _monsterSpeed;
        /// <summary>You, playing a monster: these arms are its arms.</summary>
        MonsterBody _body;
        AvatarEffects _effects;
        public AvatarEffects Effects
        {
            get
            {
                if (_effects == null) { _effects = gameObject.AddComponent<AvatarEffects>(); _effects.Init(this); }
                return _effects;
            }
        }
        Holes _shot;
        /// <summary>The bullet holes in this one.</summary>
        public Holes Shot => _shot != null ? _shot : (_shot = Holes.On(this));
        /// <summary>Lying there, dead, or hanging in a monster's fist: nothing grows back until they're on their feet again.</summary>
        public bool Down;
        /// <summary>Only its left half is left.</summary>
        public bool Halved => _gone[(int)BodyPart.Side] > 0f;
        public int ShotThrough => _shot != null ? _shot.Count : 0;
        /// <summary>It's really this monkey you see: no costume over it.</summary>
        public bool Skinned => !HideMonkey;
        /// <summary>The parts a bullet can go through: 0 body, 1-3 left upper arm, lower arm, hand, 4-6 right.</summary>
        public Transform PartOf(int i)
        {
            if (i == 0) return Body;
            var a = i < 4 ? _left : _right;
            i = (i - 1) % 3;
            return a == null ? null : i == 0 ? a.Upper : i == 1 ? a.Lower : a.Hand;
        }

        /// <summary>How many arms are still on.</summary>
        public int Arms => (Has(BodyPart.LeftArm) ? 1 : 0) + (Has(BodyPart.RightArm) ? 1 : 0);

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
            if (model != null)
            {
                Nose = Make.Find(model.transform, "Nose");
                Looks = Face.Build(model, this);
                _slicer = new BodySlicer(Body, model);
            }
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
            var hand = Make.Model("Hand", arm.Hand, paint);
            arm.Fingers = HandRig.Build(hand);
            Side(hand, left);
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
            Along(m);
            return holder;
        }

        /// <summary>The segment runs along the model's up axis from 0 to 1; turn it so it runs along the holder's +Z.</summary>
        static void Along(GameObject m) { if (m != null) m.transform.localRotation = Quaternion.Euler(90f, 0, 0) * m.transform.localRotation; }

        // ---------------------------------------------------------------- looks

        public void SetLook(Color fur, string hat, string face, bool vip, string jacket = "")
        {
            _mine = new Clothes { Fur = fur, Hat = hat, Face = face, Jacket = jacket, Vip = vip, On = true };
            if (!_copy.On) Dress(_mine);
        }

        struct Clothes { public Color Fur; public string Hat, Face, Jacket, Name; public bool Vip, On; }
        Clothes _mine, _copy;

        /// <summary>The Mimic: look exactly like this one from now on (null = like yourself again).</summary>
        public void Copy(MonkeyAvatar other)
        {
            if (other == null && !_copy.On) return;
            _copy = other == null ? default(Clothes) : new Clothes { Fur = other._furColor, Hat = other._hatId, Face = other._faceId, Jacket = other._coatId, Vip = other._badge != null, Name = other._name != null ? other._name.text : Save.Data.Name, On = true };
            if (_copy.On || _mine.On) Dress(_copy.On ? _copy : _mine);
            if (other != null) Issue(other.Issued);
            if (_name != null && _copy.On) _name.text = _copy.Name;
        }

        void Dress(Clothes c) => Dress(c.Fur, c.Hat, c.Face, c.Jacket, c.Vip);

        void Dress(Color fur, string hat, string face, string jacket, bool vip)
        {
            _furColor = fur;
            ApplyFur();
            Wear(ref _hat, ref _hatId, hat ?? "", _hatSlot);
            Wear(ref _face, ref _faceId, face ?? "", _faceSlot);
            if (_coatId != (jacket ?? "")) { _coatId = jacket ?? ""; _changedClothes = true; Coat(); }
            if (vip && _badge == null) { _badge = Make.Model("VipBadge", _badgeSlot); Relayer(_badge); }
            else if (!vip && _badge != null) { Destroy(_badge); _badge = null; }
            if (_effects != null && _changedClothes) _effects.Repaint();
            _changedClothes = false;
        }

        /// <summary>Agent: nobody has a name over their head.</summary>
        public static bool Nameless;
        public void SetName(string text, Color color)
        {
            if (_name == null) return;
            if (_copy.On) text = _copy.Name;
            if (Nameless) text = "";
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

        /// <summary>Its own colour again.</summary>
        public void Repaint() => ApplyFur();

        void ApplyFur()
        {
            Color c = _tint.HasValue ? Color.Lerp(_furColor, _tint.Value, 0.82f) : _furColor;
            if (_flash > 0f) c = Color.Lerp(c, new Color(1f, 0.25f, 0.2f), Mathf.Clamp01(_flash * 4f));
            Fur.SetColor("_BaseColor", c);
            if (_shot != null) _shot.Paint(Fur, c);
        }

        bool _changedClothes;
        void Wear(ref GameObject current, ref string id, string want, Transform slot)
        {
            if (id == want) return;
            id = want;
            _changedClothes = true;
            if (current != null) Destroy(current);
            current = string.IsNullOrEmpty(want) ? null : Clothing(ShopCatalog.Get(want), slot);
            Relayer(current);
            if (current != null && want == "HatPropeller") current.AddComponent<Spinner>().Target = Make.Find(current.transform, "Yellow_Prop");
        }

        void Relayer(GameObject go) { if (go == null) return; Layers.SetRecursive(go, Body.gameObject.layer); if (Far) Unseen(go, true); }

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

        /// <summary>Makes this monkey shootable and rippable. <paramref name="id"/> is the actor's id. A Mimic only looks like a monkey: it comes apart like a monster.</summary>
        public void MakeTarget(int id, bool mimic = false)
        {
            TargetId = id;
            var body = _hitBody = new GameObject("HitBody") { layer = Layers.Actor };
            body.transform.SetParent(Body, false);
            var cap = body.AddComponent<CapsuleCollider>();
            cap.isTrigger = true;
            cap.center = new Vector3(0, -0.24f, 0);
            cap.height = 0.74f;
            cap.radius = 0.19f;
            body.AddComponent<Hitbox>().TargetId = id;
            _noseSpot = Part(Body, new Vector3(0, -0.075f, 0.15f), 0.075f, BodyPart.Nose, id);
            _headSpot = Part(Body, new Vector3(0, 0.02f, -0.03f), 0.15f, BodyPart.Head, id); // down to the neck: that's where you take hold of a head
            _halfSpot = Part(Body, new Vector3(0, -0.45f, 0), 0.17f, BodyPart.Half, id);
            foreach (var a in new[] { _left, _right })
            {
                a.ArmSpot = Part(_root, Vector3.zero, 0.09f, a.Left ? BodyPart.LeftArm : BodyPart.RightArm, id);
                DestroyImmediate(a.ArmSpot.GetComponent<SphereCollider>());
                a.ArmCap = a.ArmSpot.AddComponent<CapsuleCollider>(); // the whole arm, shoulder to wrist
                a.ArmCap.isTrigger = true;
                a.ArmCap.direction = 2;
                a.ArmCap.radius = 0.075f;
                a.HandSpot = Part(_root, Vector3.zero, 0.08f, a.Left ? BodyPart.LeftHand : BodyPart.RightHand, id);
            }
            if (!mimic) return;
            foreach (var r in GetComponentsInChildren<RipSpot>(true))
            {
                r.Part = LimbPart.Of(r.Part == BodyPart.Half ? Core.Limb.Body : r.Part == BodyPart.LeftArm || r.Part == BodyPart.LeftHand ? Core.Limb.ArmL : r.Part == BodyPart.RightArm || r.Part == BodyPart.RightHand ? Core.Limb.ArmR : Core.Limb.Head);
                var h = r.gameObject.AddComponent<Hitbox>();
                h.TargetId = id;
                h.Limb = (int)LimbPart.LimbOf(r.Part);
            }
        }

        static GameObject Part(Transform on, Vector3 at, float radius, BodyPart part, int id)
        {
            var go = new GameObject("Rip_" + part) { layer = Layers.Actor };
            go.transform.SetParent(on, false);
            go.transform.localPosition = at;
            var c = go.AddComponent<SphereCollider>();
            c.isTrigger = true;
            c.radius = radius;
            var r = go.AddComponent<RipSpot>();
            r.TargetId = id;
            r.Part = part;
            return go;
        }

        public bool Has(BodyPart p)
        {
            if (_gone[(int)p] > 0f) return false;
            if (FingerPart.Is(p)) return Has(FingerPart.LeftOf(p) ? BodyPart.LeftHand : BodyPart.RightHand);
            bool split = _gone[(int)BodyPart.Side] > 0f; // only the left half is still here
            switch (p)
            {
                case BodyPart.Head:
                case BodyPart.Half:
                case BodyPart.RightArm: return !split;
                case BodyPart.Side: return _gone[(int)BodyPart.Head] <= 0f && _gone[(int)BodyPart.Half] <= 0f;
                case BodyPart.Nose: return Nose != null && Has(BodyPart.Head);
                case BodyPart.LeftHand: return Has(BodyPart.LeftArm);
                case BodyPart.RightHand: return Has(BodyPart.RightArm);
                default: return true;
            }
        }

        /// <summary>The finger that ends closest to here, if there's one close enough.</summary>
        public BodyPart? FingerAt(bool left, Vector3 at, float reach)
        {
            var rig = (left ? _left : _right).Fingers;
            BodyPart? best = null;
            if (rig == null || Shoes != Footwear.None || HideMonkey) return null;
            for (int i = 0; i < 3; i++)
            {
                if (!Has(FingerPart.Of(left, i))) continue;
                Vector3 a = rig.Knuckle(i), d = rig.Tip(i) - a;
                float t = Mathf.Clamp(Vector3.Dot(at - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude), 0.3f, 1f), away = (a + d * t - at).magnitude;
                if (away < reach) { reach = away; best = FingerPart.Of(left, i); }
            }
            return best;
        }

        public Vector3 PartPosition(BodyPart p)
        {
            if (FingerPart.Is(p)) return (FingerPart.LeftOf(p) ? _left : _right).Fingers.Tip(FingerPart.Index(p));
            switch (p)
            {
                case BodyPart.Nose: return Body.TransformPoint(new Vector3(0, -0.06f, 0.15f));
                case BodyPart.LeftArm: return Body.TransformPoint(ShoulderLeft);
                case BodyPart.RightArm: return Body.TransformPoint(ShoulderRight);
                case BodyPart.LeftHand: return LeftHand.position;
                case BodyPart.RightHand: return RightHand.position;
                case BodyPart.Head: return Body.TransformPoint(new Vector3(0, BodySlicer.Neck, 0));
                case BodyPart.Side: return Body.TransformPoint(new Vector3(0, BodySlicer.Middle, 0));
                default: return Body.TransformPoint(new Vector3(0, BodySlicer.Waist, 0));
            }
        }

        /// <summary>Your own part that one of your hands is touching: the other hand, the other arm, or your nose.</summary>
        public BodyPart? OwnPartAt(Vector3 palm, bool leftHand)
        {
            var other = leftHand ? _right : _left;
            if (Has(leftHand ? BodyPart.RightArm : BodyPart.LeftArm))
            {
                Vector3 a = other.Lower.position, b = other.Hand.position, d = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(palm - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                if ((a + d * t - palm).sqrMagnitude < 0.13f * 0.13f)
                {
                    var hand = leftHand ? BodyPart.RightHand : BodyPart.LeftHand;
                    if (t > 0.8f && Has(hand)) return hand;
                    return leftHand ? BodyPart.RightArm : BodyPart.LeftArm;
                }
            }
            if (Has(BodyPart.Nose) && (PartPosition(BodyPart.Nose) - palm).sqrMagnitude < 0.12f * 0.12f) return BodyPart.Nose;
            return null;
        }

        /// <summary>Takes a part off this monkey (blood and a stump); it grows back after a while.</summary>
        public const float GrowsBack = 10f;
        public void LosePart(BodyPart p, float growBack = GrowsBack, bool quiet = false)
        {
            if (!Has(p)) return;
            Calm();
            if (p == BodyPart.Side) { Split(growBack, quiet); return; }
            Vector3 at = PartPosition(p), dir;
            Vector2 wide;
            int blood, lumps = 0;
            string end = "Stump";
            Transform on = Body;
            switch (p)
            {
                case BodyPart.Nose: at = Body.TransformPoint(new Vector3(0, -0.005f, 0.108f)); dir = Body.forward; wide = new Vector2(0.022f, 0.034f); blood = 30; break;
                case BodyPart.LeftArm:
                case BodyPart.RightArm:
                {
                    float side = p == BodyPart.LeftArm ? -1f : 1f;
                    at = Body.TransformPoint(new Vector3(0.166f * side, -0.212f, -0.045f));
                    dir = Body.TransformDirection(new Vector3(side, -0.2f, 0));
                    wide = new Vector2(0.062f, 0.062f);
                    blood = 70;
                    break;
                }
                case BodyPart.LeftHand:
                case BodyPart.RightHand:
                    on = p == BodyPart.LeftHand ? LeftHand : RightHand;
                    dir = on.forward;
                    at = on.position - dir * WristBack;
                    wide = new Vector2(0.043f, 0.043f);
                    blood = 40;
                    break;
                case BodyPart.Head: at = Body.TransformPoint(new Vector3(0.003f, BodySlicer.Neck, -0.015f)); dir = Body.up; wide = new Vector2(0.15f, 0.11f); blood = 80; lumps = 2; break;
                case BodyPart.Half: dir = -Body.up; wide = new Vector2(0.144f, 0.152f); blood = 110; lumps = 4; end = "Waist"; break;
                default:
                {
                    var rig = (FingerPart.LeftOf(p) ? _left : _right).Fingers;
                    on = FingerPart.LeftOf(p) ? LeftHand : RightHand;
                    at = rig.Knuckle(FingerPart.Index(p));
                    dir = (rig.Tip(FingerPart.Index(p)) - at).normalized;
                    at += dir * 0.006f;
                    wide = new Vector2(0.015f, 0.015f);
                    blood = 16;
                    break;
                }
            }
            // Whatever was missing from it goes with it.
            if (!FingerPart.Is(p)) foreach (var w in GetComponentsInChildren<WoundTag>(true)) if (FingerPart.Is(w.Part) && (p == BodyPart.LeftArm || p == BodyPart.LeftHand) == FingerPart.LeftOf(w.Part) && p != BodyPart.Nose && p != BodyPart.Head && p != BodyPart.Half) Destroy(w.gameObject);
            Gore.Wound(on, at, dir, wide, p, p == BodyPart.Nose ? Palette.ModelMat("Nose") : Fur, end);
            if (!quiet)
            {
                Gore.Burst(at, dir, blood);
                if (lumps > 0 && Save.Gore) Lump.Throw(at, dir * 1.6f, lumps, Inside.Flesh, null, 0.8f);
                Sfx.Play(Sfx.Splat, at);
                Taffy.Pull(on, at, (wide.x + wide.y) * 0.5f, Inside.Flesh);
            }
            _gone[(int)p] = growBack;
            if (_shot != null && !FingerPart.Is(p)) _shot.Lost(p);
            Refresh();
        }

        /// <summary>Pulled in two from the top of its skull down: the right half is gone.</summary>
        void Split(float growBack, bool quiet)
        {
            if (Save.Gore)
            {
                var root = Gore.Bit(Body, "Split", Vector3.zero, Quaternion.identity, 1f, Inside.Flesh, Fur);
                root.AddComponent<WoundTag>().Part = BodyPart.Side;
                foreach (float y in new[] { 0.02f, -0.2f, -0.42f })
                {
                    var drip = new GameObject("Drip").transform;
                    drip.SetParent(root.transform, false);
                    drip.localPosition = new Vector3(0.02f, y, 0f);
                    drip.gameObject.AddComponent<Dripper>();
                }
            }
            if (!quiet)
            {
                Vector3 side = Body.right;
                foreach (float y in new[] { 0.05f, -0.15f, -0.35f }) Gore.Burst(Body.TransformPoint(new Vector3(0, y, 0)), side + Body.up * 0.4f, 60);
                if (Save.Gore) Lump.Throw(Body.TransformPoint(new Vector3(0, -0.3f, 0.05f)), side * 1.2f, 6, Inside.Flesh, null, 1f);
                Sfx.Play(Sfx.Rip, Body.position);
                Sfx.Play(Sfx.Splat, Body.position);
                Taffy.Pull(Body, Body.TransformPoint(new Vector3(0, -0.18f, 0)), 0.2f, Inside.Flesh);
            }
            _gone[(int)BodyPart.Side] = growBack;
            if (_shot != null) _shot.Lost(BodyPart.Side);
            Refresh();
        }

        public void Heal()
        {
            for (int i = 0; i < _gone.Length; i++) _gone[i] = 0f;
            if (_shot != null) _shot.Clear();
            foreach (var w in GetComponentsInChildren<WoundTag>(true)) Destroy(w.gameObject);
            Refresh();
        }

        /// <summary>Shows exactly the parts that are there, for the costume that's on.</summary>
        void Refresh()
        {
            bool split = _gone[(int)BodyPart.Side] > 0f, show = !HideMonkey, head = _gone[(int)BodyPart.Head] <= 0f;
            foreach (Transform t in Body)
                if (t.name != "HitBody" && !t.name.StartsWith("Rip_") && t.GetComponent<TextMesh>() == null && t.GetComponent<BlobShadow>() == null) t.gameObject.SetActive(show);
            if (_slicer != null) _slicer.Keep(_gone[(int)BodyPart.Half] <= 0f ? -BodySlicer.All : BodySlicer.Waist, head ? BodySlicer.All : BodySlicer.Neck, split ? -1 : 0);
            _hatSlot.gameObject.SetActive(show && head && !split);
            _faceSlot.gameObject.SetActive(show && head && !split);
            if (Looks != null) { Looks.Show(show && head); Looks.Half(split ? -1 : 0); }
            if (_maw != null) _maw.SetActive(show && head && _mawOpen);
            if (Nose != null) Nose.gameObject.SetActive(_gone[(int)BodyPart.Nose] <= 0f && !_mawOpen);
            foreach (var a in new[] { _left, _right })
            {
                bool arms = show || _body != null && !_dead;
                bool arm = arms && Has(a.Left ? BodyPart.LeftArm : BodyPart.RightArm), hand = arms && Has(a.Left ? BodyPart.LeftHand : BodyPart.RightHand);
                a.Upper.gameObject.SetActive(arm);
                a.Lower.gameObject.SetActive(arm);
                a.Hand.gameObject.SetActive(arm || _own);
                if (a.Fingers != null) foreach (var r in a.Fingers.Renderers) if (r != null) r.enabled = hand && Shoes == Footwear.None;
                if (a.Plain != null) foreach (var r in a.Plain.Renderers) if (r != null) r.enabled = false;
                if (a.Fingers != null) a.Fingers.Keep((_gone[(int)FingerPart.Of(a.Left, 0)] <= 0f ? 1 : 0) | (_gone[(int)FingerPart.Of(a.Left, 1)] <= 0f ? 2 : 0) | (_gone[(int)FingerPart.Of(a.Left, 2)] <= 0f ? 4 : 0), hand && Shoes == Footwear.None);
                var shoe = _shoes[a.Left ? 0 : 1];
                if (shoe != null) shoe.SetActive(hand);
                if (a.ArmSpot != null) a.ArmSpot.SetActive(arm);
                if (a.HandSpot != null) a.HandSpot.SetActive(hand);
            }
            if (_noseSpot == null) return;
            _hitBody.SetActive(!_dead && (Monster == null || AsMonster == MonsterKind.Mimic)); // a monster has hit boxes of its own
            _noseSpot.SetActive(show && Has(BodyPart.Nose));
            _headSpot.SetActive(show && Has(BodyPart.Head));
            _halfSpot.SetActive(show && Has(BodyPart.Half));
        }

        public void Flash() { _flash = 0.25f; ApplyFur(); if (Looks != null) Looks.Wince(); }

        // ---------------------------------------------------------------- costumes: monster, prop, chess piece, dead

        /// <summary>Its head isn't a monkey's right now.</summary>
        public bool HideHead => HideMonkey && !_dead;
        bool HideMonkey => (Monster != null && AsMonster != MonsterKind.Mimic) || _disguiseKind >= 0 || _dead;

        /// <summary>From the scoreboard: 0 monkey, 1 + monster, 50 + prop disguise, 100 + chess piece on your head.</summary>
        /// <param name="dead">You don't see them any more: a player who died floats around as a ghost.</param>
        /// <param name="body">A dead bot: that stays lying there as it is, only without a name.</param>
        public void SetCostume(byte look, bool dead, bool body = false)
        {
            if (_name != null && _lying != body) { _lying = body; _name.gameObject.SetActive(!dead && !body && _disguiseKind < 0); }
            MonsterKind? monster = look >= 1 && look < 50 ? (MonsterKind)(look - 1) : (MonsterKind?)null;
            int prop = look >= 50 && look < 100 ? look - 50 : -1;
            int piece = look >= 100 ? look - 100 : -1;
            if (_dead == dead && AsMonster == monster && _disguiseKind == prop && _crownKind == piece) return;
            _dead = dead;
            if (_shot != null && (AsMonster != monster || _disguiseKind != prop)) _shot.Clear();
            if (AsMonster != monster)
            {
                AsMonster = monster;
                if (Monster != null) Destroy(Monster.gameObject);
                Monster = null;
                if (monster != MonsterKind.Mimic) Copy(null);
                BecomeBody(_own && monster.HasValue ? MonsterBody.Of(monster.Value) : null);
                if (monster.HasValue && monster.Value != MonsterKind.Mimic)
                {
                    Monster = MonsterVisual.Create(_root, monster.Value);
                    Monster.Worn = true;
                    Monster.Loud = !_own;
                    if (TargetId >= 0) Monster.MakeTarget(TargetId, false);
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
            Refresh();
            if (_name != null) _name.gameObject.SetActive(!_dead && !_lying && (_disguiseKind < 0));
            if (_hat != null) _hat.SetActive(_crown == null && _helmet == null);
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (c.isTrigger) c.enabled = !_dead;
            if (_shadow != null) _shadow.gameObject.SetActive(!_dead);
        }

        /// <summary>Your own arms take the monster's colour and size; every finger still does what your button does.</summary>
        void BecomeBody(MonsterBody b)
        {
            // Mirrors show the whole monster, so these arms are only for your own eyes.
            if (_own)
                foreach (var a in new[] { _left, _right })
                    foreach (var part in new[] { a.Upper, a.Lower, a.Hand })
                        foreach (var r in part.GetComponentsInChildren<MeshRenderer>(true)) r.gameObject.layer = b != null && b.Arm != "Fur" ? Layers.HudOnly : Layers.Player;
            if (_effects != null) _effects.Show(Doing.None);
            _body = b;
            foreach (var a in new[] { _left, _right })
            {
                foreach (var kv in a.Paint) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
                a.Paint.Clear();
                a.Hand.localScale = Vector3.one * (b != null ? b.HandSize : 1f);
                Paws(a, b);
                if (a.Plain != null) continue;
                if (b == null || b.Arm == "Fur") continue;
                foreach (var part in new[] { a.Upper, a.Lower, a.Hand })
                    foreach (var r in part.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.GetComponentInParent<WoundTag>(true) != null) continue;
                        a.Paint[r] = r.sharedMaterials;
                        var mats = r.sharedMaterials;
                        string n = r.gameObject.name;
                        var m = Palette.ModelMat(part != a.Hand ? b.Arm : n.StartsWith("Eye") ? b.Nail : n.StartsWith("Fur") ? b.Arm : b.Hand);
                        for (int i = 0; i < mats.Length; i++) mats[i] = m;
                        r.sharedMaterials = mats;
                    }
            }
        }

        /// <summary>For the playtest: whose hands you've got ("" = a monkey's).</summary>
        public string PawsOf => _right.Plain != null && _body != null ? _body.Paw : "";
        /// <summary>A monster's own hands and arms, made for it, instead of a monkey's in its colour.</summary>
        static void Paws(Arm a, MonsterBody b)
        {
            if (a.Plain != null)
            {
                foreach (var go in a.Paw) if (go != null) DestroyImmediate(go);
                a.Paw.Clear();
                a.Fingers = a.Plain;
                a.Plain = null;
                foreach (var part in new[] { a.Upper, a.Lower }) foreach (Transform t in part) if (t.name == "ArmSeg") t.gameObject.SetActive(true);
            }
            if (b == null || b.Paw == null) return;
            var paint = new Dictionary<string, Material> { { "Fur", Palette.ModelMat(b.Arm) }, { "Limb", Palette.ModelMat(b.Hand) }, { "Eye", Palette.ModelMat(b.Nail) } };
            var hand = Make.Model("Paw" + b.Paw, a.Hand, paint);
            var rig = HandRig.Build(hand);
            if (rig == null) return;
            a.Paw.Add(Side(hand, a.Left).gameObject);
            a.Plain = a.Fingers;
            a.Fingers = rig;
            foreach (var part in new[] { a.Upper, a.Lower })
            {
                foreach (Transform t in part) if (t.name == "ArmSeg") t.gameObject.SetActive(false);
                var seg = Make.Model("Arm" + b.Paw, part);
                if (seg == null) continue;
                Along(seg);
                a.Paw.Add(seg);
            }
            foreach (var go in a.Paw) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = Layers.HudOnly;
        }

        public static readonly string[] Disguises = { "Crate", "Barrel", "Cone", "Boulder" };

        /// <summary>The Mimic's real face opens when it's about to bite.</summary>
        bool _mawOpen;
        public void ShowMaw(bool on)
        {
            if (on && _maw == null)
            {
                _maw = Make.Model("MimicMaw", Body);
                Relayer(_maw);
                Sfx.Play(Sfx.Growl, Body.position);
            }
            if (_mawOpen == on) return;
            _mawOpen = on;
            Refresh();
        }

        // ---------------------------------------------------------------- pose

        /// <summary>Put the head and hands here (world space). Rotations of the hands: fingers +Z, back of the hand +Y.</summary>
        public void Pose(Vector3 head, Quaternion headRot, Vector3 left, Quaternion leftRot, Vector3 right, Quaternion rightRot, Curl leftFingers, Curl rightFingers)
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
            if (_effects != null && _effects.Upside) Body.SetPositionAndRotation(head + Vector3.down * 0.42f * transform.localScale.x, Body.rotation * Quaternion.Euler(0, 0, 180f));
            if (_effects != null && _effects.Missile)
            {
                // A missile: nose first, belly behind, arms flat along the sides.
                Body.rotation = Quaternion.LookRotation(headRot * Vector3.down, headRot * Vector3.forward);
                if (!_own)
                {
                    left = Body.TransformPoint(new Vector3(-0.21f, -0.62f, 0.02f));
                    right = Body.TransformPoint(new Vector3(0.21f, -0.62f, 0.02f));
                    leftRot = rightRot = Quaternion.LookRotation(-Body.up, Body.forward);
                    leftFingers = rightFingers = Curl.Open;
                }
            }
            Limb(_left, ShoulderLeft, left, leftRot, leftFingers);
            Limb(_right, ShoulderRight, right, rightRot, rightFingers);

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
            Limb(_left, ShoulderLeft, left, Quaternion.LookRotation(Vector3.down, body * Vector3.left), new Curl(0.35f, 0.3f, 0.2f));
            Limb(_right, ShoulderRight, right, Quaternion.LookRotation(Vector3.down, body * Vector3.right), new Curl(0.35f, 0.3f, 0.2f));
        }

        /// <summary>Costumes stand on the floor under your head.</summary>
        void Stand(Transform t, Vector3 head, Quaternion yaw, bool ground)
        {
            RaycastHit hit;
            Vector3 feet = head + Vector3.down * 0.95f;
            if (Physics.Raycast(head, Vector3.down, out hit, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) feet = hit.point;
            t.SetPositionAndRotation(feet, yaw);
        }

        void Limb(Arm a, Vector3 shoulderLocal, Vector3 palm, Quaternion rot, Curl fingers)
        {
            bool there = Has(a.Left ? BodyPart.LeftArm : BodyPart.RightArm);
            if (!there && !_own) return;
            a.Hand.SetPositionAndRotation(palm, rot);
            if (!there) return;
            if (a.Fingers != null) a.Fingers.Set(fingers);
            // A monster's arms start where its own shoulders are, and are as thick as they should be.
            float size = _body != null ? Mathf.Max(1f, _body.Size) : 1f, thick = _body != null ? _body.Thick : 1f;
            float k = Mathf.Max(0.001f, Mathf.Abs(Body.lossyScale.x) / (1f + _wideNow)); // a small one, in a menu, has short arms
            Vector3 s = Body.TransformPoint(shoulderLocal * size);
            Vector3 w = palm - rot * Vector3.forward * WristBack * Mathf.Abs(a.Hand.lossyScale.y);
            Vector3 d = w - s;
            float dist = Mathf.Max(0.02f * k, d.magnitude);
            // Long monkey arms: they bend at the elbow when the hand is close and stretch when it's far.
            // Only part of the spare length goes into the bend, or the elbows would stick out like chicken wings.
            float half = Mathf.Max(Mathf.Lerp(dist, ArmLength * size * k, 0.55f), dist * 1.015f) * 0.5f;
            float bend = Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
            Vector3 dir = d / dist;
            Vector3 pole = Body.TransformDirection(new Vector3(a.Left ? -0.45f : 0.45f, -0.8f, -0.4f));
            pole = Vector3.ProjectOnPlane(pole, dir);
            pole = pole.sqrMagnitude > 1e-5f ? pole.normalized : Vector3.down;
            Vector3 elbow = (s + w) * 0.5f + pole * bend;
            Vector3 pull = Give(a), wrist = w + pull, joint = elbow + pull * 0.5f;
            if (pull.sqrMagnitude > 1e-6f)
            {
                // What it gains in length it loses in width.
                thick *= Mathf.Lerp(1f, Mathf.Sqrt(dist / Mathf.Max(dist, (wrist - s).magnitude)), 0.9f);
                a.Hand.position = palm + pull;
            }
            Bone(a.Upper, s, joint, 0.105f * thick, k);
            Bone(a.Lower, joint, wrist, 0.088f * thick, k);
            if (a.ArmSpot != null) { a.ArmSpot.transform.SetPositionAndRotation((s + w) * 0.25f + elbow * 0.5f, Quaternion.LookRotation(dir)); a.ArmCap.height = dist * 0.9f / k; a.HandSpot.transform.position = palm; }
        }

        /// <summary>How far this arm is pulled out right now. Let go of and it jumps back, with a wobble.</summary>
        static Vector3 Give(Arm a)
        {
            if (Time.time - a.PullAt < 0.12f) { a.Spring = Vector3.zero; return a.Pull; }
            if (a.Pull.sqrMagnitude < 1e-6f && a.Spring.sqrMagnitude < 1e-4f) return a.Pull = Vector3.zero;
            float dt = Mathf.Min(0.02f, Time.deltaTime);
            a.Spring = (a.Spring - a.Pull * 700f * dt) * Mathf.Exp(-9f * dt);
            return a.Pull += a.Spring * dt;
        }

        BodyPart _strained;
        BodyPart? _finger;
        float _fingerAt;
        float _strain, _strainAt = -9f, _wideNow;
        Vector3 _strainWay, _noseAt, _noseSize;
        Quaternion _noseTurn;
        bool _noseKnown;

        /// <summary>Somebody's pulling on a part of this one, but it's still on: it stretches. Call it every frame; 1 = about to come off.</summary>
        public void Strain(BodyPart p, Vector3 way, float much)
        {
            if (!Has(p) || HideMonkey) return;
            if (FingerPart.Is(p))
            {
                // A finger gets longer, and the whole hand comes along a bit.
                var h = FingerPart.LeftOf(p) ? _left : _right;
                h.Pull = Vector3.ClampMagnitude(way * 0.5f, 0.2f);
                h.PullAt = _fingerAt = Time.time;
                _finger = p;
                h.Fingers.Pulled(FingerPart.Index(p), Mathf.Clamp01(much));
                return;
            }
            if (p == BodyPart.LeftArm || p == BodyPart.LeftHand || p == BodyPart.RightArm || p == BodyPart.RightHand)
            {
                var a = p == BodyPart.LeftArm || p == BodyPart.LeftHand ? _left : _right;
                a.Pull = Vector3.ClampMagnitude(way, 0.6f);
                a.PullAt = Time.time;
                return;
            }
            _strained = p;
            _strain = Mathf.Clamp01(much);
            _strainWay = way;
            _strainAt = Time.time;
        }

        /// <summary>Where a spot on the body would be if nobody was pulling on it.</summary>
        public Vector3 Slack(Vector3 at) => _stretched ? Body.position + Body.rotation * Body.InverseTransformPoint(at) : at;

        /// <summary>It came off: nothing's stretched any more.</summary>
        void Calm()
        {
            _strain = 0f;
            LetFinger();
            if (_left != null) { _left.Pull = _left.Spring = Vector3.zero; _left.PullAt = -9f; }
            if (_right != null) { _right.Pull = _right.Spring = Vector3.zero; _right.PullAt = -9f; }
            Stretch();
        }

        void LetFinger()
        {
            if (!_finger.HasValue) return;
            (FingerPart.LeftOf(_finger.Value) ? _left : _right).Fingers.Pulled(FingerPart.Index(_finger.Value), 0f);
            _finger = null;
        }

        bool _stretched;
        /// <summary>The body gets longer when you pull on its head or its bottom, wider when it's about to split, and a nose is made of rubber.</summary>
        void Stretch()
        {
            if (Time.time - _strainAt > 0.12f) _strain = Mathf.MoveTowards(_strain, 0f, Time.deltaTime * 9f);
            if (_strain <= 0f && !_stretched) return;
            _stretched = _strain > 0f;
            bool nose = _strained == BodyPart.Nose, side = _strained == BodyPart.Side;
            float s = _strain * _strain * (3f - 2f * _strain);
            _wideNow = nose ? 0f : side ? 0.22f * s : -0.09f * s;
            Body.localScale = nose ? Vector3.one : new Vector3(1f + _wideNow, side ? 1f - 0.05f * s : 1f + 0.24f * s, 1f - 0.06f * s);
            if (Nose == null) return;
            if (!_noseKnown) { _noseKnown = true; _noseAt = Nose.localPosition; _noseTurn = Nose.localRotation; _noseSize = Nose.localScale; }
            Nose.localPosition = _noseAt;
            Nose.localRotation = _noseTurn;
            Nose.localScale = _noseSize;
            if (!nose || s <= 0f) return;
            // It stays stuck to the face, and the rest goes where your fingers go.
            Vector3 root = Body.TransformPoint(new Vector3(0, -0.005f, 0.108f)), tip = Body.TransformPoint(new Vector3(0, -0.075f, 0.19f)) - root;
            var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(tip, tip + _strainWay), s);
            float big = 1f + 0.95f * s;
            Nose.SetPositionAndRotation(root + turn * ((Nose.position - root) * big), turn * Nose.rotation);
            Nose.localScale = _noseSize * big;
        }

        static void Bone(Transform t, Vector3 from, Vector3 to, float thick, float scale)
        {
            Vector3 d = to - from;
            float len = Mathf.Max(0.01f * scale, d.magnitude);
            t.position = from;
            t.rotation = Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.98f ? Vector3.forward : Vector3.up);
            // The points are in the world, the size is the avatar's own.
            t.localScale = new Vector3(thick, thick, len / scale + 0.015f);
        }

        void Update()
        {
            if (_flash > 0f) { _flash -= Time.deltaTime; ApplyFur(); }
            Stretch();
            if (_finger.HasValue && Time.time - _fingerAt > 0.12f) LetFinger();
            if (Time.frameCount % 16 == (GetInstanceID() & 15) && Game.Instance != null && Game.Instance.Player != null)
            {
                float reach = Pace.Level > 1 ? 9f : 15f;
                bool far = (Game.Instance.Player.HeadPosition - Body.position).sqrMagnitude > reach * reach;
                if (_left.Fingers != null) _left.Fingers.Far(far);
                if (_right.Fingers != null) _right.Fingers.Far(far);
            }
            bool grew = false;
            for (int i = 0; i < _gone.Length && !Down; i++)
            {
                if (_gone[i] <= 0f) continue;
                _gone[i] -= Time.deltaTime;
                if (_gone[i] > 0f) continue;
                _gone[i] = 0f;
                grew = true;
                // A new arm comes with a new hand, a new head with a new nose.
                for (int k = 0; k < 6; k++)
                {
                    bool l = k < 3;
                    if (i == (int)(l ? BodyPart.LeftArm : BodyPart.RightArm) || i == (int)(l ? BodyPart.LeftHand : BodyPart.RightHand) || !l && i == (int)BodyPart.Side) _gone[(int)FingerPart.Of(l, k % 3)] = 0f;
                }
                if (i == (int)BodyPart.LeftArm) _gone[(int)BodyPart.LeftHand] = 0f;
                if (i == (int)BodyPart.RightArm) _gone[(int)BodyPart.RightHand] = 0f;
                if (i == (int)BodyPart.Head) _gone[(int)BodyPart.Nose] = 0f;
                if (i == (int)BodyPart.Side) _gone[(int)BodyPart.RightArm] = _gone[(int)BodyPart.RightHand] = 0f;
            }
            if (!grew) return;
            foreach (var w in GetComponentsInChildren<WoundTag>(true)) if (_gone[(int)w.Part] <= 0f) Destroy(w.gameObject);
            Refresh();
        }

        void OnDestroy() { if (Fur != null) Destroy(Fur); }
    }

    /// <summary>Three fingers a hand (first, second, thumb): numbers between the big parts of a monkey and the limbs of a monster.</summary>
    public static class FingerPart
    {
        const int First = 8;
        public const int End = First + 6;
        public static BodyPart Of(bool left, int finger) => (BodyPart)(First + (left ? 0 : 3) + finger);
        public static bool Is(BodyPart p) => (int)p >= First && (int)p < End;
        public static bool LeftOf(BodyPart p) => (int)p < First + 3;
        public static int Index(BodyPart p) => ((int)p - First) % 3;
    }

    /// <summary>A monster's limbs travel the same way as the parts of a monkey, with higher numbers.</summary>
    public static class LimbPart
    {
        const int First = 16;
        public static BodyPart Of(Core.Limb l) => (BodyPart)(First + (int)l);
        public static bool Is(BodyPart p) => (int)p >= First;
        public static Core.Limb LimbOf(BodyPart p) => (Core.Limb)((int)p - First);
        /// <summary>What it is on a Mimic, which looks like a monkey.</summary>
        public static BodyPart Monkey(Core.Limb l) => l == Core.Limb.Head ? BodyPart.Head : l == Core.Limb.ArmL ? BodyPart.LeftArm : l == Core.Limb.ArmR ? BodyPart.RightArm : BodyPart.Half;
    }

    /// <summary>Marks a collider that bullets and punches can hit. Limb: which one of a monster's, or -1.</summary>
    public class Hitbox : MonoBehaviour { public int TargetId = -1, Limb = -1; }

    /// <summary>A nose, limb, head or half a monkey: grab it and tear it off.</summary>
    public class RipSpot : MonoBehaviour { public int TargetId = -1; public BodyPart Part; }

    /// <summary>Marks blood/stump pieces so they can be cleaned up when the part grows back.</summary>
    public class WoundTag : MonoBehaviour { public BodyPart Part; }
}
