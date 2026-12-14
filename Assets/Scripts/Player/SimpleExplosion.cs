using UnityEngine;

public class SimpleExplosion : MonoBehaviour{
    [Header("General")]
    [SerializeField] private float size = 1f;       

    [Header("Fuego")]
    [SerializeField] private int fireCount = 40;
    [SerializeField] private float fireSpeed = 12f;
    [SerializeField] private float fireSize = 6f;
    [SerializeField] private Color fireColorA = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color fireColorB = new Color(1f, 0.3f, 0.05f);

    [Header("Chispas")]
    [SerializeField] private int sparkCount = 25;
    [SerializeField] private float sparkSpeed = 35f;
    [SerializeField] private float sparkSize = 0.8f;
    [SerializeField] private Color sparkColor = new Color(1f, 0.9f, 0.5f);

    [Header("Humo")]
    [SerializeField] private bool useSmoke = true;
    [SerializeField] private int smokeCount = 15;
    [SerializeField] private float smokeSize = 8f;
    [SerializeField] private Color smokeColor = new Color(0.15f, 0.15f, 0.15f, 0.8f);

    [Header("Luz")]
    [SerializeField] private bool useLight = true;
    [SerializeField] private Color lightColor = new Color(1f, 0.6f, 0.2f);
    [SerializeField] private float lightIntensity = 8f;
    [SerializeField] private float lightRange = 40f;
    [SerializeField] private float lightFadeTime = 0.4f;

    private static Material sharedMaterial;
    private Light flashLight;
    private float lightTimer;
    private bool played;

    public static SimpleExplosion Spawn(Vector3 position, float size = 1f, AudioClip clip = null){
        GameObject go = new GameObject("SimpleExplosion");
        go.transform.position = position;

        SimpleExplosion explosion = go.AddComponent<SimpleExplosion>();
        explosion.size = size;
        explosion.Play();
        return explosion;
    }

    public void Play(){
        if (played) return;
        played = true;

        Material mat = GetMaterial();

        CreateParticles("Fuego", fireCount, fireSpeed, fireSize, 0.5f, 1.0f,
            fireColorA, fireColorB, 0f, 0.15f, mat,
            new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));

   
        CreateParticles("Chispas", sparkCount, sparkSpeed, sparkSize, 0.4f, 1.0f,
            sparkColor, sparkColor, 1.5f, 0.3f, mat,
            AnimationCurve.Linear(0f, 1f, 1f, 0f));


        if (useSmoke){
            CreateParticles("Humo", smokeCount, fireSpeed * 0.3f, smokeSize, 1.2f, 2.0f,
                smokeColor, smokeColor, -0.05f, 0.2f, mat,
                new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.3f)));
        }

        if (useLight){
            flashLight = new GameObject("Destello").AddComponent<Light>();
            flashLight.transform.SetParent(transform, false);
            flashLight.type = LightType.Point;
            flashLight.color = lightColor;
            flashLight.range = lightRange * size;
            flashLight.intensity = lightIntensity;
        }
        
        played = false;
    }

    private void Update(){
        if (flashLight == null) return;

        lightTimer += Time.deltaTime;
        float t = Mathf.Clamp01(lightTimer / lightFadeTime);
        flashLight.intensity = Mathf.Lerp(lightIntensity, 0f, t);
        if (t >= 1f) Destroy(flashLight.gameObject);
    }

    private void CreateParticles(string name, int count, float speed, float startSize,
                                 float lifeMin, float lifeMax, Color colorA, Color colorB,
                                 float gravity, float slowDown, Material mat, AnimationCurve sizeCurve){
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * size * 0.4f, speed * size);
        main.startSize = new ParticleSystem.MinMaxCurve(startSize * size * 0.5f, startSize * size);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.maxParticles = count + 5;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]{ new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f * size;

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = speed * size * 0.1f;
        limit.dampen = slowDown;

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[]{ new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]{ new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mat;
        psr.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
    }

    private static Material GetMaterial(){
        if (sharedMaterial != null) return sharedMaterial;

        const int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
        for (int y = 0; y < s; y++){
            for (int x = 0; x < s; x++){
                float d = Vector2.Distance(new Vector2(x, y), center) / (s * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();

        Shader shader = Shader.Find("Sprites/Default"); 
        sharedMaterial = new Material(shader){ mainTexture = tex };
        return sharedMaterial;
    }
}