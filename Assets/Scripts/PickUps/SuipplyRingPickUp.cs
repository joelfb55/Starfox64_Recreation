using UnityEngine;

public class SupplyRingPickup : PickupBase{
    protected override void ApplyEffect(GameObject player){
        player.GetComponent<ShipStatusController>().IncreaseShield(10);
    }
}