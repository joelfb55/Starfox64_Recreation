using UnityEngine;

[DisallowMultipleComponent]
public class EnemyDeathEffect : MonoBehaviour
{
    [Header("Size")]
    [Min(0.01f)] public float effectScale = 1f;

    [Header("Lifetime")]
    [Min(0.05f)] public float lifetime = 1.5f;

    [Header("Sonido")]
    [SerializeField] private SoundData explosionSound;

    static int lastSoundFrame = -1;

    void Start()
    {
        PlaySound();

        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.startSizeMultiplier *= effectScale;
            main.startSpeedMultiplier *= effectScale;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.radius *= effectScale;

            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(false);
        }

        Destroy(gameObject, lifetime);
    }

    void PlaySound()
    {
        if (SoundManager.Instance == null || lastSoundFrame == Time.frameCount) return;
        lastSoundFrame = Time.frameCount;
        SoundManager.Instance.PlaySFX(explosionSound);
    }
}
