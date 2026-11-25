using UnityEngine;

[CreateAssetMenu(fileName = "NewSound", menuName = "Audio/Sound Data")]
public class SoundData : ScriptableObject {
    [Header("Referencias")]
    [SerializeField] private AudioClip[] clips;

    [Header("Parametros")]
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField, Range(0.5f, 1.5f)] private float pitch = 1f;
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0f;
    [SerializeField] private bool loop = false;


    public AudioClip[] Clips{
        get => clips;
        set => clips = value;
    }
    public float Volume{
        get => volume;
        set => volume = Mathf.Clamp01(value);
    }
    public float Pitch{
        get => pitch;
        set => pitch = Mathf.Clamp(value, 0.5f, 1.5f);
    }
    public float PitchVariation{
        get => pitchVariation;
        set => pitchVariation = Mathf.Clamp(value, 0f, 0.3f);
    }
    public bool Loop{
        get => loop;
        set => loop = value;
    }


    public AudioClip GetClip(){
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }
    public float GetPitch(){
        if (pitchVariation <= 0f) return pitch;
        return pitch + Random.Range(-pitchVariation, pitchVariation);
    }
}