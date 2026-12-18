using System;
using UnityEngine;

public class ShipStatusController : MonoBehaviour, IDamageable{
    public static ShipStatusController Instance {get; private set;}
    public static int FinalScore {get; private set;}

    // Eventos para UI
    public event EventHandler<float> OnShieldChanged; // %
    public event EventHandler<int> OnLivesChanged;
    public event EventHandler<int> OnBombsChanged;
    public event EventHandler<int> OnScoreChanged;
    public event EventHandler OnLifeLost;
    public event EventHandler OnPlayerDied;

    [Header("Referencias")]
    [SerializeField] private GameObject explosionPrefab;

    [Header("Parametros")]
    [SerializeField] private int maxLives = 3;
    [SerializeField] private float maxShield = 100f;
    [SerializeField] private int startingBombs = 3;
    [SerializeField] private int maxBombs = 10;
    [SerializeField] private float invulnerableDuration = 1.5f;

    [Header("Sonido")]
    [SerializeField] private SoundData damageSound;
    [SerializeField] private SoundData explosionSound;

    private const int DamageScorePenalty = 8;

    private int currentLives;
    private float currentShield;
    private int currentBombs;
    private int currentScore;
    private int checkpointScore;
    private float invulnerableTimer;
    
    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    private void Start(){
        currentLives = maxLives;
        currentShield = maxShield;
        currentBombs = startingBombs;
        currentScore = 0;
        checkpointScore = 0;
        FinalScore = 0;

        OnLivesChanged?.Invoke(this, currentLives);
        OnShieldChanged?.Invoke(this, currentShield / maxShield);
        OnBombsChanged?.Invoke(this, currentBombs);
        OnScoreChanged?.Invoke(this, currentScore);
    }
    private void Update(){
        if (invulnerableTimer > 0f) invulnerableTimer -= Time.deltaTime;
    }

    public void Update_UI_Info(){
        OnLivesChanged?.Invoke(this, currentLives);
        OnShieldChanged?.Invoke(this, currentShield / maxShield);
        OnBombsChanged?.Invoke(this, currentBombs);
        OnScoreChanged?.Invoke(this, currentScore);
    }

    public void HealShield(float amount){
        currentShield = Mathf.Min(maxShield, currentShield + amount);
        OnShieldChanged?.Invoke(this, currentShield / maxShield);
    }
    public void TakeDamage(int damage){
        if (invulnerableTimer > 0f || currentLives <= 0 || currentShield <= 0f) return;
        if (ShipMovementController.Instance != null && (ShipMovementController.Instance.IsFrozen || ShipMovementController.Instance.IsRolling)) return;

        currentShield = Mathf.Max(0f, currentShield - damage);
        invulnerableTimer = invulnerableDuration;
        OnShieldChanged?.Invoke(this, currentShield / maxShield);
        SetScore(Mathf.Max(0, currentScore - DamageScorePenalty));

        if (currentShield <= 0f){
            LoseLife();
            return;
        }
        SoundManager.Instance.PlaySFX(damageSound);
        if (TryGetComponent(out ShipDamageFeedback feedback)) feedback.PlayDamageFeedback();
    }
    private void LoseLife(){
        currentLives--;
        OnLivesChanged?.Invoke(this, currentLives);

        Explode();

        if (currentLives <= 0) OnPlayerDied?.Invoke(this, EventArgs.Empty);
        else OnLifeLost?.Invoke(this, EventArgs.Empty);
    }
    private void Explode(){
        if (explosionPrefab != null) Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        SoundManager.Instance.PlaySFX(explosionSound);

        if (GameInput.Instance != null) GameInput.Instance.DisableControls();
        if (ShipShooterController.Instance != null){
            ShipShooterController.Instance.CancelShooting();
            ShipShooterController.Instance.ResetLaserLevel();
        }
        gameObject.SetActive(false);
    }
    public void Respawn(){
        currentShield = maxShield;
        invulnerableTimer = invulnerableDuration;
        gameObject.SetActive(true);
        OnShieldChanged?.Invoke(this, 1f);
        SetScore(checkpointScore);
    }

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

    public void AddScore(int amount){
        if (amount <= 0) return;
        SetScore(currentScore + amount);
    }
    public void SaveCheckpointScore(){
        checkpointScore = currentScore;
    }
    private void SetScore(int value){
        currentScore = value;
        FinalScore = currentScore;
        OnScoreChanged?.Invoke(this, currentScore);
    }
}
