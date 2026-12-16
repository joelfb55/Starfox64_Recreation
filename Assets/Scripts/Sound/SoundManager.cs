using UnityEngine;
using UnityEngine.SceneManagement;

public class SoundManager : MonoBehaviour{
    public static SoundManager Instance { get; private set; }

    private AudioSource musicSource;
    private AudioSource sfxSource;

    private float musicVolume = 1f;
    private float sfxVolume = 1f;


    private void Awake(){
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        sfxSource = gameObject.AddComponent<AudioSource>();

        musicSource.loop = true;

        // Cargar prefs.
        musicVolume = PlayerPrefs.GetFloat("SF64_VolMusic", 10f) / 10f;
        sfxVolume = PlayerPrefs.GetFloat("SF64_VolSE", 10f) / 10f;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDestroy(){
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode){
        StopMusic();
    }


    public void PlaySFX(SoundData sound){
        if (sound == null) return;
        AudioClip clip = sound.GetClip();
        if (clip == null) return;

        sfxSource.PlayOneShot(clip, sound.Volume * sfxVolume);
    }
    public void PlayMusic(SoundData music){
        if (music == null) return;
        AudioClip clip = music.GetClip();
        if (clip == null || musicSource.clip == clip) return;

        musicSource.clip = clip;
        musicSource.volume = music.Volume * musicVolume;
        musicSource.loop = music.Loop;
        musicSource.Play();
    }

    public void StopMusic(){
        musicSource.Stop();
        musicSource.clip = null;
    }

    // *Se podria hacer con AudioSource.PlayClipAtPoint -> he investigado y parece asi como esta se puede llegar a usar un mixer y mas cosas que no permite esa llamada sola
    public void PlaySFXAtPosition(SoundData sound, Vector3 position){ 
        if (sound == null) return;
        AudioClip clip = sound.GetClip();
        if (clip == null) return;

        GameObject tempAudio = new GameObject("TempSFX_" + sound.name);
        tempAudio.transform.position = position;

        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = sound.Volume * sfxVolume;
        source.spatialBlend = 1f;
        source.Play();

        Destroy(tempAudio, clip.length);
    }


    public void SetMusicVolume(float value){
        musicVolume = Mathf.Clamp01(value); // Queda en [0,1]
        musicSource.volume = musicVolume;
    }
    public void SetSFXVolume(float value){
        sfxVolume = Mathf.Clamp01(value); // Queda en [0,1]
    }
}
