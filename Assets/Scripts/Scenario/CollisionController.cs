using UnityEngine;

public class CollisionController : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out ShipStatusController ship)) ship.TakeDamage(20);
    }
}
