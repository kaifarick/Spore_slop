using SporeSlop.Interaction;
using SporeSlop.NetworkPlay;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>
    /// Detect the nearest capability ahead, then check for loose props under the toes.
    /// Reach is short and measured to collider surface so grab requires standing against the object.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Detection")]
        [Tooltip("Usually Visual — player root does not rotate.")]
        [SerializeField] Transform facingSource;
        [SerializeField] float detectRange = 1f;
        [SerializeField] float detectWidth = 1f;
        [SerializeField] float verticalMargin = 0.3f;
        [Tooltip("Used only when no CharacterController is present.")]
        [SerializeField] float originHeight = 1f;
        [SerializeField] float originForwardOffset = 0.2f;
        [Tooltip("Maximum horizontal reach to a collider inside the body-height detection box.")]
        [SerializeField] float maxReachDistance = 0.85f;
        [Tooltip("Minimum speed toward the player's front, in m/s, for an early catch.")]
        [SerializeField, Min(0f)] float minCatchSpeed = 0.5f;
        [SerializeField] LayerMask detectMask = ~0;
        [SerializeField] QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

        [Header("Debug")]
        [SerializeField] bool logTargetChanges;
        [SerializeField] bool drawGizmos = true;

        NetworkObject _actor;
        CharacterController _controller;
        PlayerMovement _movement;
        readonly Collider[] _overlapHits = new Collider[16];

        public Transform CurrentTarget { get; private set; }

        void Awake()
        {
            if (facingSource == null)
            {
                Transform visual = transform.Find("Visual");
                facingSource = visual != null ? visual : transform;
            }

            _actor = GetComponent<NetworkObject>();
            _controller = GetComponent<CharacterController>();
            _movement = GetComponent<PlayerMovement>();
        }

        void Update()
        {
            Transform detected = DetectInteractable();
            if (detected == CurrentTarget)
                return;

            CurrentTarget = detected;

            if (!logTargetChanges)
                return;

            if (CurrentTarget != null)
                Debug.Log($"[PlayerInteraction] Target: {CurrentTarget.name}", CurrentTarget);
            else
                Debug.Log("[PlayerInteraction] Target: none");
        }

        void GetDetectionBox(out Vector3 center, out Vector3 halfExtents, out Quaternion orientation)
        {
            Vector3 forward = GetForward();
            orientation = Quaternion.LookRotation(forward, Vector3.up);

            float centerY;
            float halfHeight;
            if (_controller != null)
            {
                centerY = _controller.bounds.center.y;
                halfHeight = _controller.bounds.extents.y + verticalMargin;
            }
            else
            {
                centerY = transform.position.y + originHeight;
                halfHeight = 1f + verticalMargin;
            }

            halfExtents = new Vector3(detectWidth * 0.5f, halfHeight, detectRange * 0.5f);

            Vector3 basePosition = transform.position;
            basePosition.y = centerY;
            center = basePosition + forward * (originForwardOffset + halfExtents.z);
        }

        internal Transform DetectInteractable(bool incomingOnly = false)
        {
            GetDetectionBox(out Vector3 center, out Vector3 halfExtents, out Quaternion orientation);

            int hitCount = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                _overlapHits,
                orientation,
                detectMask,
                incomingOnly ? triggerInteraction : QueryTriggerInteraction.Collide);

            Vector3 reachOrigin = GetReachOrigin();
            float maxReachSq = maxReachDistance * maxReachDistance;
            float bestDistanceSq = float.MaxValue;
            Transform best = null, plant = null;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _overlapHits[i];
                if (hit == null)
                    continue;
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                if (!incomingOnly && hit.isTrigger && hit.TryGetComponent(out HazelBranch branch))
                {
                    if (branch.CanShake && (hit.ClosestPoint(reachOrigin) - reachOrigin).sqrMagnitude <= maxReachSq &&
                        Vector3.Dot(hit.bounds.center - reachOrigin, orientation * Vector3.forward) > 0f &&
                        !Physics.Linecast(reachOrigin, hit.bounds.center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        plant = branch.transform;
                    continue;
                }

                var source = incomingOnly ? null : hit.GetComponent<Evolugen>();
                if (source == null && hit.isTrigger && (triggerInteraction == QueryTriggerInteraction.Ignore ||
                    (triggerInteraction == QueryTriggerInteraction.UseGlobal && !Physics.queriesHitTriggers)))
                    continue;
                var target = source == null ? hit.GetComponentInParent<Grabbable>() : null;
                if (source == null && (target == null || !target.isActiveAndEnabled || target.IsHeld))
                    continue;

                Vector3 toSurface = hit.ClosestPoint(reachOrigin) - reachOrigin;
                float horizontalDistanceSq = toSurface.x * toSurface.x + toSurface.z * toSurface.z;
                float distanceSq = toSurface.sqrMagnitude;
                if (horizontalDistanceSq > maxReachSq || distanceSq >= bestDistanceSq)
                    continue;
                if (source != null)
                {
                    if (!source.Available || Vector3.Dot(hit.bounds.center - reachOrigin, orientation * Vector3.forward) <= 0f ||
                        Physics.Linecast(reachOrigin, hit.bounds.center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        continue;
                    bestDistanceSq = distanceSq;
                    best = source.transform;
                    continue;
                }

                if (incomingOnly && !IsIncoming(target, reachOrigin, orientation * Vector3.forward))
                    continue;

                bestDistanceSq = distanceSq;
                best = target.transform;
            }

            if (best || incomingOnly || !_controller || !_controller.isGrounded)
                return best;

            var loose = AtFeet(reachOrigin, orientation);
            var timber = loose ? null : AtCut(orientation * Vector3.forward);
            // Leave E available for a pass that is already on its way.
            if ((loose || plant || timber) && TryGetComponent(out PlayerGrab receiver) &&
                HasPassInFront(receiver.PassTravel, inFlightOnly: true))
                return null;
            if (loose || timber || plant) return loose ? loose : timber ? timber : plant;
            var animal = FindAnimal(false);
            return animal ? animal.Catchable.transform : null;
        }

        internal ShoreAnimal FindAnimal(bool feeding)
        {
            var run = _movement && _movement.Route ? _movement.Route.Run : null;
            return _actor && run && run.IsServer && run.Wildlife
                ? run.Wildlife.Find(_actor, GetForward(), feeding) : null;
        }

        // A log sits beyond the ordinary pickup box when held at arm's length.
        // Leave small-item reach unchanged, including the fallback under the toes.
        Transform AtCut(Vector3 forward)
        {
            var outing = _movement && _movement.Route ? _movement.Route.Run : null;
            var log = outing ? outing.Timber : null;
            return log && log.CanReach(transform, forward) ? log.transform : null;
        }

        // Stepping onto a fallen prop can lift the entire forward box above it.
        // Only search the front of the footprint, never the space below a ledge.
        Transform AtFeet(Vector3 origin, Quaternion orientation)
        {
            var forward = orientation * Vector3.forward;
            float radius = _controller.radius + _controller.skinWidth;
            float depth = Mathf.Min(radius, originForwardOffset + detectRange);
            var feet = new Vector3(origin.x, _controller.bounds.min.y, origin.z);
            var half = new Vector3(Mathf.Min(radius, detectWidth * .5f), radius * .5f, depth * .5f);
            int count = Physics.OverlapBoxNonAlloc(feet + forward * half.z, half, _overlapHits,
                orientation, detectMask, QueryTriggerInteraction.Ignore);
            float nearest = maxReachDistance * maxReachDistance;
            Transform best = null;
            for (int i = 0; i < count; ++i)
            {
                var hit = _overlapHits[i];
                var body = hit.attachedRigidbody;
                if (!body || body.isKinematic || !body.TryGetComponent(out Grabbable prop) ||
                    !prop.isActiveAndEnabled || prop.IsHeld || prop.WaistCarry != null)
                    continue;

                var center = hit.bounds.center;
                if (center.y > feet.y + half.y || Vector3.Dot(center - feet, forward) < 0f)
                    continue;
                float distance = (hit.ClosestPoint(feet) - feet).sqrMagnitude;
                if (distance > nearest || (Physics.Linecast(origin, center, out var obstacle,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && obstacle.rigidbody != body))
                    continue;
                nearest = distance;
                best = prop.transform;
            }
            return best;
        }

        // Look farther along the pickup lane for a pass cue. This never extends pickup reach.
        internal bool HasPassInFront(float travel, bool inFlightOnly = false)
        {
            GetDetectionBox(out _, out Vector3 halfExtents, out Quaternion orientation);
            Vector3 origin = GetReachOrigin();
            Vector3 forward = orientation * Vector3.forward;
            halfExtents.z = (maxReachDistance + travel) * 0.5f;
            int count = Physics.OverlapBoxNonAlloc(origin + forward * halfExtents.z, halfExtents,
                _overlapHits, orientation, detectMask, triggerInteraction);

            for (int i = 0; i < count; i++)
            {
                Collider hit = _overlapHits[i];
                if (hit is CharacterController player)
                {
                    if (inFlightOnly || player == _controller || !player.TryGetComponent(out PlayerGrab sender))
                        continue;
                    Grabbable prop = sender.Held;
                    if (prop == null || prop.WaistCarry != null || prop.Body == null)
                        continue;
                    Vector3 center = player.bounds.center;
                    if (Vector3.Dot(center - origin, forward) > 0f &&
                        (!Physics.Linecast(origin, center, out var obstacle, Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore) || obstacle.collider == player))
                        return true;
                    continue;
                }

                var incoming = hit.GetComponentInParent<Grabbable>();
                if (incoming != null && incoming.isActiveAndEnabled && !incoming.IsHeld &&
                    IsIncoming(incoming, origin, forward))
                    return true;
            }
            return false;
        }

        internal LedgeRescue FindRescueTarget(LedgeRescue helper)
        {
            if (helper == null || !helper.CanHelp)
                return null;
            Vector3 forward = GetForward();
            int count = Physics.OverlapSphereNonAlloc(GetReachOrigin(), 2.6f, _overlapHits,
                detectMask, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity;
            LedgeRescue best = null;
            for (int i = 0; i < count; i++)
            {
                if (!(_overlapHits[i] is CharacterController) ||
                    !_overlapHits[i].TryGetComponent(out LedgeRescue target) || target == helper ||
                    !helper.InReach(target, forward, out float distance) || distance >= closest)
                    continue;
                best = target;
                closest = distance;
            }
            return best;
        }

        Vector3 GetReachOrigin()
        {
            if (_controller != null)
                return _controller.bounds.center;

            Vector3 origin = transform.position;
            origin.y += originHeight;
            return origin;
        }

        bool IsIncoming(Grabbable target, Vector3 origin, Vector3 forward)
        {
            Rigidbody body = target.Body;
            if (target.WaistCarry != null || body == null || body.isKinematic)
                return false;

            Vector3 offset = body.worldCenterOfMass - origin;
            bool dropping = body.linearVelocity.y < -minCatchSpeed && offset.y > 0f &&
                body.TryGetComponent(out SaltNut nut) && nut.Falling;
            if (Vector3.Dot(offset, forward) <= 0f || (!dropping && Vector3.Dot(body.linearVelocity, forward) >= -minCatchSpeed))
                return false;

            return !Physics.Linecast(origin, body.worldCenterOfMass, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.rigidbody == body;
        }

        Vector3 GetForward()
        {
            Transform source = facingSource != null ? facingSource : transform;
            Vector3 forward = source.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
        }

        void OnDrawGizmosSelected()
        {
            if (!drawGizmos)
                return;

            Vector3 center;
            Vector3 halfExtents;
            Quaternion orientation;

            if (Application.isPlaying)
            {
                GetDetectionBox(out center, out halfExtents, out orientation);
            }
            else
            {
                Vector3 forward = GetForward();
                orientation = Quaternion.LookRotation(forward, Vector3.up);
                halfExtents = new Vector3(detectWidth * 0.5f, 1f + verticalMargin, detectRange * 0.5f);
                Vector3 basePosition = transform.position;
                basePosition.y += originHeight;
                center = basePosition + forward * (originForwardOffset + halfExtents.z);
            }

            Gizmos.color = CurrentTarget != null ? Color.green : Color.yellow;
            Gizmos.matrix = Matrix4x4.TRS(center, orientation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, halfExtents * 2f);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
