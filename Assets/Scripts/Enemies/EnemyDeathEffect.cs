using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class EnemyDeathEffect : MonoBehaviour
{
    [Header("Size")]
    [Min(0.01f)] public float effectScale = 1f;

    [Header("Lifetime")]
    [Min(0.05f)] public float lifetime = 1.5f;

    public bool waitForAudioToFinish = true;

    public bool destroyWhenFinished = true;

    [Header("Playback")]
    public bool playOnStart = true;

    public ParticleSystem[] particleSystems;

    [Header("Audio (optional)")]
    public AudioClip deathClip;
    [Range(0f, 1f)] public float volume = 0.8f;
    [Range(0f, 0.5f)] public float pitchVariation = 0.1f;

    public bool HasPlayed { get; private set; }

    AudioSource audioSource;
    float[] baseSize;
    float[] baseSpeed;
    float[] baseRadius;
    bool initialized;

    public static EnemyDeathEffect Spawn(EnemyDeathEffect prefab, Vector3 position, float scale = -1f)
    {
        if (prefab == null) return null;

        EnemyDeathEffect fx = Instantiate(prefab, position, Quaternion.identity);
        if (scale > 0f) fx.effectScale = scale;
        fx.PlayEffect();
        return fx;
    }

    void Awake()
    {
        Init();
    }

    void Start()
    {
        if (playOnStart && !HasPlayed) PlayEffect();
    }

    void Init()
    {
        if (initialized) return;
        initialized = true;

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (particleSystems == null || particleSystems.Length == 0)
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);

        int count = particleSystems.Length;
        baseSize = new float[count];
        baseSpeed = new float[count];
        baseRadius = new float[count];

        for (int i = 0; i < count; i++)
        {
            ParticleSystem ps = particleSystems[i];
            if (ps == null) continue;

            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Local;
            baseSize[i] = main.startSizeMultiplier;
            baseSpeed[i] = main.startSpeedMultiplier;

            ParticleSystem.ShapeModule shape = ps.shape;
            baseRadius[i] = shape.radius;
        }
    }

    public void ApplyScale()
    {
        Init();

        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem ps = particleSystems[i];
            if (ps == null) continue;

            ParticleSystem.MainModule main = ps.main;
            main.startSizeMultiplier = baseSize[i] * effectScale;
            main.startSpeedMultiplier = baseSpeed[i] * effectScale;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.radius = baseRadius[i] * effectScale;
        }
    }

    public void PlayEffect()
    {
        Init();
        HasPlayed = true;
        ApplyScale();

        foreach (ParticleSystem ps in particleSystems)
        {
            if (ps == null) continue;
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(false);
        }

        float audioDuration = 0f;
        if (deathClip != null)
        {
            audioSource.Stop();
            audioSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            audioSource.PlayOneShot(deathClip, volume);
            audioDuration = deathClip.length / Mathf.Max(0.01f, Mathf.Abs(audioSource.pitch));
        }

        if (destroyWhenFinished)
        {
            float total = waitForAudioToFinish ? Mathf.Max(lifetime, audioDuration) : lifetime;
            CancelInvoke(nameof(Finish));
            Invoke(nameof(Finish), total);
        }
    }

    void Finish()
    {
        Destroy(gameObject);
    }

    void OnValidate()
    {
        if (Application.isPlaying && initialized) ApplyScale();
    }
}
