using System;
using UnityEngine;

public class ShipShooterController : MonoBehaviour{
    public static ShipShooterController Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform centerShooterPoint;
    [SerializeField] private Transform[] shooterPoints;
    [SerializeField] private Transform chargeVisual;

    [Space]
    [SerializeField] private GameObject laserPrefab;
    [SerializeField] private GameObject hyperLaserPrefab;
    [SerializeField] private GameObject chargedLaserPrefab;
    [SerializeField] private GameObject bombPrefab;

    [Header("Parametros")]
    [SerializeField] private float shootingLaserRate = 0.15f; // ms
    [SerializeField] private float holdToChargeDelay = 0.22f;

    [Header("Sound")]
    [SerializeField] private SoundData laserSound;
    [SerializeField] private SoundData chargedSound;

    private bool isShootingLaser;
    private bool pendingChargedShot;
    private bool pendingBombAction;
    private float holdTimer;
    private float nextShootLaserTime;
    private int laserLevel = 1;
    private Transform lockedTarget;


    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (chargeVisual != null){
            chargeVisual.localScale = Vector3.zero;
            chargeVisual.gameObject.SetActive(false);
        }
    }
    private void Start(){
        GameInput.Instance.OnShootLaserStarted += GameInput_OnShootLaserStarted;
        GameInput.Instance.OnShootLaserCanceled += GameInput_OnShootLaserCanceled;

        GameInput.Instance.OnShootBombAction += GameInput_OnShootBombAction;
    }
    private void OnDestroy(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnShootLaserStarted -= GameInput_OnShootLaserStarted;
            GameInput.Instance.OnShootLaserCanceled -= GameInput_OnShootLaserCanceled;

            GameInput.Instance.OnShootBombAction -= GameInput_OnShootBombAction;
        }
    }


    private void GameInput_OnShootLaserStarted(object sender, EventArgs e){
        if (isShootingLaser) return;
        isShootingLaser = true;
        pendingChargedShot = false;
        holdTimer = 0f;
        ClearLockOn();
    }
    private void GameInput_OnShootLaserCanceled(object sender, EventArgs e){
        if (IsLaserCharged()){
            pendingChargedShot = true;
            isShootingLaser = false;
        }else{
            ResetChargeState();
        }
    }
    private void GameInput_OnShootBombAction(object sender, EventArgs e){
        pendingBombAction = true;
    }


    private void Update(){
        // Bomba inteligente
        if (pendingBombAction){
            pendingBombAction = false;

            if (bombPrefab != null && centerShooterPoint != null && aimTarget3D != null){
                if (ShipStatusController.Instance != null && ShipStatusController.Instance.TryUseBomb()){
                    Vector3 targetPos = (IsLaserCharged() && lockedTarget != null) ? lockedTarget.position : aimTarget3D.position;
                    Vector3 aimToShooter = (targetPos - centerShooterPoint.position).normalized;
                    Quaternion bombRotation = Quaternion.LookRotation(aimToShooter);

                    GameObject bombObj = Instantiate(bombPrefab, centerShooterPoint.position, bombRotation);
                    if (IsLaserCharged() && lockedTarget != null && bombObj.TryGetComponent(out Projectile projectile)){
                        projectile.SetTarget(lockedTarget);
                    }
                }
            }
        }

        // Disparo cargado al soltar
        if (pendingChargedShot){
            if (chargedLaserPrefab != null && centerShooterPoint != null && aimTarget3D != null){
                Vector3 targetPos = lockedTarget != null ? lockedTarget.position : aimTarget3D.position;
                Vector3 aimToShooter = (targetPos - centerShooterPoint.position).normalized;
                Quaternion laserRotation = Quaternion.LookRotation(aimToShooter);

                SoundManager.Instance.PlaySFX(chargedSound);
                GameObject projectileObj = Instantiate(chargedLaserPrefab, centerShooterPoint.position, laserRotation);
                if (projectileObj.TryGetComponent(out Projectile projectile)){
                    projectile.SetTarget(lockedTarget);
                }
            }

            pendingChargedShot = false;
            ResetChargeState();
            return;
        }

        if (!isShootingLaser) return;

        holdTimer += Time.deltaTime;

        // Rafaga normal mientras no pase el umbral de carga
        if (holdTimer < holdToChargeDelay){
            if (Time.time >= nextShootLaserTime){
                if (laserLevel == 1){
                    SpawnLaser(laserPrefab, centerShooterPoint);
                }else if (laserLevel == 2){
                    foreach (Transform shooterPoint in shooterPoints){
                        SpawnLaser(laserPrefab, shooterPoint);
                    }
                }else{
                    GameObject prefabToUse = hyperLaserPrefab != null ? hyperLaserPrefab : laserPrefab;
                    foreach (Transform shooterPoint in shooterPoints){
                        SpawnLaser(prefabToUse, shooterPoint);
                    }
                }

                nextShootLaserTime = Time.time + shootingLaserRate;
            }
            return;
        }

        // Cargando disparo
        UpdateChargeVisual(Mathf.Clamp01((holdTimer - holdToChargeDelay) / 0.5f));

        if (IsLaserCharged()){
            // Lock-On
            if (lockedTarget == null || !lockedTarget.gameObject.activeInHierarchy || IsBehindShip(lockedTarget)){
                ClearLockOn();
            }

            if (lockedTarget == null && Pointer.Instance != null){
                Transform hovered = Pointer.Instance.GetHoveredTarget();
                if (hovered != null && !IsBehindShip(hovered)){
                    lockedTarget = hovered;
                    Pointer.Instance.SetLockOnTarget(lockedTarget);
                }
            }
        }
    }


    public Transform GetLockedTarget(){
        return lockedTarget;
    }
    public bool IsLaserCharged(){
        return holdTimer >= holdToChargeDelay + 0.5f;
    }
    public void UpgradeLaser(){
        laserLevel = Mathf.Clamp(laserLevel + 1, 1, 3);
    }
    public void CancelShooting(){
        pendingChargedShot = false;
        pendingBombAction = false;
        ResetChargeState();
    }
    public void ResetLaserLevel(){
        laserLevel = 1;
        ResetChargeState();
    }


    private void SpawnLaser(GameObject prefab, Transform shooterPoint){
        if (prefab == null || shooterPoint == null || aimTarget3D == null) return;

        Vector3 aimToShooter = (aimTarget3D.position - shooterPoint.position).normalized;
        Quaternion laserRotation = Quaternion.LookRotation(aimToShooter);
        SoundManager.Instance.PlaySFX(laserSound);
        Instantiate(prefab, shooterPoint.position, laserRotation);
    }
    private bool IsBehindShip(Transform enemy){
        return transform.parent.InverseTransformPoint(enemy.position).z < transform.localPosition.z;
    }
    private void ClearLockOn(){
        lockedTarget = null;
        if (Pointer.Instance != null) Pointer.Instance.SetLockOnTarget(null);
    }
    private void ResetChargeState(){
        isShootingLaser = false;
        holdTimer = 0f;
        ClearLockOn();
        UpdateChargeVisual(0f);
    }
    private void UpdateChargeVisual(float progress){
        if (chargeVisual == null) return;

        if (progress <= 0f){
            chargeVisual.localScale = Vector3.zero;
            chargeVisual.gameObject.SetActive(false);
        }else{
            if (!chargeVisual.gameObject.activeSelf) chargeVisual.gameObject.SetActive(true);
            float pulse = progress >= 1f ? 1f + Mathf.Sin(Time.time * 25f) * 0.1f : 1f;
            chargeVisual.localScale = Vector3.one * (0.72f * progress * pulse);
        }
    }
}