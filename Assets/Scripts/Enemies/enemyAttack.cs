using UnityEngine;

public class enemyAttack : MonoBehaviour
{
    public float speed = 30f;
    public float lifetime = 5f;
    public int damage = 1;

    void Start() => Destroy(gameObject, lifetime);

    void Update()
    {
        transform.position += transform.forward * speed * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<ShipStatusController>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}