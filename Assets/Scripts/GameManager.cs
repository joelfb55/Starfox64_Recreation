using System;
using UnityEngine;

public class GameManager : MonoBehaviour{
    public static GameManager Instance { get; private set; }

    [Header("Referencias")]
    [SerializeField] private GameObject playerShip;
    [SerializeField] private PauseMenuUI pauseMenuUI;
    [SerializeField] private Checkpoint[] checkPoints = new Checkpoint[3];

    private bool isPaused = false;
    private Transform actualPickedCheckPoint;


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
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].OnCheckPointEnter += Checkpoint_OnCheckPointEnter;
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
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].OnCheckPointEnter -= Checkpoint_OnCheckPointEnter;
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
    
    
    private void Checkpoint_OnCheckPointEnter(object sender, Transform checkpoint){ actualPickedCheckPoint = checkpoint;}
    private void GameInput_OnSelectCheckpointAction(object sender, int index){
        if (checkPoints == null || index < 0 || index >= checkPoints.Length) return;
        if (checkPoints[index] == null || playerShip == null) return;

        Loader.LoadPlayerAt(playerShip.transform, checkPoints[index].transform);
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].ResetCheckpoint();
        }
    }
    public void Restart(){
        if (isPaused) ResumeGame();
        if (playerShip == null) return;

        Loader.LoadPlayerAt(playerShip.transform, actualPickedCheckPoint);
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].ResetCheckpoint();
        }
    }
}
