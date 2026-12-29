using System.Collections;
using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // The host keeps the clutch. A pass changes only NetworkGrabbable's holder.
    [RequireComponent(typeof(NetworkGrabbable), typeof(CapsuleCollider))]
    public sealed class PhysicalEgg : NetworkBehaviour
    {
        [SerializeField] Transform gripVisual;
        [SerializeField] GripOffsets grip = new()
        {
            left = new Vector3(.085f, .012f, .03f),
            right = new Vector3(-.038f, .006f, .03f)
        };
        internal int Slot { get; private set; }
        internal NetworkGenes Parent { get; private set; }
        readonly NetworkVariable<byte> _clutch = new();
        internal byte Clutch => _clutch.Value;
        Grabbable _prop;
        ForageRoute _route;
        Vector3 _returnPoint;

        internal void Prepare(int slot, NetworkGenes parent)
        {
            Slot = slot;
            Parent = parent;
            _returnPoint = transform.position;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) _clutch.Value = Parent.Clutch;
            _prop = GetComponent<Grabbable>();
            _prop.FitGrip(grip);
            _route = NetworkManager.GetComponent<ForageRoute>();
            if (IsClient) StartCoroutine(ShowShell());
        }

        // A joining client can receive the prop before the shared nest.
        IEnumerator ShowShell()
        {
            while (IsSpawned && (!_route.Nest || _route.Nest.Display == null))
                yield return null;
            if (IsSpawned) _route.Nest.Display.AttachTo(gripVisual, Clutch);
        }

        internal bool HeldBy(PlayerGrab carrier) =>
            carrier && carrier.isActiveAndEnabled && _prop.Holder == carrier && carrier.Held == _prop;

        internal void Remove()
        {
            if (_prop.IsHeld) _prop.Holder.ForceRelease();
            NetworkObject.Despawn();
        }

        // Prefer supported ground beside the pair. Keep the egg out of walls and both bodies.
        internal static Vector3 LandingPoint(NetworkGenes first, NetworkGenes second)
        {
            var origin = first.transform.position;
            var across = Vector3.ProjectOnPlane(second.transform.position - origin, Vector3.up);
            if (across.sqrMagnitude < .01f) across = first.GetComponent<PlayerMovement>().Facing * Vector3.forward;
            if (TryBeside(origin, across, out var point) ||
                TryBeside(second.transform.position, -across, out point)) return point;
            // Both players can be airborne. Drop from just above a parent in that case.
            var above = origin + Vector3.up * 1.3f;
            return Physics.CheckSphere(above, .25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? second.transform.position + Vector3.up * 1.3f : above;
        }

        static bool TryBeside(Vector3 origin, Vector3 direction, out Vector3 point)
        {
            var offset = Quaternion.AngleAxis(60f, Vector3.up) * direction.normalized * .59f;
            for (int i = 0; i < 8; ++i, offset = Quaternion.AngleAxis(45f, Vector3.up) * offset)
            {
                point = origin + offset;
                if (Supported(point) && !Physics.Linecast(origin, point, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) return true;
            }
            point = default;
            return false;
        }

        static bool Supported(Vector3 point) =>
            Physics.Raycast(point, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && !hit.rigidbody && hit.collider is not CharacterController &&
            hit.normal.y >= .55f && hit.point.y >= IslandBrook.Sea - .25f &&
            !Physics.CheckSphere(point, .25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || _prop.IsHeld || !_route.Run ||
                _prop.Body.position.y >= _route.Run.WaterLevel) return;
            // Recover this very object without awarding a delivery or recomputing the child.
            var body = _prop.Body;
            var point = _returnPoint;
            if (!Supported(point) && !TryBeside(_returnPoint, Vector3.forward, out point) &&
                (!Parent || !TryBeside(Parent.transform.position, Vector3.forward, out point)))
                point = _route.NestPoint.position + Vector3.up * 1.3f;
            _prop.SetHolder(null);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = point;
            body.rotation = Quaternion.identity;
            GetComponent<NetworkTransform>().Teleport(point, Quaternion.identity, transform.localScale);
        }
    }
}
