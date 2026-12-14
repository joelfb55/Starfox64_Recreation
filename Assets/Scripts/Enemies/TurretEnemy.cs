using UnityEngine;

public class TurretEnemy : EnemyBase
{
    [Header("Paràmetres")]
    [SerializeField] private int turretRotationSpeed;

    [Header("Disparo")]
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform muzzle;              
    [SerializeField] private float fireRate = 1.5f;          
    [SerializeField] private float shootRange = 80f;
    [SerializeField] private float aimTolerance = 10f;       
    [SerializeField] private float spreadAngle = 0f;         

    private ShipMovementController ship;
    private float nextFireTime;

    protected override void Start()
    {
        base.Start();
        FindShip();
    }

    private void FindShip()
    {
        ship = ShipMovementController.Instance != null
            ? ShipMovementController.Instance
            : FindAnyObjectByType<ShipMovementController>();
    }

    private void Update()
    {
        if (ship == null)
        {
            FindShip();
            if (ship == null) return;
        }

        Transform shipContainer = ship.transform;

       
        Vector3 toTarget = shipContainer.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(-toTarget, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, turretRotationSpeed * Time.deltaTime);
        }

        
        TryShoot(shipContainer);
    }

    private void TryShoot(Transform target)
    {
        if (projectilePrefab == null || muzzle == null) return;
        if (Time.time < nextFireTime) return;

        Vector3 toShip = target.position - muzzle.position;
        if (toShip.magnitude > shootRange) return;

   
        Vector3 barrelFlat = muzzle.forward; barrelFlat.y = 0f;
        Vector3 toShipFlat = toShip;         toShipFlat.y = 0f;
        if (Vector3.Angle(barrelFlat, toShipFlat) > aimTolerance) return;

        Shoot(toShip.normalized);
        nextFireTime = Time.time + 1f / fireRate;
    }

    private void Shoot(Vector3 direction)
    {
        Quaternion rot = Quaternion.LookRotation(direction);

        if (spreadAngle > 0f)
        {
            rot *= Quaternion.Euler(
                Random.Range(-spreadAngle, spreadAngle),
                Random.Range(-spreadAngle, spreadAngle),
                0f);
        }

        Instantiate(projectilePrefab, muzzle.position, rot);
    }

    protected override void OnDamaged()
    {
        Debug.Log($"{gameObject.name} golpeado. Vida restante: {currentHealth}");
    }

    protected override void Die()
    {
        Debug.Log($"{gameObject.name} destruido");
        base.Die();
    }
}