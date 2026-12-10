using UnityEngine;

namespace BloodyHell
{
    /// <summary>
    /// Shows the syringe in the stab state and hides it in locomotion or recovery.
    /// </summary>
    public sealed class BossSyringeStateBehaviour : StateMachineBehaviour
    {
        private GameObject syringeObject;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            FindSyringe(animator);
            if (syringeObject)
                syringeObject.SetActive(stateInfo.IsName("bossStabbingAnim"));
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (stateInfo.IsName("bossStabbingAnim") && syringeObject)
                syringeObject.SetActive(false);
        }

        private void FindSyringe(Animator animator)
        {
            if (syringeObject) return;
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform syringe = hand ? hand.Find("syringe") : null;
            if (!syringe)
            {
                foreach (Transform child in animator.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "syringe")
                    {
                        syringe = child;
                        break;
                    }
                }
            }
            syringeObject = syringe ? syringe.gameObject : null;
        }
    }
}