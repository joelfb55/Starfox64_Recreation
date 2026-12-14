using UnityEngine;

public class BossHitFeedback : MonoBehaviour{
    [Header("Referencias")]
    [SerializeField] private BossBrain boss;
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Transform punchTarget;

    [Header("Flash")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashDuration = 0.15f;
    [SerializeField] private float emissionIntensity = 2f;

    [Header("Golpe de escala")]
    [SerializeField] private float punchScale = 0.08f;
    [SerializeField] private float punchDuration = 0.2f;

    [Header("Intensidad segun el dano")]
    [SerializeField] private float damageForFullIntensity = 10f;
    [SerializeField, Range(0f, 1f)] private float minIntensity = 0.4f;
    [SerializeField] private float minTimeBetweenHits = 0.05f;

    [Header("Sonido")]
    // [SerializeField] private 
    

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");   
    private static readonly int ColorId = Shader.PropertyToID("_Color");          
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private struct RendererState{
        public Renderer renderer;
        public int colorId;       // -1 si el material no tiene color base
        public Color baseColor;
        public bool hasEmission;
        public Color baseEmission;
    }

    private RendererState[] states;
    private MaterialPropertyBlock block;
    private Vector3 baseScale;

    private float flashTimer;
    private float flashIntensity;
    private bool flashing;
    private float punchTimer;
    private float punchIntensity;
    private float lastHitTime = -10f;

    private void Awake(){
        if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
        if (punchTarget == null) punchTarget = transform;
        baseScale = punchTarget.localScale;
        block = new MaterialPropertyBlock();

        states = new RendererState[renderers.Length];
        for (int i = 0; i < renderers.Length; i++){
            Renderer r = renderers[i];
            RendererState s = new RendererState{ renderer = r, colorId = -1, baseColor = Color.white, baseEmission = Color.black };
            Material mat = r != null ? r.sharedMaterial : null;
            if (mat != null){
                if (mat.HasProperty(BaseColorId)) s.colorId = BaseColorId;
                else if (mat.HasProperty(ColorId)) s.colorId = ColorId;
                if (s.colorId >= 0) s.baseColor = mat.GetColor(s.colorId);

                s.hasEmission = mat.HasProperty(EmissionId);
                if (s.hasEmission) s.baseEmission = mat.GetColor(EmissionId);
            }
            states[i] = s;
        }
    }

    private void OnEnable(){
        if (boss == null) boss = GetComponentInParent<BossBrain>();
        if (boss != null) boss.OnHit += HandleDamaged;
    }
    private void OnDisable(){
        if (boss != null) boss.OnHit -= HandleDamaged;
        ResetVisuals();
    }

    private void HandleDamaged(int damage){
        float t = damageForFullIntensity > 0.001f ? Mathf.Clamp01(damage / damageForFullIntensity) : 1f;
        PlayHit(Mathf.Lerp(minIntensity, 1f, t));
    }

    public void PlayHit(float intensity = 1f){
        if (Time.time - lastHitTime < minTimeBetweenHits) return;
        lastHitTime = Time.time;

        flashTimer = flashDuration;
        flashIntensity = intensity;
        flashing = true;
        punchTimer = punchDuration;
        punchIntensity = intensity;
    }

    private void Update(){
        float dt = Time.deltaTime;

        if (flashing){
            flashTimer -= dt;
            if (flashTimer <= 0f){
                flashing = false;
                ApplyFlash(0f);
            }
            else{
                float k = flashTimer / Mathf.Max(0.0001f, flashDuration);
                ApplyFlash(k * flashIntensity);
            }
        }

        if (punchTimer > 0f){
            punchTimer -= dt;
            float k = Mathf.Clamp01(punchTimer / Mathf.Max(0.0001f, punchDuration));
            punchTarget.localScale = baseScale * (1f + punchScale * punchIntensity * k * k);
            if (punchTimer <= 0f) punchTarget.localScale = baseScale;
        }
    }

    private void ApplyFlash(float amount){
        amount = Mathf.Clamp01(amount);
        for (int i = 0; i < states.Length; i++){
            RendererState s = states[i];
            if (s.renderer == null) continue;

            if (amount <= 0f){
                s.renderer.SetPropertyBlock(null); // vuelve al material original
                continue;
            }

            block.Clear();
            if (s.colorId >= 0) block.SetColor(s.colorId, Color.Lerp(s.baseColor, flashColor, amount));
            if (s.hasEmission) block.SetColor(EmissionId, s.baseEmission + flashColor * (emissionIntensity * amount));
            s.renderer.SetPropertyBlock(block);
        }
    }

    private void ResetVisuals(){
        flashing = false;
        flashTimer = 0f;
        punchTimer = 0f;
        if (states != null) ApplyFlash(0f);
        if (punchTarget != null) punchTarget.localScale = baseScale;
    }
}