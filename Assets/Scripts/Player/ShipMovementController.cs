using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShipMovementController : MonoBehaviour{
    public static ShipMovementController Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform playerModel;
    [SerializeField] private ParticleSystem rollParticles;
    
    [Header("Parametros")]
    [SerializeField] private float zSpeed = 18f;
    [SerializeField] private float xySpeed = 18f;
    [SerializeField] private float xMovLimitLow= -100f;
    [SerializeField] private float xMovLimitHigh = 100f;
    [SerializeField] private float yMovLimitLow = -50f;
    [SerializeField] private float yMovLimitHigh = 50f;

    [Header("Boss")]
    [SerializeField] private float bossYawSpeed = 60f;
    [SerializeField] private float bossSideOffset = 15f;
    [SerializeField] private float bossSideSpeed = 25f;
    [SerializeField] private float bossInputSmoothTime = 0.15f;
    [SerializeField] private float uTurnTime = 1.8f;
    [SerializeField] private float uTurnLoopHeight = 22f;
    [SerializeField] private float uTurnSpeedMultiplier = 1.5f;

    public bool IsInBoss {get; private set;}
    public bool IsFrozen {get; private set;}
    public bool IsRolling => isRolling;

    private Camera mainCamera;
    private Transform playerContainer;
    private Vector3 initialCameraLocalPos;
    private Vector3 initialShipLocalPos;
    private bool isRolling = false;
    private float bossYaw;
    private float bossYawVelocity;
    private Transform frozenLookTarget;
    private Vector2 bossSmoothedInput;
    private Vector2 bossInputVelocity;
    private bool isUTurning;
    private Coroutine uTurnRoutine;
    private float arenaTurnTimer;
    private Vector3 bossEntryPosition;
    private Quaternion bossEntryRotation = Quaternion.identity;

    // para parar la nave cuando muere el boss
    private float moveSpeedFactor = 1f;
    private float moveSpeedFactorVelocity;

    private float uTurnProgress;
    private Vector3 uTurnStartLocalPos;
    private Quaternion uTurnStartLocalRot;
    private Vector3 uTurnPivotShift;
    private Vector3 uTurnFlatLocalPos;
    private Vector3 uTurnCamOffset;
    private Vector3 uTurnCamLastLocalPos;
    private Quaternion uTurnCamLocalRot;


    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        playerContainer = transform.parent;
        initialShipLocalPos = transform.localPosition;

        mainCamera = Camera.main;
        if (mainCamera != null) initialCameraLocalPos = mainCamera.transform.localPosition;
    }
    private void Start(){
        GameInput.Instance.OnRollAction += GameInput_OnRollAction;
    }
    private void OnDisable(){
        isRolling = false;
    }
    private void OnDestroy(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnRollAction -= GameInput_OnRollAction;
        }
    }


    public List<float> GetMovementBounds(){ return new List<float>{xMovLimitLow, xMovLimitHigh, yMovLimitLow, yMovLimitHigh};}
    public void TeleportTo(float worldZ){
        CancelUTurn();

        if (playerContainer != null){
            Vector3 p = playerContainer.position;
            playerContainer.position = new Vector3(p.x, p.y, worldZ);
        }
        transform.localPosition = initialShipLocalPos;
        transform.localRotation = Quaternion.identity;
        if (mainCamera != null) mainCamera.transform.localPosition = initialCameraLocalPos;
    }
    private void CancelUTurn(){
        if (!isUTurning) return;

        if (uTurnRoutine != null) StopCoroutine(uTurnRoutine);
        uTurnRoutine = null;
        isUTurning = false;

        if (playerContainer != null) playerContainer.rotation = Quaternion.Euler(0f, bossYaw, 0f);
        transform.localPosition = uTurnStartLocalPos;
        transform.localRotation = uTurnStartLocalRot;
        if (mainCamera != null){
            mainCamera.transform.localPosition = uTurnStartLocalPos + uTurnCamOffset;
            mainCamera.transform.localRotation = uTurnCamLocalRot;
        }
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
        clampedPos.x = Mathf.Clamp(clampedPos.x, xMovLimitLow, xMovLimitHigh);
        clampedPos.y = Mathf.Clamp(clampedPos.y, yMovLimitLow, yMovLimitHigh);
        transform.localPosition = clampedPos;

        if (!IsInBoss && TunnelLimits.Instance != null) transform.position = TunnelLimits.Instance.Clamp(transform.position);
    }
    private void LocalMove(float x, float y){
        transform.localPosition += new Vector3(x, y, 0f) * xySpeed * Time.deltaTime;
        ClampPosition();
    }
    // en el boss A/D tambien giran la camara
    private void BossSteer(Vector2 input){
        bool steerLocked = isUTurning && uTurnProgress < 0.8f;
        Vector2 wanted = (steerLocked || IsFrozen) ? Vector2.zero : input;
        bossSmoothedInput = Vector2.SmoothDamp(bossSmoothedInput, wanted, ref bossInputVelocity, bossInputSmoothTime);
        if (isUTurning) return;

        if (IsFrozen && frozenLookTarget != null){
            Vector3 toTarget = frozenLookTarget.position - transform.position;
            float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            bossYaw = Mathf.SmoothDampAngle(bossYaw, targetYaw, ref bossYawVelocity, 0.6f);
        }else bossYaw += bossSmoothedInput.x * bossYawSpeed * Time.deltaTime;
        playerContainer.rotation = Quaternion.Euler(0f, bossYaw, 0f);

        Vector3 localPos = transform.localPosition;
        localPos.x = Mathf.MoveTowards(localPos.x, bossSmoothedInput.x * bossSideOffset, bossSideSpeed * Time.deltaTime);
        transform.localPosition = localPos;
        LocalMove(0f, bossSmoothedInput.y);
    }
    private float SafeUTurnDir(){
        float side = TowardCenterSide();
        return side != 0f ? -side : 1f;
    }
    private void StartUTurn(float dir){
        if (!IsInBoss || isUTurning || IsFrozen || playerContainer == null) return;
        uTurnRoutine = StartCoroutine(UTurnRoutine(dir));
    }
    private float TowardCenterSide(){
        BossArena arena = BossArena.Instance;
        if (arena == null || playerContainer == null) return 0f;

        Vector3 toCenter = arena.Center - playerContainer.position;
        toCenter.y = 0f;
        float side = Vector3.Dot(playerContainer.right, toCenter);
        return Mathf.Abs(side) > 0.01f ? Mathf.Sign(side) : 1f;
    }
    private static float EaseInOutSine(float x){
        return 0.5f - 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(x));
    }
    private float UTurnTotalTime(){
        return Mathf.Max(0.01f, uTurnTime + 0.6f);
    }
    private float UTurnManeuver(float t){
        return t * UTurnTotalTime() / Mathf.Max(0.01f, uTurnTime);
    }
    private float UTurnHeight(float t){
        const float descendStart = 0.8f;
        float maneuver = UTurnManeuver(t);
        float climb = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * EaseInOutSine(maneuver / 0.6f));
        float descend = Mathf.SmoothStep(0f, 1f, (maneuver - descendStart) / (UTurnManeuver(1f) - descendStart));
        return uTurnLoopHeight * climb * (1f - descend);
    }
    private float UTurnPitch(float t, float forwardSpeed){
        const float step = 0.001f;
        float before = Mathf.Max(0f, t - step);
        float after = Mathf.Min(1f, t + step);
        float climbSpeed = (UTurnHeight(after) - UTurnHeight(before)) / ((after - before) * UTurnTotalTime());
        float pitch = Mathf.Atan2(climbSpeed, forwardSpeed) * Mathf.Rad2Deg;
        return pitch < -90f ? pitch + 360f : pitch;
    }
    private IEnumerator UTurnRoutine(float dir){
        isUTurning = true;
        uTurnProgress = 0f;
        uTurnStartLocalPos = transform.localPosition;
        uTurnStartLocalRot = transform.localRotation;
        uTurnFlatLocalPos = uTurnStartLocalPos;
        uTurnPivotShift = Vector3.zero;
        if (mainCamera != null){
            uTurnCamLastLocalPos = mainCamera.transform.localPosition;
            uTurnCamOffset = uTurnCamLastLocalPos - uTurnStartLocalPos;
            uTurnCamLocalRot = mainCamera.transform.localRotation;
        }

        while (uTurnProgress < 1f){
            uTurnProgress = Mathf.Clamp01(uTurnProgress + Time.deltaTime / UTurnTotalTime());
            StepUTurn(uTurnProgress, dir);
            if (uTurnProgress < 1f) yield return null;
        }

        ApplyUTurnCamera();
        bossYaw = Mathf.Repeat(bossYaw + 180f, 360f);
        playerContainer.rotation = Quaternion.Euler(0f, bossYaw, 0f);
        isUTurning = false;
        uTurnRoutine = null;
    }
    private void StepUTurn(float t, float dir){
        const float speedRamp = 0.2f;
        Quaternion start = Quaternion.Euler(0f, bossYaw, 0f);
        float maneuver = UTurnManeuver(t);

        float turnT = EaseInOutSine((maneuver - 0.1f) / 0.9f);
        Quaternion turn = Quaternion.Euler(0f, 180f * dir * turnT, 0f);

        float ramp = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) / speedRamp);
        float loopAngle = Mathf.PI * EaseInOutSine(maneuver / 0.6f);
        float forwardSpeed = zSpeed * Mathf.Lerp(1f, uTurnSpeedMultiplier, ramp) * Mathf.Cos(loopAngle);

        Vector3 depth = new Vector3(0f, 0f, uTurnStartLocalPos.z);
        Vector3 pivotShift = start * (depth - turn * depth);
        Vector3 travel = start * Vector3.forward * (forwardSpeed * moveSpeedFactor * Time.deltaTime);
        playerContainer.rotation = start * turn;
        playerContainer.position += pivotShift - uTurnPivotShift + travel;
        uTurnPivotShift = pivotShift;

        float startX = uTurnStartLocalPos.x;
        float endX = Mathf.Clamp(-startX, xMovLimitLow, xMovLimitHigh);
        uTurnFlatLocalPos = Quaternion.Inverse(turn) * new Vector3(startX, 0f, 0f);
        uTurnFlatLocalPos += new Vector3((endX + startX) * turnT, uTurnStartLocalPos.y, uTurnStartLocalPos.z);
        transform.localPosition = uTurnFlatLocalPos + Vector3.up * UTurnHeight(t);

        float rollT = EaseInOutSine((maneuver - 0.5f) / 0.5f);
        Quaternion rotation = start
            * Quaternion.AngleAxis(-UTurnPitch(t, forwardSpeed), Vector3.right)
            * Quaternion.AngleAxis(180f * dir * rollT, Vector3.forward)
            * Quaternion.Slerp(uTurnStartLocalRot, Quaternion.identity, Mathf.SmoothStep(0f, 1f, t / 0.25f));

        float aimT = Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.2f);
        if (aimT > 0f && aimTarget3D != null){
            Vector3 toAim = aimTarget3D.position - transform.position;
            if (toAim.sqrMagnitude > 0.001f) rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(toAim), aimT);
        }
        transform.rotation = rotation;
    }
    private void ApplyUTurnCamera(){
        if (mainCamera == null) return;

        Transform cam = mainCamera.transform;
        uTurnCamOffset += cam.localPosition - uTurnCamLastLocalPos;

        float bump = Mathf.Sin(Mathf.PI * uTurnProgress);
        bump *= bump;

        Vector3 localPos = uTurnFlatLocalPos + uTurnCamOffset;
        localPos.y += UTurnHeight(uTurnProgress) * 0.45f + 8f * bump;
        localPos.z -= 22f * bump;

        Vector3 toShip = transform.localPosition - localPos;
        Quaternion look = toShip.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toShip) : uTurnCamLocalRot;
        cam.localPosition = localPos;
        cam.localRotation = Quaternion.Slerp(uTurnCamLocalRot, look, bump);
        uTurnCamLastLocalPos = localPos;
    }
    // da la vuelta solo si se va a salir de la arena
    private void CheckArenaTurn(){
        arenaTurnTimer -= Time.deltaTime;
        if (!IsInBoss || isUTurning || arenaTurnTimer > 0f || playerContainer == null || BossArena.Instance == null) return;

        Vector3 push = BossArena.Instance.InwardPush(playerContainer.position);
        push.y = 0f;
        if (push.magnitude < 0.2f) return;

        if (Vector3.Dot(playerContainer.forward, push.normalized) < -0.1f){
            StartUTurn(SafeUTurnDir());
            arenaTurnTimer = 2.5f;
        }
    }
    private void ClampToArena(){
        if (playerContainer == null || BossArena.Instance == null) return;
        Vector3 p = playerContainer.position;
        Vector3 c = BossArena.Instance.Clamp(p);
        p.x = c.x;
        p.z = c.z;
        playerContainer.position = p;
    }
    private void LookAtTarget(){
        if (aimTarget3D == null) return;

        Vector3 lookPoint = IsFrozen && frozenLookTarget != null ? frozenLookTarget.position : aimTarget3D.position;
        Vector3 aimToShip = (lookPoint - transform.position).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(aimToShip);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, 340f * Time.deltaTime);
    }
    private void HorizontalLean(float horizontalInput){
        Vector3 currentEuler = playerModel.localEulerAngles; // Rotacion a nivel local
        float targetZ = -horizontalInput * 45f;
        float smoothZ = Mathf.LerpAngle(currentEuler.z, targetZ, 10f * Time.deltaTime); // Interpolar
        playerModel.localEulerAngles = new Vector3(currentEuler.x, currentEuler.y, smoothZ);
    }
    void Update(){
        Vector2 moveInput = GameInput.Instance.GetMovementVectorNormalized();
        if (IsInBoss && playerContainer != null) BossSteer(moveInput);
        else LocalMove(moveInput.x, moveInput.y);

        CheckArenaTurn();

        moveSpeedFactor = Mathf.SmoothDamp(moveSpeedFactor, IsFrozen ? 0f : 1f, ref moveSpeedFactorVelocity, 0.6f);

        if(playerContainer != null && !isUTurning){
            // en el boss avanza hacia donde mira
            Vector3 forward = IsInBoss ? playerContainer.forward : Vector3.forward;
            playerContainer.Translate(forward * zSpeed * moveSpeedFactor * Time.deltaTime, Space.World);
        }
        if (!isRolling) HorizontalLean(IsInBoss ? bossSmoothedInput.x : moveInput.x);
        if (!isUTurning) LookAtTarget();
    }
     private void LateUpdate(){
        if (IsInBoss) ClampToArena();
        if(mainCamera != null){
            if (isUTurning) ApplyUTurnCamera();
            if (rollParticles != null) rollParticles.transform.rotation = mainCamera.transform.rotation;
            if (isUTurning) return;

            float distZ = Vector3.Dot(transform.position - mainCamera.transform.position, mainCamera.transform.forward);
            Vector3 viewportPos = mainCamera.WorldToViewportPoint(transform.position);

            // Margen interior(Cam sigue player)
            Vector2 clampedInnerViewport = new Vector2(
                Mathf.Clamp(viewportPos.x, 0.3f, 0.7f),
                Mathf.Clamp(viewportPos.y, 0.3f, 0.7f)
            );

            Vector3 innerShift = GetCameraLocalShiftForViewport(clampedInnerViewport, viewportPos, distZ);
            Vector3 targetCamLocalPos = mainCamera.transform.localPosition + innerShift;

            mainCamera.transform.localPosition = Vector3.Lerp(
                mainCamera.transform.localPosition,
                targetCamLocalPos,
                8f * Time.deltaTime
            );

            // Margen exterior(No sale de este)
            Vector3 updatedViewportPos = mainCamera.WorldToViewportPoint(transform.position);
            Vector2 clampedOuterViewport = new Vector2(
                Mathf.Clamp(updatedViewportPos.x, 0.06f, 0.94f),
                Mathf.Clamp(updatedViewportPos.y, 0.08f, 0.92f)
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
        float totalRotation = 360f * -dir; // vuelta completa en sentido -dir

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

            float spinSign = Mathf.Sign(dir);

            var rotationModule = rollParticles.rotationOverLifetime;
            rotationModule.zMultiplier = Mathf.Abs(rotationModule.zMultiplier) * spinSign;

            rollParticles.Play();
        }

        // Roll
        StartCoroutine(BarrelRollRoutine(dir));
    }

    public void ChangeLimits(float x_l, float x_h, float y_l, float y_h){
        xMovLimitLow = x_l;
        xMovLimitHigh = x_h;
        yMovLimitLow = y_l;
        yMovLimitHigh = y_h;
    }

    public void SetFrozen(bool value, Transform lookTarget = null){
        IsFrozen = value;
        frozenLookTarget = lookTarget;
    }

    public void EnterBoss(){
        if (!IsInBoss && playerContainer != null){
            bossEntryPosition = playerContainer.position;
            bossEntryRotation = playerContainer.rotation;
        }
        IsInBoss = true;
        bossSmoothedInput = Vector2.zero;
        bossInputVelocity = Vector2.zero;
        if (playerContainer != null){
            Vector3 e = playerContainer.eulerAngles;
            bossYaw = e.y;
        }
    }
    public void ExitBoss(){
        if (!IsInBoss) return;
        IsInBoss = false;
        arenaTurnTimer = 0f;
        bossSmoothedInput = Vector2.zero;
        bossInputVelocity = Vector2.zero;
        CancelUTurn();
        if (playerContainer != null){
            Vector3 p = playerContainer.position;
            playerContainer.SetPositionAndRotation(new Vector3(bossEntryPosition.x, bossEntryPosition.y, p.z), bossEntryRotation);
        }
    }









    // Extra
     private void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;
        if (transform.parent != null) Gizmos.matrix = transform.parent.localToWorldMatrix;

        Vector3 center = new Vector3(
            (xMovLimitLow + xMovLimitHigh) * 0.5f,
            (yMovLimitLow + yMovLimitHigh) * 0.5f,
            transform.localPosition.z);

        Vector3 size = new Vector3(
            xMovLimitHigh - xMovLimitLow,
            yMovLimitHigh - yMovLimitLow,
            0f);

        Gizmos.color = new Color(0.6f, 0f, 1f);
        for(int i = 0; i < 300; i++){
            Gizmos.DrawWireCube(center + new Vector3(0, 0, i*30), size);
        }

        Gizmos.matrix = previousMatrix;
    }
}