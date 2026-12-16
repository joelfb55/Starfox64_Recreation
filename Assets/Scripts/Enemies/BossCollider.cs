using UnityEngine;


public class BossColider : MonoBehaviour, IDamageable
{
    [SerializeField] private int contactDamage = 10;

    private BossBrain boss;

    private void Awake()
    {
        boss = GetComponentInParent<BossBrain>();
    }

    public void TakeDamage(int damage)
    {
        if (boss != null) boss.TakeDamage(damage);
    }

    private void OnTriggerEnter(Collider other)
    {

        ShipStatusController ship = other.GetComponentInParent<ShipStatusController>();
        if (ship == null) return;

        ship.TakeDamage(contactDamage);
    }
}