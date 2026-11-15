using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class GameInput : MonoBehaviour{

    public event EventHandler<float> OnRollAction;

    public event EventHandler OnShootLaserStarted;
    public event EventHandler OnShootLaserCanceled;
    public event EventHandler OnShootBombAction;

    public static GameInput Instance {get; private set;}
    private PlayerInputActions playerInputActions;


    private void Awake(){
        if(Instance != null) Debug.LogError("Mas de un game input");
        Instance = this;

        playerInputActions = new PlayerInputActions();
        playerInputActions.Player.Enable();

        playerInputActions.Player.Roll.performed += Roll_performed;

        playerInputActions.Player.ShootLaser.started += ShootLaser_started;
        playerInputActions.Player.ShootLaser.canceled += ShootLaser_canceled;
        playerInputActions.Player.ShootBomb.performed += ShootBomb_performed;
    }
    private void OnDestroy() {
        playerInputActions.Player.Disable();
    }
    
    public Vector2 GetMovementVectorNormalized(){
        Vector2 inputVector = playerInputActions.Player.Move.ReadValue<Vector2>();
        inputVector = inputVector.normalized;
        return inputVector;
    }
    public Vector2 GetMouseScreenPosition(){
        Vector2 inputVector = playerInputActions.Player.Look.ReadValue<Vector2>();
        return inputVector;
    }
    public void Roll_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnRollAction?.Invoke(this, obj.ReadValue<float>());
    }
    public void ShootLaser_started(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnShootLaserStarted?.Invoke(this, EventArgs.Empty);
    }
    public void ShootLaser_canceled(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnShootLaserCanceled?.Invoke(this, EventArgs.Empty);
    }

    public void ShootBomb_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnShootBombAction?.Invoke(this, EventArgs.Empty);
    }
}
