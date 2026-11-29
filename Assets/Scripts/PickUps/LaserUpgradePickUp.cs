using UnityEngine;

public class LaserUpgradePickup : PickupBase{
    protected override void ApplyEffect(GameObject player){
        ShipShooterController shooter = player.GetComponentInChildren<ShipShooterController>(); // Tmb se podria hacer por instance
        if (shooter != null) shooter.UpgradeLaser();
    }
}