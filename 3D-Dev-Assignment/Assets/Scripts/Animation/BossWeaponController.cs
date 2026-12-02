using UnityEngine;

namespace BloodyHell
{
    /// <summary>
    /// Controls boss weapon visibility. Ensures syringe is hidden by default
    /// and provides direct toggle methods for animation events or behaviours.
    /// </summary>
    public class BossWeaponController : MonoBehaviour
    {
        [Tooltip("Reference to the syringe weapon attached to the hand bone.")]
        [SerializeField] private GameObject syringe;

        public GameObject Syringe => syringe;

        private void Awake()
        {
            if (syringe == null)
            {
                var allTransforms = GetComponentsInChildren<Transform>(true);
                foreach (var t in allTransforms)
                {
                    if (t.name == "syringe")
                    {
                        syringe = t.gameObject;
                        break;
                    }
                }
            }

            // Hide weapon by default until attack animation triggers it
            SetSyringeActive(false);
        }

        public void SetSyringeActive(bool active)
        {
            if (syringe != null)
            {
                syringe.SetActive(active);
            }
        }

        // Animation Event hooks if needed
        public void ShowSyringe() => SetSyringeActive(true);
        public void HideSyringe() => SetSyringeActive(false);
    }
}
