using UnityEngine;

public class ConstantRotation : MonoBehaviour {
    [SerializeField] private float rotationSpeed = 90f; // degrees per second

    private void Update() {
        transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);
    }
}
