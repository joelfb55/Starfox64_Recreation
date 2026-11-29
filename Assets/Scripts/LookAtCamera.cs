using UnityEngine;

public class LookAtCamera : MonoBehaviour{
    public enum Mode{
        CameraForward,       // = rot. cam.
        LookAtCamera,        // +Z to cam
        LookAtCameraFlipped, 
        YAxisOnly            
    }

    [Header("Parametros")]
    [SerializeField] private Mode mode = Mode.CameraForward;

    private Transform camTransform;

    private void Start(){
        if (Camera.main != null) camTransform = Camera.main.transform;
    }
    private void LateUpdate(){
        if (camTransform == null) return;

        switch (mode){
            case Mode.CameraForward:
                transform.rotation = camTransform.rotation;
                break;

            case Mode.LookAtCamera:
                transform.LookAt(camTransform);
                break;

            case Mode.LookAtCameraFlipped:
                transform.LookAt(transform.position + camTransform.rotation * Vector3.forward, camTransform.rotation * Vector3.up);
                break;

            case Mode.YAxisOnly:
                Vector3 direction = camTransform.position - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(-direction);
                break;
        }
    }
}
