using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;


public class StartMenuController : MonoBehaviour{
    [Header("Referencias")]
    [SerializeField] private TMP_Text pressText;
    [SerializeField] private Image buttonIcon;
    [SerializeField] private TMP_Text startText;

    [Space]
    [SerializeField] private SoundData titleMusic;
    [SerializeField] private SoundData selectSFX;

    [Header("Parametros")]
    [SerializeField] private Color colorA = Color.white;
    [SerializeField] private Color colorB = new Color(1f, 0.27f, 0.27f);
    [SerializeField] private float blinkSpeed = 3.5f;

    bool isChanging = false;

    private void Start(){
        GameInput.Instance.SwitchToMenuControls();
        GameInput.Instance.OnMenuSubmitAction += GameInput_OnLoadMainMenu;
        GameInput.Instance.OnMenuClickAction += GameInput_OnLoadMainMenu;

        SoundManager.Instance.PlayMusic(titleMusic);
    }
    private void OnDestroy(){
        if (GameInput.Instance != null) GameInput.Instance.OnMenuSubmitAction -= GameInput_OnLoadMainMenu;
        if (GameInput.Instance != null) GameInput.Instance.OnMenuClickAction -= GameInput_OnLoadMainMenu;
    }


    private void Update(){
        if(isChanging) return; // Evita intento de cambiar mientras ya esta cambiando

        float t = (Mathf.Sin(Time.time * blinkSpeed) + 1f) * 0.5f;
        Color currentColor = Color.Lerp(colorA, colorB, t);

        if (pressText != null) pressText.color = currentColor;
        if (buttonIcon != null) buttonIcon.color = currentColor;
        if (startText != null) startText.color = currentColor;
    }


    private void GameInput_OnLoadMainMenu(object sender, EventArgs e){
        if (isChanging) return;
        SoundManager.Instance.PlaySFX(selectSFX);
        isChanging = true;

        Debug.Log("Cambio escena");
        StartCoroutine(Loader.LoadAsync(Loader.Scene.MainMenuScene, 0.7f));
    }
}
