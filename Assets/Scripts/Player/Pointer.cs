using UnityEngine;

public class Pointer : MonoBehaviour{
    [Header("Referencias")]
    [SerializeField] private Transform aimTarget3D;
    [SerializeField] private Transform secondTarget;

    [Header("Ajustes de Proyección")]
    [SerializeField] private float distanceFromCamera = 35f;
    [SerializeField] private float chaseSpeed = 12f;
    
    private RectTransform rectTransform;
    private Camera mainCamera;
    private Vector2 clampedScreenPos;

    private void Awake() {
        rectTransform = GetComponent<RectTransform>(); // Transform en un canvas
        mainCamera = Camera.main;
    }
    private void OnEnable() {
        Cursor.lockState = CursorLockMode.Confined; // Limita cursor a la ventana
        Cursor.visible = false;
    }
    private void OnDisable() {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LateUpdate() { // Evitamos asi desfases raros
        if (GameInput.Instance == null) return;
        Vector2 rawMousePos = GameInput.Instance.GetMouseScreenPosition();
        
        // 2D
        clampedScreenPos.x = Mathf.Clamp(rawMousePos.x, 0f, Screen.width);
        clampedScreenPos.y = Mathf.Clamp(rawMousePos.y, 0f, Screen.height);

        rectTransform.position = clampedScreenPos;

        if(secondTarget != null){
            secondTarget.position = 
            Vector2.Lerp(secondTarget.position, rectTransform.position, Time.deltaTime * chaseSpeed);
        }

        // 3D
        if (aimTarget3D != null && mainCamera != null) {
            Vector3 screenPoint = new Vector3(clampedScreenPos.x, clampedScreenPos.y, distanceFromCamera);
            aimTarget3D.position = mainCamera.ScreenToWorldPoint(screenPoint);
        }
    }

    // Dibuja una esfera en Scene
    private void OnDrawGizmos() {
        if (aimTarget3D == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(aimTarget3D.position, 0.5f);
    }
}
