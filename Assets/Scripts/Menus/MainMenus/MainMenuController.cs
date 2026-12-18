using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class MainMenuController : MonoBehaviour{
    
    [Serializable]
    public class SubMenuEntry{
        public Button triggerButton; // Boton que activa ese menu
        public SubMenuBase subMenu;
    }

    [Header("Referencias")]
    [SerializeField] private GameObject mainButtonsPanel;
    [SerializeField] private Button playButton;
    [SerializeField] private List<SubMenuEntry> subMenus = new List<SubMenuEntry>();

    [Space]
    [SerializeField] private Transform leftShip;
    [SerializeField] private Transform rightShip;

    [Space]
    [SerializeField] private SoundData mainMenuMusic;
    [SerializeField] private SoundData selectSFX;
    [SerializeField] private SoundData moveSFX;

    [Header("Parametros")]
    [SerializeField] private float sideMargin = 1f;
    [SerializeField] private float followSpeed = 16f;
    [SerializeField] private float spinSpeed = 300f;
    [SerializeField] private float hoverAmplitude = 0.06f;
    [SerializeField] private float hoverFrequency = 3f;
    
    private Camera mainCamera;
    private bool isChanging = false;
    private GameObject lastSelectedButton;
    private SubMenuEntry activeEntry;
    private bool wasNavigatingVertical = false;

    private void Start(){
        if (mainCamera == null) mainCamera = Camera.main;

        GameInput.Instance.SwitchToMenuControls();
        GameInput.Instance.OnMenuCancelAction += GameInput_OnMenuCancel;

        lastSelectedButton = playButton.gameObject;
        EventSystem.current.SetSelectedGameObject(lastSelectedButton); // Seleccionar el 1er boton al entrar -> para control por teclas

        playButton.onClick.AddListener(() =>{
            if (isChanging) return;
            isChanging = true;
            StartCoroutine(Loader.LoadAsync(Loader.Scene.GameMenuScene, 0.7f));
        });

        foreach (SubMenuEntry entry in subMenus){
            if (entry.triggerButton == null || entry.subMenu == null) continue;

            SubMenuEntry capturedEntry = entry;
            capturedEntry.triggerButton.onClick.AddListener(() => OpenSubMenu(capturedEntry));
            capturedEntry.subMenu.OnCloseRequested += () => CloseActiveSubMenu();
            capturedEntry.subMenu.Close();
        }

        SoundManager.Instance.PlayMusic(mainMenuMusic);

    }
    private void OnDestroy(){
        if (GameInput.Instance != null){
            GameInput.Instance.OnMenuCancelAction -= GameInput_OnMenuCancel;
        }
    }

    private void SelectUIElement(GameObject target){
        lastSelectedButton = target;
        if (EventSystem.current != null && !EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(target);
    }
    private void OpenSubMenu(SubMenuEntry entry){
        activeEntry = entry;

        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
        entry.subMenu.Open();

        if (entry.subMenu.FirstSelected != null) SelectUIElement(entry.subMenu.FirstSelected.gameObject);
        SoundManager.Instance.PlaySFX(selectSFX);
    }
    private void CloseActiveSubMenu(){
        if (activeEntry == null) return;

        SoundManager.Instance.PlaySFX(selectSFX);

        Button buttonToReturn = activeEntry.triggerButton;
        activeEntry.subMenu.Close();
        activeEntry = null;

        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
        if (buttonToReturn != null) SelectUIElement(buttonToReturn.gameObject);
    }


    private Vector3 GetButtonEdgeWorldPos(RectTransform buttonRect, float shipZ, bool isLeftEdge){
        Vector3[] corners = new Vector3[4];
        buttonRect.GetWorldCorners(corners); // corners[0] = D-L, corners[1] = U-L, corners[2] = U-R, corners[3] = D-R
        
        Vector3 edgeCenter = isLeftEdge?
            (corners[0] + corners[1]) * 0.5f: // dL-uL -> h_L/2
            (corners[2] + corners[3]) * 0.5f; // dR-uR -> h_R/2

        Canvas canvas = buttonRect.GetComponentInParent<Canvas>();
        Camera canvasCam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)? canvas.worldCamera: null;

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(canvasCam, edgeCenter);
        float distanceToShipPlane = Mathf.Abs(shipZ - mainCamera.transform.position.z);

        return mainCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, distanceToShipPlane));
    }
    private void Update(){

        // Sonido primero
        Vector2 v = GameInput.Instance.GetNavigationVector();
        bool isNavigatingVertical = Mathf.Abs(v.y) > 0.5f && Mathf.Abs(v.x) < 0.5f;
        if (isNavigatingVertical && !wasNavigatingVertical) SoundManager.Instance.PlaySFX(moveSFX);
        wasNavigatingVertical = isNavigatingVertical;

        // Esto es para que las naves roten si se hace clcik fuera de los botones
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if(selected != null) lastSelectedButton = selected;
        else if(lastSelectedButton != null){
            selected = lastSelectedButton;
            if (!EventSystem.current.alreadySelecting) EventSystem.current.SetSelectedGameObject(lastSelectedButton);
        }
        //---
        
        if (selected == null) return;
        RectTransform selectedRect = selected.GetComponent<RectTransform>();
        if (selectedRect == null) return;

        float hoverOffset = Mathf.Sin(Time.unscaledTime * hoverFrequency) * hoverAmplitude;

        if (leftShip != null){
            Vector3 edgePos = GetButtonEdgeWorldPos(selectedRect, leftShip.position.z, isLeftEdge: true);
            Vector3 targetPos = new Vector3(edgePos.x - sideMargin, edgePos.y + hoverOffset, leftShip.position.z);

            leftShip.position = Vector3.Lerp(leftShip.position, targetPos, Time.unscaledDeltaTime * followSpeed);
            leftShip.Rotate(Vector3.up, -spinSpeed * Time.unscaledDeltaTime, Space.Self);
        }

        if (rightShip != null){
            Vector3 edgePos = GetButtonEdgeWorldPos(selectedRect, rightShip.position.z, isLeftEdge: false);
            Vector3 targetPos = new Vector3(edgePos.x + sideMargin, edgePos.y + hoverOffset, rightShip.position.z);

            rightShip.position = Vector3.Lerp(rightShip.position, targetPos, Time.unscaledDeltaTime * followSpeed);
            rightShip.Rotate(Vector3.up, -spinSpeed * Time.unscaledDeltaTime, Space.Self);
        }
    }


    private void GameInput_OnMenuCancel(object sender, EventArgs e){
        if (isChanging) return;
        if(activeEntry == null){
           isChanging = true; 
           StartCoroutine(Loader.LoadAsync(Loader.Scene.TitleMenuScene, 0.7f));
        } 
        CloseActiveSubMenu();
    }
}
