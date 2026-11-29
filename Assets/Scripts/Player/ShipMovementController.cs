using System;
using System.Collections;
using UnityEngine;

public class ShipMovementController : MonoBehaviour{
    public static ShipMovementController Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Transform playerContainer;
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform playerModel;
    [SerializeField] private ParticleSystem rollParticles;
    
    [Header("Parametros")]
    [SerializeField] private float zSpeed = 18f;
    [SerializeField] private float xySpeed = 18f;
    [SerializeField] private float xMovLimit = 0.05f;
    [SerializeField] private float yMovLimit = 0.05f;

    [Space]
    [SerializeField] private float aimRotationSpeed = 340f;
    [SerializeField] private float leanLimit = 45f; // En grados
    [SerializeField] private float leanLerpSpeed = 10f;

    [Space]
    [SerializeField] private int numberOfRolls = 1;

    
    private Camera mainCamera;
    private bool isRolling = false;
    private ParticleSystemRenderer rollParticlesRenderer;
    private bool invertParticleSpin = true;


    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        mainCamera = Camera.main;
    }
    private void Start(){
        GameInput.Instance.OnRollAction += GameInput_OnRollAction;
    }

    void Update(){
        Vector2 moveInput = GameInput.Instance.GetMovementVectorNormalized();
        LocalMove(moveInput.x, moveInput.y);
        if(playerContainer != null) playerContainer.Translate(Vector3.forward * zSpeed * Time.deltaTime, Space.World);
        if (!isRolling) HorizontalLean(moveInput.x);

        LookAtTarget();
    }


    private void ClampPosition() {
        Vector3 viewportPos = mainCamera.WorldToViewportPoint(transform.position); // coordWorld -> coordsViewp
        
        // Limites mov segun cam
        viewportPos.x = Mathf.Clamp(viewportPos.x, xMovLimit, 1 - xMovLimit);
        viewportPos.y = Mathf.Clamp(viewportPos.y, yMovLimit, 1 - yMovLimit);

        transform.position = mainCamera.ViewportToWorldPoint(viewportPos);
    }
    private void LocalMove(float x, float y) {
        transform.localPosition += new Vector3(x, y, 0f) * xySpeed * Time.deltaTime;
        ClampPosition();
    }
    private void LookAtTarget() {
        if (aimTarget3D == null) return;

        Vector3 aimToShip = (aimTarget3D.position - transform.position).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(aimToShip);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, aimRotationSpeed * Time.deltaTime);
    }
    private void HorizontalLean(float horizontalInput) {
        Vector3 currentEuler = playerModel.localEulerAngles; // Rotacion a nivel local
        float targetZ = -horizontalInput * leanLimit;
        float smoothZ = Mathf.LerpAngle(currentEuler.z, targetZ, leanLerpSpeed * Time.deltaTime); // Interpolar
        playerModel.localEulerAngles = new Vector3(currentEuler.x, currentEuler.y, smoothZ);
    }

    private void GameInput_OnRollAction(object sender, float dir){
        if (isRolling || Mathf.Approximately(dir, 0f)) return;

        // Particulas
        if (rollParticles != null) {
            rollParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            float spinSign = Mathf.Sign(invertParticleSpin ? dir : -dir);

            if (rollParticlesRenderer != null) {
                rollParticlesRenderer.flip = (spinSign < 0f) ? new Vector3(1f, 0f, 0f) : Vector3.zero;
            }

            var rotationModule = rollParticles.rotationOverLifetime;
            rotationModule.zMultiplier = Mathf.Abs(rotationModule.zMultiplier) * spinSign;

            rollParticles.Play();
        }

        // Roll
        StartCoroutine(BarrelRollRoutine(dir));
    }

    private void LateUpdate(){
        if(mainCamera != null){
            rollParticles.transform.rotation = mainCamera.transform.rotation;
        }
    }

    private IEnumerator BarrelRollRoutine(float dir) {
        isRolling = true;

        float elapsed = 0f;
        float duration = 0.4f;
        float startZ = playerModel.localEulerAngles.z;
        float totalRotation = numberOfRolls * 360f * -dir; // Dos vueltas completas en sentido -dir

        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = Mathf.Sin(t * Mathf.PI * 0.5f);

            Vector3 currentEuler = playerModel.localEulerAngles;
            playerModel.localEulerAngles = new Vector3(currentEuler.x, currentEuler.y, startZ + totalRotation * easedT);

            yield return null;
        }

        isRolling = false;
    }
}
