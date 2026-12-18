using System;
using UnityEngine;

public abstract class EnemyBase : MonoBehaviour, IDamageable{
    [Serializable]
    public struct DropEntry{
        public GameObject pickupPrefab;
        [Min(0f)] public float weight; // Mayor peso = + prob relativa
    }

    [Header("Referencias Super Clase")]
    [SerializeField] private DropEntry[] dropTable;

    [Space]
    [SerializeField] private GameObject explosionPrefab;

    [Header("Parametros Super Clase")]
    [SerializeField] protected float maxHealth = 3f;
    [Range(0f, 1f)] [SerializeField] private float dropChance = 0.4f;

    protected float currentHealth;
    private bool isDead = false;

    public event Action<int> OnHit;

    protected virtual int ScorePoints => 10;


    protected virtual void Start(){
        currentHealth = maxHealth;
    }


    private void TryDropPickup(){
        if (dropTable == null || dropTable.Length == 0) return;
        if (dropChance <= 0f || UnityEngine.Random.value > dropChance) return; // No suelta nada

        // Ruleta por Peso
        float totalWeight = 0f;
        for (int i = 0; i < dropTable.Length; i++){
            if (dropTable[i].pickupPrefab != null && dropTable[i].weight > 0f){
                totalWeight += dropTable[i].weight;
            }
        }

        if (totalWeight <= 0f) return;

        float randomRoll = UnityEngine.Random.Range(0f, totalWeight);
        float cumulativeWeight = 0f;

        for (int i = 0; i < dropTable.Length; i++){
            if (dropTable[i].pickupPrefab == null || dropTable[i].weight <= 0f) continue;

            cumulativeWeight += dropTable[i].weight;
            if (randomRoll <= cumulativeWeight){
                Instantiate(dropTable[i].pickupPrefab, transform.position, Quaternion.identity);
                return;
            }
        }
    }
    public virtual void TakeDamage(int damage){
        if (isDead) return;

        OnHit?.Invoke(damage);
        currentHealth -= damage;
        OnDamaged();

        if (currentHealth <= 0f) Die();
    }
    protected virtual void OnDamaged(){ }
    protected virtual void Die(){
        if (isDead) return;
        isDead = true;

        if (explosionPrefab != null){
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        if (ShipStatusController.Instance != null) ShipStatusController.Instance.AddScore(ScorePoints);
        TryDropPickup();
        gameObject.SetActive(false);
    }
    public void ResetEnemy(){
        currentHealth = maxHealth;
        if (!isDead) return;
        isDead = false;
        gameObject.SetActive(true);
    }
}