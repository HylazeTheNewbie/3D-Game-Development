using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PoisonScript : MonoBehaviour
{
    [Header("Poison Damage Settings")]
    public float damagePerTick = 10f;
    public float tickInterval = 1f;
    public bool damageOnEnter = true;
    public float lingerDuration = 0f;

    [Header("Audio Source Reference")]
    public AudioSource poisonAudioSource;
    public bool onlyPlayWhileAffected = false;

    private PlayerStateScript _trackedPlayer;
    private int _playerColliderCount;
    private float _nextDamageTime;
    private float _lingerEndTime;

    private void Reset()
    {
        poisonAudioSource = GetComponent<AudioSource>();
        if (poisonAudioSource != null)
        {
            poisonAudioSource.loop = true;
            poisonAudioSource.spatialBlend = 1f;
        }
    }

    private void Awake()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        if (colliders.Length == 0)
        {
            SphereCollider autoCol = gameObject.AddComponent<SphereCollider>();
            autoCol.isTrigger = true;
            autoCol.radius = 3f;
        }
        else
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].isTrigger = true;
            }
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;

        if (poisonAudioSource == null)
        {
            poisonAudioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        if (poisonAudioSource == null)
        {
            poisonAudioSource = GetComponent<AudioSource>();
        }

        if (onlyPlayWhileAffected)
        {
            StopLoopAudio();
        }
        else
        {
            StartLoopAudio();
        }
    }

    private void OnDisable()
    {
        _trackedPlayer = null;
        _playerColliderCount = 0;
        _lingerEndTime = 0f;
        StopLoopAudio();
    }

    private void Update()
    {
        if (_trackedPlayer == null) return;

        if (!_trackedPlayer.gameObject.activeInHierarchy || _trackedPlayer.currentHealth <= 0f)
        {
            _trackedPlayer = null;
            _playerColliderCount = 0;
            _lingerEndTime = 0f;
            if (onlyPlayWhileAffected)
            {
                StopLoopAudio();
            }
            return;
        }

        bool isInside = _playerColliderCount > 0;
        bool isLingering = !isInside && Time.time < _lingerEndTime;

        if (!isInside && !isLingering)
        {
            _trackedPlayer = null;
            if (onlyPlayWhileAffected)
            {
                StopLoopAudio();
            }
            return;
        }

        if (onlyPlayWhileAffected)
        {
            StartLoopAudio();
        }

        if (Time.time >= _nextDamageTime)
        {
            if (damagePerTick > 0f)
            {
                _trackedPlayer.TakeDamage(damagePerTick);
            }
            _nextDamageTime = Time.time + Mathf.Max(0.1f, tickInterval);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerStateScript state = FindPlayerState(other);
        if (state == null) return;

        _trackedPlayer = state;
        _playerColliderCount++;
        _lingerEndTime = 0f;

        if (onlyPlayWhileAffected)
        {
            StartLoopAudio();
        }

        if (_playerColliderCount == 1 && Time.time >= _nextDamageTime)
        {
            if (damageOnEnter && damagePerTick > 0f)
            {
                _trackedPlayer.TakeDamage(damagePerTick);
            }
            _nextDamageTime = Time.time + Mathf.Max(0.1f, tickInterval);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerStateScript state = FindPlayerState(other);
        if (state == null) return;

        _playerColliderCount = Mathf.Max(0, _playerColliderCount - 1);
        if (_playerColliderCount == 0)
        {
            if (lingerDuration > 0f)
            {
                _lingerEndTime = Time.time + lingerDuration;
            }
            else if (onlyPlayWhileAffected)
            {
                StopLoopAudio();
            }
        }
    }

    private void StartLoopAudio()
    {
        if (poisonAudioSource == null || poisonAudioSource.clip == null) return;

        poisonAudioSource.loop = true;
        if (!poisonAudioSource.isPlaying)
        {
            poisonAudioSource.Play();
        }
    }

    private void StopLoopAudio()
    {
        if (poisonAudioSource != null && poisonAudioSource.isPlaying)
        {
            poisonAudioSource.Stop();
        }
    }

    private PlayerStateScript FindPlayerState(Collider other)
    {
        PlayerStateScript state = other.GetComponentInParent<PlayerStateScript>();
        if (state != null) return state;

        bool isPlayerCollider =
            other.GetComponentInParent<CharacterController>() != null ||
            other.GetComponentInParent<ProceduralFPSWeaponScript>() != null ||
            other.CompareTag("Player") ||
            other.transform.root.CompareTag("Player");

        if (!isPlayerCollider) return null;

        state = other.transform.root.GetComponentInChildren<PlayerStateScript>(true);
        if (state != null) return state;

        return FindFirstObjectByType<PlayerStateScript>();
    }
}