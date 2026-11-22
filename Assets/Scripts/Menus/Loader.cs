using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using UnityEngine.SceneManagement;

public class Loader : MonoBehaviour{
    public enum Scene{
        TitleMenuScene,
        MainMenuScene,
        GameMenuScene
    }

    private static readonly int ProgressProperty = Shader.PropertyToID("_Progress");
    private static Loader instance;

    [Header("Transición")]
    [SerializeField] private Material transitionMaterial;

    private Material runtimeTransitionMat;
    private CanvasGroup blockerGroup;
    private bool isTransitioning = false;

    private void Awake(){
        if (instance != null && instance != this){
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SetupTransitionOverlay();
    }

    public static void Load(Scene targetSceneName){
        SceneManager.LoadScene(targetSceneName.ToString());
    }

    public static IEnumerator LoadAsync(Scene targetScene, float minWaitTime = 0f, Action<float> onProgress = null, float transitionDuration = 0.3f){
        EnsureInstanceExists();

        if (instance.isTransitioning) yield break;

        yield return instance.StartCoroutine(instance.LoadAsyncRoutine(targetScene, minWaitTime, onProgress, transitionDuration));
    }

    private static void EnsureInstanceExists(){
        if (instance != null) return;

        GameObject loaderObj = new GameObject("[Loader]");
        // Awake() se ejecutará automáticamente al añadir el componente
        loaderObj.AddComponent<Loader>();
    }

    private void SetupTransitionOverlay(){
        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        blockerGroup = canvasObj.AddComponent<CanvasGroup>();
        blockerGroup.blocksRaycasts = false;

        GameObject imgObj = new GameObject("TransitionImage");
        imgObj.transform.SetParent(canvasObj.transform, false);

        Image img = imgObj.AddComponent<Image>();
        RectTransform rect = img.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Si se creó al vuelo en el Editor sin pasar por TitleMenuScene, busca el material por ruta
        #if UNITY_EDITOR
        if (transitionMaterial == null){
            transitionMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_MenuTransition.mat");
        }
        #endif

        if (transitionMaterial != null){
            runtimeTransitionMat = new Material(transitionMaterial);
            runtimeTransitionMat.SetFloat(ProgressProperty, 0f);
            img.material = runtimeTransitionMat;
        }
        else{
            Debug.LogWarning("No se asignó Transition Material en Loader.");
            img.color = Color.black;
        }
    }

    private IEnumerator LoadAsyncRoutine(Scene targetScene, float minWaitTime, Action<float> onProgress, float transitionDuration){
        isTransitioning = true;
        blockerGroup.blocksRaycasts = true;

        yield return AnimateProgress(0f, 1f, transitionDuration);

        AsyncOperation operation = SceneManager.LoadSceneAsync(targetScene.ToString());
        operation.allowSceneActivation = false;

        float timer = 0f;

        while (operation.progress < 0.9f || timer < minWaitTime){
            timer += Time.unscaledDeltaTime;

            float normalizedProgress = Mathf.Clamp01(operation.progress / 0.9f);
            onProgress?.Invoke(normalizedProgress);

            yield return null;
        }

        onProgress?.Invoke(1f);
        operation.allowSceneActivation = true;

        while (!operation.isDone){
            yield return null;
        }

        yield return AnimateProgress(1f, 0f, transitionDuration);

        blockerGroup.blocksRaycasts = false;
        isTransitioning = false;
    }

    private IEnumerator AnimateProgress(float from, float to, float duration){
        if (runtimeTransitionMat == null || duration <= 0f) yield break;

        float timer = 0f;
        while (timer < duration){
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float eased = Mathf.SmoothStep(from, to, t);

            runtimeTransitionMat.SetFloat(ProgressProperty, eased);
            yield return null;
        }

        runtimeTransitionMat.SetFloat(ProgressProperty, to);
    }
}