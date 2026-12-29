using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // Each crab owns its grip. Only the hands and free flight use the physics body.
    // On foot the separate carapace follows the timed path while this grip stays parked.
    [RequireComponent(typeof(NetworkGrabbable), typeof(NetworkTransform), typeof(SphereCollider))]
    public sealed class AnimalCarry : MonoBehaviour
    {
        [SerializeField] Transform grip;
        [SerializeField, Min(.1f)] float reach = 1.4f;
        [SerializeField, Min(1f)] float flightLimit = 5f;
        Grabbable _prop;
        SphereCollider _ball;
        double _released;
        public float Reach => reach;
        internal Vector3 DisplayFeet => grip.position - Vector3.up * _ball.radius;
        internal Vector3 Forward => grip.forward;
        internal event System.Action<bool> GripChanged;

        ShoreAnimal _resident;

        internal void Bind(ShoreAnimal resident, bool host)
        {
            _resident = resident;
            _prop = GetComponent<Grabbable>();
            _ball = GetComponent<SphereCollider>();
            if (host) _prop.HolderChanged += OnGrip;
            else _prop.Body.detectCollisions = false;
        }

        internal void Unbind() => _prop.HolderChanged -= OnGrip;

        void OnGrip(PlayerGrab holder, bool thrown)
        {
            if (!holder) _released = Time.timeAsDouble;
            GripChanged?.Invoke(holder != null);
        }

        internal void PrepareGrip(Quaternion rotation)
        {
            if (_prop.Body.isKinematic)
                transform.SetPositionAndRotation(_resident.Position + Vector3.up * _ball.radius, rotation);
        }

        internal void Park()
        {
            if (_prop.IsHeld) _prop.Holder.ForceRelease();
            _ball.enabled = false;
            _prop.SetKinematic(true);
        }

        internal bool Lost => transform.position.y < -4f || Time.timeAsDouble - _released > flightLimit;

        internal bool Landed(out Vector3 feet)
        {
            feet = default;
            if (_prop.Body.isKinematic || _prop.Body.linearVelocity.y > .25f) return false;
            if (!Physics.Raycast(_prop.Body.position, Vector3.down, out var ground, _ball.radius + .055f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                ground.rigidbody || ground.collider is CharacterController || ground.normal.y < .7f) return false;
            feet = ground.point;
            return true;
        }
    }
}
