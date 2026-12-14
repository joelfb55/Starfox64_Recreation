using UnityEngine;

public class BombPickup : PickupBase{
    protected override void ApplyEffect(GameObject player){
        player.GetComponent<ShipStatusController>().AddBomb(1);
    }
}