using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class GameInput : MonoBehaviour{
    public static GameInput Instance {get; private set;}

    // Play
    public event EventHandler<float> OnRollAction;
    public event EventHandler OnShootLaserStarted;
    public event EventHandler OnShootLaserCanceled;
    public event EventHandler OnShootBombAction;
    public event EventHandler OnPauseAction;
    public event EventHandler<int> OnSelectCheckpoint;

    // Menu
    //public event EventHandler<Vector2> OnMenuNavigateAction;
    public event EventHandler OnMenuSubmitAction;
    public event EventHandler OnMenuCancelAction;
    public event EventHandler OnMenuClickAction;
    public event EventHandler OnMenuSoundTestAction;


    private static PlayerInputActions playerInputActions;

    private void Awake(){
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        if(Instance != null) Debug.LogError("Mas de un game input");
        Instance = this;
        playerInputActions = new PlayerInputActions();

        // Subscripciones PLAY
        playerInputActions.Player.Roll.performed += Roll_performed;

        playerInputActions.Player.ShootLaser.started += ShootLaser_started;
        playerInputActions.Player.ShootLaser.canceled += ShootLaser_canceled;
        playerInputActions.Player.ShootBomb.performed += ShootBomb_performed;

        playerInputActions.Player.Pause.performed += Pause_performed;

        playerInputActions.Player.SelectCheckpoint.performed += SelectCheckpoint_performed;

        // Subscripciones MENU
        playerInputActions.Menu.Submit.performed += Submit_performed; 
        playerInputActions.Menu.Cancel.performed += Cancel_performed;
        playerInputActions.Menu.Click.performed += Click_performed;
        playerInputActions.Menu.SoundTest.performed += SoundTest_performed;

        DontDestroyOnLoad(gameObject);
    }
    private void OnDestroy() {
        if (Instance == this && playerInputActions != null) playerInputActions.Dispose();
    }


    // Modos
    public void SwitchToMenuControls(){
        playerInputActions.Player.Disable();
        playerInputActions.Menu.Enable();

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
    public void SwitchToGameplayControls(){
        playerInputActions.Menu.Disable();
        playerInputActions.Player.Enable();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Confined;
    }
    public void DisableControls(){
        playerInputActions.Player.Disable();
        playerInputActions.Menu.Disable();
    }
    
    
    // Eventos PLAY
    public Vector2 GetMovementVectorNormalized(){
        Vector2 inputVector = playerInputActions.Player.Move.ReadValue<Vector2>();
        inputVector = inputVector.normalized;
        return inputVector;
    }
    public Vector2 GetMouseScreenPosition(){
        Vector2 inputVector = playerInputActions.Player.Look.ReadValue<Vector2>();
        return inputVector;
    }
    public Vector2 GetAimStickVector(){
        Vector2 inputVector = playerInputActions.Player.AimStick.ReadValue<Vector2>();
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

    public void Pause_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnPauseAction?.Invoke(this, EventArgs.Empty);
    }

    public void SelectCheckpoint_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        if (!obj.performed) return;

        int index = Mathf.RoundToInt(obj.ReadValue<float>()) - 1;
        if (index >= 0) OnSelectCheckpoint?.Invoke(this, index);
    }

    // Eventos MENU
    public Vector2 GetNavigationVector(){
        Vector2 inputVector = playerInputActions.Menu.Navigate.ReadValue<Vector2>();
        return inputVector;
    }
    public void Submit_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnMenuSubmitAction?.Invoke(this, EventArgs.Empty);
    }
    public void Cancel_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnMenuCancelAction?.Invoke(this, EventArgs.Empty);
    }
    public void Click_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        if (obj.ReadValueAsButton()) OnMenuClickAction?.Invoke(this, EventArgs.Empty);
    }
    public void SoundTest_performed(UnityEngine.InputSystem.InputAction.CallbackContext obj){
        OnMenuSoundTestAction?.Invoke(this, EventArgs.Empty);
    }
}
