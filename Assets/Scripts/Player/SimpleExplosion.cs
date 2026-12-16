using UnityEngine;

public class SimpleExplosion : MonoBehaviour{
    [SerializeField, Range(0.2f, 5f)] private float explosionScale = 1.5f;

    private static Material puffMaterial;
    private static Material glowMaterial;
    private static Material ringMaterial;
    private static Material debrisMaterial;
    private static Mesh debrisMesh;

    private Light flashLight;
    private Transform shakenCamera;
    private Vector3 shakeOffset;
    private float timer;
    private bool playing;


    public void SpawnAt(Vector3 position){
        GameObject go = new GameObject("SimpleExplosion");
        go.transform.position = position;

        SimpleExplosion explosion = go.AddComponent<SimpleExplosion>();
        explosion.explosionScale = explosionScale;
        explosion.Play();
        Destroy(go, 3.5f);
    }
    private void Play(){
        playing = true;
        CreateMaterials();
        debrisMaterial.color = new Color(0.75f, 0.77f, 0.82f);

        CreateFlash();
        CreateRing();
        CreateFire();
        CreateSparks();
        CreateDebris();
        CreateSmoke();
        CreateLight();

        if (Camera.main != null) shakenCamera = Camera.main.transform;
    }
    private void Update(){
        if (!playing) return;
        timer += Time.deltaTime;

        if (flashLight != null){
            flashLight.intensity = Mathf.Lerp(8f, 0f, timer / 0.4f);
            if (timer >= 0.4f) Destroy(flashLight.gameObject);
        }
        if (shakenCamera != null){
            float strength = 0.8f * Mathf.Clamp01(1f - timer / 0.45f);
            MoveCamera(Random.insideUnitSphere * strength);
            if (timer >= 0.45f) shakenCamera = null;
        }
    }
    private void OnDestroy(){
        if (shakenCamera != null) MoveCamera(Vector3.zero);
    }
    private void MoveCamera(Vector3 offset){
        shakenCamera.localPosition += offset - shakeOffset;
        shakeOffset = offset;
    }


