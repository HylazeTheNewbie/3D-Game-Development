using UnityEngine;

namespace BloodyHell
{
    /// <summary>
    /// StateMachineBehaviour attached to bossInjectAnim in BossMutantAnimator.
    /// Enables the syringe during stabbing and hides it upon exit.
    /// </summary>
    public class BossSyringeStateBehaviour : StateMachineBehaviour
    {
        private GameObject syringeObject;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            EnsureSyringeRef(animator);
            if (syringeObject != null)
            {
                syringeObject.SetActive(true);
            }
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (syringeObject != null)
            {
                syringeObject.SetActive(false);
            }
        }

        private void EnsureSyringeRef(Animator animator)
        {
            if (syringeObject != null) return;

            // 1. Search in right hand bone first
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand != null)
            {
                Transform s = hand.Find("syringe");
                if (s != null)
                {
                    syringeObject = s.gameObject;
                    return;
                }
            }

            // 2. Search anywhere in hierarchy (including inactive)
            var allTransforms = animator.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t.name == "syringe")
                {
                    syringeObject = t.gameObject;
                    return;
                }
            }
        }
    }
}
