using UnityEngine;

public class ChargedLaser : Projectile{
    [Header("Parametros Disparo Cargado")]
    [SerializeField] private float splashRadius = 4.5f;

    protected override void BeforeMove(){
        if (target != null && target.gameObject.activeInHierarchy){
            Vector3 dirToTarget = (target.position - transform.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(dirToTarget);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 360f * Time.deltaTime);
        }
    }
    protected override void OnHit(RaycastHit hit){
        Collider[] hits = Physics.OverlapSphere(transform.position, splashRadius, hitMask);
        foreach (Collider col in hits){
            if (col.TryGetComponent(out IDamageable damageable)){
                damageable.TakeDamage(damage);
            }
        }

        Destroy(gameObject);
    }
}