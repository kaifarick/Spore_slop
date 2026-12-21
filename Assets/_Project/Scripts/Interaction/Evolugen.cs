using SporeSlop.Genetics;
using SporeSlop.NetworkPlay;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.Interaction
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class Evolugen : NetworkBehaviour
    {
        [Tooltip("Fixed dose when Random Pool is empty.")]
        [SerializeField] LocusDefinition mutation;
        [Tooltip("Draw one new trait on the server. Duplicates do not increase the odds.")]
        [SerializeField] LocusDefinition[] randomPool = System.Array.Empty<LocusDefinition>();
        [SerializeField] Transform core;
        Vector3 _baseScale;
        bool _spent;

        public override void OnNetworkSpawn()
        {
            if (core != null)
                _baseScale = core.localScale;
        }

        internal bool Available => IsSpawned && !_spent && isActiveAndEnabled;
        internal bool CanAffect(NetworkGenes genes) => Available && genes.CanAbsorb(mutation, randomPool);

        // Only reached through the server's current interaction query, never a client-supplied target.
        internal void Consume(PlayerGrab actor)
        {
            if (!IsServer || !Available || actor.Held != null || !actor.isActiveAndEnabled ||
                !actor.TryGetComponent<NetworkGenes>(out var genes))
                return;
            _spent = true;
            if (!genes.TryAbsorb(mutation, randomPool))
            {
                _spent = false;
                return;
            }
            NetworkObject.Despawn();
        }

        void Update()
        {
            if (IsSpawned && core != null)
                core.localScale = _baseScale * (1f + 0.055f * Mathf.Sin(Time.time * 4f));
        }
    }
}
