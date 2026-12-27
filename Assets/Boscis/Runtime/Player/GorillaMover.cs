// Arm-based movement in the style of Gorilla Tag.
// Approach follows GorillaLocomotion by Another Axiom (MIT licence, see THIRD_PARTY_NOTICES.md):
// hands can't pass through the world, so pushing a stuck hand moves the body the other way,
// and letting go launches you with your recent average velocity.
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    public class GorillaMover : MonoBehaviour
    {
        [Header("Feel")]
        public float maxArmLength = 1.5f;
        public float unstickDistance = 1f;
        public float boostAbove = 0.4f;      // m/s; slower throws aren't boosted
        public float jumpMultiplier = 1.25f;
        public float maxJumpSpeed = 6.5f;
        public float handRadius = 0.05f;
        public float precision = 0.995f;
        public float slide = 0.03f;          // how much a two-hand push slides along walls
        public int velocityHistorySize = 6;
        public float belly = 0.6f;           // your belly rests on the floor this far under your eyes
        const float BellyRadius = 0.14f;

        public Rigidbody Body { get; private set; }
        public SphereCollider Head { get; private set; }
        public Transform LeftTracked { get; private set; }
        public Transform RightTracked { get; private set; }
        public bool Frozen { get; set; }
        /// <summary>That arm is off: there's nothing to push with on that side.</summary>
        public bool LeftGone { get { return _leftGone || Time.frameCount - _freeLeft < 2; } set { _leftGone = value; } }
        public bool RightGone { get { return _rightGone || Time.frameCount - _freeRight < 2; } set { _rightGone = value; } }
        bool _leftGone, _rightGone;
        int _freeLeft = -9, _freeRight = -9;
        /// <summary>This hand holds a joystick or a hammer right now: it goes where it wants and doesn't push you around. Say so every frame.</summary>
        public void LetBe(bool left) { if (left) _freeLeft = Time.frameCount; else _freeRight = Time.frameCount; }
        /// <summary>On skis: PlayerRig.Ski does everything.</summary>
        public bool Sliding { get; set; }

        /// <summary>Where the hands really are (stopped at surfaces). Visual hands go here.</summary>
        public Vector3 LeftHand => _lastLeft;
        public Vector3 RightHand => _lastRight;
        public bool LeftTouching => _wasLeft;
        public bool RightTouching => _wasRight;
        public Vector3 Velocity => _lastVelocity;
        /// <summary>Which way the surface under each hand faces.</summary>
        public Vector3 LeftNormal { get; private set; } = Vector3.up;
        public Vector3 RightNormal { get; private set; } = Vector3.up;
        Vector3 _normal;

        Vector3 _lastLeft, _lastRight, _lastHead, _lastPosition, _lastVelocity;
        bool _wasLeft, _wasRight, _initialised;
        VelocityHistory _history;
        int _mask = Layers.WorldMask;

        public void Init(Rigidbody body, SphereCollider head, Transform leftTracked, Transform rightTracked)
        {
            Body = body; Head = head; LeftTracked = leftTracked; RightTracked = rightTracked;
            _history = new VelocityHistory(velocityHistorySize);
            Snap();
        }

        /// <summary>
        /// Call after teleporting so hands don't drag you back. The hands reach out from your head: whatever is in between
        /// (the floor, when your arms hang down) stops them, so they never start inside or behind something.
        /// </summary>
        public void Snap()
        {
            if (Head == null) return;
            _lastHead = Head.transform.position;
            _lastPosition = transform.position;
            Vector3 n;
            _wasLeft = ReachOut(LeftTracked, LeftGone, out _lastLeft, out n);
            if (_wasLeft) LeftNormal = n;
            _wasRight = ReachOut(RightTracked, RightGone, out _lastRight, out n);
            if (_wasRight) RightNormal = n;
            _history?.Clear();
            _initialised = true;
        }

        bool ReachOut(Transform tracked, bool gone, out Vector3 hand, out Vector3 normal)
        {
            hand = CurrentHand(tracked);
            normal = Vector3.up;
            Vector3 head = Head.transform.position, end;
            if (gone || !Cast(head, handRadius, hand - head, out end, true)) return false;
            hand = end;
            normal = _normal;
            return true;
        }

        /// <summary>
        /// How far up you have to go before both hands are above the floor you're on (0: they already are).
        /// Your arms hang lower than your belly does, so right after a teleport they'd be in the ground.
        /// </summary>
        public float HandsBelow(float floor)
        {
            float low = float.MaxValue;
            if (!LeftGone) low = Mathf.Min(low, CurrentHand(LeftTracked).y);
            if (!RightGone) low = Mathf.Min(low, CurrentHand(RightTracked).y);
            return low == float.MaxValue ? 0f : Mathf.Clamp(floor + handRadius + 0.03f - low, 0f, maxArmLength);
        }

        /// <summary>The floor you'd land on.</summary>
        public bool Floor(out RaycastHit hit)
            => Physics.SphereCast(Head.transform.position, BellyRadius * 0.7f, Vector3.down, out hit, belly + maxArmLength, _mask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f;

        /// <summary>Up, as far as there's room over your head.</summary>
        public void Rise(float up)
        {
            if (up <= 0f) return;
            RaycastHit roof;
            float r = Head.radius * Head.transform.lossyScale.x;
            if (Physics.SphereCast(Head.transform.position, r * 0.95f, Vector3.up, out roof, up + 0.02f, _mask, QueryTriggerInteraction.Ignore)) up = Mathf.Max(0f, roof.distance - 0.02f);
            transform.position += Vector3.up * up;
            Physics.SyncTransforms();
        }

        /// <summary>You can't push yourself around while you're frozen, but your hands still don't go into the floor: you stay up on them.</summary>
        void HoldStill(float dt)
        {
            RaycastHit floor;
            if (Head.gameObject.activeInHierarchy && LeftTracked != null && !Hanging && Floor(out floor) && floor.distance < belly + 0.7f)
            {
                float up = HandsBelow(floor.point.y);
                if (up > 0.005f) { Rise(Mathf.Min(up, 2.5f * dt)); StopFalling(); }
            }
            Snap();
        }
        /// <summary>What ice is made of: hands slide on it, and so do you.</summary>
        public static PhysicsMaterial Ice => _ice != null ? _ice : _ice = new PhysicsMaterial("Ice") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
        static PhysicsMaterial _ice;
        bool _icy;
        /// <summary>You are on somebody's ice floor: everything under your hands slips.</summary>
        public static bool Slick;

        /// <summary>A hand on ice hardly pushes, and doesn't stop you either.</summary>
        void Slip(ref Vector3 move)
        {
            Vector3 v = Body.linearVelocity;
            if (Woozy.Now > 0f) move = Quaternion.Euler(0, Woozy.Sway * 17f, 0) * move * (1f - 0.22f * Woozy.Now); // you push, but not quite where you wanted
            if (!_icy) { Body.linearVelocity = Vector3.zero; return; }
            Body.linearVelocity = new Vector3(v.x + move.x * 1.6f, Mathf.Max(0f, v.y), v.z + move.z * 1.6f);
            move = new Vector3(move.x * 0.2f, move.y, move.z * 0.2f);
        }

        /// <summary>Something else decides where you are (a car, a wall you're stuck to): leave your height alone.</summary>
        public bool Hanging { get; set; }

        /// <summary>Where a hand would be if nothing was in the way.</summary>
        public Vector3 CurrentHand(Transform tracked)
        {
            Vector3 head = Head.transform.position;
            Vector3 d = tracked.position - head;
            return d.magnitude < maxArmLength ? tracked.position : head + d.normalized * maxArmLength;
        }

        void Update()
        {
            if (!_initialised || Head == null) return;
            if (Sliding) { Snap(); return; }
            if (Frozen) { HoldStill(Time.deltaTime); return; }

            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            StayAboveFloor(dt);
            bool leftHit = false, rightHit = false;
            Vector3 leftMove = Vector3.zero, rightMove = Vector3.zero, end;
            // Reaches a few millimetres down, so resting hands count as touching. A slow frame mustn't make that metres.
            float nudge = Mathf.Min(dt, 1f / 30f);
            Vector3 gravityNudge = Physics.gravity * 2f * nudge * nudge;

            // Hands that hit something this frame want to push the body.
            Vector3 left = CurrentHand(LeftTracked);
            if (!LeftGone && Cast(_lastLeft, handRadius, left - _lastLeft + gravityNudge, out end, true))
            {
                leftMove = (_wasLeft ? _lastLeft : end) - left;
                Slip(ref leftMove);
                if (_icy) _lastLeft = end;
                leftHit = true;
            }
            Vector3 right = CurrentHand(RightTracked);
            if (!RightGone && Cast(_lastRight, handRadius, right - _lastRight + gravityNudge, out end, true))
            {
                rightMove = (_wasRight ? _lastRight : end) - right;
                Slip(ref rightMove);
                if (_icy) _lastRight = end;
                rightHit = true;
            }

            bool both = (leftHit || _wasLeft) && (rightHit || _wasRight);
            Vector3 move = both ? (leftMove + rightMove) * 0.5f : leftMove + rightMove;

            // A hand resting on the floor never pulls your belly into it.
            RaycastHit floor;
            if (move.y < 0f && FloorUnder(Head.transform.position, out floor)) move.y = 0f;

            // Make sure the head can actually go there.
            Vector3 headNow = Head.transform.position;
            if (Cast(_lastHead, Head.radius * Head.transform.lossyScale.x, headNow + move - _lastHead, out end, false))
            {
                move = end - _lastHead;
                Vector3 check = headNow - _lastHead + move;
                if (Physics.Raycast(_lastHead, check, check.magnitude + Head.radius * precision * 0.999f, _mask))
                    move = _lastHead - headNow;
            }
            if (move != Vector3.zero) transform.position += move;
            _lastHead = Head.transform.position;

            // Settle the hands where they end up after the body moved.
            left = CurrentHand(LeftTracked);
            if (!LeftGone && Cast(_lastLeft, handRadius, left - _lastLeft, out end, !both)) { _lastLeft = end; leftHit = true; LeftNormal = _normal; }
            else _lastLeft = left;
            right = CurrentHand(RightTracked);
            if (!RightGone && Cast(_lastRight, handRadius, right - _lastRight, out end, !both)) { _lastRight = end; rightHit = true; RightNormal = _normal; }
            else _lastRight = right;

            // Velocity history and jump on release.
            _lastVelocity = (transform.position - _lastPosition) / dt;
            _history.Add(ToNum(_lastVelocity));
            _lastPosition = transform.position;
            if (leftHit || rightHit)
            {
                Vector3 avg = ToUnity(_history.Average);
                if (avg.magnitude > boostAbove && !(_icy && avg.y < 1.2f))
                    Body.linearVelocity = ToUnity(LocomotionMath.ReleaseVelocity(ToNum(avg), jumpMultiplier, maxJumpSpeed, boostAbove));
            }

            // Unstick a hand that's been pulled far away and has a clear line from the head.
            left = CurrentHand(LeftTracked);
            if (leftHit && (left - _lastLeft).magnitude > unstickDistance && !BlockedFromHead(left))
            { _lastLeft = left; leftHit = false; }
            right = CurrentHand(RightTracked);
            if (rightHit && (right - _lastRight).magnitude > unstickDistance && !BlockedFromHead(right))
            { _lastRight = right; rightHit = false; }

            if (leftHit && !_wasLeft) { XRInputs.Buzz(XRNode.LeftHand, 0.25f, 0.03f); Tap(_lastLeft, LeftNormal); }
            if (rightHit && !_wasRight) { XRInputs.Buzz(XRNode.RightHand, 0.25f, 0.03f); Tap(_lastRight, RightNormal); }
            _wasLeft = leftHit;
            _wasRight = rightHit;
        }

        /// <summary>What your hand lands on, you hear.</summary>
        void Tap(Vector3 at, Vector3 normal)
        {
            RaycastHit hit;
            if (!Physics.Raycast(at + normal * 0.05f, -normal, out hit, 0.3f, _mask, QueryTriggerInteraction.Ignore)) return;
            Sfx.Play(Sfx.Tap(Palette.Feel(hit.collider)), at, Mathf.Clamp(0.25f + _lastVelocity.magnitude * 0.06f, 0.25f, 0.7f));
            Sonar.Made(at, 0.7f + Mathf.Min(1.2f, _lastVelocity.magnitude * 0.12f));
        }

        bool FloorUnder(Vector3 head, out RaycastHit hit)
            => Physics.SphereCast(head, BellyRadius * 0.7f, Vector3.down, out hit, Mathf.Max(0.02f, belly - BellyRadius * 0.7f + 0.005f), _mask, QueryTriggerInteraction.Ignore);

        /// <summary>The physics engine can drop you through the floor in a slow frame. This looks at the way you came and puts you back on top.</summary>
        void StayAboveFloor(float dt)
        {
            Vector3 fell = transform.position - _lastPosition;
            RaycastHit hit;
            if (fell.y < -0.001f)
            {
                Vector3 from = _lastHead + Vector3.down * (belly - BellyRadius - 0.02f);
                if (Physics.SphereCast(from, BellyRadius, Vector3.down, out hit, 0.02f - fell.y, _mask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
                {
                    float allowed = Mathf.Max(0f, hit.distance - 0.02f);
                    if (allowed < -fell.y - 0.002f)
                    {
                        transform.position += Vector3.up * (-fell.y - allowed);
                        StopFalling();
                    }
                }
            }
            // Still too low (you ducked, or something pushed you down): come up smoothly.
            if (FloorUnder(Head.transform.position, out hit) && hit.normal.y > 0.6f)
            {
                float low = belly - BellyRadius * 0.7f - hit.distance;
                if (low > 0.03f) { transform.position += Vector3.up * Mathf.Min(low, 3f * dt); StopFalling(); }
            }
        }

        void StopFalling()
        {
            Vector3 v = Body.linearVelocity;
            if (v.y < 0f) Body.linearVelocity = new Vector3(v.x, 0f, v.z);
        }

        bool BlockedFromHead(Vector3 hand)
        {
            Vector3 h = Head.transform.position;
            Vector3 d = hand - h;
            return Physics.SphereCast(h, handRadius * precision, d, out _, d.magnitude - handRadius, _mask);
        }

        // ---------------------------------------------------------------- sphere casting

        bool Cast(Vector3 start, float radius, Vector3 movement, out Vector3 end, bool singleHand)
        {
            RaycastHit hit;
            if (SphereCastStop(start, radius * precision, movement, precision, out end, out hit))
            {
                Vector3 first = end;
                if (hit.normal.sqrMagnitude > 0.5f) _normal = hit.normal;
                _icy = Slick || _ice != null && hit.collider != null && hit.collider.sharedMaterial == _ice;
                float slip = singleHand ? 0.001f : slide;
                Vector3 along = Vector3.ProjectOnPlane(start + movement - first, hit.normal) * slip;
                if (SphereCastStop(end, radius, along, precision * precision, out end, out hit)) return true;
                if (SphereCastStop(along + first, radius, start + movement - (along + first), precision * precision * precision, out end, out hit)) return true;
                end = first;
                return true;
            }
            if (SphereCastStop(start, radius * 0.66f, movement.normalized * (movement.magnitude + radius * precision * 0.34f),
                               precision * 0.66f, out end, out hit))
            {
                end = start;
                return true;
            }
            end = Vector3.zero;
            return false;
        }

        bool SphereCastStop(Vector3 start, float radius, Vector3 movement, float prec, out Vector3 end, out RaycastHit hit)
        {
            if (movement.sqrMagnitude < 1e-12f)
            {
                // Not moving: are we already inside something?
                if (Physics.CheckSphere(start, radius * prec, _mask))
                {
                    Physics.Raycast(start, Vector3.down, out hit, radius * 2f, _mask);
                    if (hit.collider == null) hit.normal = Vector3.up;
                    end = start;
                    return true;
                }
                hit = default;
                end = Vector3.zero;
                return false;
            }
            if (Physics.SphereCast(start, radius * prec, movement, out hit, movement.magnitude + radius * (1 - prec), _mask))
            {
                end = hit.point + hit.normal * radius;
                Vector3 toEnd = end - start;
                RaycastHit inner;
                if (Physics.SphereCast(start, radius * prec * prec, toEnd, out inner,
                                       toEnd.magnitude + radius * (1 - prec * prec), _mask))
                {
                    end = start + toEnd.normalized * Mathf.Max(0f, hit.distance - radius * (1f - prec * prec));
                    hit = inner;
                }
                else if (Physics.Raycast(start, toEnd, out inner, toEnd.magnitude + radius * prec * prec * 0.999f, _mask))
                {
                    end = start;
                    hit = inner;
                }
                return true;
            }
            if (Physics.Raycast(start, movement, out hit, movement.magnitude + radius * prec * 0.999f, _mask))
            {
                end = start;
                return true;
            }
            end = Vector3.zero;
            return false;
        }

        static System.Numerics.Vector3 ToNum(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        static Vector3 ToUnity(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
