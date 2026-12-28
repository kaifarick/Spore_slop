using System.Collections.Generic;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One free body. Players never take ownership of the rolling rigidbody.
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class RollingStone : NetworkBehaviour
    {
        [SerializeField, Min(0f)] float pushForce = 185f;
        [SerializeField, Min(.1f)] float cruiseSpeed = 3.65f;
        [SerializeField, Range(.3f, .65f)] float reach = .46f;
        [SerializeField, Range(.05f, 1f)] float downhillDamping = .28f;
        [SerializeField, Min(.1f)] float hardImpactSpeed = 2.45f;

        readonly List<PlayerMovement> _pushers = new(4);
        readonly BoulderContacts _contacts = new();
        readonly Collider[] _blockers = new Collider[8];
        Rigidbody _body;
        float _linearDrag, _angularDrag;
        ForageRoute _route;
        Transform _returnPoint;
        internal bool Returning => _returnPoint != null;
        internal float Speed => Vector3.ProjectOnPlane(_body.linearVelocity, Vector3.up).magnitude;
        public float Radius { get; private set; }

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _linearDrag = _body.linearDamping;
            _angularDrag = _body.angularDamping;
            Radius = GetComponent<SphereCollider>().radius * transform.lossyScale.x;
        }

        bool Contact(PlayerMovement player, Vector3 intent, float allowance, out Vector3 normal, out float gap)
        {
            Vector3 offset = _body.position - player.transform.position;
            float height = offset.y;
            offset.y = 0f;
            float distance = offset.magnitude;
            normal = offset.normalized;
            gap = distance - Radius;
            if (Mathf.Abs(height) > .78f || gap > reach + allowance ||
                Vector3.Dot(normal, intent) < .48f || Vector3.Dot(normal, player.Facing * Vector3.forward) < .43f)
                return false;

            // A short wall, another player or a held object can block the palms.
            return HasClearPath(player);
        }

        internal bool HasClearPath(PlayerMovement player)
        {
            return Physics.Linecast(player.transform.position, _body.position, out var hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.rigidbody == _body;
        }

        internal bool Approach(PlayerMovement player, Vector3 intent, ref Vector3 travel)
        {
            float margin = player.Pushing == this ? .14f : .045f;
            if (!IsSpawned || !IsServer || !isActiveAndEnabled || Returning ||
                !Contact(player, intent, margin + travel.magnitude, out var normal, out float gap))
                return false;
            float advance = Vector3.Dot(travel, normal);
            if (advance < 0f || gap - advance > reach + margin)
                return false;

            // Side-by-side partners walking parallel must not slide apart along the arc.
            // A deliberate turn still allows the player to walk around the stone.
            float free = Mathf.Max(0f, gap - reach);
            if (advance > free)
            {
                if (Vector3.Dot(intent.normalized, normal) > .61f)
                    travel *= free / advance;
                else
                    travel -= normal * (advance - free);
            }
            if (!_pushers.Contains(player))
                _pushers.Add(player);
            return true;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer) return;
            if (Returning)
            {
                TryReturn();
                return;
            }
            if (_body.IsSleeping() && _pushers.Count == 0 && !_contacts.Active) return;
            if (_route && _route.Brook) _route.Brook.Resist(_body, Radius);
            Vector3 normal = UpdateSlope();
            Vector3 drive = PushForce();
            _contacts.Resolve(this, _body, normal, reach, hardImpactSpeed, ref drive);
            if (drive.sqrMagnitude > .0001f)
                _body.AddForce(drive, ForceMode.Force);
        }

        // Reduce rolling losses only on the clay or on a descent. Gravity and
        // player input remain the only sources of sustained acceleration.
        Vector3 UpdateSlope()
        {
            Vector3 up = Vector3.up;
            float resistance = 1f;
            if (Physics.Raycast(_body.position, Vector3.down, out var hit, Radius * 1.17f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.rigidbody &&
                hit.collider is not CharacterController && hit.normal.y > .8f)
            {
                up = hit.normal;
                var clay = _route ? _route.Clay : null;
                if (clay && hit.distance <= Radius + .045f)
                    resistance = clay.Resistance(hit.point);
            }
            Vector3 descent = Vector3.ProjectOnPlane(Vector3.down, up);
            float blend = Vector3.Dot(_body.linearVelocity, descent) > 0f
                ? Mathf.InverseLerp(.05f, .31f, descent.magnitude) : 0f;
            _body.linearDamping = Mathf.Lerp(_linearDrag, downhillDamping, blend) * resistance;
            _body.angularDamping = Mathf.Lerp(_angularDrag, downhillDamping, blend) * resistance;
            return up;
        }

        Vector3 PushForce()
        {
            Vector3 sum = Vector3.zero;
            // Outer hands on a four-wide arc press at about 49 degrees. Let
            // partners push in parallel even when only one stands on clay.
            // Otherwise asymmetrical grip slowly steers the stone off the row.
            float steering = (_pushers.Count > 1 ? 52f : 40f) * Mathf.Deg2Rad;
            for (int i = _pushers.Count - 1; i >= 0; --i)
            {
                var player = _pushers[i];
                if (!player || player.Pushing != this || !player.TryPushIntent(out var intent) ||
                    !Contact(player, intent, .18f, out var normal, out _))
                {
                    if (player && player.Pushing == this) player.Pushing = null;
                    _pushers.RemoveAt(i);
                    continue;
                }
                var heading = Vector3.RotateTowards(normal, intent.normalized, steering, 0f);
                sum += heading * (Vector3.Dot(normal, intent) * (1f - .65f * player.FootSlip));
            }
            if (sum.sqrMagnitude < .0001f) return Vector3.zero;
            float speed = Vector3.Dot(_body.linearVelocity, sum.normalized);
            float drive = Mathf.InverseLerp(cruiseSpeed, cruiseSpeed * .59f, speed);
            return Vector3.ClampMagnitude(sum, 3.4f) * (pushForce * drive);
        }

        internal void ReturnTo(Transform start)
        {
            ClearContacts();
            _returnPoint = start;
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            TryReturn();
        }

        void TryReturn()
        {
            var start = _returnPoint;
            int count = Physics.OverlapSphereNonAlloc(start.position, Radius, _blockers,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (_blockers[i].attachedRigidbody != _body)
                {
                    _body.Sleep();
                    return;
                }
            _returnPoint = null;
            _body.WakeUp();
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            _body.position = start.position;
            _body.rotation = start.rotation;
            GetComponent<NetworkTransform>().Teleport(start.position, start.rotation, transform.localScale);
        }

        ShorePlants _plants;
        SandSurface _sand;

        public override void OnNetworkSpawn()
        {
            _route = NetworkManager.GetComponent<ForageRoute>();
            if (_route && _route.Brook) _route.Brook.Track(transform);
            _plants = NetworkManager.GetComponent<ShorePlants>();
            if (_plants) _plants.Track(this);
            _sand = NetworkManager.GetComponent<SandSurface>();
            if (_sand) _sand.Track(this);
        }

        public override void OnNetworkDespawn()
        {
            if (_route && _route.Brook) _route.Brook.Forget(transform);
            if (_plants) _plants.Forget(transform);
            if (_sand) _sand.Forget(this);
            ClearContacts();
        }
        void OnDisable() => ClearContacts();

        void RestoreResistance()
        {
            if (!_body) return;
            _body.linearDamping = _linearDrag;
            _body.angularDamping = _angularDrag;
        }

        void ClearContacts()
        {
            RestoreResistance();
            _contacts.Clear(this);
            foreach (var player in _pushers)
                if (player && player.Pushing == this) player.Pushing = null;
            _pushers.Clear();
        }
    }
}
