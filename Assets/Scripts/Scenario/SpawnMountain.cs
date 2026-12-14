using UnityEngine;

public class SpawnMountain : MonoBehaviour
{
    [Header("Refs")]
    public GameObject mountain;
    //public GameObject margins;

    private void OnTriggerEnter(Collider other)
    {
        mountain.SetActive(true);
        other.GetComponent<ShipMovementController>().EnterBoss();
        
        //margins.SetActive(true);
    }
}
