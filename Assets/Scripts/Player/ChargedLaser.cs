using UnityEngine;

public class ChargedLaser : Projectile{
    [Header("Referencias")]
    [SerializeField] private GameObject explosionEffectPrefab;

    [Header("Parametros Disparo Cargado")]
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float splashRadius = 4.5f;


    protected override void BeforeMove(){
        if (target != null && target.gameObject.activeInHierarchy){
            Vector3 dirToTarget = (target.position - transform.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(dirToTarget);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }
    }
    protected override void OnHit(RaycastHit hit){
        if (explosionEffectPrefab != null){
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, splashRadius, hitMask);
        foreach (Collider col in hits){
            if (col.TryGetComponent(out IDamageable damageable)){
                damageable.TakeDamage(damage);
            }
        }

        Destroy(gameObject);
    }
}