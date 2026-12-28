using SporeSlop.Interaction;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One free prop for grabbing, passing, tipping and the existing mutation actions.
    [RequireComponent(typeof(NetworkGrabbable), typeof(MeshCollider))]
    public sealed class SaltCone : NetworkBehaviour
    {
        [SerializeField] AudioSource sound;
        [SerializeField] Transform crown;
        [SerializeField, Min(.1f)] float rattleSpeed = 1.15f;
        [SerializeField, Min(.1f)] float rollThreshold = .8f;
        [SerializeField, Min(0f)] float maxLift = 2.45f;
        internal ShoreReactions Reactions { private get; set; }
        Grabbable _prop;
        float _nextSound, _flutter;

        public override void OnNetworkSpawn()
        {
            _prop = GetComponent<Grabbable>();
        }

        internal void Recover(Transform site, bool newRun)
        {
            if (_prop.IsHeld)
            {
                if (!newRun) return;
                _prop.Holder.ForceRelease();
            }
            var body = _prop.Body;
            if (!newRun && Physics.CheckBox(site.position, new Vector3(.24f, .39f, .24f),
                site.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                body.Sleep();
                return;
            }
            _nextSound = 0;
            _prop.SetHolder(null);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = site.position;
            body.rotation = site.rotation;
            body.WakeUp();
            GetComponent<NetworkTransform>().Teleport(site.position, site.rotation, transform.localScale);
        }

        void OnCollisionEnter(Collision hit)
        {
            if (!IsSpawned || !IsServer || _prop.IsHeld || hit.contactCount == 0)
                return;
            float speed = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, hit.GetContact(0).normal));
            if (hit.rigidbody && hit.rigidbody.TryGetComponent<RollingStone>(out _))
                Deflect(hit.rigidbody, speed);
            var contact = hit.GetContact(0);
            if (Reactions && !hit.rigidbody && hit.collider is not CharacterController && contact.normal.y > .65f)
                Reactions.Landed(contact.point, speed, false, true);
            if (speed < rattleSpeed || Time.time < _nextSound) return;
            // Two cones hitting each other make one sound, even on a crowded pile.
            if (hit.collider.TryGetComponent(out SaltCone other) && other.NetworkObjectId < NetworkObjectId)
                return;
            _nextSound = Time.time + .22f;
            RattleRpc(Mathf.InverseLerp(rattleSpeed, 5f, speed));
        }

        // The lower half of a sphere otherwise wedges the foot against the sand.
        // Keep tangential motion. Only a stone rolling into the cone can kick it clear.
        void Deflect(Rigidbody stone, float contactSpeed)
        {
            var body = _prop.Body;
            var away = Vector3.ProjectOnPlane(body.position - stone.position, Vector3.up).normalized;
            float approach = Vector3.Dot(stone.linearVelocity, away);
            if (approach < rollThreshold || contactSpeed < rollThreshold) return;
            float speed = Mathf.Min(approach, contactSpeed);
            float outwards = Mathf.Max(0f, speed * 1.65f - Vector3.Dot(body.linearVelocity, away));
            float lift = Mathf.Max(0f, Mathf.Min(maxLift, speed) - body.linearVelocity.y);
            body.AddForce(away * outwards + Vector3.up * lift, ForceMode.VelocityChange);
            body.AddTorque(Vector3.Cross(Vector3.up, away) * (lift * 2f), ForceMode.VelocityChange);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        void RattleRpc(float strength)
        {
            sound.pitch = .92f + .065f * (NetworkObjectId % 3);
            sound.PlayOneShot(sound.clip, .45f + .55f * strength);
            _flutter = 1f;
        }

        void Update()
        {
            if (_flutter <= 0f) return;
            _flutter = Mathf.Max(0f, _flutter - Time.deltaTime * 2.5f);
            float flick = Mathf.Sin((1f - _flutter) * 17f) * _flutter * _flutter;
            crown.localRotation = Quaternion.Euler(19f * flick, 0f, -23f * flick);
        }
    }
}
