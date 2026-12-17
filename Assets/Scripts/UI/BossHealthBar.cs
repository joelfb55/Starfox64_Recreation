using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private BossBrain boss;
    [SerializeField] private GameObject bar;
    [SerializeField] private Image fill;

    private void Update()
    {
        bool visible = boss != null && boss.gameObject.activeInHierarchy;
        if (bar.activeSelf != visible) bar.SetActive(visible);
        if (visible) fill.fillAmount = boss.HealthPercent;
    }
}
