using UnityEngine;

public class ShipRotator : MonoBehaviour{
    [SerializeField] private Vector3 rotationSpeed = new Vector3(0f, 8f, 0f);

    private Vector3 startLocalPos;

    private void Start(){
        startLocalPos = transform.localPosition;
    }

    private void Update(){
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);

        float offsetY = Mathf.Sin(Time.time * 0.6f) * 0.15f;
        transform.localPosition = startLocalPos + Vector3.up * offsetY;
    }
}
