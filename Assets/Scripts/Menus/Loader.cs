using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;

public class Loader : MonoBehaviour{
    public enum Scene{
        TitleMenuScene,
        MainMenuScene,
        GameMenuScene
    }
    public static Loader Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Material transitionMaterial;

    private static readonly int ProgressProperty = Shader.PropertyToID("_Progress");
    private Material runtimeTransitionMat;
    private CanvasGroup blockerGroup; // Usado para bloquear clicks
    private bool isTransitioning = false;


    private void SetupTransitionOverlay(){
        // Creacion canvas bloq.
        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        blockerGroup = canvasObj.AddComponent<CanvasGroup>();
        blockerGroup.blocksRaycasts = false;

        // Creacion img = 100% pantalla
        GameObject imgObj = new GameObject("TransitionImage");
        imgObj.transform.SetParent(canvasObj.transform, false);

        Image img = imgObj.AddComponent<Image>();
        RectTransform rect = img.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (transitionMaterial != null){
            runtimeTransitionMat = new Material(transitionMaterial); // Se copia por precaucion
            runtimeTransitionMat.SetFloat(ProgressProperty, 0f);
            img.material = runtimeTransitionMat;
        }else{
            Debug.LogWarning("No se asignó Transition Material en Loader.");
            img.color = Color.black;
        }
    }
    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetupTransitionOverlay();
    }


    public static void Load(Scene targetSceneName){
        SceneManager.LoadScene(targetSceneName.ToString());
    }
    private IEnumerator AnimateProgress(float from, float to, float duration){
        if (runtimeTransitionMat == null || duration <= 0f) yield break;

        float timer = 0f;
        while (timer < duration){
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);
            float eased = Mathf.SmoothStep(from, to, t); // Paso "suave" entre % a %

            runtimeTransitionMat.SetFloat(ProgressProperty, eased);
            yield return null;
        }

        runtimeTransitionMat.SetFloat(ProgressProperty, to);
    }
    public static IEnumerator LoadAsync(Scene targetScene, float minWaitTime = 0f, Action<float> onProgress = null, float transitionDuration = 0.3f){
        if (Instance.isTransitioning) yield break;

        yield return Instance.StartCoroutine(Instance.LoadAsyncRoutine(targetScene, minWaitTime, onProgress, transitionDuration));
    }
    // minWaitTime = tiempo min en pantalla negra || transitionTime = tiempo de la transicion para pasar a pantalla negra
    private IEnumerator LoadAsyncRoutine(Scene targetScene, float minWaitTime, Action<float> onProgress, float transitionDuration){
        isTransitioning = true;
        blockerGroup.blocksRaycasts = true; // Bloqueamos clicks

        // Animacion
        yield return AnimateProgress(0f, 1f, transitionDuration);

        // Carga escena nueva
        AsyncOperation operation = SceneManager.LoadSceneAsync(targetScene.ToString());
        operation.allowSceneActivation = false; // Permite escena cargada al 90%

        float timer = 0f;
        while (operation.progress < 0.9f || timer < minWaitTime){
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        // Carga final
        operation.allowSceneActivation = true; // Permitimos cargar escena
        while (!operation.isDone){
            yield return null;
        }

        yield return AnimateProgress(1f, 0f, transitionDuration);
        blockerGroup.blocksRaycasts = false;
        isTransitioning = false;
    }


    public static void LoadPlayerAt(Transform player, Transform targetPosition, float transitionDuration = 0.35f){
        if (Instance == null || player == null) return;
        if (Instance.isTransitioning) return;
        
        Instance.StartCoroutine(Instance.LoadPlayerAtRoutine(player, targetPosition, transitionDuration));
    }
    private IEnumerator LoadPlayerAtRoutine(Transform player, Transform targetPosition, float transitionDuration){
        Vector3 finalPosition = targetPosition == null? new Vector3(0,0,0) : targetPosition.position;
        isTransitioning = true;
        blockerGroup.blocksRaycasts = true;

        yield return AnimateProgress(0f, 1f, transitionDuration);

        Transform container = player.parent;
        if (container != null){
            container.position = new Vector3(container.position.x, container.position.y, finalPosition.z);
        }

        player.position = finalPosition;
        player.localPosition = new Vector3(player.localPosition.x, player.localPosition.y, 0f);
        player.localRotation = Quaternion.identity;

        if (ShipMovementController.Instance != null){
            ShipMovementController.Instance.SnapCameraToShip();
        }

        yield return AnimateProgress(1f, 0f, transitionDuration);

        blockerGroup.blocksRaycasts = false;
        isTransitioning = false;
    }
}