    private void CreateFlash(){
        Color color = new Color(1f, 0.95f, 0.75f);
        ParticleSystem ps = CreateSystem("Fogonazo", glowMaterial, 5, 0.22f, 0.22f, 0f, 26f, 26f, color, color);
        SetBursts(ps, 1, 1);
        SetShape(ps, 0f);
        SetSize(ps, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.7f)));
        SetFade(ps, 0.3f);
    }
    private void CreateRing(){
        Color color = new Color(1f, 0.75f, 0.4f, 0.8f);
        ParticleSystem ps = CreateSystem("Onda", ringMaterial, 4, 0.5f, 0.5f, 0f, 42f, 42f, color, color);
        SetBursts(ps, 1, 1);
        SetShape(ps, 0f);
        SetSize(ps, new AnimationCurve(new Keyframe(0f, 0.1f, 0f, 2.6f), new Keyframe(1f, 1f, 0.2f, 0f)));
        SetFade(ps, 0.1f);
    }
    private void CreateFire(){
        ParticleSystem ps = CreateSystem("Fuego", puffMaterial, 3, 0.5f, 1f, 12f, 3.6f, 7.2f, new Color(1f, 0.85f, 0.2f), new Color(1f, 0.3f, 0.05f));
        SetBursts(ps, 10, 4);
        SetShape(ps, 2.2f);
        SetDrag(ps, 1.8f, 0.12f);
        SetSize(ps, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.3f)));
        SetFade(ps, 0.45f);
        SetSpin(ps, 90f);
    }
    private void CreateSparks(){
        ParticleSystem ps = CreateSystem("Chispas", glowMaterial, 6, 0.4f, 1f, 35f, 0.4f, 0.8f, new Color(1f, 0.9f, 0.5f), new Color(1f, 0.85f, 0.2f));
        SetBursts(ps, 25, 1);
        SetShape(ps, 1f);
        SetDrag(ps, 7f, 0.08f);
        SetGravity(ps, 1.5f);
        SetSize(ps, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.lengthScale = 2f;
        psr.velocityScale = 0.08f;
    }
    private void CreateDebris(){
        ParticleSystem ps = CreateSystem("Restos", debrisMaterial, 2, 1.1f, 1.9f, 20f, 0.44f, 1.1f, Color.white, Color.white);
        SetBursts(ps, 14, 1);
        SetShape(ps, 1.5f);
        SetGravity(ps, 2.2f);
        SetSize(ps, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));

        ParticleSystem.MainModule main = ps.main;
        main.startRotation3D = true;
        ParticleSystem.MinMaxCurve anyAngle = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationX = anyAngle;
        main.startRotationY = anyAngle;
        main.startRotationZ = anyAngle;

        ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        ParticleSystem.MinMaxCurve anySpin = new ParticleSystem.MinMaxCurve(-9f, 9f);
        spin.x = anySpin;
        spin.y = anySpin;
        spin.z = anySpin;

        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Mesh;
        psr.mesh = debrisMesh;
        psr.alignment = ParticleSystemRenderSpace.World;
    }
    private void CreateSmoke(){
        Color color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
        ParticleSystem ps = CreateSystem("Humo", puffMaterial, 1, 1.2f, 2.2f, 6f, 4.8f, 8f, color, color);
        SetBursts(ps, 3, 4);
        SetShape(ps, 2.5f);
        SetDrag(ps, 0.96f, 0.1f);
        SetGravity(ps, -0.05f);
        SetSize(ps, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));
        SetFade(ps, 0.2f);
        SetSpin(ps, 30f);
    }
    private void CreateLight(){
        flashLight = new GameObject("Destello").AddComponent<Light>();
        flashLight.transform.SetParent(transform, false);
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.6f, 0.2f);
        flashLight.range = 40f * explosionScale;
        flashLight.intensity = 8f;
    }


    private ParticleSystem CreateSystem(string systemName, Material material, int order, float lifeMin, float lifeMax, float speed, float sizeMin, float sizeMax, Color colorA, Color colorB){
        GameObject go = new GameObject(systemName);
        go.transform.SetParent(transform, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * explosionScale * 0.4f, speed * explosionScale);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin * explosionScale, sizeMax * explosionScale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = material;
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.maxParticleSize = 5f;
        psr.sortingOrder = order;

        ps.Play();
        return ps;
    }
    private void SetBursts(ParticleSystem ps, int count, int bursts){
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]{new ParticleSystem.Burst(0f, (short)count, (short)count, bursts, 0.09f)});
    }
    private void SetShape(ParticleSystem ps, float radius){
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = radius > 0f;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius * explosionScale;
    }
    private void SetDrag(ParticleSystem ps, float limit, float dampen){
        ParticleSystem.LimitVelocityOverLifetimeModule drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.limit = limit * explosionScale;
        drag.dampen = dampen;
    }
    private void SetGravity(ParticleSystem ps, float gravity){
        ParticleSystem.MainModule main = ps.main;
        main.gravityModifier = gravity * explosionScale;
    }
    private static void SetSize(ParticleSystem ps, AnimationCurve curve){
        ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }
    private static void SetSpin(ParticleSystem ps, float degrees){
        ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-degrees * Mathf.Deg2Rad, degrees * Mathf.Deg2Rad);
    }
    private static void SetFade(ParticleSystem ps, float solidUntil){
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[]{new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f)},
            new[]{new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, solidUntil), new GradientAlphaKey(0f, 1f)});
        ParticleSystem.ColorOverLifetimeModule colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        colorOverLife.color = new ParticleSystem.MinMaxGradient(fade);
    }


    private static void CreateMaterials(){
        if (puffMaterial != null) return;

        puffMaterial = CreateMaterial(PuffAlpha);
        glowMaterial = CreateMaterial((x, y, d) => Mathf.Pow(Mathf.Clamp01(1f - d), 1.5f));
        ringMaterial = CreateMaterial((x, y, d) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.13f), 2f));
        debrisMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        debrisMesh = CreateDebrisMesh();
    }
    private static float PuffAlpha(float x, float y, float d){
        float noise = Mathf.PerlinNoise(x * 5f + 3.1f, y * 5f + 7.7f) * 0.65f + Mathf.PerlinNoise(x * 12f + 11f, y * 12f + 5f) * 0.35f;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - d - noise * 0.45f) * 2.6f));
    }
    private static Material CreateMaterial(System.Func<float, float, float, float> alpha){
        const int side = 128;
        Texture2D texture = new Texture2D(side, side, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[side * side];
        for (int i = 0; i < pixels.Length; i++){
            float x = (i % side + 0.5f) / side;
            float y = (i / side + 0.5f) / side;
            float distance = new Vector2(x - 0.5f, y - 0.5f).magnitude * 2f;
            pixels[i] = new Color(1f, 1f, 1f, alpha(x, y, distance));
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return new Material(Shader.Find("Sprites/Default")){mainTexture = texture};
    }
    private static Mesh CreateDebrisMesh(){
        Vector3 top = new Vector3(0.1f, 0.35f, 0f);
        Vector3 bottom = new Vector3(-0.1f, -0.3f, 0.1f);
        Vector3[] rim = {new Vector3(-0.6f, 0f, -0.3f), new Vector3(-0.2f, 0.05f, 0.6f), new Vector3(0.7f, -0.05f, 0.15f), new Vector3(0.2f, 0f, -0.55f)};

        Vector3[] vertices = new Vector3[24];
        int[] triangles = new int[24];
        for (int i = 0; i < 4; i++){
            Vector3 a = rim[i];
            Vector3 b = rim[(i + 1) % 4];
            new[]{top, a, b, bottom, b, a}.CopyTo(vertices, i * 6);
        }
        for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

        Mesh mesh = new Mesh{name = "Debris", vertices = vertices, triangles = triangles, uv = new Vector2[24]};
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
