using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class VictoryController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Graphic pressEnterText;

    [Space]
    [SerializeField] private SoundData victoryMusic;
    [SerializeField] private SoundData selectSFX;

    [Header("Parametros")]
    [SerializeField] private float showDelay = 5f;
    [SerializeField] private float blinkInterval = 0.5f;

    private float timer;
    private float blinkTimer;
    private bool revealed;
    private bool loading;

    private void Start()
    {
        GameInput.Instance.SwitchToMenuControls();
        SoundManager.Instance.PlayMusic(victoryMusic);

        if (mainMenuButton != null){
            mainMenuButton.onClick.AddListener(() =>{
                SoundManager.Instance.StopMusic();
                //SoundManager.Instance.PlaySFX(selectSFX);
                StartCoroutine(Loader.LoadAsync(Loader.Scene.TitleMenuScene, 0.7f));
            });
            EventSystem.current.SetSelectedGameObject(mainMenuButton.gameObject);
        }
        pressEnterText.enabled = false;
        
    }

    private void Update()
    {
        if (loading) return;

        if (!revealed)
        {
            timer += Time.unscaledDeltaTime;
            if (timer < showDelay) return;
            Reveal();
        }

        blinkTimer += Time.unscaledDeltaTime;
        if (pressEnterText != null)
        {
            pressEnterText.enabled = Mathf.FloorToInt(blinkTimer / blinkInterval) % 2 == 0;
        }
    }

    private void Reveal()
    {
        revealed = true;
        blinkTimer = 0f;

        if (mainMenuButton != null)
        {
            mainMenuButton.gameObject.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(mainMenuButton.gameObject);
        }
        if (pressEnterText != null) pressEnterText.enabled = true;
    }
}