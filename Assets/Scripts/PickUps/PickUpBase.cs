using System.Collections;
using UnityEngine;

public abstract class PickupBase : MonoBehaviour{
    [Header("Parametros")]
    [SerializeField] private bool eterno = false;
    [SerializeField] private float collectDuration = 0.35f;
    [SerializeField] private float collectScale = 1.5f;
    [SerializeField] private float collectSpinSpeed = 900f;

    [Header("Sonido")]
    [SerializeField] private SoundData pickUpSound;

    private const int ScorePoints = 5;

    private bool isCollected = false;
    private bool isAnimating = false;
    private Vector3 initialLocalPos;
    private Vector3 initialLocalScale;

    protected virtual void Awake(){
        initialLocalPos = transform.localPosition;
        initialLocalScale = transform.localScale;
    }
    protected virtual void Start(){
        if(!eterno) Destroy(gameObject, 15f);
    }
    protected virtual void Update(){
        float spinSpeed = isAnimating ? collectSpinSpeed : 90f;
        transform.Rotate(Vector3.up * spinSpeed * Time.deltaTime, Space.World);
    }


    private void OnTriggerEnter(Collider other){
        if (isCollected) return;

        
        ShipStatusController playerShip = other.GetComponentInParent<ShipStatusController>();
        if (playerShip == null) return;

        isCollected = true;
        SoundManager.Instance.PlaySFX(pickUpSound);
        ApplyEffect(playerShip.gameObject);
        playerShip.AddScore(ScorePoints);

        StartCoroutine(CollectCoroutine(playerShip.transform));
    }
    private IEnumerator CollectCoroutine(Transform shipTransform){
        isAnimating = true;
        Vector3 startPos = transform.position;
        float elapsed = 0f;

        while (elapsed < collectDuration){
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / collectDuration);

            float scale = t < 0.3f
                ? Mathf.Lerp(1f, collectScale, t / 0.3f)
                : Mathf.Lerp(collectScale, 0f, (t - 0.3f) / 0.7f);
            transform.localScale = initialLocalScale * scale;

            if (shipTransform != null) transform.position = Vector3.Lerp(startPos, shipTransform.position, t * t);
            yield return null;
        }

        isAnimating = false;
        if (!eterno){
            Destroy(gameObject);
            yield break;
        }
        SetCollected(true);
    }
    private void SetCollected(bool value){
        isCollected = value;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = value;
    }
    public void ResetPickup(){
        if (!isCollected) return;

        StopAllCoroutines();
        isAnimating = false;
        transform.localPosition = initialLocalPos;
        transform.localScale = initialLocalScale;
        SetCollected(false);
    }

    protected abstract void ApplyEffect(GameObject player);
}