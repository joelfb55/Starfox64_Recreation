using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour{
    public static GameManager Instance { get; private set; }

    private class ScenarioItem{
        public GameObject obj;
        public float minZ;
        public float maxZ;
        public bool visible = true;
    }

    [Header("Referencias")]
    [SerializeField] private GameObject playerShip;
    [SerializeField] private PauseMenuUI pauseMenuUI;
    [SerializeField] private GameOverMenuUI gameOverMenuUI;
    [SerializeField] private GameObject hud;
    [SerializeField] private Checkpoint[] checkPoints = new Checkpoint[3];
    [SerializeField] private BossBrain boss;

    [Header("Parametros")]
    [SerializeField] private float spawnDistance = 400f;

    [Header("Sonido")]
    [SerializeField] private SoundData levelMusic;

    private bool isPaused = false;
    private bool isBossDefeated = false;
    private bool isGameOver = false;
    private Transform actualPickedCheckPoint;
    private BossEntry bossEntry;
    private SpawnMountain bossSpawn;
    private readonly List<ScenarioItem> scenarioItems = new List<ScenarioItem>();
    private float sampleTimer;
    private float bossTimer;


    private void Awake() {
        if (Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (FindAnyObjectByType<FogController>() == null) gameObject.AddComponent<FogController>();
    }
    private void Start(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnPauseAction += GameInput_OnPauseAction;
            GameInput.Instance.OnSelectCheckpoint += GameInput_OnSelectCheckpointAction;
        }
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].OnCheckPointEnter += Checkpoint_OnCheckPointEnter;
        }
        bossEntry = FindAnyObjectByType<BossEntry>(FindObjectsInactive.Include);
        bossSpawn = FindAnyObjectByType<SpawnMountain>(FindObjectsInactive.Include);
        if (boss == null) boss = FindAnyObjectByType<BossBrain>(FindObjectsInactive.Include);
        if (boss != null){
            boss.OnDying += Boss_OnDying;
            boss.OnDied += Boss_OnDied;
        }
        if (ShipStatusController.Instance != null){
            ShipStatusController.Instance.OnLifeLost += Player_OnLifeLost;
            ShipStatusController.Instance.OnPlayerDied += Player_OnPlayerDied;
        }
        
        if (pauseMenuUI != null) pauseMenuUI.Close();
        GameInput.Instance.SwitchToGameplayControls();
        SoundManager.Instance.PlayMusic(levelMusic);

        CollectScenario();
        SampleScenario();
    }
    private void Update(){
        bossTimer = IsInBoss() ? bossTimer + Time.deltaTime : 0f;
        sampleTimer -= Time.deltaTime;
        if (sampleTimer <= 0f) SampleScenario();
    }
    private void OnDestroy(){
        Time.timeScale = 1f;
        if (GameInput.Instance != null){
            GameInput.Instance.OnPauseAction -= GameInput_OnPauseAction;
            GameInput.Instance.OnSelectCheckpoint -= GameInput_OnSelectCheckpointAction;
        }
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].OnCheckPointEnter -= Checkpoint_OnCheckPointEnter;
        }
        if (boss != null){
            boss.OnDying -= Boss_OnDying;
            boss.OnDied -= Boss_OnDied;
        }
        if (ShipStatusController.Instance != null){
            ShipStatusController.Instance.OnLifeLost -= Player_OnLifeLost;
            ShipStatusController.Instance.OnPlayerDied -= Player_OnPlayerDied;
        }
    }


    private static bool IsInBoss(){
        return ShipMovementController.Instance != null && ShipMovementController.Instance.IsInBoss;
    }
    private void CollectScenario(){
        GameObject scenario = GameObject.Find("Scenario");
        if (scenario == null){
            Debug.LogWarning("GameManager: no se encuentra el objeto Scenario.", this);
            return;
        }

        foreach (Transform section in scenario.transform){
            if (section.name != "Boss") CollectItems(section);
        }
    }
    private void CollectItems(Transform node){
        if (!node.gameObject.activeSelf) return;

        bool isGroup = node.childCount > 0 && node.GetComponents<Component>().Length == 1;
        if (!isGroup){
            scenarioItems.Add(CreateItem(node));
            return;
        }
        foreach (Transform child in node) CollectItems(child);
    }
    private static ScenarioItem CreateItem(Transform node){
        ScenarioItem item = new ScenarioItem{obj = node.gameObject, minZ = node.position.z, maxZ = node.position.z};
        foreach (Renderer r in node.GetComponentsInChildren<Renderer>()) ExtendItem(item, r.bounds);
        foreach (Collider c in node.GetComponentsInChildren<Collider>()) ExtendItem(item, c.bounds);
        return item;
    }
    private static void ExtendItem(ScenarioItem item, Bounds bounds){
        if (bounds.size == Vector3.zero) return;
        item.minZ = Mathf.Min(item.minZ, bounds.min.z);
        item.maxZ = Mathf.Max(item.maxZ, bounds.max.z);
    }
    private void SampleScenario(){
        sampleTimer = 0.2f;
        if (playerShip == null) return;

        bool hideAll = IsInBoss() && bossTimer >= 1f;
        float playerZ = playerShip.transform.position.z;
        float nearZ = playerZ - 100f;
        float farZ = playerZ + spawnDistance;

        for (int i = scenarioItems.Count - 1; i >= 0; i--){
            ScenarioItem item = scenarioItems[i];
            if (item.obj == null){
                scenarioItems.RemoveAt(i);
                continue;
            }

            bool visible = !hideAll && item.maxZ >= nearZ && item.minZ <= farZ;
            if (visible == item.visible) continue;
            item.visible = visible;
            item.obj.SetActive(visible);
        }
    }


    private void GameInput_OnPauseAction(object sender, EventArgs e) { PauseGame();}
    public void PauseGame(){
        if (isPaused) return;
        isPaused = true;

        Time.timeScale = 0f;
        if (GameInput.Instance != null) GameInput.Instance.SwitchToMenuControls();
        if (pauseMenuUI != null) pauseMenuUI.Open();
        if (hud != null) hud.SetActive(false);
    }
    public void ResumeGame(){
        if (!isPaused) return;
        isPaused = false;

        Time.timeScale = 1f;
        if (pauseMenuUI != null) pauseMenuUI.Close();
        if (hud != null) hud.SetActive(true);
        if (GameInput.Instance != null) GameInput.Instance.SwitchToGameplayControls();
    }
    
    
    private void Checkpoint_OnCheckPointEnter(object sender, Transform checkpoint){
        actualPickedCheckPoint = checkpoint;
        if (ShipStatusController.Instance != null) ShipStatusController.Instance.SaveCheckpointScore();
    }
    private void GameInput_OnSelectCheckpointAction(object sender, int index){
        if (isBossDefeated) return;
        if (checkPoints == null || index < 0 || index >= checkPoints.Length) return;
        if (checkPoints[index] == null || playerShip == null) return;

        LoadCheckpoint(checkPoints[index].transform);
    }
    private void Boss_OnDying(){ isBossDefeated = true;}
    private void Boss_OnDied(){ if (!isGameOver) StartCoroutine(LoadVictoryRoutine());}
    private IEnumerator LoadVictoryRoutine(){
        yield return new WaitForSeconds(1.5f);
        yield return Loader.LoadAsync(Loader.Scene.VictoryScene, 0.7f);
    }
    public void Restart(){
        if (isPaused) ResumeGame();
        if (playerShip == null || isBossDefeated) return;

        LoadCheckpoint(actualPickedCheckPoint);
    }


    private void Player_OnLifeLost(object sender, EventArgs e){ StartCoroutine(RespawnRoutine());}
    private void Player_OnPlayerDied(object sender, EventArgs e){
        isGameOver = true;
        StartCoroutine(GameOverRoutine());
    }
    private IEnumerator RespawnRoutine(){
        yield return new WaitForSeconds(1.2f);
        LoadCheckpoint(actualPickedCheckPoint, RespawnPlayer);
    }
    private void ResetLevelObjects(){
        foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsInactive.Include)) enemy.ResetEnemy();
        foreach (PickupBase pickup in FindObjectsByType<PickupBase>(FindObjectsInactive.Include)) pickup.ResetPickup();
    }
    private void RespawnPlayer(){
        ResetLevelObjects();
        ShipStatusController.Instance.Respawn();
        GameInput.Instance.SwitchToGameplayControls();
    }
    private IEnumerator GameOverRoutine(){
        yield return new WaitForSeconds(1.2f);
        GameInput.Instance.SwitchToMenuControls();
        if (hud != null) hud.SetActive(false);
        if (gameOverMenuUI != null) gameOverMenuUI.Open();
        else Debug.LogWarning("Falta asignar GameOverMenuUI en el GameManager.");
    }
    private void ResetBossFight(){
        if (bossSpawn != null) bossSpawn.ResetSpawn();
        if (bossEntry != null && bossEntry.ResetEntry()) SoundManager.Instance.PlayMusic(levelMusic);
    }
    private void LoadCheckpoint(Transform checkpoint, Action onCovered = null){
        Loader.LoadPlayerAt(playerShip.transform, checkpoint, onCovered: () => {
            ResetBossFight();
            SampleScenario();
            onCovered?.Invoke();
        });
        for (int i = 0; i < checkPoints.Length; i++){
            if (checkPoints[i] != null) checkPoints[i].ResetCheckpoint();
        }
    }
}
