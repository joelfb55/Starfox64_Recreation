using UnityEngine;

[CreateAssetMenu(fileName = "NewSound", menuName = "Audio/Sound Data")]
public class SoundData : ScriptableObject {
    [Header("Referencias")]
    [SerializeField] private AudioClip[] clips;

    [Header("Parametros")]
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private bool loop = false;


    public float Volume => volume;
    public bool Loop => loop;


    public AudioClip GetClip(){
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }
}
