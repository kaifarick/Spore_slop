using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>Place the wrists around the pass target or under the carried body.</summary>
    public sealed class CarryHandIK : StateMachineBehaviour
    {
        PlayerGrab _grab;

        public override void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (_grab == null)
                _grab = animator.GetComponentInParent<PlayerGrab>();
            float blend = animator.GetLayerWeight(layerIndex);
            if (_grab == null || blend <= 0f)
                return;

            var carry = _grab.Held != null ? _grab.Held.WaistCarry : null;
            if (carry != null)
            {
                Place(animator, AvatarIKGoal.RightHand, carry.WaistHandPosition);
                Place(animator, AvatarIKGoal.LeftHand, carry.BackHandPosition);
                return;
            }

            if (_grab.Pose.Active)
            {
                Place(animator, AvatarIKGoal.LeftHand, _grab.Pose.Wrist(-1f), blend);
                Place(animator, AvatarIKGoal.RightHand, _grab.Pose.Wrist(1f), blend);
                return;
            }

            // Frame a pass before the prop arrives.
            Transform anchor = _grab.HoldPoint;
            if (anchor == null)
                return;
            Vector3 center = anchor.position - anchor.up * 0.12f - anchor.forward * 0.13f;
            Vector3 side = anchor.right * 0.335f;
            Place(animator, AvatarIKGoal.LeftHand, center - side, blend);
            Place(animator, AvatarIKGoal.RightHand, center + side, blend);
        }

        static void Place(Animator animator, AvatarIKGoal hand, Vector3 target, float weight = 1f)
        {
            animator.SetIKPositionWeight(hand, weight);
            animator.SetIKPosition(hand, target);
        }
    }
}
