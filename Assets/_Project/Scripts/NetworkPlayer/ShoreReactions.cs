using SporeSlop.Genetics;
using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One dispatcher per outing. Only host contacts and accepted actions reach it.
    [DisallowMultipleComponent, RequireComponent(typeof(CollectorCrab), typeof(Bodun))]
    public sealed class ShoreReactions : MonoBehaviour
    {
        CollectorCrab _crab;
        Bodun _bodun;

        void Awake()
        {
            _crab = GetComponent<CollectorCrab>();
            _bodun = GetComponent<Bodun>();
        }

        internal void Restart()
        {
            _crab.ResetTrip();
            _bodun.ResetPasture();
        }

        // A shell's first landing on the lower rock still belongs to the collector.
        // On the upper beach both kinds of projectile can ring the plate.
        internal bool Landed(Vector3 point, float speed, bool shell, bool first)
        {
            if (shell && _crab.OnStone(point))
            {
                if (first) _crab.Hear(point);
                return true;
            }
            return first && _bodun.Ring(point, speed);
        }

        internal void React(MutationActions actor, MutationAction action, bool opening = false)
        {
            _crab.React(actor, action, opening);
            if (action == MutationAction.Sneeze) _bodun.Gust(actor);
        }

        internal void SeeChange(MutationActions actor) => _crab.SeeChange(actor);
    }
}
