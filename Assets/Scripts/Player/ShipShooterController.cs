using System;
using UnityEngine;

public class ShipShooterController : MonoBehaviour{
    public static ShipShooterController Instance {get;private set;}

    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform[] shooterPoints;
    [SerializeField] private GameObject laserPrefab;

    [Header("Parametros")]
    [SerializeField] private float shootingLaserRate = 0.15f; //ms

    private bool isShootingLaser;
    private float nextShootLaserTime;

    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    private void Start(){
        GameInput.Instance.OnShootLaserStarted += GameInput_OnShootLaserStarted;
        GameInput.Instance.OnShootLaserCanceled += GameInput_OnShootLaserCanceled;

        GameInput.Instance.OnShootBombAction += GameInput_OnShootBombAction;
    }
    private void OnDestroy(){
        if(GameInput.Instance != null){
            GameInput.Instance.OnShootLaserStarted -= GameInput_OnShootLaserStarted;
            GameInput.Instance.OnShootLaserCanceled -= GameInput_OnShootLaserCanceled;

            GameInput.Instance.OnShootBombAction += GameInput_OnShootBombAction;
        }
    }
    private void GameInput_OnShootLaserStarted(object sender, EventArgs e) {isShootingLaser = true;}
    private void GameInput_OnShootLaserCanceled(object sender, EventArgs e) {isShootingLaser = false;}

    private void GameInput_OnShootBombAction(object sender, EventArgs e){
        if(ShipStatusController.Instance.TryUseBomb()) Debug.Log("Bomb");
    }
    

    private void Update(){
        if (isShootingLaser && Time.time >= nextShootLaserTime){
            // Shoot Laser
            foreach (Transform shooterPoint in shooterPoints){
                Vector3 aimToShooter = (aimTarget3D.position - shooterPoint.position).normalized;
                Quaternion laserRotation = Quaternion.LookRotation(aimToShooter);
                Instantiate(laserPrefab, shooterPoint.position, laserRotation);
            }

            nextShootLaserTime = Time.time + shootingLaserRate;
        }
    }

    public void UpgradeLaser(){
        Debug.Log("Laser Upgraded");
    }
}
