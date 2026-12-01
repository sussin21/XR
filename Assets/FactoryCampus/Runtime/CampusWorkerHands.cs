using UnityEngine;

namespace FactorySafety.Campus
{
    // The Animator plays the imported clip. IK only aligns the visible palm with the scene prop.
    public sealed class CampusWorkerHands : MonoBehaviour
    {
        public Animator animator;
        public CampusDressingView view;

        void OnAnimatorIK(int layer)
        {
            if (view == null) return;
            SetHand(AvatarIKGoal.LeftHand, true);
            SetHand(AvatarIKGoal.RightHand, false);
        }

        void SetHand(AvatarIKGoal hand, bool left)
        {
            bool contact = view.TryHandContact(left, out var position, out float weight);
            animator.SetIKPositionWeight(hand, contact ? weight : 0);
            if (contact) animator.SetIKPosition(hand, position);
        }
    }
}
