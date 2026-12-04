using UnityEngine;
using UnityEngine.UI; //

public class Pointer : MonoBehaviour{
    public static Pointer Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform secondTarget;

    [Header("Parametros")]
    [SerializeField] private float distanceFromCamera = 35f;
    [SerializeField] private float maxAimDistance = 150f;
    [SerializeField] private float aimAssistRadius = 1.2f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float chaseSpeed = 12f;

    [Space]
    [SerializeField] private Color normalReticleColor = Color.green;
    [SerializeField] private Color lockedReticleColor = Color.red;
    [SerializeField] private float lockedScaleMultiplier = 1.35f;
    
    private RectTransform rectTransform;
    private Image secondTargetImage;
    private Vector3 initialSecondTargetScale;
    private Camera mainCamera;
    private Vector2 clampedScreenPos;
    private Transform lookingTarget; // Enemigo visto
    private Transform lockedTarget; // Enemigo elegido

    private void Awake() {
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        rectTransform = GetComponent<RectTransform>(); // Transform en un canvas
        mainCamera = Camera.main;

        if (secondTarget != null){
            secondTargetImage = secondTarget.GetComponent<Image>(); // Necesario para cambio color
            initialSecondTargetScale = secondTarget.localScale;
        }
    }
    private void OnEnable() {
        Cursor.lockState = CursorLockMode.Confined; // Limita cursor a la ventana
        Cursor.visible = false;
    }
    private void OnDisable() {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    
    public Transform GetHoveredTarget(){ return lookingTarget;}
    public void SetLockOnTarget(Transform target){
        lockedTarget = target;

        if (secondTarget != null){
            secondTarget.localScale = lockedTarget != null?
                initialSecondTargetScale * lockedScaleMultiplier:
                initialSecondTargetScale;
        }

        if (secondTargetImage != null) secondTargetImage.color = lockedTarget != null ? lockedReticleColor : normalReticleColor;
    }
    
    private void LateUpdate() { // Evitamos asi desfases raros
        if (GameInput.Instance == null) return;
        Vector2 rawMousePos = GameInput.Instance.GetMouseScreenPosition();
        
        // 2D
        clampedScreenPos.x = Mathf.Clamp(rawMousePos.x, 0f, Screen.width);
        clampedScreenPos.y = Mathf.Clamp(rawMousePos.y, 0f, Screen.height);

        rectTransform.position = clampedScreenPos;

        // 3D
        Ray ray = mainCamera.ScreenPointToRay(clampedScreenPos);
        if (Physics.SphereCast(ray, aimAssistRadius, out RaycastHit hit, maxAimDistance, enemyLayer)){
            lookingTarget = hit.transform;
            if (aimTarget3D != null) aimTarget3D.position = hit.collider.bounds.center;
        }else{
            lookingTarget = null;
            if (aimTarget3D != null){
                Vector3 screenPoint = new Vector3(clampedScreenPos.x, clampedScreenPos.y, distanceFromCamera);
                aimTarget3D.position = mainCamera.ScreenToWorldPoint(screenPoint);
            }
        }

        // Segundo pointer
        if (secondTarget != null){
            Vector2 targetScreenPos = rectTransform.position;

            if (lockedTarget != null && lockedTarget.gameObject.activeInHierarchy){
                Vector3 lockedScreen = mainCamera.WorldToScreenPoint(lockedTarget.position);
                if (lockedScreen.z > 0f) targetScreenPos = lockedScreen;
            }

            secondTarget.position = Vector2.Lerp(secondTarget.position, targetScreenPos, Time.deltaTime * chaseSpeed);
        }
    }

    // Dibuja una esfera en Scene
    private void OnDrawGizmos() {
        if (aimTarget3D == null) return;
        Gizmos.color = lookingTarget != null ? Color.red : Color.cyan;
        Gizmos.DrawWireSphere(aimTarget3D.position, 0.5f);
    }
}
