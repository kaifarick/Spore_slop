using System.Collections.Generic;
using SporeSlop.Interaction;
using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>
    /// Grab / hold / release / throw for <see cref="Grabbable"/> on <see cref="PlayerInteraction.CurrentTarget"/>.
    /// Props are parented to HoldPoint (ADR-006); ragdolls are supported at the waist and upper back.
    /// Interact = grab or drop; Attack while holding = throw along character facing.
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
        [SerializeField] bool logEvents;

        PlayerInteraction _interaction;
        Grabbable _held;
        CharacterController _controller;
        readonly List<Collider> _ignoredDuringHold = new List<Collider>();

        public Grabbable Held => _held;

        void Awake()
        {
            _interaction = GetComponent<PlayerInteraction>();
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
            ForceRelease();
        }

        public void ForceRelease()
        {
            if (_held != null)
                Drop();
        }

        public void Interact()
        {
            if (_held != null)
            {
                Drop();
                return;
            }

            Transform detected = _interaction.DetectInteractable();
            if (detected == null)
                return;

            Grabbable target = detected.GetComponent<Grabbable>();
            if (target != null && target.isActiveAndEnabled && !target.IsHeld)
                Grab(target);
        }

        void FixedUpdate()
        {
            if (_held != null && _held.WaistCarry != null && !_held.WaistCarry.TryFollow())
                ForceRelease();
        }

        void Grab(Grabbable target)
        {
            if (holdPoint == null)
            {
                Debug.LogWarning($"{nameof(PlayerGrab)} on {name}: holdPoint is not assigned.", this);
                return;
            }

            _held = target;
            target.Holder = this;
            if (target.WaistCarry != null)
            {
                IgnoreHolderCollisions(target);
                target.WaistCarry.Grab(holdPoint, facingSource != null ? facingSource : transform, transform);
                return;
            }

            if (_held.Body != null)
            {
                _held.Body.linearVelocity = Vector3.zero;
                _held.Body.angularVelocity = Vector3.zero;
                _held.Body.isKinematic = true;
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
            DetachHeld(applyThrowVelocity: true);
        }

        void DetachHeld(bool applyThrowVelocity)
        {
            if (_held == null)
                return;

            Grabbable released = _held;
            released.Holder = null;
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
                released.Body.isKinematic = false;
                released.Body.linearVelocity = Vector3.zero;
                released.Body.angularVelocity = Vector3.zero;

                if (applyThrowVelocity)
                {
                    Vector3 direction = GetThrowDirection();
                    released.Body.AddForce(direction * throwSpeed, ForceMode.VelocityChange);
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
