using UnityEngine;

public class EnemyHitFeedback : MonoBehaviour{
    [SerializeField] private Transform punchTarget;
    [SerializeField] private Color flashColor = new Color(1f, 0.11f, 0.11f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");   
    private static readonly int ColorId = Shader.PropertyToID("_Color");          
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private struct RendererState{
        public Renderer renderer;
        public int colorId;
        public Color baseColor;
        public bool hasEmission;
        public Color baseEmission;
    }

    private RendererState[] states;
    private MaterialPropertyBlock block;
    private Vector3 baseScale;

    private EnemyBase enemy;
    private float intensity;
    private float lastHitTime = -10f;
    private bool playing;

    private void Awake(){
        enemy = GetComponentInParent<EnemyBase>();
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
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
        if (enemy != null) enemy.OnHit += HandleDamaged;
    }
    private void OnDisable(){
        if (enemy != null) enemy.OnHit -= HandleDamaged;
        ResetVisuals();
    }

    private void HandleDamaged(int damage){
        PlayHit(Mathf.Lerp(0.4f, 1f, damage / 10f));
    }

    public void PlayHit(float hitIntensity = 1f){
        if (Time.time - lastHitTime < 0.05f) return;
        lastHitTime = Time.time;
        intensity = hitIntensity;
        playing = true;
    }

    private void Update(){
        if (!playing) return;

        float elapsed = Time.time - lastHitTime;
        ApplyFlash((1f - elapsed / 0.15f) * intensity);

        float k = Mathf.Clamp01(1f - elapsed / 0.2f);
        punchTarget.localScale = baseScale * (1f + 0.08f * intensity * k * k);
        if (k <= 0f) playing = false;
    }

    private void ApplyFlash(float amount){
        amount = Mathf.Clamp01(amount);
        for (int i = 0; i < states.Length; i++){
            RendererState s = states[i];
            if (s.renderer == null) continue;

            if (amount <= 0f){
                s.renderer.SetPropertyBlock(null);
                continue;
            }

            block.Clear();
            if (s.colorId >= 0) block.SetColor(s.colorId, Color.Lerp(s.baseColor, flashColor, amount));
            if (s.hasEmission) block.SetColor(EmissionId, s.baseEmission + flashColor * (2f * amount));
            s.renderer.SetPropertyBlock(block);
        }
    }

    private void ResetVisuals(){
        playing = false;
        if (states != null) ApplyFlash(0f);
        if (punchTarget != null) punchTarget.localScale = baseScale;
    }
}