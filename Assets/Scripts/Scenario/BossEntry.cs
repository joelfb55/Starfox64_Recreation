using UnityEngine;

public class BossEntry : MonoBehaviour
{
    [SerializeField] private float xMovLimitLow;
    [SerializeField] private float xMovLimitHigh;
    [SerializeField] private float yMovLimitLow;
    [SerializeField] private float yMovLimitHigh;

    public SoundData bossMusic;

    public GameObject boss;

    private void OnTriggerEnter(Collider other)
    {
        boss.SetActive(true);
        RenderSettings.fogEndDistance = 800f; 
        SoundManager.Instance.StopMusic();
        SoundManager.Instance.PlayMusic(bossMusic);
    }
}
