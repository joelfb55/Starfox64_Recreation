using UnityEngine;

public class BossEntry : MonoBehaviour
{
    public SoundData bossMusic;

    public GameObject boss;

    private bool triggered;

    private void Update()
    {
        if (triggered) return;

        ShipMovementController ship = ShipMovementController.Instance;
        if (ship == null || ship.transform.position.z < transform.position.z) return;

        triggered = true;
        boss.SetActive(true);
        if (FogController.Instance != null) FogController.Instance.EnterBoss();
        SoundManager.Instance.StopMusic();
        SoundManager.Instance.PlayMusic(bossMusic);
    }

    public bool ResetEntry()
    {
        if (!triggered) return false;

        triggered = false;
        if (boss.TryGetComponent(out BossBrain brain)) brain.ResetFight();
        else boss.SetActive(false);
        if (FogController.Instance != null) FogController.Instance.ExitBoss();
        return true;
    }
}
