using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // A loose snack and a second slot reserved for the high branch. A lost item returns without producing another food charge.
    [RequireComponent(typeof(ShoreReactions))]
    public sealed class SaltOrchard : NetworkBehaviour
    {
        [SerializeField] SaltNut prefab;
        [SerializeField] Transform[] shoots;
        [SerializeField] HazelBranch[] branches;
        [SerializeField] Transform recovery;
        [SerializeField, Min(1)] float growDelay = 12f;
        [SerializeField, Min(4)] int capacity = 8;
        [SerializeField] float seaLevel = -5f;
        [SerializeField, Min(1)] float retireSeconds = 90f;
        [SerializeField, Min(1)] float pileRetireSeconds = 12f;
        [SerializeField, Min(0)] float rollSpeed = .85f;
        readonly List<SaltNut> _items = new();
        SaltNut[] _crop;
        float[] _due;
        ShoreReactions _reactions;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _reactions = GetComponent<ShoreReactions>();
            _crop = new SaltNut[shoots.Length + branches.Length];
            _due = new float[_crop.Length];
            for (int i = 0; i < shoots.Length; i++) Grow(i);
        }

        internal void Restart()
        {
            _reactions.Restart();
            foreach (var item in _items)
                if (item != null && item.IsSpawned) item.NetworkObject.Despawn();
            _items.Clear();
            System.Array.Clear(_crop, 0, _crop.Length);
            System.Array.Clear(_due, 0, _due.Length);
            foreach (var branch in branches) branch.Sprout();
            for (int i = 0; i < shoots.Length; i++) Grow(i);
        }

        void Grow(int i)
        {
            if (i >= shoots.Length)
            {
                branches[i - shoots.Length].Sprout();
                _crop[i] = null;
                _due[i] = 0;
                return;
            }
            var bush = shoots[i];
            SpawnNut(i, bush.position, bush.forward * rollSpeed);
        }

        internal bool Release(HazelBranch branch, Vector3 position, Vector3 velocity)
        {
            int index = System.Array.IndexOf(branches, branch);
            if (index < 0 || _crop[shoots.Length + index] != null) return false;
            SpawnNut(shoots.Length + index, position, velocity);
            return true;
        }

        void SpawnNut(int slot, Vector3 position, Vector3 velocity)
        {
            var nut = Instantiate(prefab, position, Quaternion.identity);
            nut.Plant(_reactions, velocity);
            _crop[slot] = nut;
            _due[slot] = 0;
            _items.Add(nut);
            nut.NetworkObject.Spawn();
            if (slot >= shoots.Length) nut.Detach();
        }

        bool MakeRoom()
        {
            int occupied = _items.Count;
            foreach (var branch in branches)
                if (branch.Growing) ++occupied;
            if (occupied < capacity) return true;
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                if (!item.CanRetire(item.OnPile ? pileRetireSeconds : retireSeconds)) continue;
                _items.RemoveAt(i);
                item.NetworkObject.Despawn();
                return true;
            }
            return false;
        }

        internal SaltNut Nearest(Vector3 point, float reach)
        {
            SaltNut best = null;
            float limit = reach * reach;
            foreach (var nut in _items)
            {
                if (!nut.Available) continue;
                float distance = (nut.transform.position - point).sqrMagnitude;
                if (distance > limit) continue;
                limit = distance;
                best = nut;
            }
            return best;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || NetworkManager.ShutdownInProgress) return;
            for (int i = 0; i < _crop.Length; i++)
            {
                bool high = i >= shoots.Length;
                if (high && branches[i - shoots.Length].Growing) continue;
                var item = _crop[i];
                if (item == null || item.IsShell)
                {
                    if (_due[i] == 0) _due[i] = Time.time + growDelay;
                    if (Time.time >= _due[i] && MakeRoom()) Grow(i);
                }
                else if (item.transform.position.y < seaLevel)
                    item.PutDown(shoots[high ? i - shoots.Length : i].position, false);
            }
            foreach (var item in _items)
                if (item.IsShell && item.transform.position.y < seaLevel)
                    item.PutDown(recovery.position, false);
        }
    }
}
