using UnityEngine;

public class SmartBomb : Projectile{
    [Header("Referencias")]
    [SerializeField] private GameObject bombVisual;
    [SerializeField] private Transform explosionVisual;

    [Header("Parametros Bomba")]
    [SerializeField] private float explosionRadius = 12f;
    [SerializeField] private LayerMask scenarioMask = 1;

    [Header("Sonido")]
    [SerializeField] private SoundData bombShoot;
    [SerializeField] private SoundData bombExplode;

    private float timer;
    private bool hasDetonated;


    private void Awake(){
        if (explosionVisual != null){
            explosionVisual.localScale = Vector3.zero;
            explosionVisual.gameObject.SetActive(false);
        }
    }
    protected override void Start(){
        // No llamamos a base.Start() para controlar la destruccion tras expandir la esfera 3D
        SoundManager.Instance.PlaySFX(bombShoot);
    }


    protected override void Update(){
        timer += Time.deltaTime;

        if (hasDetonated){
            if (explosionVisual != null){
                explosionVisual.localScale = Vector3.one * Mathf.Lerp(2f, explosionRadius * 2f, timer);
            }

            if (timer >= 1f){
                Destroy(gameObject);
            }
            return;
        }

        if (timer >= lifeTime || HasHitScenario()){
            Detonate();
            return;
        }

        base.Update();
    }


    protected override void BeforeMove(){
        if (target != null && target.gameObject.activeInHierarchy){
            Vector3 dirToTarget = (target.position - transform.position).normalized;
            Quaternion targetRot = Quaternion.LookRotation(dirToTarget);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 320f * Time.deltaTime);
        }
    }
    protected override void OnHit(RaycastHit hit){
        Detonate();
    }


    private bool HasHitScenario(){
        if (transform.position.y <= hitRadius) return true;
        if (!ShipMovementController.Instance.IsInBoss && TunnelLimits.Instance != null && !TunnelLimits.Instance.Contains(transform.position)) return true;

        RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, transform.forward, speed * Time.deltaTime, scenarioMask);
        foreach (RaycastHit hit in hits){
            if (hit.collider.TryGetComponent(out CollisionController _)) return true;
        }
        return false;
    }
    private void Detonate(){
        if (hasDetonated) return;
        hasDetonated = true;
        timer = 0f;
        SoundManager.Instance.PlaySFX(bombExplode);
        if (bombVisual != null) bombVisual.SetActive(false);

        if (explosionVisual != null){
            explosionVisual.localScale = Vector3.one * 2f;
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