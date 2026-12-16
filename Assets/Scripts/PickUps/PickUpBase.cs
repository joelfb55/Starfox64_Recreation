using UnityEngine;

public abstract class PickupBase : MonoBehaviour{
    [Header("Parametros")]
    [SerializeField] private bool eterno = false;

    [Header("Sonido")]
    [SerializeField] private SoundData pickUpSound;

    private bool isCollected = false;

    protected virtual void Start(){
        if(!eterno) Destroy(gameObject, 15f);
    }
    protected virtual void Update(){
        transform.Rotate(Vector3.up * 90f * Time.deltaTime, Space.World);
    }


    private void OnTriggerEnter(Collider other){
        if (isCollected) return;

        
        ShipStatusController playerShip = other.GetComponentInParent<ShipStatusController>();
        if (playerShip == null){
          Debug.Log("no");
          return;  
        } 

        isCollected = true;
        SoundManager.Instance.PlaySFX(pickUpSound);
        ApplyEffect(playerShip.gameObject);

        Destroy(gameObject);
    }

    protected abstract void ApplyEffect(GameObject player);
}