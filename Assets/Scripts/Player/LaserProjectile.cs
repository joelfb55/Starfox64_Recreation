using UnityEngine;

public class LaserProjectile : Projectile{
    protected override void OnHit(RaycastHit hit){
        if (hit.collider.TryGetComponent(out ShipMovementController ship) && ship.IsRolling){
            transform.forward = Vector3.Reflect(transform.forward, hit.normal);
            return;
        }

        base.OnHit(hit);
    }
}