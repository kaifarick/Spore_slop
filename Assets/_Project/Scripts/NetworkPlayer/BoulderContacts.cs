using System.Collections.Generic;
using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // CharacterControllers can stop a rigidbody without reporting an impact to
    // the player. Sample the incoming normal speed before the solver removes it.
    internal sealed class BoulderContacts
    {
        readonly Collider[] _nearby = new Collider[24];
        readonly List<PlayerMovement> _touching = new(4);
        public bool Active => _touching.Count > 0;

        public void Resolve(RollingStone stone, Rigidbody body, Vector3 up, float reach,
            float hardSpeed, ref Vector3 drive)
        {
            float range = stone.Radius + reach;
            for (int i = _touching.Count - 1; i >= 0; --i)
            {
                var player = _touching[i];
                if (player && player.CanAssist && (player.transform.position - body.position).sqrMagnitude <
                    (range + .35f) * (range + .35f))
                {
                    if (player.Bracing == stone)
                    {
                        Vector3 toPlayer = Vector3.ProjectOnPlane(player.transform.position - body.position, Vector3.up);
                        if (!player.CanBraceStone || toPlayer.magnitude > range + .07f ||
                            Vector3.Dot(player.Facing * Vector3.forward, -toPlayer.normalized) < .57f ||
                            !stone.HasClearPath(player))
                            player.Bracing = null;
                        else
                            Block(body, up, toPlayer.normalized, ref drive);
                    }
                    continue;
                }
                if (player && player.Bracing == stone) player.Bracing = null;
                _touching.RemoveAt(i);
            }

            var velocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            if (velocity.sqrMagnitude < .01f) return;
            int count = Physics.OverlapSphereNonAlloc(body.position, range + velocity.magnitude * Time.fixedDeltaTime,
                _nearby, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                if (_nearby[i] is not CharacterController controller ||
                    !controller.TryGetComponent(out PlayerMovement player) || !player.CanAssist || player.Bracing == stone)
                    continue;

                var offset = player.transform.position - body.position;
                if (Mathf.Abs(offset.y) > .78f) continue;
                offset.y = 0f;
                Vector3 normal = offset.normalized;
                float speed = Vector3.Dot(velocity, normal);
                if (speed < .10f) continue;
                bool stand = player.CanBraceStone && Vector3.Dot(player.Facing * Vector3.forward, -normal) >= .64f;
                bool ready = stand || player.Pushing == stone;
                float contact = ready ? range : stone.Radius + controller.radius;
                if (offset.magnitude > contact + speed * Time.fixedDeltaTime || !stone.HasClearPath(player)) continue;

                bool first = !_touching.Contains(player);
                if (first) _touching.Add(player);
                if (ready)
                {
                    if (stand) player.Bracing = stone;
                    Block(body, up, normal, ref drive);
                }
                if (first && speed >= .72f)
                {
                    float strength = Mathf.Clamp(.66f * speed / hardSpeed, .25f, 1f);
                    player.MeetStone(normal, strength, ready);
                }
            }
        }

        // Cancel only motion into the palms. Sideways momentum and a deliberate
        // push away from the catcher are free. Balance gravity along the ramp.
        static void Block(Rigidbody body, Vector3 up, Vector3 outward, ref Vector3 drive)
        {
            Vector3 along = Vector3.ProjectOnPlane(outward, up).normalized;
            Vector3 axis = Vector3.Cross(up, along);
            float closing = Vector3.Dot(body.linearVelocity, along);
            float spin = Vector3.Dot(body.angularVelocity, axis);
            // Let the elbows compress for several ticks. Faster arrivals use
            // more of the available space between the palms and capsule.
            float absorb = closing < .09f ? 1f : 1f - Mathf.Exp(-23f * Time.fixedDeltaTime);
            if (closing > 0f) body.linearVelocity -= along * (closing * absorb);
            if (spin > 0f) body.angularVelocity -= axis * (spin * absorb);
            float pressure = Vector3.Dot(Physics.gravity * body.mass + drive, along);
            if (pressure > 0f) drive -= along * pressure;
        }

        public void Clear(RollingStone stone)
        {
            foreach (var player in _touching)
                if (player && player.Bracing == stone) player.Bracing = null;
            _touching.Clear();
        }
    }
}
