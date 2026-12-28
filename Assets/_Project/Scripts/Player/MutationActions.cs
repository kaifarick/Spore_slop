using System;
using SporeSlop.Genetics;
using SporeSlop.Interaction;
using UnityEngine;

namespace SporeSlop.Player
{
    // The local workbench and the playing host use the same prop and jump rules.
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerMovement))]
    public sealed class MutationActions : MonoBehaviour
    {
        [Header("Sneeze")]
        [SerializeField, Min(.1f)] float reach = 3.8f;
        [SerializeField, Range(5f, 85f)] float halfAngle = 36f;
        [SerializeField, Min(.1f)] float push = 6.4f, maxSpeed = 9f, sneezeDelay = .85f;

        [Header("Spring tail")]
        [SerializeField, Min(.1f)] float forwardOffset = .98f, radius = .82f;
        [SerializeField, Min(.1f)] float holdSeconds = 2f, recovery = .8f, launchHeight = 1.65f;
        [SerializeField, Range(1f, 1.5f)] float jumpHeightFactor = 1.17f;

        readonly Collider[] _hits = new Collider[32];
        readonly Rigidbody[] _pushed = new Rigidbody[32];
        PlayerMovement _movement;
        CharacterController _controller;
        PlyukhAppearance _look;
        MutationAction _known;
        float _sneezeReady, _springReady, _until;
        bool _armed;
        internal event Action<bool> TailChanged;
        internal event Action<MutationAction> Fired;
        internal bool Armed => _armed;
        internal Vector3 Forward => _movement.Facing * Vector3.forward;
        internal Vector3 Feet => transform.position + Vector3.up * (_controller.center.y - _controller.height * .5f);
        internal Vector3 Pad => Feet + Forward * forwardOffset;

        void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _controller = GetComponent<CharacterController>();
            _look = GetComponentInChildren<PlyukhAppearance>(true);
        }

        internal void SetActions(MutationAction actions)
        {
            _known = actions;
            if ((_known & MutationAction.SpringTail) == 0) Close();
        }

        internal void ResetActions()
        {
            SetActions(MutationAction.None);
            _sneezeReady = _springReady = 0f;
        }

        void OnDisable() => Close();

        internal bool TryUse(MutationAction action)
        {
            if (!isActiveAndEnabled || (_known & action) == 0 || !_movement.CanAct) return false;
            switch (action)
            {
                case MutationAction.Sneeze when Time.time >= _sneezeReady:
                    _sneezeReady = Time.time + sneezeDelay;
                    Blow();
                    Fire(action);
                    return true;
                case MutationAction.SpringTail when !_armed && Time.time >= _springReady && _movement.CanAssist:
                    _armed = true;
                    _until = Time.time + holdSeconds;
                    TailChanged?.Invoke(true);
                    ShowTail(true);
                    return true;
                default:
                    return false;
            }
        }

        internal void ShowTail(bool open) => _look?.Display?.SetTail(open, this, radius);
        internal void ShowPulse(MutationAction action) => _look?.Display?.Pulse(action, this, reach);

        void Fire(MutationAction action)
        {
            ShowPulse(action);
            Fired?.Invoke(action);
        }

        internal void Close()
        {
            if (!_armed) return;
            _armed = false;
            _springReady = Time.time + recovery;
            TailChanged?.Invoke(false);
            ShowTail(false);
        }

        bool Ready => _armed && Time.time < _until && _movement.CanAssist;

        void LateUpdate()
        {
            if (_armed && !Ready) Close();
        }

        static bool Free(Collider collider, out Rigidbody body)
        {
            body = collider.attachedRigidbody;
            return body && !body.isKinematic && body.TryGetComponent<Grabbable>(out var prop) &&
                prop.isActiveAndEnabled && !prop.IsHeld && prop.WaistCarry == null;
        }

        static bool Clear(Vector3 origin, Vector3 target, Rigidbody body) =>
            !Physics.Linecast(origin, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            (body != null && hit.rigidbody == body);

        internal Vector3 GustOrigin => transform.position + Vector3.up * .32f;

        internal bool InGust(Vector3 point, Rigidbody target = null) => InGust(GustOrigin, Forward, point, target);

        internal bool InGust(Vector3 origin, Vector3 forward, Vector3 point, Rigidbody target = null)
        {
            Vector3 delta = point - origin;
            float distance = Vector3.Dot(delta, forward);
            Vector3 side = delta - distance * forward;
            side.y = 0f;
            return distance > 0f && delta.sqrMagnitude <= reach * reach && Mathf.Abs(delta.y) <= 1.65f &&
                side.magnitude <= .32f + Mathf.Tan(halfAngle * Mathf.Deg2Rad) * distance &&
                Clear(origin, point, target);
        }

        void Blow()
        {
            Vector3 origin = GustOrigin;
            Vector3 forward = Forward;
            int count = Physics.OverlapSphereNonAlloc(origin, reach, _hits, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            int pushed = 0;
            for (int i = 0; i < count; ++i)
            {
                if (_hits[i].isTrigger)
                {
                    if (_hits[i].TryGetComponent(out SporeSlop.NetworkPlay.HazelBranch branch))
                        branch.Gust(this);
                    continue;
                }
                if (!Free(_hits[i], out var body) || Array.IndexOf(_pushed, body, 0, pushed) >= 0) continue;
                if (!InGust(body.worldCenterOfMass, body)) continue;
                Vector3 velocity = body.linearVelocity;
                Vector3 horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
                body.linearVelocity = Vector3.ClampMagnitude(horizontal + forward * push, maxSpeed)
                    + Vector3.up * velocity.y;
                _pushed[pushed++] = body;
            }
            Array.Clear(_pushed, 0, pushed);
        }

        void FixedUpdate()
        {
            if (!Ready) return;
            Vector3 pad = Pad;
            int count = Physics.OverlapBoxNonAlloc(pad + Vector3.up * .23f,
                new Vector3(radius, .23f, radius), _hits, Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                if (!Free(_hits[i], out var body)) continue;
                Vector3 center = body.worldCenterOfMass;
                Vector3 velocity = body.linearVelocity;
                if (velocity.y > .15f || center.y < pad.y - .1f ||
                    Vector3.ProjectOnPlane(center - pad, Vector3.up).sqrMagnitude > radius * radius ||
                    !Clear(transform.position, center, body)) continue;
                velocity.y = Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * launchHeight);
                body.linearVelocity = velocity;
                Bounce();
                return;
            }
        }

        void Bounce()
        {
            Close();
            Fire(MutationAction.SpringTail);
        }

        // Called only on an accepted jump edge. No continuous force or automatic launch.
        internal float JumpMultiplier()
        {
            if (!isActiveAndEnabled) return 1f;
            int count = Physics.OverlapSphereNonAlloc(transform.position, 2.5f, _hits,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                if (_hits[i] is not CharacterController actor || !actor.TryGetComponent<MutationActions>(out var other) ||
                    other == this || !other.Ready) continue;
                Vector3 delta = Feet - other.Pad;
                if (Mathf.Abs(delta.y) > .42f || delta.sqrMagnitude > other.radius * other.radius ||
                    (Physics.Linecast(other.transform.position, transform.position, out var hit,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider != _controller)) continue;
                other.Bounce();
                return Mathf.Sqrt(other.jumpHeightFactor);
            }
            return 1f;
        }
    }
}
