using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class VictoryController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Graphic pressEnterText;
    [SerializeField] private TextMeshProUGUI scoreText;

    [Space]
    [SerializeField] private SoundData victoryMusic;
    [SerializeField] private SoundData impactSound;
    [SerializeField] private SoundData tickSound;
    [SerializeField] private SoundData finalSound;

    private const float ScoreDelay = 2f;
    private const float EntryDuration = 0.35f;
    private const float EntryScale = 2.5f;
    private const float CountDuration = 1.2f;
    private const float PopDuration = 0.25f;
    private const float PopScale = 1.3f;
    private const float TickInterval = 0.06f;
    private const float RevealDelay = 0.8f;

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

        if (scoreText != null)
        {
            scoreText.enabled = false;
            StartCoroutine(AnimateScore());
        }
        else Reveal();
    }

    private void Update()
    {
        if (!revealed) return;
        timer += Time.unscaledDeltaTime;

        if (pressEnterText != null)
        {
            pressEnterText.enabled = Mathf.FloorToInt(timer / 0.5f) % 2 == 0;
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

    private IEnumerator AnimateScore()
    {
        int finalScore = ShipStatusController.FinalScore;
        Transform scoreTransform = scoreText.rectTransform;
        Vector3 baseScale = scoreTransform.localScale;

        yield return new WaitForSecondsRealtime(ScoreDelay);

        scoreText.text = "FINAL SCORE: 0";
        scoreText.enabled = true;

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / EntryDuration)
        {
            float eased = 1f - (1f - t) * (1f - t);
            scoreTransform.localScale = baseScale * Mathf.Lerp(EntryScale, 1f, eased);
            scoreText.alpha = eased;
            yield return null;
        }
        scoreTransform.localScale = baseScale;
        scoreText.alpha = 1f;
        SoundManager.Instance.PlaySFX(impactSound);

        int shownScore = 0;
        float lastTick = -TickInterval;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / CountDuration)
        {
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            int value = Mathf.RoundToInt(finalScore * eased);
            if (value != shownScore)
            {
                shownScore = value;
                scoreText.text = "FINAL SCORE: " + shownScore;
                if (Time.unscaledTime - lastTick >= TickInterval)
                {
                    lastTick = Time.unscaledTime;
                    SoundManager.Instance.PlaySFX(tickSound);
                }
            }
            yield return null;
        }
        scoreText.text = "FINAL SCORE: " + finalScore;
        SoundManager.Instance.PlaySFX(finalSound);

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / PopDuration)
        {
            scoreTransform.localScale = baseScale * Mathf.Lerp(1f, PopScale, Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        scoreTransform.localScale = baseScale;

        yield return new WaitForSecondsRealtime(RevealDelay);
        Reveal();
    }
}