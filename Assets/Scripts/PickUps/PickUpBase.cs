using UnityEngine;

public abstract class PickupBase : MonoBehaviour{
    [Header("Referencias")]
    [SerializeField] private GameObject pickupVFX;

    [Header("Parametros")]
    [SerializeField] private float rotateSpeed = 90f;
    [SerializeField] private float lifeTime = 15f;

    private bool isCollected = false;

    protected virtual void Start(){
        Destroy(gameObject, lifeTime);
    }
    protected virtual void Update(){
        transform.Rotate(Vector3.up * rotateSpeed * Time.deltaTime, Space.World);
    }


    private void OnTriggerEnter(Collider other){
        if (isCollected) return;

        ShipStatusController playerShip = other.GetComponentInParent<ShipStatusController>();
        if (playerShip == null){
          Debug.Log("no");
          return;  
        } 

        isCollected = true;
        ApplyEffect(playerShip.gameObject);

        if (pickupVFX != null) Instantiate(pickupVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }

    protected abstract void ApplyEffect(GameObject player);
}