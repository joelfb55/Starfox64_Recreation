
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hereda de EnemyBase: vida (maxHealth), TakeDamage(int) / IDamageable, explosion, sonido de muerte y drops
public class BossBrain : EnemyBase{
    [Serializable]
    public class Phase{
        [Range(0f, 1f)] public float healthPercent = 1f;
        public float speedMultiplier = 1f;
        public float wanderMultiplier = 1f;
        public float fireInterval = 2.5f;
        public int burstCount = 1;
    }

    [Header("Referencias")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform eye;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Fases (la vida maxima se configura arriba, en Parametros Super Clase)")]
    [SerializeField] private Phase[] phases = {
        new Phase{ healthPercent = 1f,    speedMultiplier = 1f,    wanderMultiplier = 1f,   fireInterval = 2.5f, burstCount = 1 },
        new Phase{ healthPercent = 0.66f, speedMultiplier = 1.25f, wanderMultiplier = 1.4f, fireInterval = 2f,   burstCount = 3 },
        new Phase{ healthPercent = 0.33f, speedMultiplier = 1.5f,  wanderMultiplier = 1.8f, fireInterval = 1.4f, burstCount = 5 },
    };

    [Header("Mirada")]
    [SerializeField] private float bodyLookSpeed = 5f;
    [SerializeField] private float eyeLookSpeed = 12f;

    [Header("Orbita alrededor del jugador")]
    [SerializeField] private Vector2 orbitDistance = new Vector2(80f, 130f);
    [SerializeField] private float orbitSpeed = 14f;
    [SerializeField] private Vector2 orbitReverseInterval = new Vector2(5f, 10f);
    [SerializeField] private float orbitHeightRange = 35f;
    [SerializeField] private float distanceCorrection = 1f;
    [SerializeField] private float maxRadialSpeed = 25f;
    [SerializeField, Range(0.2f, 1f)] private float safeDistanceFactor = 0.6f;
    [SerializeField] private float retreatSpeed = 20f;
    [SerializeField] private float moveSmoothTime = 0.8f;

    [Header("Movimiento aleatorio")]
    [SerializeField] private float wanderSpeed = 10f;
    [SerializeField] private float wanderFrequency = 0.3f;

    [Header("Saltos aleatorios")]
    [SerializeField] private Vector2 orbitDuration = new Vector2(4f, 8f);
    [SerializeField] private Vector2 roamDuration = new Vector2(2.5f, 5f);
    [SerializeField] private float roamSpeed = 40f;
    [SerializeField] private float roamSmoothTime = 0.25f;
    [SerializeField, Range(0.2f, 1f)] private float roamVerticalSqueeze = 0.5f;
    [SerializeField] private float roamArriveRadius = 6f;

    [Header("Arena")]
    [SerializeField, Range(0.1f, 1f)] private float bossMarginScale = 1f;
    [SerializeField] private float centerSeekSpeed = 55f;
    [SerializeField] private float centerPull = 4f;
    [SerializeField] private float edgeSmoothTime = 0.3f;

    [Header("Muerte")]
    [SerializeField] private GameObject deathExplosionPrefab;
    [SerializeField] private float deathBuildUpTime = 3f;
    [SerializeField] private float deathRadius = 12f;

    [Header("Ataque")]
    [SerializeField] private bool active = true;
    [SerializeField] private float initialAttackDelay = 2f;
    [SerializeField] private float telegraphTime = 0.8f;
    [SerializeField] private float telegraphEyeScale = 1.4f;
    [SerializeField] private float burstDelay = 0.15f;
    [SerializeField] private float projectileSpeed = 60f;
    [SerializeField, Range(0f, 1f)] private float leadAmount = 0.5f;

    public event Action OnDying;  // al empezar la secuencia de muerte
    public event Action OnDied;   // al terminarla, justo antes de la explosion final y de destruir al boss
    public event Action<int> OnPhaseChanged;
    public event Action<int> OnHit; 

    public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
    public int CurrentPhaseIndex => phaseIndex;

    private int phaseIndex = -1;
    private bool dead;
    private int lastDamage;
    private readonly List<GameObject> deathFx = new List<GameObject>();

    private Vector3 velocity;
    private Vector3 velocityDamp;
    private Vector3 offset;      // posicion del boss relativa al contenedor del jugador
    private Transform anchor;    // contenedor del jugador 
    private Vector3 targetVelocity;
    private Vector3 lastTargetPos;
    private bool hasLastTargetPos;
    private float noiseSeed;
    private Vector3 baseEyeScale = Vector3.one;
    private Coroutine attackRoutine;
    private bool roaming;
    private float stateTimer;
    private Vector3 roamTargetOffset; // punto destino 
    private float orbitDirection = 1f;
    private float directionTimer;
    private bool started;
    private bool hasBeenInsideArena;
    private bool pendingPlacement;      // true = en el proximo frame se coloca en activationPosition
    private Vector3 activationPosition;  // posicion de mundo en la que estaba al activarse

    private Phase CurrentPhase => (phases != null && phases.Length > 0 && phaseIndex >= 0) ? phases[phaseIndex] : null;

    private void Awake(){
        noiseSeed = UnityEngine.Random.Range(0f, 1000f);
        stateTimer = UnityEngine.Random.Range(orbitDuration.x, orbitDuration.y);
        orbitDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        directionTimer = UnityEngine.Random.Range(orbitReverseInterval.x, orbitReverseInterval.y);
        if (eye != null) baseEyeScale = eye.localScale;
    }
    protected override void Start(){
        base.Start(); // currentHealth = maxHealth

        if (target == null && ShipMovementController.Instance != null)
            target = ShipMovementController.Instance.transform;

        if (target == null)
            Debug.LogWarning("BossBrain: no hay target. Asigna uno o asegurate de que existe ShipMovementController.", this);
        else if (transform.parent != null && target.IsChildOf(transform.parent))
            Debug.LogWarning("BossBrain: el boss comparte padre con la nave, se movera con el contenedor del jugador y se alejara el doble. Sacalo de ese padre.", this);

        anchor = target != null ? (target.parent != null ? target.parent : target) : null;

        UpdatePhase();
        started = true;
        if (active) StartAttacks();
    }

    private void OnEnable(){
        activationPosition = transform.position;
        pendingPlacement = true;
        velocity = Vector3.zero;
        velocityDamp = Vector3.zero;

        if (started && active) StartAttacks();
    }
 
    private void OnDisable(){
        attackRoutine = null; 
        if (eye != null) eye.localScale = baseEyeScale;
    }

    private void CaptureOffset(){
        if (anchor != null) offset = transform.position - anchor.position;
    }

    // Cualquier cosa que dane enemigos (IDamageable) dana tambien al boss. La vida y la muerte las gestiona EnemyBase
    public override void TakeDamage(int damage){
        if (dead || damage <= 0) return;
        lastDamage = damage;
        base.TakeDamage(damage); // resta vida, llama a OnDamaged() y a Die() si llega a 0
    }

    // Lo llama EnemyBase en cada golpe
    protected override void OnDamaged(){
        OnHit?.Invoke(lastDamage);
        UpdatePhase();
    }

    private void UpdatePhase(){
        if (phases == null || phases.Length == 0) return;

        // Fase = la de menor healthPercent que siga siendo >= vida actual
        int best = -1;
        float bestThreshold = float.MaxValue;
        for (int i = 0; i < phases.Length; i++){
            float th = phases[i].healthPercent;
            if (HealthPercent <= th && th < bestThreshold){
                bestThreshold = th;
                best = i;
            }
        }
        if (best < 0) best = 0;

        if (best != phaseIndex){
            phaseIndex = best;
            OnPhaseChanged?.Invoke(phaseIndex);
        }
    }

    // Al morir no desaparece de golpe: lanza una secuencia de explosiones 
    protected override void Die(){
        if (dead) return;
        dead = true;
        SoundManager.Instance.StopMusic();
        StopAllCoroutines();
        attackRoutine = null;
        if (eye != null) eye.localScale = baseEyeScale;

        // Ya no se le puede golpear ni hace dano por contacto
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        // El jugador se queda parado mientras dura la secuencia
        if (ShipMovementController.Instance != null){
            ShipMovementController.Instance.SetFrozen(true);
        }

        OnDying?.Invoke();
        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence(){
        BossHitFeedback feedback = GetComponentInChildren<BossHitFeedback>();

        // 1) Explosiones en cadena por todo el cuerpo, cada vez mas seguidas
        float elapsed = 0f;
        float nextBurst = 0f;
        while (elapsed < deathBuildUpTime){
            elapsed += Time.deltaTime;
            nextBurst -= Time.deltaTime;
            if (nextBurst <= 0f){
                Vector3 p = transform.position + UnityEngine.Random.insideUnitSphere * (deathRadius * 0.8f);
                SpawnDeathExplosion(p, UnityEngine.Random.Range(0.7f, 1.4f));
                if (feedback != null) feedback.PlayHit(1f);
                nextBurst = Mathf.Lerp(0.25f, 0.07f, elapsed / Mathf.Max(0.01f, deathBuildUpTime));
            }
            yield return null;
        }

        // 2) Tres anillos de explosiones que se expanden, en un circulo de cara al jugador
        const int ringCount = 3;
        for (int ring = 0; ring < ringCount; ring++){
            Vector3 toPlayer = target != null ? target.position - transform.position : transform.forward;
            if (toPlayer.sqrMagnitude < 0.001f) toPlayer = Vector3.forward;
            toPlayer.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, toPlayer);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(toPlayer, right);

            float ringRadius = deathRadius * (0.5f + 0.6f * ring);
            int count = 10 + 6 * ring;
            for (int i = 0; i < count; i++){
                float a = (i + 0.5f * ring) / count * Mathf.PI * 2f; // cada anillo desfasado respecto al anterior
                Vector3 p = transform.position + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * ringRadius;
                SpawnDeathExplosion(p, 1.2f + 0.3f * ring);
            }
            if (feedback != null) feedback.PlayHit(1.5f);
            yield return new WaitForSeconds(0.25f);
        }

        // 3) Pausa corta y explosion final
        yield return new WaitForSeconds(0.2f);
        FinishDeath();
    }

    private void SpawnDeathExplosion(Vector3 worldPos, float scale){
        if (deathExplosionPrefab == null) return;
        GameObject fx = Instantiate(deathExplosionPrefab, worldPos, UnityEngine.Random.rotation, transform);
        fx.transform.localScale *= scale;
        deathFx.Add(fx);
    }

    private void FinishDeath(){
        for (int i = 0; i < deathFx.Count; i++){
            if (deathFx[i] != null) deathFx[i].transform.SetParent(null, true);
        }
        deathFx.Clear();
        OnDied?.Invoke();
        base.Die();
    }

    private void LateUpdate(){
        if (dead){
            if (anchor != null) transform.position = anchor.position + offset;
            if (target != null && Time.deltaTime > 0f) Look(Time.deltaTime);
            return;
        }
        if (!active || target == null || anchor == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (pendingPlacement){
            pendingPlacement = false;
            transform.position = activationPosition;
            CaptureOffset();
            hasBeenInsideArena = false;
            BossArena placementArena = BossArena.Instance;
            return;
        }

        TrackTargetVelocity(dt);
        Look(dt);
        Move(dt);
    }

    private void TrackTargetVelocity(float dt){
        if (hasLastTargetPos){
            Vector3 instant = (target.position - lastTargetPos) / dt;
            targetVelocity = Vector3.Lerp(targetVelocity, instant, 1f - Mathf.Exp(-10f * dt));
        }
        lastTargetPos = target.position;
        hasLastTargetPos = true;
    }

    private void Look(float dt){
        Vector3 toTarget = target.position - transform.position;
        if (toTarget.sqrMagnitude > 0.0001f){
            Quaternion bodyRot = Quaternion.LookRotation(-toTarget);
            transform.rotation = Quaternion.Slerp(transform.rotation, bodyRot, 1f - Mathf.Exp(-bodyLookSpeed * dt));
        }
        if (eye != null){
            Vector3 toTargetFromEye = target.position - eye.position;
            if (toTargetFromEye.sqrMagnitude > 0.0001f){
                Quaternion eyeRot = Quaternion.LookRotation(toTargetFromEye);
                eye.rotation = Quaternion.Slerp(eye.rotation, eyeRot, 1f - Mathf.Exp(-eyeLookSpeed * dt));
            }
        }
    }

    private void Move(float dt){
        Phase phase = CurrentPhase;
        float speedMul = phase != null ? phase.speedMultiplier : 1f;
        float wanderMul = phase != null ? phase.wanderMultiplier : 1f;

        UpdateState(dt);
        UpdateOrbitDirection(dt);

        BossArena arena = BossArena.Instance;
        float edge = arena != null ? arena.EdgeProximity(transform.position, bossMarginScale) : 0f;

        // Del jugador hacia el boss 
        Vector3 fromPlayer = transform.position - target.position;
        float dist = fromPlayer.magnitude;
        Vector3 outDir = dist > 0.001f ? fromPlayer / dist : -anchor.forward;

        Vector3 desired = Vector3.zero;
        float smoothTime;

        if (roaming){
            // SALTO ALEATORIO
            Vector3 toPoint = roamTargetOffset - offset;
            float d = toPoint.magnitude;
            float arrive = Mathf.Clamp01(d / Mathf.Max(0.01f, roamArriveRadius * 3f));
            if (d > 0.01f) desired = toPoint / d * roamSpeed * speedMul * Mathf.Max(0.3f, arrive);
            smoothTime = roamSmoothTime;
        }
        else{
            // ORBITA
            float breathe = Mathf.PerlinNoise(Time.time * 0.1f, noiseSeed + 5f);
            float preferred = Mathf.Lerp(orbitDistance.x, orbitDistance.y, breathe);
            float radialSpeed = Mathf.Clamp((preferred - dist) * distanceCorrection, -maxRadialSpeed, maxRadialSpeed);
            desired += outDir * radialSpeed;

            // Giro alrededor del jugador 
            Vector3 tangent = Vector3.Cross(Vector3.up, outDir);
            if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.right;
            tangent.Normalize();

            // Cerca del borde, rodea al jugador en el sentido que lo lleva hacia el centro
            if (arena != null && edge > 0.2f){
                Vector3 toCenterFlat = arena.Center - transform.position;
                toCenterFlat.y = 0f;
                float side = Vector3.Dot(tangent, toCenterFlat);
                if (Mathf.Abs(side) > 1f) orbitDirection = Mathf.Sign(side);
            }
            desired += tangent * orbitDirection * orbitSpeed * speedMul;

            // Altura: sube y baja respecto al jugador
            float targetY = target.position.y + (Mathf.PerlinNoise(noiseSeed + 50f, Time.time * 0.15f) * 2f - 1f) * orbitHeightRange;
            desired.y += Mathf.Clamp((targetY - transform.position.y) * 0.8f, -15f, 15f);


            Vector3 up = Vector3.Cross(outDir, tangent).normalized;
            float t = Time.time * wanderFrequency;
            float nx = Mathf.PerlinNoise(t, noiseSeed) * 2f - 1f;
            float ny = Mathf.PerlinNoise(noiseSeed + 37.1f, t) * 2f - 1f;
            float nz = Mathf.PerlinNoise(t, noiseSeed + 91.7f) * 2f - 1f;
            desired += (tangent * nx + up * ny + outDir * nz * 0.5f) * wanderSpeed * wanderMul;

            smoothTime = moveSmoothTime;
        }

        float safeDist = orbitDistance.x * safeDistanceFactor;
        if (dist < safeDist){
            float f = Mathf.Clamp01((safeDist - dist) / Mathf.Max(0.01f, safeDist * 0.5f));
            desired += outDir * retreatSpeed * speedMul * f;
        }

        // Arena: siempre intenta volver al centro
        if (arena != null){
            // 1) Atraccion suave y constante hacia el centro
            Vector3 toCenter = arena.Center - transform.position;
            toCenter.y = 0f;
            if (toCenter.sqrMagnitude > 0.0001f) desired += toCenter.normalized * centerPull;

            // 2) Cerca del borde, prioriza el regreso al centro.
            if (edge > 0f){
                float w = Mathf.SmoothStep(0f, 1f, edge);
                Vector3 inward = arena.InwardDirection(transform.position, bossMarginScale);
                desired = Vector3.Lerp(desired, inward * centerSeekSpeed, w);
                smoothTime = Mathf.Lerp(smoothTime, edgeSmoothTime, w);
            }
        }

        velocity = Vector3.SmoothDamp(velocity, desired, ref velocityDamp, smoothTime);
        offset += velocity * dt;
        transform.position = anchor.position + offset;

        if (arena != null){
            if (arena.Contains(transform.position)) hasBeenInsideArena = true;
            else if (hasBeenInsideArena){
                Vector3 clamped = arena.Clamp(transform.position);
                transform.position = clamped;
                offset = clamped - anchor.position;
            }
        }
    }

    // De vez en cuando cambia el sentido en que rodea al jugador
    private void UpdateOrbitDirection(float dt){
        directionTimer -= dt;
        if (directionTimer > 0f) return;

        if (UnityEngine.Random.value < 0.6f) orbitDirection = -orbitDirection;
        directionTimer = UnityEngine.Random.Range(orbitReverseInterval.x, orbitReverseInterval.y);
    }

    // Alterna entre ORBITA y SALTOS ALEATORIOS. En fases avanzadas salta mas tiempo y orbita menos
    private void UpdateState(float dt){
        stateTimer -= dt;

        if (roaming && stateTimer > 0.3f && Vector3.Distance(offset, roamTargetOffset) < roamArriveRadius)
            PickRoamTarget();

        if (stateTimer > 0f) return;

        Phase phase = CurrentPhase;
        float wm = phase != null ? Mathf.Max(0.1f, phase.wanderMultiplier) : 1f;

        roaming = !roaming;
        if (roaming){
            stateTimer = UnityEngine.Random.Range(roamDuration.x, roamDuration.y) * wm;
            PickRoamTarget();
        }
        else{
            stateTimer = UnityEngine.Random.Range(orbitDuration.x, orbitDuration.y) / wm;
        }
    }

    private void PickRoamTarget(){
        // Punto aleatorio 
        BossArena arena = BossArena.Instance;
        Vector3 shipOffset = target.position - anchor.position;

        // Prueba varios puntos al azar y se queda con el primero que cae fuera de la zona de borde.
        // Asi los saltos aleatorios nunca le llevan hacia la pared
        bool found = false;
        for (int i = 0; i < 10 && !found; i++){
            Vector3 d = UnityEngine.Random.onUnitSphere;
            d.y *= roamVerticalSqueeze;
            d.Normalize();
            // Los saltos solo van a puntos delante del jugador
            if (Vector3.Dot(d, anchor.forward) < 0f) d = Vector3.Reflect(d, anchor.forward);

            float radius = UnityEngine.Random.Range(orbitDistance.x, orbitDistance.y);
            roamTargetOffset = shipOffset + d * radius;

            found = arena == null || arena.EdgeProximity(anchor.position + roamTargetOffset, bossMarginScale) <= 0f;
        }

        // Si ninguno vale, usa el ultimo recortado al interior de la zona segura
        if (!found && arena != null){
            Vector3 world = arena.Clamp(anchor.position + roamTargetOffset, arena.SoftMargin * bossMarginScale);
            roamTargetOffset = world - anchor.position;
        }
    }

    private void StartAttacks(){
        if (attackRoutine == null) attackRoutine = StartCoroutine(AttackLoop());
    }

    private IEnumerator AttackLoop(){
        yield return new WaitForSeconds(initialAttackDelay);

        while (!dead){
            Phase phase = CurrentPhase;
            int bursts = phase != null ? Mathf.Max(1, phase.burstCount) : 1;
            float interval = phase != null ? phase.fireInterval : 2.5f;

            yield return Telegraph();

            for (int i = 0; i < bursts && !dead; i++){
                FireProjectile();
                yield return new WaitForSeconds(burstDelay);
            }
            yield return new WaitForSeconds(interval);
        }
    }

    // El ojo se hincha un momento para avisar al jugador
    private IEnumerator Telegraph(){
        if (eye == null || telegraphTime <= 0f) yield break;

        float elapsed = 0f;
        while (elapsed < telegraphTime){
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / telegraphTime);
            eye.localScale = Vector3.Lerp(baseEyeScale, baseEyeScale * telegraphEyeScale, t);
            yield return null;
        }
        eye.localScale = baseEyeScale;
    }

    private void FireProjectile(){
        if (projectilePrefab == null || target == null) return;

        Transform origin = eye != null ? eye : transform;
        float dist = Vector3.Distance(origin.position, target.position);
        float travelTime = projectileSpeed > 0.01f ? dist / projectileSpeed : 0f;

        Vector3 aimPoint = target.position + targetVelocity * travelTime * leadAmount;
        Vector3 dir = (aimPoint - origin.position).normalized;

        Instantiate(projectilePrefab, origin.position, Quaternion.LookRotation(dir));
    }

    private void OnDrawGizmosSelected(){
        // Rojo: radio de la megaexplosion de muerte
        Gizmos.color = new Color(1f, 0.25f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, deathRadius);

        if (target != null){
            // Naranja: rango de distancia de la orbita alrededor del jugador
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Gizmos.DrawWireSphere(target.position, orbitDistance.x);
            Gizmos.DrawWireSphere(target.position, orbitDistance.y);
        }

        if (Application.isPlaying && target != null){
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, target.position);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, transform.position + velocity);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(target.position, target.position + targetVelocity);
        }
    }
}