using System;
using UnityEngine;

public class ShipStatusController : MonoBehaviour, IDamageable{
    public static ShipStatusController Instance {get; private set;}

    // Eventos para UI
    public event EventHandler<float> OnShieldChanged; // %
    public event EventHandler<int> OnLivesChanged;
    public event EventHandler<int> OnBombsChanged;
    public event EventHandler OnPlayerDied;
    
    [Header("Parametros")]
    [SerializeField] private int maxLives = 3;
    [SerializeField] private float maxShield = 100f;
    [SerializeField] private int maxBombs = 3;
    [SerializeField] private float invulnerableDuration = 1.5f;

    private int currentLives;
    private float currentShield;
    private int currentBombs;
    private float invulnerableTimer;
    
    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    private void Start(){
        Debug.Log("START");
        currentLives = maxLives;
        currentShield = maxShield;
        currentBombs = maxBombs;

        OnLivesChanged?.Invoke(this, currentLives);
        OnShieldChanged?.Invoke(this, currentShield / maxShield);
        OnBombsChanged?.Invoke(this, currentBombs);
    }
    private void Update(){
        if (invulnerableTimer > 0f) invulnerableTimer -= Time.deltaTime;
    }

    public void HealShield(float amount){
        currentShield = Mathf.Min(maxShield, currentShield + amount);
        OnShieldChanged?.Invoke(this, currentShield / maxShield);
    }
    public void TakeDamage(int damage){
        if (invulnerableTimer > 0f || currentLives <= 0) return;

        currentShield = Mathf.Max(0f, currentShield - damage);
        invulnerableTimer = invulnerableDuration;
        OnShieldChanged?.Invoke(this, currentShield / maxShield);

        if (currentShield <= 0f) LoseLife();
    }
    private void LoseLife(){
        currentLives--;
        OnLivesChanged?.Invoke(this, currentLives);

        if(currentLives <= 0){
            OnPlayerDied?.Invoke(this, EventArgs.Empty);
            // Aqui puedes avisar a GameManager o asi bro para el Game Over o reiniciar
        }else{ // Esto puedes pasarlo a una funcion restart o asi
            currentShield = maxShield;
            OnShieldChanged?.Invoke(this, 1f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log("COLLISION ENTER");
    }

    /*
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("TRIGGER ENTER");
        TakeDamage(10);
    }
    */

    public bool TryUseBomb(){
        if (currentBombs <= 0) return false;

        currentBombs--;
        OnBombsChanged?.Invoke(this, currentBombs);
        return true;
    }
    public void AddBomb(int amount){
        currentBombs = Mathf.Min(maxBombs, currentBombs + amount);
        OnBombsChanged?.Invoke(this, currentBombs);
    }
    public void AddLife(int amount){
        currentLives += amount;
        OnLivesChanged?.Invoke(this, currentLives);
    }
}
