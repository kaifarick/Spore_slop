using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One instance per resident. The host chooses actions, each species animates its own legs.
    public abstract class ShoreAnimal : NetworkBehaviour
    {
        public abstract Vector3 Position { get; }
        // Server-only. The network root itself is the home pose for observers and late joiners.
        internal AnimalHabitat Habitat { get; set; }

        protected double Now => NetworkManager.ServerTime.Time;
        protected bool Active => IsSpawned && IsServer && isActiveAndEnabled && !NetworkManager.ShutdownInProgress;
        internal abstract void RestartAnimal();
        internal virtual AnimalCarry Catchable => null;
        [SerializeField, Min(.1f)] float feedingReach = 1.85f;
        internal float FeedingReach => feedingReach;
        internal virtual bool AcceptsFood => false;
        internal virtual void Eat(Vector3 from) { }

        protected static Vector3 Feet(NetworkObject player)
        {
            var capsule = player.GetComponent<CharacterController>();
            return player.transform.position + Vector3.up * (capsule.center.y - capsule.height * .5f);
        }

        protected bool Visible(Vector3 feet, float range, Transform subject, float eyeHeight = .39f)
        {
            Vector3 eye = Position + Vector3.up * eyeHeight;
            Vector3 target = feet + Vector3.up * eyeHeight;
            if (Mathf.Abs(feet.y - Position.y) >= .7f || (eye - target).sqrMagnitude > range * range) return false;
            return !Physics.Linecast(eye, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.transform == subject;
        }

        internal bool InReach(NetworkObject player, Vector3 forward, float range)
        {
            if (!Active || !player || !player.IsSpawned || !player.GetComponent<NetworkGenes>().Alive) return false;
            var feet = Feet(player);
            var toward = Vector3.ProjectOnPlane(Position - feet, Vector3.up);
            return Vector3.Dot(toward, forward) > .65f * toward.magnitude && Visible(feet, range, player.transform);
        }
    }
}
