using System;
using System.Collections;
using UnityEngine;

public class ShipMovementController : MonoBehaviour{
    public static ShipMovementController Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform playerModel;
    [SerializeField] private ParticleSystem rollParticles;
    
    [Header("Parametros")]
    [SerializeField] private bool move = false;
    [SerializeField] private float zSpeed = 18f;
    [SerializeField] private float xySpeed = 18f;
    [SerializeField] private float xMovLimit = 100f;
    [SerializeField] private float yMovLimit = 50f;

    [Space]
    [SerializeField] private Vector2 innerMargin = new Vector2(0.25f, 0.25f);
    [SerializeField] private Vector2 outerMargin = new Vector2(0.06f, 0.08f);
    [SerializeField] private float cameraFollowLerp = 8f;

    [Space]
    [SerializeField] private float aimRotationSpeed = 340f;
    [SerializeField] private float leanLimit = 45f; // En grados
    [SerializeField] private float leanLerpSpeed = 10f;

    [Space]
    [SerializeField] private int numberOfRolls = 1;

    private Rigidbody rb;

    private Camera mainCamera;
    private Transform playerContainer;
    private Vector3 initialCameraLocalPos;
    private Vector3 initialShipLocalPos;
    private bool isRolling = false;
    private ParticleSystemRenderer rollParticlesRenderer;
    private bool invertParticleSpin = true;


    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        playerContainer = transform.parent;
        initialShipLocalPos = transform.localPosition;

