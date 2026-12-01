using UnityEngine;

public class SmartBomb : Projectile{
    [Header("Referencias")]
    [SerializeField] private GameObject bombVisual;
    [SerializeField] private Transform explosionVisual;

    [Header("Parametros Bomba")]
    [SerializeField] private float turnSpeed = 320f;
    [SerializeField] private float explosionRadius = 12f;
    [SerializeField] private float startExplosionScale = 0.5f;
    [SerializeField] private float explosionDuration = 0.35f;

    private float lifeTimer;
    private float explosionTimer;
    private bool hasDetonated;


    private void Awake(){
        if (explosionVisual != null){
            explosionVisual.localScale = Vector3.zero;
            explosionVisual.gameObject.SetActive(false);
        }
    }
    protected override void Start(){
        // No llamamos a base.Start() para controlar la destruccion tras expandir la esfera 3D
    }


    protected override void Update(){
        if (hasDetonated){
            explosionTimer += Time.deltaTime;
            float t = Mathf.Clamp01(explosionTimer / explosionDuration);
            float currentScale = Mathf.Lerp(startExplosionScale, explosionRadius * 2f, t);

            if (explosionVisual != null){
                explosionVisual.localScale = Vector3.one * currentScale;
            }

            if (t >= 1f){
                Destroy(gameObject);
            }
            return;
        }

        lifeTimer += Time.deltaTime;
        if (lifeTimer >= lifeTime){
            Detonate();
            return;
        }

        base.Update();
    }


    protected override void BeforeMove(){
        if (target != null && target.gameObject.activeInHierarchy){
            Vector3 dirToTarget = (target.position - transform.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(dirToTarget);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }
    }
    protected override void OnHit(RaycastHit hit){
        Detonate();
    }


    private void Detonate(){
        if (hasDetonated) return;
        hasDetonated = true;

        if (bombVisual != null) bombVisual.SetActive(false);

        if (explosionVisual != null){
            explosionVisual.localScale = Vector3.one * startExplosionScale;
            explosionVisual.gameObject.SetActive(true);
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius, hitMask);
        foreach (Collider col in hits){
            if (col.TryGetComponent(out IDamageable damageable)){
                damageable.TakeDamage(damage);
            }
        }
    }
    private void OnDrawGizmos(){
        Gizmos.color = new Color(1f, 0.35f, 0f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }

}