using UnityEngine;

public class SimpleExplosionEffect : MonoBehaviour{
    private Light flashLight;
    private Transform shakenCamera;
    private Vector3 shakeOffset;
    private float timer;


    private void Start(){
        flashLight = GetComponentInChildren<Light>();
        if (Camera.main != null) shakenCamera = Camera.main.transform;
        Destroy(gameObject, 3.5f);
    }
    private void Update(){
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
}
