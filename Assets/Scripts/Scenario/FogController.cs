using System.Collections;
using UnityEngine;

public class FogController : MonoBehaviour{
    public static FogController Instance {get; private set;}

    [SerializeField] private float levelFogEnd = 300f;
    [SerializeField] private float bossFogEnd = 600f;

    private Coroutine transitionRoutine;


    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(this);
            return;
        }
        Instance = this;
    }
    private void Start(){
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        if (Camera.main != null) RenderSettings.fogColor = Camera.main.backgroundColor;
        RenderSettings.fogStartDistance = 0f;
        RenderSettings.fogEndDistance = levelFogEnd;
    }
    private void OnDestroy(){
        if (Instance == this) Instance = null;
    }


    public void EnterBoss(){
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(TransitionRoutine(bossFogEnd));
    }
    public void ExitBoss(){
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = null;
        RenderSettings.fogEndDistance = levelFogEnd;
    }
    private IEnumerator TransitionRoutine(float targetEnd){
        float initialEnd = RenderSettings.fogEndDistance;
        float elapsed = 0f;

        while (elapsed < 3f){
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / 3f);
            RenderSettings.fogEndDistance = Mathf.Lerp(initialEnd, targetEnd, t);
            yield return null;
        }

        RenderSettings.fogEndDistance = targetEnd;
        transitionRoutine = null;
    }
}