        mainCamera = Camera.main;
        if (mainCamera != null)  initialCameraLocalPos = mainCamera.transform.localPosition;
    }
    private void Start(){
        GameInput.Instance.OnRollAction += GameInput_OnRollAction;
        rb = GetComponent<Rigidbody>();
    }
    private void OnDestroy(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnRollAction -= GameInput_OnRollAction;
        }
    }


    public Vector2 GetMovementBounds(){ return new Vector2(xMovLimit, yMovLimit);}
    public void SnapCameraToShip(){
        if (mainCamera == null) return;

        Vector3 shipOffset = transform.localPosition - initialShipLocalPos;

        mainCamera.transform.localPosition = new Vector3(
            initialCameraLocalPos.x + shipOffset.x,
            initialCameraLocalPos.y + shipOffset.y,
            initialCameraLocalPos.z
        );
    }
    private Vector3 GetCameraLocalShiftForViewport(Vector2 targetViewportPos, Vector2 currentViewportPos, float distAlongCamForward){
        if (mainCamera == null || playerContainer == null || distAlongCamForward <= 0.01f) return Vector3.zero;

        Vector3 desiredWorld = mainCamera.ViewportToWorldPoint(new Vector3(targetViewportPos.x, targetViewportPos.y, distAlongCamForward));
        Vector3 currentWorld = mainCamera.ViewportToWorldPoint(new Vector3(currentViewportPos.x, currentViewportPos.y, distAlongCamForward));
        Vector3 localDelta = playerContainer.InverseTransformVector(currentWorld - desiredWorld);

        float dotRight = Mathf.Max(0.2f, Mathf.Abs(Vector3.Dot(playerContainer.right, mainCamera.transform.right)));
        float dotUp = Mathf.Max(0.2f, Mathf.Abs(Vector3.Dot(playerContainer.up, mainCamera.transform.up)));

        return new Vector3(localDelta.x / dotRight, localDelta.y / dotUp, 0f);
    }
    private void ClampPosition(){
        // Limites mov local respecto al (0,0,0) del contenedor
        Vector3 clampedPos = transform.localPosition;
        clampedPos.x = Mathf.Clamp(clampedPos.x, -xMovLimit, xMovLimit);
        clampedPos.y = Mathf.Clamp(clampedPos.y, -yMovLimit, yMovLimit);
        transform.localPosition = clampedPos;
        //rb.MovePosition(clampedPos);
    }
    private void LocalMove(float x, float y){
        transform.localPosition += new Vector3(x, y, 0f) * xySpeed * Time.deltaTime;
        //rb.MovePosition(rb.position + new Vector3(x, y, 0f) * xySpeed * Time.deltaTime);
        ClampPosition();
    }
    private void LookAtTarget(){
        if (aimTarget3D == null) return;

        Vector3 aimToShip = (aimTarget3D.position - transform.position).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(aimToShip);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, aimRotationSpeed * Time.deltaTime);
    }
    private void HorizontalLean(float horizontalInput){
        Vector3 currentEuler = playerModel.localEulerAngles; // Rotacion a nivel local
        float targetZ = -horizontalInput * leanLimit;
        float smoothZ = Mathf.LerpAngle(currentEuler.z, targetZ, leanLerpSpeed * Time.deltaTime); // Interpolar
        playerModel.localEulerAngles = new Vector3(currentEuler.x, currentEuler.y, smoothZ);
    }
    void Update(){
        Vector2 moveInput = GameInput.Instance.GetMovementVectorNormalized();
        LocalMove(moveInput.x, moveInput.y);
        if(move && playerContainer != null){
            playerContainer.Translate(Vector3.forward * zSpeed * Time.deltaTime, Space.World);
            //rb.MovePosition(rb.position += Vector3.forward * zSpeed * Time.deltaTime);
        }
        if (!isRolling) HorizontalLean(moveInput.x);


        //Debug.Log("Transform: " + transform.position);
        //Debug.Log("Rigidbody: " + rb.position);
        LookAtTarget();
    }
     private void LateUpdate(){
        if(mainCamera != null){
            if (rollParticles != null) rollParticles.transform.rotation = mainCamera.transform.rotation;

            float distZ = Vector3.Dot(transform.position - mainCamera.transform.position, mainCamera.transform.forward);
            Vector3 viewportPos = mainCamera.WorldToViewportPoint(transform.position);

            // Margen interior(Cam sigue player)
            float minInnerX = innerMargin.x;
            float maxInnerX = 1f - innerMargin.x;
            float minInnerY = innerMargin.y;
            float maxInnerY = 1f - innerMargin.y;

            Vector2 clampedInnerViewport = new Vector2(
                Mathf.Clamp(viewportPos.x, minInnerX, maxInnerX),
                Mathf.Clamp(viewportPos.y, minInnerY, maxInnerY)
            );

            Vector3 innerShift = GetCameraLocalShiftForViewport(clampedInnerViewport, viewportPos, distZ);
            Vector3 targetCamLocalPos = mainCamera.transform.localPosition + innerShift;

            mainCamera.transform.localPosition = Vector3.Lerp(
                mainCamera.transform.localPosition,
                targetCamLocalPos,
                cameraFollowLerp * Time.deltaTime
            );

            // Margen exterior(No sale de este)
            float minOuterX = Mathf.Min(outerMargin.x, innerMargin.x);
            float maxOuterX = 1f - minOuterX;
            float minOuterY = Mathf.Min(outerMargin.y, innerMargin.y);
            float maxOuterY = 1f - minOuterY;

            Vector3 updatedViewportPos = mainCamera.WorldToViewportPoint(transform.position);
            Vector2 clampedOuterViewport = new Vector2(
                Mathf.Clamp(updatedViewportPos.x, minOuterX, maxOuterX),
                Mathf.Clamp(updatedViewportPos.y, minOuterY, maxOuterY)
            );

            if (!Mathf.Approximately(updatedViewportPos.x, clampedOuterViewport.x) || !Mathf.Approximately(updatedViewportPos.y, clampedOuterViewport.y)){
                Vector3 outerShift = GetCameraLocalShiftForViewport(clampedOuterViewport, updatedViewportPos, distZ);
                mainCamera.transform.localPosition += outerShift;
            }
        }
    }


    private IEnumerator BarrelRollRoutine(float dir){
        isRolling = true;

        float elapsed = 0f;
        float duration = 0.4f;
        float startZ = playerModel.localEulerAngles.z;
        float totalRotation = numberOfRolls * 360f * -dir; // numRolls vueltas completas en sentido -dir

        while (elapsed < duration){
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = Mathf.Sin(t * Mathf.PI * 0.5f);

            Vector3 currentEuler = playerModel.localEulerAngles;
            playerModel.localEulerAngles = new Vector3(currentEuler.x, currentEuler.y, startZ + totalRotation * easedT);

            yield return null;
        }

        isRolling = false;
    }
    private void GameInput_OnRollAction(object sender, float dir){
        if (isRolling || Mathf.Approximately(dir, 0f)) return;

        // Particulas
        if (rollParticles != null){
            rollParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            float spinSign = Mathf.Sign(invertParticleSpin ? dir : -dir);

            if (rollParticlesRenderer != null){
                rollParticlesRenderer.flip = (spinSign < 0f) ? new Vector3(1f, 0f, 0f) : Vector3.zero;
            }

            var rotationModule = rollParticles.rotationOverLifetime;
            rotationModule.zMultiplier = Mathf.Abs(rotationModule.zMultiplier) * spinSign;

            rollParticles.Play();
        }

        // Roll
        StartCoroutine(BarrelRollRoutine(dir));
    }
}