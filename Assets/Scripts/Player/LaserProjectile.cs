using UnityEngine;

public class LaserProjectile : MonoBehaviour{
    [Header("Parametros")]
    [SerializeField] private float speed = 130f;
    [SerializeField] private float hitRadius = 0.4f; // Grosor láser
    [SerializeField] private float lifeTime = 2.5f;
    [SerializeField] private int damage = 1;
    [SerializeField] private LayerMask hitMask;

    private void Start() {
        Destroy(gameObject, lifeTime); // (obj, time)
    }

    private void Update() {
        float stepDistance = speed * Time.deltaTime;

        // Comprueba tramo que va a recorrer este frame
        if (Physics.SphereCast(transform.position, hitRadius, transform.forward, out RaycastHit hit, stepDistance, hitMask)) {
            transform.position = hit.point;

            if (hit.collider.TryGetComponent(out IDamageable target)) target.TakeDamage(damage);

            Destroy(gameObject);
            return;
        }

        transform.position += transform.forward * stepDistance;
    }
}
