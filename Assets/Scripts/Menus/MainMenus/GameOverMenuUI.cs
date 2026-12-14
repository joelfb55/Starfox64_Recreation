using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverMenuUI : MonoBehaviour{

    [Header("Referencias")]
    [SerializeField] private GameObject headerPausePanel;
    [SerializeField] private GameObject pauseButtonsPanel;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button quitButton;

    [Space]
    [SerializeField] private SoundData selectSFX;
    [SerializeField] private SoundData moveSFX;

    [Header("Parametros")]
    [SerializeField] private Color blinkColorA = new Color(0.95f, 0.22f, 0.18f, 1f); // Rojo SF64
    [SerializeField] private Color blinkColorB = new Color(0.45f, 0.12f, 0.12f, 1f); // Rojo apagado
    [SerializeField] private Color unselectedColor = new Color(0.28f, 0.28f, 0.28f, 1f); // Gris oscuro
    [SerializeField] private float blinkSpeed = 8f;

    private bool isOpen = false;
    private bool isChanging = false;
    private GameObject lastSelectedButton;
    private bool wasNavigatingVertical = false;
    private Dictionary<GameObject, TextMeshProUGUI> buttonTexts = new Dictionary<GameObject, TextMeshProUGUI>();

    private void Start(){
        GameInput.Instance.OnMenuCancelAction += GameInput_OnMenuCancel;

        CacheButtonText(retryButton);
        CacheButtonText(quitButton);

        if (retryButton != null){
            retryButton.onClick.AddListener(() =>{
                if (isChanging) return;
                isChanging = true;
                SoundManager.Instance.PlaySFX(selectSFX);
                StartCoroutine(Loader.LoadAsync(Loader.Scene.GameMenuScene, 0.7f));
            });
        }

        if (quitButton != null){
            quitButton.onClick.AddListener(() =>{
                if (isChanging) return;
                isChanging = true;
                SoundManager.Instance.PlaySFX(selectSFX);
                Time.timeScale = 1f;
                StartCoroutine(Loader.LoadAsync(Loader.Scene.TitleMenuScene, 0.7f));
            });
        }

        Close();
    }

    private void OnDestroy(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnMenuCancelAction -= GameInput_OnMenuCancel;
        }
    }

    private void CacheButtonText(Selectable btn){
        if (btn == null) return;
        TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (txt != null) buttonTexts[btn.gameObject] = txt;
    }

    public void Open(){
        isOpen = true;
        isChanging = false;

        if (headerPausePanel != null) headerPausePanel.SetActive(true);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);

        lastSelectedButton = retryButton.gameObject;
        EventSystem.current.SetSelectedGameObject(lastSelectedButton);

        //SoundManager.Instance.PlaySFX(pauseSFX);
    }

    public void Close(){
        isOpen = false;

        if (headerPausePanel != null) headerPausePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(false);
    }

    private void SelectUIElement(GameObject target){
        lastSelectedButton = target;
        if (EventSystem.current != null && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(target);
    }


    private void Update(){
        if (!isOpen) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null) lastSelectedButton = selected;
        else if (lastSelectedButton != null){
            selected = lastSelectedButton;
            if (!EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(lastSelectedButton);
        }

        if (selected == null) return;

        float t = (Mathf.Sin(Time.unscaledTime * blinkSpeed) + 1f) * 0.5f;
        Color activeBlinkColor = Color.Lerp(blinkColorB, blinkColorA, t);

        foreach (var pair in buttonTexts){
            pair.Value.color = (pair.Key == selected) ? activeBlinkColor : unselectedColor;
        }

        Vector2 v = GameInput.Instance.GetNavigationVector();
        bool isNavigatingVertical = Mathf.Abs(v.y) > 0.5f && Mathf.Abs(v.x) < 0.5f;
        if (isNavigatingVertical && !wasNavigatingVertical) SoundManager.Instance.PlaySFX(moveSFX);
        wasNavigatingVertical = isNavigatingVertical;
    }

    private void GameInput_OnMenuCancel(object sender, EventArgs e){
        if (!isOpen || isChanging) return;
    }
    

}