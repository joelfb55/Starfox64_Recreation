using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

public class PauseMenuUI : MonoBehaviour{

    [Serializable]
    public class SubMenuEntry{
        public Button triggerButton;
        public SubMenuBase subMenu;
    }

    [Header("Referencias")]
    [SerializeField] private GameObject headerPausePanel;
    [SerializeField] private GameObject pauseButtonsPanel;
    [SerializeField] private GameObject imagesPausePanel;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private List<SubMenuEntry> subMenus = new List<SubMenuEntry>();

    [Space]
    [SerializeField] private SoundData pauseSFX;
    [SerializeField] private SoundData selectSFX;
    [SerializeField] private SoundData moveSFX;

    [Header("Parametros")]
    [SerializeField] private Color blinkColorA = new Color(0.604f, 0.036f, 0.006f, 1f);
    [SerializeField] private Color blinkColorB = Color.white;
    [SerializeField] private Color unselectedColor = new Color(0.286f, 0.286f, 0.294f, 1f); // Gris oscuro
    [SerializeField] private float blinkSpeed = 15f;

    private bool isOpen = false;
    private bool isChanging = false;
    private GameObject lastSelectedButton;
    private SubMenuEntry activeEntry;
    private bool wasNavigatingVertical = false;
    private Dictionary<GameObject, TextMeshProUGUI> buttonTexts = new Dictionary<GameObject, TextMeshProUGUI>();

    private void Start(){
        GameInput.Instance.OnMenuCancelAction += GameInput_OnMenuCancel;

        CacheButtonText(continueButton);
        CacheButtonText(retryButton);
        CacheButtonText(quitButton);

        continueButton.onClick.AddListener(() =>{
            if (isChanging) return;
            SoundManager.Instance.PlaySFX(selectSFX);
            GameManager.Instance.ResumeGame();
        });

        if (retryButton != null){
            retryButton.onClick.AddListener(() =>{
                if (isChanging) return;
                isChanging = true;
                SoundManager.Instance.PlaySFX(selectSFX);
                Time.timeScale = 1f;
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

        foreach (SubMenuEntry entry in subMenus){
            if (entry.triggerButton == null || entry.subMenu == null) continue;

            CacheButtonText(entry.triggerButton);
            foreach (Selectable subBtn in entry.subMenu.GetComponentsInChildren<Selectable>(true)){
                CacheButtonText(subBtn);
            }

            SubMenuEntry capturedEntry = entry;
            capturedEntry.triggerButton.onClick.AddListener(() => OpenSubMenu(capturedEntry));
            capturedEntry.subMenu.OnCloseRequested += () => CloseActiveSubMenu();
            capturedEntry.subMenu.Close();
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

        // Si es un Slider sin texto propio, busca el texto de cabecera en su fila padre
        if (txt == null && btn is Slider && btn.transform.parent != null){
            txt = btn.transform.parent.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (txt != null) buttonTexts[btn.gameObject] = txt;
    }

    public void Open(){
        isOpen = true;
        isChanging = false;
        activeEntry = null;

        if (headerPausePanel != null) headerPausePanel.SetActive(true);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);
        if(imagesPausePanel != null) imagesPausePanel.SetActive(true);

        lastSelectedButton = continueButton.gameObject;
        EventSystem.current.SetSelectedGameObject(lastSelectedButton);

        SoundManager.Instance.PlaySFX(pauseSFX);
    }

    public void Close(){
        isOpen = false;

        if (activeEntry != null){
            activeEntry.subMenu.Close();
            activeEntry = null;
        }

        if (headerPausePanel != null) headerPausePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(false);
        if(imagesPausePanel != null) imagesPausePanel.SetActive(false);
    }

    private void SelectUIElement(GameObject target){
        lastSelectedButton = target;
        if (EventSystem.current != null && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(target);
    }

    private void OpenSubMenu(SubMenuEntry entry){
        activeEntry = entry;

        if (headerPausePanel != null) headerPausePanel.SetActive(false);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(false);
        if(imagesPausePanel != null) imagesPausePanel.SetActive(false);

        entry.subMenu.Open();

        if (entry.subMenu.FirstSelected != null) SelectUIElement(entry.subMenu.FirstSelected.gameObject);
        else{
            Selectable first = entry.subMenu.GetComponentInChildren<Selectable>();
            if (first != null) SelectUIElement(first.gameObject);
        }
        SoundManager.Instance.PlaySFX(selectSFX);
    }

    private void CloseActiveSubMenu(){
        if (activeEntry == null) return;

        SoundManager.Instance.PlaySFX(selectSFX);

        Button buttonToReturn = activeEntry.triggerButton;
        activeEntry.subMenu.Close();
        activeEntry = null;

        if (headerPausePanel != null) headerPausePanel.SetActive(true);
        if (pauseButtonsPanel != null) pauseButtonsPanel.SetActive(true);
        if(imagesPausePanel != null) imagesPausePanel.SetActive(true);
        if (buttonToReturn != null) SelectUIElement(buttonToReturn.gameObject);
    }

    private void Update(){
        if (!isOpen) return;

        // Esto es para mantener el foco si se hace click fuera de los botones
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected != null) lastSelectedButton = selected;
        else if (lastSelectedButton != null){
            selected = lastSelectedButton;
            if (!EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(lastSelectedButton);
        }
        //---

        if (selected == null) return;

        // Parpadeo de color en el boton seleccionado (equivale a mover las naves en MainMenu)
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

        if (activeEntry == null){
            GameManager.Instance.ResumeGame();
            return;
        }
        CloseActiveSubMenu();
    }

}