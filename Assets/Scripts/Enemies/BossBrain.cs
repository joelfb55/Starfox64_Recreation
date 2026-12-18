
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// la vida y los drops van en EnemyBase
public class BossBrain : EnemyBase{
    [Serializable]
    public class Phase{
        [Range(0f, 1f)] public float healthPercent = 1f;
        public float speedMultiplier = 1f;
        public float fireInterval = 2.5f;
        public int burstCount = 1;
    }

    [Header("Referencias")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform eye;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Fases")]
    [SerializeField] private Phase[] phases = {
        new Phase{ healthPercent = 1f,    speedMultiplier = 1f,    fireInterval = 2.5f, burstCount = 1 },
        new Phase{ healthPercent = 0.66f, speedMultiplier = 1.25f, fireInterval = 2f,   burstCount = 3 },
        new Phase{ healthPercent = 0.33f, speedMultiplier = 1.5f,  fireInterval = 1.4f, burstCount = 5 },
    };

    [Header("Orbita alrededor del jugador")]
    [SerializeField] private float orbitRadius = 300f;
    [SerializeField] private float orbitSpeed = 14f;

    [Header("Ataque")]
    [SerializeField, Range(0f, 1f)] private float leadAmount = 0.5f;

    [Header("Muerte")]
    [SerializeField] private GameObject deathExplosionPrefab;
    [SerializeField] private float deathRadius = 50f;

    public event Action OnDying;
    public event Action OnDied;

    public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
    protected override int ScorePoints => 100;

    private bool dead;
    private readonly List<GameObject> deathFx = new List<GameObject>();

    private Vector3 velocity;
    private Vector3 velocityDamp;
    private Vector3 offset;      // posicion respecto al jugador
    private Transform anchor;
    private Vector3 targetVelocity;
    private Vector3 lastTargetPos;
    private Vector3 baseEyeScale = Vector3.one;
    private float orbitDirection = 1f;
    private bool hasBeenInsideArena;
    private bool pendingPlacement;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private readonly List<GameObject> firedProjectiles = new List<GameObject>();

    private Phase CurrentPhase{
        get{
            Phase best = phases[0];
            foreach (Phase phase in phases){
                if (HealthPercent <= phase.healthPercent && phase.healthPercent < best.healthPercent) best = phase;
            }
            return best;
        }
    }

    private void Awake(){
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        if (eye != null) baseEyeScale = eye.localScale;
    }
    public void ResetFight(){
        if (dead) return;

        foreach (GameObject projectile in firedProjectiles){
            if (projectile != null) Destroy(projectile);
        }
        firedProjectiles.Clear();

        currentHealth = maxHealth;
        transform.SetPositionAndRotation(initialPosition, initialRotation);
        gameObject.SetActive(false);
    }
    protected override void Start(){
        base.Start();

        if (target == null && ShipMovementController.Instance != null)
            target = ShipMovementController.Instance.transform;
            
        anchor = target != null ? (target.parent != null ? target.parent : target) : null;
    }

    private void OnEnable(){
        pendingPlacement = true;
        hasBeenInsideArena = false;
        orbitDirection = 1f;
        velocity = Vector3.zero;
        velocityDamp = Vector3.zero;
        targetVelocity = Vector3.zero;
        StartCoroutine(AttackLoop());
    }

    private void OnDisable(){
        if (eye != null) eye.localScale = baseEyeScale;
    }

    public override void TakeDamage(int damage){
        if (dead || damage <= 0) return;
        if (target != null && !target.gameObject.activeInHierarchy) return;
        base.TakeDamage(damage);
    }

    // al morir suelta varias explosiones antes de desaparecer
    protected override void Die(){
        if (dead) return;
        dead = true;
        SoundManager.Instance.StopMusic();
        StopAllCoroutines();
        if (eye != null) eye.localScale = baseEyeScale;

        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        if (ShipMovementController.Instance != null){
            ShipMovementController.Instance.SetFrozen(true, transform);
        }

        OnDying?.Invoke();
        StartCoroutine(DeathSequence());
    }

    private IEnumerator DeathSequence(){
        EnemyHitFeedback feedback = GetComponentInChildren<EnemyHitFeedback>();

        // explosiones por todo el cuerpo
        const float buildUpTime = 3f;
        float elapsed = 0f;
        float nextBurst = 0f;
        while (elapsed < buildUpTime){
            elapsed += Time.deltaTime;
            nextBurst -= Time.deltaTime;
            if (nextBurst <= 0f){
                Vector3 p = transform.position + UnityEngine.Random.insideUnitSphere * (deathRadius * 0.8f);
                SpawnDeathExplosion(p, UnityEngine.Random.Range(0.7f, 1.4f));
                if (feedback != null) feedback.PlayHit(1f);
                nextBurst = Mathf.Lerp(0.25f, 0.07f, elapsed / buildUpTime);
            }
            yield return null;
        }

        // anillos de explosiones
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
                float a = (i + 0.5f * ring) / count * Mathf.PI * 2f;
                Vector3 p = transform.position + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * ringRadius;
                SpawnDeathExplosion(p, 1.2f + 0.3f * ring);
            }
            if (feedback != null) feedback.PlayHit(1.5f);
            yield return new WaitForSeconds(0.25f);
        }

