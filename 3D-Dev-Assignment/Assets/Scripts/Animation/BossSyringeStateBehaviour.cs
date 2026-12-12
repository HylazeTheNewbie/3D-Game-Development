using UnityEngine;

namespace BloodyHell
{
    /// <summary>
    /// Shows the syringe in the stab state and hides it in locomotion or recovery.
    /// </summary>
    public sealed class BossSyringeStateBehaviour : StateMachineBehaviour
    {
        private GameObject syringeObject;
        private Transform syringeTransform;
        private Transform playerTarget;
        private Quaternion authoredLocalRotation;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            FindSyringe(animator);
            if (!playerTarget && GameObject.Find("Player"))
                playerTarget = GameObject.Find("Player").transform;
            if (syringeObject)
            {
                authoredLocalRotation = syringeTransform.localRotation;
                syringeObject.SetActive(stateInfo.IsName("bossStabbingAnim"));
            }
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (!stateInfo.IsName("bossStabbingAnim") || !syringeTransform)
                return;

            if (!playerTarget)
                return;

            Vector3 direction = playerTarget.position - syringeTransform.position;
            if (direction.sqrMagnitude > 0.001f)
                syringeTransform.rotation = Quaternion.LookRotation(direction.normalized, animator.transform.up);
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (stateInfo.IsName("bossStabbingAnim") && syringeObject)
            {
                if (syringeTransform)
                    syringeTransform.localRotation = authoredLocalRotation;
                syringeObject.SetActive(false);
            }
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
            syringeTransform = syringe;
        }
    }
}
