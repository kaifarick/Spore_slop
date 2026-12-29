using System.Collections.Generic;
using SporeSlop.Interaction;
using SporeSlop.NetworkPlay;
using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>
    /// Grab / hold / release / throw for <see cref="Grabbable"/> on <see cref="PlayerInteraction.CurrentTarget"/>.
    /// Props are parented to HoldPoint (ADR-006); ragdolls are supported at the waist and upper back.
    /// Interact = grab, prepare to catch or drop. Attack throws along character facing.
    /// </summary>
    [RequireComponent(typeof(PlayerInteraction))]
    public class PlayerGrab : MonoBehaviour
    {
        [SerializeField] Transform holdPoint;
        [Tooltip("Keep shared props at the scene root while they follow HoldPoint so they survive player despawn.")]
        [SerializeField] bool keepPropsAtSceneRoot;
        [Tooltip("Usually Visual — throw goes along this forward (flat). Falls back to HoldPoint.")]
        [SerializeField] Transform facingSource;
        [Tooltip("Throw speed applied as VelocityChange (mass-independent).")]
        [SerializeField] float throwSpeed = 12f;
        [Tooltip("Extra up blend on throw direction (0 = pure character forward).")]
        [SerializeField] float throwUpwardBias = 0.2f;
        [Tooltip("Seconds to receive an incoming prop after Interact finds nothing in reach.")]
        [SerializeField, Min(0f)] float catchWindow = 0.65f;
        [SerializeField] CarryPose carryPose = new();
        [SerializeField] bool logEvents;

        PlayerInteraction _interaction;
        ShoulderRide _ride;
        LedgeRescue _rescue;
        Grabbable _held;
        float _catchUntil;
        bool _passInSight;
        CharacterController _controller;
        readonly List<Collider> _ignoredDuringHold = new List<Collider>();

        public Grabbable Held => _held;
        public SharedLog Log { get; internal set; }
        internal Transform HoldPoint => holdPoint;
        internal CarryPose Pose => carryPose;
        internal float ThrowFactor { get; set; } = 1f;
        public float ThrowSpeed => throwSpeed * ThrowFactor;
        internal float PassTravel => throwSpeed * catchWindow;
        public bool ReadyToCatch => Time.time < _catchUntil;
        internal bool ShowCatchPose => ReadyToCatch && _passInSight;

        void Awake()
        {
            _interaction = GetComponent<PlayerInteraction>();
            _ride = GetComponent<ShoulderRide>();
            _rescue = GetComponent<LedgeRescue>();
            _controller = GetComponent<CharacterController>();

            if (facingSource == null)
            {
                Transform visual = transform.Find("Visual");
                if (visual != null)
                    facingSource = visual;
            }
        }

        void OnDisable()
        {
            if (_ride) _ride.Interrupt();
            _rescue?.Interrupt();
            ForceRelease();
        }

        public void ForceRelease()
        {
            _catchUntil = 0f;
            if (Log) Log.Release(this);
            if (_held != null)
                Drop();
        }

        public void Interact()
        {
            if (!isActiveAndEnabled || (_ride && _ride.Paired) || (_rescue != null && _rescue.Busy))
                return;

            if (Log || _held != null)
            {
                if (_held && _held.TryGetComponent<SaltNut>(out var nut) && nut.TryFeed(this, _interaction)) return;
                ForceRelease();
                return;
            }

            if (TryHelp())
                return;
            Transform detected = _interaction.DetectInteractable();
            if (detected == null)
            {
                // Buffer an early catch or rescue even when there is no visible pass to signal.
                _passInSight = _interaction.HasPassInFront(PassTravel);
                _catchUntil = Time.time + catchWindow;
                return;
            }

            if (detected.TryGetComponent<SharedLog>(out var log))
            {
                log.TryGrip(this);
                if (Log) _catchUntil = 0f;
                return;
            }

            if (detected.TryGetComponent(out HazelBranch branch))
            {
                if (branch.Shake(this)) _catchUntil = 0f;
                return;
            }

            if (detected.TryGetComponent<Evolugen>(out var source))
            {
                _catchUntil = 0f;
                source.Consume(this);
                return;
            }

            Grabbable target = detected.GetComponent<Grabbable>();
            if (target != null && target.isActiveAndEnabled && !target.IsHeld)
                Grab(target);
        }

        bool TryHelp()
        {
            var target = _interaction.FindRescueTarget(_rescue);
            if (target == null)
                return false;
            _catchUntil = 0f;
            _rescue.Help(target);
            return true;
        }

        void FixedUpdate()
        {
            if (ReadyToCatch && !TryHelp())
            {
                Transform incoming = _interaction.DetectInteractable(incomingOnly: true);
                if (incoming != null)
                    Grab(incoming.GetComponent<Grabbable>());
            }

            if (_held != null && _held.WaistCarry != null && !_held.WaistCarry.TryFollow())
                ForceRelease();
        }

        void Grab(Grabbable target)
        {
            _catchUntil = 0f;
            if (holdPoint == null)
            {
                Debug.LogWarning($"{nameof(PlayerGrab)} on {name}: holdPoint is not assigned.", this);
                return;
            }

            if (target.TryGetComponent<AnimalCarry>(out var animal)) animal.PrepareGrip(holdPoint.rotation);
            _held = target;
            target.SetHolder(this);
            if (target.WaistCarry != null)
            {
                IgnoreHolderCollisions(target);
                target.WaistCarry.Grab(holdPoint, facingSource != null ? facingSource : transform, transform);
                return;
            }

            if (_held.Body != null && !_held.Body.isKinematic)
            {
                _held.Body.linearVelocity = Vector3.zero;
                _held.Body.angularVelocity = Vector3.zero;
                _held.SetKinematic(true);
            }

            foreach (Collider col in _held.Colliders)
                col.enabled = false;

            Transform heldTransform = _held.transform;
            if (!keepPropsAtSceneRoot)
                heldTransform.SetParent(holdPoint, worldPositionStays: false);
            heldTransform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);

            if (logEvents)
                Debug.Log($"[PlayerGrab] Grabbed: {_held.name}", _held);
        }

        void LateUpdate()
        {
            if (keepPropsAtSceneRoot && _held != null && _held.WaistCarry == null)
                _held.transform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);
        }

        void IgnoreHolderCollisions(Grabbable target)
        {
            if (_controller == null)
                return;

            foreach (Collider bone in target.Colliders)
            {
                if (bone == null || !bone.enabled || Physics.GetIgnoreCollision(_controller, bone))
                    continue;

                Physics.IgnoreCollision(_controller, bone);
                _ignoredDuringHold.Add(bone);
            }
        }

        void Drop()
        {
            DetachHeld(applyThrowVelocity: false);
        }

        public void Throw()
        {
            _catchUntil = 0f;
            DetachHeld(applyThrowVelocity: true);
        }

        void DetachHeld(bool applyThrowVelocity)
        {
            if (_held == null)
                return;

            Grabbable released = _held;
            released.SetHolder(null, applyThrowVelocity);
            _held = null;
            if (released.WaistCarry != null)
            {
                released.WaistCarry.Release();
                foreach (Collider bone in _ignoredDuringHold)
                {
                    if (bone != null && _controller != null)
                        Physics.IgnoreCollision(_controller, bone, false);
                }
                _ignoredDuringHold.Clear();
                return;
            }
            if (keepPropsAtSceneRoot)
                released.transform.SetPositionAndRotation(holdPoint.position, holdPoint.rotation);
            else
                released.transform.SetParent(null, worldPositionStays: true);

            foreach (Collider col in released.Colliders)
                col.enabled = true;

            if (released.Body != null)
            {
                released.SetKinematic(false);
                released.Body.linearVelocity = Vector3.zero;
                released.Body.angularVelocity = Vector3.zero;

                if (applyThrowVelocity)
                {
                    Vector3 direction = GetThrowDirection();
                    released.MarkThrown(this, _controller);
                    released.Body.AddForce(direction * ThrowSpeed, ForceMode.VelocityChange);
                }
            }

            if (logEvents)
            {
                string action = applyThrowVelocity ? "Thrown" : "Released";
                Debug.Log($"[PlayerGrab] {action}: {released.name}", released);
            }
        }

        Vector3 GetThrowDirection()
        {
            Transform source = facingSource != null ? facingSource : holdPoint;
            Vector3 forward = source != null ? source.forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = source != null ? source.forward : Vector3.forward;

            Vector3 direction = forward.normalized + Vector3.up * throwUpwardBias;
            if (direction.sqrMagnitude < 0.0001f)
                return Vector3.up;

            return direction.normalized;
        }
    }
}
