using System;
using System.Collections;
using UnityEngine;

public class Checkpoint : MonoBehaviour{
    public event EventHandler<Transform> OnCheckPointEnter;
    
    [Header("Referencias")]
    [SerializeField] private Transform ringContainer;
    [SerializeField] private GameObject pyramidPrefab;
    [SerializeField] private GameObject textObject;

    [Header("Parametros")]
    [SerializeField] private int pyramidCount = 8;
    [SerializeField] private float ringRadius = 2.5f;
    [SerializeField] private float ringOrbitSpeed = 45f;
    [SerializeField] private float pyramidSpinSpeed = 240f;
    [SerializeField] private float blinkInterval = 0.15f;
    [SerializeField] private float collectDuration = 0.3f;
    [SerializeField] private Vector2 viewportMargin = new Vector2(0.08f, 0.1f);

    private Transform[] pyramids;
    private float blinkTimer;
    private bool isCollected = false;
    private Vector3 initialRingLocalPos;
    private Vector3 initialRingLocalScale;


    private void Awake(){
        if (ringContainer != null){
            initialRingLocalPos = ringContainer.localPosition;
            initialRingLocalScale = ringContainer.localScale;
        }
    }
    private void SpawnRingPyramids(){
        if (ringContainer == null || pyramidPrefab == null || pyramidCount <= 0) return;

        pyramids = new Transform[pyramidCount];
        float angleStep = 360f / pyramidCount;

        for (int i = 0; i < pyramidCount; i++){
            float angleRad = i * angleStep * Mathf.Deg2Rad;
            Vector3 localPos = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * ringRadius;

            GameObject pyramidObj = Instantiate(pyramidPrefab, ringContainer);
            pyramidObj.transform.localPosition = localPos;
            pyramidObj.transform.LookAt(ringContainer.position, ringContainer.forward);

            pyramids[i] = pyramidObj.transform;
        }
    }
    private void Start(){
        SpawnRingPyramids();
    }
    private void RotateRing(float speedMultiplier){
        if (ringContainer != null){
            ringContainer.Rotate(Vector3.forward * (ringOrbitSpeed * speedMultiplier) * Time.deltaTime, Space.Self);
        }

        if (pyramids != null){
            float reverseDir = -Mathf.Sign(ringOrbitSpeed);
            for (int i = 0; i < pyramids.Length; i++){
                if (pyramids[i] != null){
                    pyramids[i].Rotate(Vector3.up * (pyramidSpinSpeed * reverseDir * speedMultiplier) * Time.deltaTime, Space.Self);
                }
            }
        }
    }
    private void Update(){
        if (isCollected) return;

        RotateRing(1f);

        if (textObject != null){
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= blinkInterval){
                blinkTimer = 0f;
                textObject.SetActive(!textObject.activeSelf);
            }
        }
    }
    
    
    private IEnumerator CompressIntoShipCoroutine(Transform shipTransform){
        if (textObject != null) textObject.SetActive(false);

        Vector3 startScale = ringContainer != null ? ringContainer.localScale : Vector3.one;
        float elapsed = 0f;

        while (elapsed < collectDuration){
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / collectDuration);
            float easeIn = t * t;

            if (ringContainer != null){
                if (shipTransform != null){
                    ringContainer.position = Vector3.Lerp(transform.position, shipTransform.position, easeIn);
                }
                ringContainer.localScale = Vector3.Lerp(startScale, Vector3.zero, easeIn);
            }

            RotateRing(3f);
            yield return null;
        }

        if (ringContainer != null) ringContainer.gameObject.SetActive(false);
    }
    private void OnTriggerEnter(Collider other){
        if (isCollected) return;
        if (!other.CompareTag("Player")) return;

        isCollected = true;
        OnCheckPointEnter?.Invoke(this, this.transform);
        StartCoroutine(CompressIntoShipCoroutine(other.transform));
    }


    public void ResetCheckpoint(){
        StopAllCoroutines();
        isCollected = false;

        if (ringContainer != null){
            ringContainer.gameObject.SetActive(true);
            ringContainer.localPosition = initialRingLocalPos;
            ringContainer.localScale = initialRingLocalScale;
        }

        if (textObject != null){
            textObject.SetActive(true);
            blinkTimer = 0f;
        }
    }
    
    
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