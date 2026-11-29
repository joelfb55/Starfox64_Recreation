using UnityEngine;

public class Checkpoint : MonoBehaviour{
    [Header("Parametros")]
    [SerializeField] private Vector2 viewportMargin = new Vector2(0.08f, 0.1f);

    private void OnDrawGizmos(){ DrawBoundsGizmo(false);}
    private void OnDrawGizmosSelected(){ DrawBoundsGizmo(true);}
    private void DrawBoundsGizmo(bool isSelected){
        Camera cam = Camera.main;
        if (cam == null || cam.transform.parent == null) return;

        Transform playerContainer = cam.transform.parent;
        float distZ = Mathf.Abs(cam.transform.localPosition.z);

        // Esquinas visibles de la camara a la distancia del (0,0,0) del contenedor
        Vector3 worldBL = cam.ViewportToWorldPoint(new Vector3(viewportMargin.x, viewportMargin.y, distZ));
        Vector3 worldTR = cam.ViewportToWorldPoint(new Vector3(1f - viewportMargin.x, 1f - viewportMargin.y, distZ));

        Vector3 localBL = playerContainer.InverseTransformPoint(worldBL);
        Vector3 localTR = playerContainer.InverseTransformPoint(worldTR);

        float minX = playerContainer.position.x + localBL.x;
        float maxX = playerContainer.position.x + localTR.x;
        float minY = playerContainer.position.y + localBL.y;
        float maxY = playerContainer.position.y + localTR.y;

        // Caja proyectada en la Z del checkpoint
        Vector3 boxCenter = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, transform.position.z);
        Vector3 boxSize = new Vector3(Mathf.Abs(maxX - minX), Mathf.Abs(maxY - minY), 0.1f);

        Gizmos.color = isSelected ? Color.cyan : new Color(0f, 0.8f, 1f, 0.45f);
        Gizmos.DrawWireCube(boxCenter, boxSize);

        // Punto de aparicion de la nave
        bool isInside = transform.position.x >= minX && transform.position.x <= maxX &&
                        transform.position.y >= minY && transform.position.y <= maxY;

        Gizmos.color = isInside ? Color.green : Color.red;
        Gizmos.DrawSphere(transform.position, 0.35f);

        if (isSelected) Gizmos.DrawLine(boxCenter, transform.position);
    }
}