        // explosion final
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
        if (target == null || anchor == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (pendingPlacement){
            pendingPlacement = false;
            transform.position = initialPosition;
            offset = initialPosition - anchor.position;
            lastTargetPos = target.position;
            return;
        }

        TrackTargetVelocity(dt);
        Look(dt);
        Move(dt);
    }

    private void TrackTargetVelocity(float dt){
        Vector3 instant = (target.position - lastTargetPos) / dt;
        targetVelocity = Vector3.Lerp(targetVelocity, instant, 1f - Mathf.Exp(-10f * dt));
        lastTargetPos = target.position;
    }

    private void Look(float dt){
        Vector3 toTarget = target.position - transform.position;
        if (toTarget.sqrMagnitude > 0.0001f){
            Quaternion bodyRot = Quaternion.LookRotation(-toTarget);
            transform.rotation = Quaternion.Slerp(transform.rotation, bodyRot, 1f - Mathf.Exp(-5f * dt));
        }
        if (eye != null){
            Vector3 toTargetFromEye = target.position - eye.position;
            if (toTargetFromEye.sqrMagnitude > 0.0001f){
                Quaternion eyeRot = Quaternion.LookRotation(toTargetFromEye);
                eye.rotation = Quaternion.Slerp(eye.rotation, eyeRot, 1f - Mathf.Exp(-12f * dt));
            }
        }
    }

    private void Move(float dt){
        BossArena arena = BossArena.Instance;
        float edge = arena != null ? arena.EdgeProximity(transform.position) : 0f;

        Vector3 fromPlayer = transform.position - target.position;
        float dist = fromPlayer.magnitude;
        Vector3 outDir = dist > 0.001f ? fromPlayer / dist : -anchor.forward;

        float smoothTime = 0.8f;

        // orbita
        Vector3 desired = outDir * Mathf.Clamp(orbitRadius - dist, -25f, 25f);

        Vector3 tangent = Vector3.Cross(Vector3.up, outDir);
        if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.right;
        tangent.Normalize();

        if (arena != null && edge > 0.2f){
            Vector3 toCenterFlat = arena.Center - transform.position;
            toCenterFlat.y = 0f;
            float side = Vector3.Dot(tangent, toCenterFlat);
            if (Mathf.Abs(side) > 1f) orbitDirection = Mathf.Sign(side);
        }
        desired += tangent * orbitDirection * orbitSpeed * CurrentPhase.speedMultiplier;
        desired.y += Mathf.Clamp((target.position.y - transform.position.y) * 0.8f, -15f, 15f);

        if (arena != null){
            Vector3 toCenter = arena.Center - transform.position;
            toCenter.y = 0f;
            if (toCenter.sqrMagnitude > 0.0001f) desired += toCenter.normalized * 4f;

            // si esta cerca del borde vuelve al centro
            if (edge > 0f){
                float w = Mathf.SmoothStep(0f, 1f, edge);
                Vector3 inward = arena.InwardDirection(transform.position);
                desired = Vector3.Lerp(desired, inward * 55f, w);
                smoothTime = Mathf.Lerp(smoothTime, 0.3f, w);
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

    private IEnumerator AttackLoop(){
        yield return new WaitForSeconds(2f);

        while (!dead){
            Phase phase = CurrentPhase;
            yield return Telegraph();

            for (int i = 0; i < phase.burstCount && !dead; i++){
                FireProjectile();
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(phase.fireInterval);
        }
    }

    // el ojo crece para avisar del disparo
    private IEnumerator Telegraph(){
        if (eye == null) yield break;

        const float duration = 0.8f;
        float elapsed = 0f;
        while (elapsed < duration){
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            eye.localScale = Vector3.Lerp(baseEyeScale, baseEyeScale * 1.4f, t);
            yield return null;
        }
        eye.localScale = baseEyeScale;
    }

    private void FireProjectile(){
        if (projectilePrefab == null || target == null) return;

        Transform origin = eye != null ? eye : transform;
        float dist = Vector3.Distance(origin.position, target.position);
        float projectileSpeed = projectilePrefab.TryGetComponent(out Projectile projectile) ? projectile.Speed : 0f;
        float travelTime = projectileSpeed > 0.01f ? dist / projectileSpeed : 0f;

        Vector3 aimPoint = target.position + targetVelocity * travelTime * leadAmount;
        Vector3 dir = (aimPoint - origin.position).normalized;

        firedProjectiles.RemoveAll(p => p == null);
        firedProjectiles.Add(Instantiate(projectilePrefab, origin.position, Quaternion.LookRotation(dir)));
    }

    private void OnDrawGizmosSelected(){
        Gizmos.color = new Color(1f, 0.25f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, deathRadius);

        if (target != null){
            Gizmos.color = new Color(1f, 0.6f, 0.1f);
            Gizmos.DrawWireSphere(target.position, orbitRadius);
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