using System;
using UnityEngine;

public class GameManager : MonoBehaviour{
    public static GameManager Instance { get; private set; }

    [Header("Referencias")]
    [SerializeField] private PauseMenuUI pauseMenuUI;


    private bool isPaused = false;

    private void Awake() {
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    private void Start(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnPauseAction += GameInput_OnPauseAction;
            GameInput.Instance.OnMenuCancelAction += GameInput_OnMenuCancelAction;
            GameInput.Instance.OnSelectCheckpoint += GameInput_OnSelectCheckpointAction;
        }
        
        if (pauseMenuUI != null) pauseMenuUI.Close();
        
        GameInput.Instance.SwitchToGameplayControls();
    }
    private void OnDestroy(){
        Time.timeScale = 1f;
        if (GameInput.Instance != null){
            GameInput.Instance.OnPauseAction -= GameInput_OnPauseAction;
            GameInput.Instance.OnMenuCancelAction -= GameInput_OnMenuCancelAction;
            GameInput.Instance.OnSelectCheckpoint -= GameInput_OnSelectCheckpointAction;
        }
    }


    private void GameInput_OnPauseAction(object sender, EventArgs e) { PauseGame();}
    private void GameInput_OnMenuCancelAction(object sender, EventArgs e){ if(isPaused) ResumeGame();}
    public void PauseGame(){
        if (isPaused) return;
        isPaused = true;

        Time.timeScale = 0f;
        if (GameInput.Instance != null) GameInput.Instance.SwitchToMenuControls();
        if (pauseMenuUI != null) pauseMenuUI.Open();
    }
    public void ResumeGame(){
        if (!isPaused) return;
        isPaused = false;

        Time.timeScale = 1f;
        if (pauseMenuUI != null) pauseMenuUI.Close();
        if (GameInput.Instance != null) GameInput.Instance.SwitchToGameplayControls();
    }
    private void GameInput_OnSelectCheckpointAction(object sender, int index){
        Debug.Log("checkPoint " + index);
    }

}
