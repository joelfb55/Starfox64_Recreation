using UnityEngine;
using UnityEngine.UI; //

public class Pointer : MonoBehaviour{
    public static Pointer Instance {get; private set;}

    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform secondTarget;

    [Header("Parametros")]
    [SerializeField] private float distanceFromCamera = 35f;
    [SerializeField] private float levelMaxAimDistance = 200f;
    [SerializeField] private float bossMaxAimDistance = 600f;
    [SerializeField] private float aimAssistRadius = 1.2f;
    [SerializeField] private float stickAimSpeed = 1.2f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Colores")]
    [SerializeField] private Color normalColor = new Color(0.255f, 1f, 0.322f);
    [SerializeField] private Color searchingInteriorColor = Color.red;
    [SerializeField] private Color searchingExteriorColor = Color.yellow;
    [SerializeField] private Color lockedExteriorColor = Color.red;

    private RectTransform rectTransform;
    private Image pointerImage;
    private Image secondTargetImage;
    private Vector3 initialSecondTargetScale;
    private Camera mainCamera;
    private Transform lookingTarget; // Enemigo visto
    private Transform lockedTarget; // Enemigo elegido
    private Vector2 pointerScreenPos;
    private Vector2 lastMousePos = new Vector2(float.NaN, float.NaN);

    private void Awake() {
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        rectTransform = GetComponent<RectTransform>(); // Transform en un canvas
        pointerImage = GetComponent<Image>();
        mainCamera = Camera.main;

        if (secondTarget != null){
            secondTargetImage = secondTarget.GetComponent<Image>(); // Necesario para cambio color
            initialSecondTargetScale = secondTarget.localScale;
        }
        SetLockOnTarget(null);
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
        bool isSearching = lockedTarget == null && ShipShooterController.Instance != null && ShipShooterController.Instance.IsLaserCharged();

        if (secondTarget != null){
            secondTarget.localScale = lockedTarget != null || isSearching?
                initialSecondTargetScale * 0.5f:
                initialSecondTargetScale;
        }

        if (pointerImage != null) pointerImage.color = isSearching ? searchingInteriorColor : normalColor;
        if (secondTargetImage != null) secondTargetImage.color = isSearching ? searchingExteriorColor : (lockedTarget != null ? lockedExteriorColor : normalColor);
    }
    
    private void LateUpdate() { // Evitamos asi desfases raros
        if (GameInput.Instance == null || Time.timeScale == 0f) return;
        Vector2 rawMousePos = GameInput.Instance.GetMouseScreenPosition();
        Vector2 aimStick = GameInput.Instance.GetAimStickVector();

        if (aimStick != Vector2.zero) pointerScreenPos += aimStick * stickAimSpeed * Screen.height * Time.deltaTime;
        else if (rawMousePos != lastMousePos) pointerScreenPos = rawMousePos;
        lastMousePos = rawMousePos;

        // 2D
        Vector2 clampedScreenPos = new Vector2(Mathf.Clamp(pointerScreenPos.x, 0f, Screen.width), Mathf.Clamp(pointerScreenPos.y, 0f, Screen.height));
        pointerScreenPos = clampedScreenPos;

        rectTransform.position = clampedScreenPos;

        // 3D
        bool isInBoss = ShipMovementController.Instance != null && ShipMovementController.Instance.IsInBoss;
        float maxAimDistance = isInBoss ? bossMaxAimDistance : levelMaxAimDistance;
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

            secondTarget.position = Vector2.Lerp(secondTarget.position, targetScreenPos, Time.deltaTime * 12f);
        }
    }

    // Dibuja una esfera en Scene
    private void OnDrawGizmos() {
        if (aimTarget3D == null) return;
        Gizmos.color = lookingTarget != null ? Color.red : Color.cyan;
        Gizmos.DrawWireSphere(aimTarget3D.position, 0.5f);
    }
}
