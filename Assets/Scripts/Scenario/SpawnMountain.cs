using UnityEngine;

public class SpawnMountain : MonoBehaviour
{
    [Header("Refs")]
    public GameObject mountain;
    //public GameObject margins;

    private bool triggered;
    private bool mountainWasActive;

    private void Update()
    {
        if (triggered) return;

        ShipMovementController ship = ShipMovementController.Instance;
        if (ship == null || ship.transform.position.z < transform.position.z) return;

        triggered = true;
        ship.EnterBoss();
        if (mountain != null){
            mountainWasActive = mountain.activeSelf;
            mountain.SetActive(true);
        }
        
        //margins.SetActive(true);
    }

    public void ResetSpawn()
    {
        if (!triggered) return;

        triggered = false;
        if (ShipMovementController.Instance != null) ShipMovementController.Instance.ExitBoss();
        if (mountain != null) mountain.SetActive(mountainWasActive);
    }
}
