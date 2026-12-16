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

    private float timer;
    private bool revealed;

    private void Start()
    {
        GameInput.Instance.SwitchToMenuControls();
        SoundManager.Instance.PlayMusic(victoryMusic);

        if (mainMenuButton != null){
            mainMenuButton.onClick.AddListener(() =>{
                SoundManager.Instance.StopMusic();
                StartCoroutine(Loader.LoadAsync(Loader.Scene.TitleMenuScene, 0.7f));
            });
            EventSystem.current.SetSelectedGameObject(mainMenuButton.gameObject);
        }
        pressEnterText.enabled = false;
        
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < 5f) return;
        if (!revealed) Reveal();

        if (pressEnterText != null)
        {
            pressEnterText.enabled = Mathf.FloorToInt((timer - 5f) / 0.5f) % 2 == 0;
        }
    }

    private void Reveal()
    {
        revealed = true;

        if (mainMenuButton != null)
        {
            mainMenuButton.gameObject.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(mainMenuButton.gameObject);
        }
        if (pressEnterText != null) pressEnterText.enabled = true;
    }
}