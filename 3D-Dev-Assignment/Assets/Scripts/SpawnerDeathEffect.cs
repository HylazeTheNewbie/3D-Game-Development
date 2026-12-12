using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.VFX;
    
/// <summary>
/// Plays the spawner's one-shot shrink, subtle darkening, and blood scatter death sequence.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(HealthComponent))]
public sealed class SpawnerDeathEffect : MonoBehaviour
{
    [SerializeField] private HealthComponent health;
    [SerializeField] private Transform bloodScatterEffect;
    [SerializeField] private GameObject spawnerHealthBar;
    [Header("Death SFX")]
    [SerializeField] private AudioClip shrinkSound;
    [SerializeField] private AudioClip explosionSound;
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    [SerializeField, Range(0f, 1f)] private float deathSoundVolume = 1f;
    [Header("Death Reward")]
    [SerializeField] private GameObject ammoPickupPrefab;
    [SerializeField] private PlayerCombatHealth rewardPlayerHealth;
    [SerializeField, Min(1)] private int minimumDeathAmmoPickups = 7;
    [SerializeField, Min(1)] private int maximumDeathAmmoPickups = 10;
    [SerializeField, Range(0f, 1f)] private float deathHealMaxHealthPercent = 0.5f;
    [SerializeField, Min(0.05f)] private float shrinkAndBlackenDuration = 0.8f;
    [SerializeField, Range(0f, 1f)] private float darkeningAmount = 0.6f;
    [SerializeField, Min(0f)] private float effectCleanupDelay = 4f;

    private readonly List<RendererColor> rendererColors = new List<RendererColor>();
    private Vector3 initialScale;
    private bool deathSequenceStarted;
    private AudioSource deathAudioSource;

    private struct RendererColor
    {
        public Renderer renderer;
        public int materialIndex;
        public int colorPropertyId;
        public Color initialColor;
    }

    private void Awake()
    {
        if (health == null)
            health = GetComponent<HealthComponent>();

        deathAudioSource = GetComponent<AudioSource>();
        if (deathAudioSource == null)
            deathAudioSource = gameObject.AddComponent<AudioSource>();
        deathAudioSource.playOnAwake = false;
        deathAudioSource.loop = false;
        deathAudioSource.spatialBlend = 1f;
        deathAudioSource.minDistance = 5f;
        deathAudioSource.maxDistance = 35f;
        deathAudioSource.volume = 1f;
        if (sfxMixerGroup != null)
            deathAudioSource.outputAudioMixerGroup = sfxMixerGroup;

        initialScale = transform.localScale;

        if (bloodScatterEffect == null)
        {
            Transform child = transform.Find("bloodScatterVFX");
            if (child != null)
                bloodScatterEffect = child;
        }

        // Suppress the graph's automatic initial event. We send OnPlay explicitly
        // after the death transition, which keeps it death-only and one-shot.
        if (bloodScatterEffect != null)
        {
            VisualEffect visualEffect = bloodScatterEffect.GetComponent<VisualEffect>();
            if (visualEffect != null)
                visualEffect.initialEventName = string.Empty;
        }

        CacheRendererColors();

        // Keep the graph's OnPlay initial event from firing during scene startup.
        if (bloodScatterEffect != null)
            bloodScatterEffect.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (health != null)
            health.OnKilled += HandleKilled;
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnKilled -= HandleKilled;
    }

    private void HandleKilled(BloodyHell.Interface.DamageInfo _)
    {
        if (deathSequenceStarted)
            return;

        deathSequenceStarted = true;
        if (spawnerHealthBar != null)
            spawnerHealthBar.SetActive(false);

        if (shrinkSound != null)
            deathAudioSource.PlayOneShot(shrinkSound, deathSoundVolume);

        GrantDeathReward();

        if (bloodScatterEffect != null)
        {
            bloodScatterEffect.SetParent(null, true);
            bloodScatterEffect.position = transform.position;
        }

        StartCoroutine(PlayDeathSequence());
    }

    private void GrantDeathReward()
    {
        if (!rewardPlayerHealth)
            rewardPlayerHealth = FindFirstObjectByType<PlayerCombatHealth>();

        if (rewardPlayerHealth && rewardPlayerHealth.IsAlive)
            rewardPlayerHealth.Heal(rewardPlayerHealth.MaxHealth * deathHealMaxHealthPercent);

        if (!ammoPickupPrefab) return;

        int count = Random.Range(minimumDeathAmmoPickups, maximumDeathAmmoPickups + 1);
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * 3f;
            Vector3 origin = transform.position + new Vector3(offset.x, 100f, offset.y);
            Vector3 position = Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point + Vector3.up * 0.5f
                : transform.position + new Vector3(offset.x, 0.5f, offset.y);
            Instantiate(ammoPickupPrefab, position, Quaternion.identity);
        }
    }

    private IEnumerator PlayDeathSequence()
    {
        float duration = Mathf.Max(0.05f, shrinkAndBlackenDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, eased);
            ApplyBlackening(eased * darkeningAmount);
            yield return null;
        }

        transform.localScale = Vector3.zero;
        ApplyBlackening(darkeningAmount);

        if (explosionSound != null)
            deathAudioSource.PlayOneShot(explosionSound, deathSoundVolume);

        if (bloodScatterEffect != null)
        {
            bloodScatterEffect.gameObject.SetActive(true);
            VisualEffect visualEffect = bloodScatterEffect.GetComponent<VisualEffect>();
            if (visualEffect != null)
                visualEffect.SendEvent("OnPlay");
        }

        float cleanupElapsed = 0f;
        while (cleanupElapsed < effectCleanupDelay || (deathAudioSource != null && deathAudioSource.isPlaying))
        {
            cleanupElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (bloodScatterEffect != null)
            Destroy(bloodScatterEffect.gameObject);

        Destroy(gameObject);
    }

    private void CacheRendererColors()
    {
        rendererColors.Clear();
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer targetRenderer in renderers)
        {
            if (bloodScatterEffect != null &&
                (targetRenderer.transform == bloodScatterEffect || targetRenderer.transform.IsChildOf(bloodScatterEffect)))
                continue;

            Material[] materials = targetRenderer.sharedMaterials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                Material material = materials[materialIndex];
                if (material == null)
                    continue;

                string colorProperty = material.HasProperty("_BaseColor") ? "_BaseColor" :
                    material.HasProperty("_Color") ? "_Color" : null;
                if (colorProperty == null)
                    continue;

                rendererColors.Add(new RendererColor
                {
                    renderer = targetRenderer,
                    materialIndex = materialIndex,
                    colorPropertyId = Shader.PropertyToID(colorProperty),
                    initialColor = material.GetColor(colorProperty)
                });
            }
        }
    }

    private void ApplyBlackening(float amount)
    {
        var block = new MaterialPropertyBlock();
        foreach (RendererColor entry in rendererColors)
        {
            if (entry.renderer == null)
                continue;

            entry.renderer.GetPropertyBlock(block, entry.materialIndex);
            block.SetColor(entry.colorPropertyId, Color.Lerp(entry.initialColor, Color.black, amount));
            entry.renderer.SetPropertyBlock(block, entry.materialIndex);
            block.Clear();
        }
    }
}
