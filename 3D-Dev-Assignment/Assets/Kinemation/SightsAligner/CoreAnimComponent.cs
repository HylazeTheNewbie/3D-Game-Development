using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Kinemation.SightsAligner
{
    [Serializable]
    public struct DynamicBone
    {
        public Transform target;
        public Transform hintTarget;
        public GameObject obj;

        public void Retarget()
        {
            if (target == null || obj == null)
            {
                return;
            }

            obj.transform.position = target.position;
            obj.transform.rotation = target.rotation;
        }
    }

    public class CoreAnimComponent : MonoBehaviour
    {
        [Header("Rig")]
        [Tooltip("Doesn't use Target and Hint")]
        [SerializeField] private DynamicBone masterDynamic;
        [SerializeField] private DynamicBone rightHand;
        [SerializeField] private DynamicBone leftHand;

        [Tooltip("Used for mesh space calculations")]
        [SerializeField] private Transform rootBone;

        [Header("Blending")]
        [Range(0f, 1f)]
        public float aimLayerAlphaLoc = 0f;
        [Range(0f, 1f)]
        public float aimLayerAlphaRot = 0f;

        [Header("Tools")]
        public GunAimData aimData;
        [SerializeField] private Transform aimTarget;
        [SerializeField] private Animator animator;
        public bool aiming;

        private float _smoothAim;
        private (Vector3, Quaternion) _smoothAimPoint;

        public void SetAiming(bool isAiming)
        {
            aiming = isAiming;
        }

        private void Retarget()
        {
            if (masterDynamic.obj == null || aimData.pivotPoint == null) return;

            masterDynamic.obj.transform.position = aimData.pivotPoint.position;
            masterDynamic.obj.transform.rotation = aimData.pivotPoint.rotation;

            rightHand.Retarget();
            leftHand.Retarget();
        }

        private void ApplyProceduralLayer()
        {
            if (masterDynamic.obj == null || aimData.pivotPoint == null || aimTarget == null) return;

            var masterTransform = masterDynamic.obj.transform;
            _smoothAim = AnimToolkitLib.GlerpLayer(_smoothAim, aiming ? 1f : 0f, aimData.aimSpeed);

            Vector3 scopeAimLoc = Vector3.zero;
            Quaternion scopeAimRot = Quaternion.identity;

            if (aimData.aimPoint != null)
            {
                scopeAimRot = Quaternion.Inverse(aimData.pivotPoint.rotation) * aimData.aimPoint.rotation;
                scopeAimLoc = -aimData.pivotPoint.InverseTransformPoint(aimData.aimPoint.position);
            }

            if (!_smoothAimPoint.Item1.Equals(scopeAimLoc))
            {
                _smoothAimPoint.Item1 = AnimToolkitLib.Glerp(_smoothAimPoint.Item1, scopeAimLoc, aimData.aimSpeed);
            }

            if (!_smoothAimPoint.Item2.Equals(scopeAimRot))
            {
                _smoothAimPoint.Item2 = AnimToolkitLib.Glerp(_smoothAimPoint.Item2, scopeAimRot, aimData.aimSpeed);
            }

            Vector3 addAimLoc = aimData.target != null ? aimData.target.aimLoc : Vector3.zero;
            Quaternion addAimRot = (aimData.target != null ? aimData.target.aimRot : Quaternion.identity) * _smoothAimPoint.Item2;

            Vector3 baseLoc = masterTransform.position;
            Quaternion baseRot = masterTransform.rotation;

            AnimToolkitLib.MoveInBoneSpace(masterTransform, masterTransform, addAimLoc);
            masterTransform.rotation *= addAimRot;
            AnimToolkitLib.MoveInBoneSpace(masterTransform, masterTransform, _smoothAimPoint.Item1);

            addAimLoc = masterTransform.position;
            addAimRot = masterTransform.rotation;

            ApplyAiming(_smoothAimPoint.Item1, _smoothAimPoint.Item2);

            masterTransform.position = Vector3.Lerp(masterTransform.position, addAimLoc, aimLayerAlphaLoc);
            masterTransform.rotation = Quaternion.Slerp(masterTransform.rotation, addAimRot, aimLayerAlphaRot);

            masterTransform.position = Vector3.Lerp(baseLoc, masterTransform.position, _smoothAim);
            masterTransform.rotation = Quaternion.Slerp(baseRot, masterTransform.rotation, _smoothAim);
        }

        private void ApplyAiming(Vector3 loc, Quaternion rot)
        {
            if (aimData.aimPoint == null)
            {
                masterDynamic.obj.transform.position = aimTarget.position;
                masterDynamic.obj.transform.rotation = aimTarget.rotation;
                return;
            }

            Quaternion targetRot = aimTarget.rotation * Quaternion.Inverse(aimData.aimPoint.rotation) * masterDynamic.obj.transform.rotation;
            masterDynamic.obj.transform.rotation = targetRot;

            Vector3 pointOffset = aimTarget.position - aimData.aimPoint.position;
            masterDynamic.obj.transform.position += pointOffset;
        }

        private void ApplyIK()
        {
            if (rightHand.target != null && rightHand.obj != null && rightHand.target.parent != null && rightHand.target.parent.parent != null)
            {
                Transform lowerBone = rightHand.target.parent;
                AnimToolkitLib.SolveTwoBoneIK(lowerBone.parent, lowerBone, rightHand.target,
                    rightHand.obj.transform, rightHand.hintTarget, 1f, 1f, 1f);
            }

            if (leftHand.target != null && leftHand.obj != null && leftHand.target.parent != null && leftHand.target.parent.parent != null)
            {
                Transform lowerBone = leftHand.target.parent;
                AnimToolkitLib.SolveTwoBoneIK(lowerBone.parent, lowerBone, leftHand.target,
                    leftHand.obj.transform, leftHand.hintTarget, 1f, 1f, 1f);
            }
        }

        private void LateUpdate()
        {
            Retarget();
            ApplyProceduralLayer();
            ApplyIK();
        }

        public void CalculateAimData()
        {
            if (aimData.pivotPoint == null || aimTarget == null)
            {
                Debug.LogWarning("PivotPoint or AimTarget is missing!");
                return;
            }

            if (animator != null && animator.runtimeAnimatorController != null && aimData.target != null)
            {
                string stateName = !string.IsNullOrEmpty(aimData.target.stateName)
                    ? aimData.target.stateName
                    : (aimData.target.staticPose != null ? aimData.target.staticPose.name : string.Empty);

                if (!string.IsNullOrEmpty(stateName))
                {
                    int stateHash = Animator.StringToHash(stateName);
                    if (animator.HasState(0, stateHash))
                    {
                        animator.Play(stateHash, 0, 0f);
                        animator.Update(0f);
                    }
                }
            }

            if (aimData.target != null)
            {
                aimData.target.aimLoc = aimData.pivotPoint.InverseTransformPoint(aimTarget.position);
                aimData.target.aimRot = Quaternion.Inverse(aimData.pivotPoint.rotation) * aimTarget.rotation;

#if UNITY_EDITOR
                EditorUtility.SetDirty(aimData.target);
                AssetDatabase.SaveAssets();
#endif
                Debug.Log("Aim data calculated successfully without Animator errors!");
            }
        }

        public void SetupBones()
        {
            if (rootBone == null)
            {
                var root = transform.Find("rootBone");

                if (root != null)
                {
                    rootBone = root.transform;
                }
                else
                {
                    var bone = new GameObject("rootBone");
                    bone.transform.parent = transform;
                    rootBone = bone.transform;
                    rootBone.localPosition = Vector3.zero;
                    rootBone.localRotation = Quaternion.identity;
                }
            }

            var children = transform.GetComponentsInChildren<Transform>(true);

            bool foundRightHand = false;
            bool foundLeftHand = false;
            bool foundHead = false;

            foreach (var bone in children)
            {
                string lowerName = bone.name.ToLower();
                if (lowerName.Contains("ik") || lowerName.Contains("thumb") || lowerName.Contains("index")
                    || lowerName.Contains("middle") || lowerName.Contains("ring") || lowerName.Contains("pinky"))
                {
                    continue;
                }

                bool bLeftMatches = lowerName.EndsWith("lefthand") || lowerName.Contains("hand_l")
                                    || lowerName.Contains("hand l") || lowerName.Contains("l hand")
                                    || lowerName.Contains("l.hand") || lowerName.Contains("hand.l");
                if (!foundLeftHand && bLeftMatches)
                {
                    leftHand.target = bone;

                    if (leftHand.hintTarget == null && bone.parent != null)
                    {
                        leftHand.hintTarget = bone.parent.parent != null ? bone.parent.parent : bone.parent;
                    }

                    foundLeftHand = true;
                    continue;
                }

                bool bRightMatches = lowerName.EndsWith("righthand") || lowerName.Contains("hand_r")
                                     || lowerName.Contains("hand r") || lowerName.Contains("r hand")
                                     || lowerName.Contains("r.hand") || lowerName.Contains("hand.r");
                if (!foundRightHand && bRightMatches)
                {
                    rightHand.target = bone;

                    if (rightHand.hintTarget == null && bone.parent != null)
                    {
                        rightHand.hintTarget = bone.parent.parent != null ? bone.parent.parent : bone.parent;
                    }

                    foundRightHand = true;
                }

                if (!foundHead && lowerName.Contains("head") && !lowerName.Contains("headtop"))
                {
                    if (masterDynamic.obj == null)
                    {
                        var boneObject = bone.transform.Find("MasterIK");

                        if (boneObject != null)
                        {
                            masterDynamic.obj = boneObject.gameObject;
                        }
                        else
                        {
                            masterDynamic.obj = new GameObject("MasterIK");
                            masterDynamic.obj.transform.parent = bone;
                            masterDynamic.obj.transform.localPosition = Vector3.zero;
                            masterDynamic.obj.transform.localRotation = Quaternion.identity;
                        }
                    }

                    if (rightHand.obj == null)
                    {
                        var boneObject = masterDynamic.obj.transform.Find("RightHandIK");

                        if (boneObject != null)
                        {
                            rightHand.obj = boneObject.gameObject;
                        }
                        else
                        {
                            rightHand.obj = new GameObject("RightHandIK");
                        }

                        rightHand.obj.transform.parent = masterDynamic.obj.transform;
                        rightHand.obj.transform.localPosition = Vector3.zero;
                        rightHand.obj.transform.localRotation = Quaternion.identity;
                    }

                    if (leftHand.obj == null)
                    {
                        var boneObject = masterDynamic.obj.transform.Find("LeftHandIK");

                        if (boneObject != null)
                        {
                            leftHand.obj = boneObject.gameObject;
                        }
                        else
                        {
                            leftHand.obj = new GameObject("LeftHandIK");
                        }

                        leftHand.obj.transform.parent = masterDynamic.obj.transform;
                        leftHand.obj.transform.localPosition = Vector3.zero;
                        leftHand.obj.transform.localRotation = Quaternion.identity;
                    }

                    foundHead = true;
                }
            }

            bool bFound = foundRightHand && foundLeftHand && foundHead;
            Debug.Log(bFound ? "All bones are found!" : "Some bones are missing!");
        }

        public void Init(GunAimData data, Transform aimPoint)
        {
            aimData = data;
            aimData.aimPoint = aimPoint;

            if (aimData.pivotPoint != null && aimData.aimPoint != null)
            {
                _smoothAimPoint.Item2 = Quaternion.Inverse(aimData.pivotPoint.rotation) * aimData.aimPoint.rotation;
                _smoothAimPoint.Item1 = -aimData.pivotPoint.InverseTransformPoint(aimData.aimPoint.position);
            }
        }
    }
}