using UnityEngine;

namespace SporeSlop.Player
{
    /// <summary>Place the rescuer's palms under the two simulated supports during the holding animation.</summary>
    public sealed class CarryHandIK : StateMachineBehaviour
    {
        PlayerGrab _grab;

        public override void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (_grab == null)
                _grab = animator.GetComponentInParent<PlayerGrab>();
            var carry = _grab != null && _grab.Held != null ? _grab.Held.WaistCarry : null;
            if (carry == null)
                return;

            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
            animator.SetIKPosition(AvatarIKGoal.RightHand, carry.WaistHandPosition);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
            animator.SetIKPosition(AvatarIKGoal.LeftHand, carry.BackHandPosition);
        }
    }
}
