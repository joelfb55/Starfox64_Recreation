using UnityEngine;

public abstract class Projectile : MonoBehaviour{
    [Header("Parametros Base")]
    [SerializeField] protected float speed = 130f;
    [SerializeField] protected float hitRadius = 0.4f;
    [SerializeField] protected float lifeTime = 2.5f;
    [SerializeField] protected int damage = 1;
    [SerializeField] protected LayerMask hitMask;

    protected Transform target;

    public float Speed => speed;


    protected virtual void Start(){
        Destroy(gameObject, lifeTime);
    }


    public void SetTarget(Transform lockTarget){
        target = lockTarget;
    }


    protected virtual void Update(){
        BeforeMove();

        float stepDistance = speed * Time.deltaTime;

        // Comprueba tramo que va a recorrer este frame
        if (Physics.SphereCast(transform.position, hitRadius, transform.forward, out RaycastHit hit, stepDistance, hitMask)){
            transform.position = hit.point;
            OnHit(hit);
            return;
        }

        transform.position += transform.forward * stepDistance;
    }


    protected virtual void BeforeMove(){
    }
    protected virtual void OnHit(RaycastHit hit){
        if (hit.collider.TryGetComponent(out IDamageable damageable)) damageable.TakeDamage(damage);
        Destroy(gameObject);
    }
}