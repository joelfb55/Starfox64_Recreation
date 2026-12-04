using UnityEngine;

public class CollisionController : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("TRIGGER ENTER");
        other.GetComponent<ShipStatusController>().TakeDamage(10);
    }
}
