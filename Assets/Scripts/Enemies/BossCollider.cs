using UnityEngine;


public class BossColider : MonoBehaviour
{
    [SerializeField] private int contactDamage = 10;

    private void OnTriggerEnter(Collider other)
    {

        ShipStatusController ship = other.GetComponentInParent<ShipStatusController>();
        if (ship == null) return;

        ship.TakeDamage(contactDamage);
    }
}