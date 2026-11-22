using UnityEngine;

public class ShipRotator : MonoBehaviour{
    [Header("Rotacion")]
    [SerializeField] private Vector3 rotationSpeed = new Vector3(0f, 8f, 0f);

    [Header("Flotacion")]
    [SerializeField] private float bobAmplitude = 0.15f;
    [SerializeField] private float bobFrequency = 0.6f;

    private Vector3 startLocalPos;

    private void Start(){
        startLocalPos = transform.localPosition;
    }

    private void Update(){
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);

        float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.localPosition = startLocalPos + Vector3.up * offsetY;
    }
}
