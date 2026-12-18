 using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Updater : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TextMeshProUGUI ShieldDisplay; 
    [SerializeField] private Image Shield; 
    [SerializeField] private TextMeshProUGUI BombsDisplay;
    [SerializeField] private TextMeshProUGUI LivesDisplay;
    [SerializeField] private TextMeshProUGUI ScoreDisplay;

    [Header("Puntuacion")]
    [SerializeField] private float scoreCountTime = 0.5f;
    [SerializeField] private float scoreMinCountSpeed = 40f;

    private const float PopDuration = 0.2f;
    private const float PopScale = 1.25f;

    private int targetScore;
    private float displayedScore;
    private float popTimer = PopDuration;
    private Vector3 scoreBaseScale;

    private void Start()
    {
        if (ScoreDisplay != null) scoreBaseScale = ScoreDisplay.rectTransform.localScale;

        if (ShipStatusController.Instance != null)
        {

            ShipStatusController.Instance.OnShieldChanged += UpdateShieldText;
            ShipStatusController.Instance.OnBombsChanged += UpdateBombsText;
            ShipStatusController.Instance.OnLivesChanged += UpdateLivesText;
            ShipStatusController.Instance.OnScoreChanged += UpdateScoreText;

        }
        ShipStatusController.Instance.Update_UI_Info();
    }

    private void OnDisable()
    {

        if (ShipStatusController.Instance != null)
        {
            ShipStatusController.Instance.OnShieldChanged -= UpdateShieldText;
            ShipStatusController.Instance.OnBombsChanged -= UpdateBombsText;
            ShipStatusController.Instance.OnLivesChanged -= UpdateLivesText;
            ShipStatusController.Instance.OnScoreChanged -= UpdateScoreText;
        }
    }

    public void UpdateShieldText(object sender, float newVal)
    {
        ShieldDisplay.text = Mathf.RoundToInt(100*newVal) + "%";
        Shield.fillAmount = newVal;
    }

    public void UpdateBombsText(object sender, int newVal)
    {
        BombsDisplay.text = "x " +newVal.ToString();
    }

    public void UpdateLivesText(object sender, int newVal)
    {
        LivesDisplay.text = "x " +newVal.ToString();
    }

    public void UpdateScoreText(object sender, int newVal)
    {
        if (newVal > targetScore) popTimer = 0f;
        targetScore = newVal;
        if (newVal < displayedScore)
        {
            displayedScore = newVal;
            RefreshScoreText();
        }
    }

    private void Update()
    {
        if (popTimer < PopDuration && ScoreDisplay != null)
        {
            popTimer += Time.deltaTime;
            float t = Mathf.Clamp01(popTimer / PopDuration);
            ScoreDisplay.rectTransform.localScale = scoreBaseScale * Mathf.Lerp(1f, PopScale, Mathf.Sin(t * Mathf.PI));
        }

        if (displayedScore >= targetScore) return;

        float speed = Mathf.Max(scoreMinCountSpeed, (targetScore - displayedScore) / scoreCountTime);
        displayedScore = Mathf.MoveTowards(displayedScore, targetScore, speed * Time.deltaTime);
        RefreshScoreText();
    }

    private void RefreshScoreText()
    {
        if (ScoreDisplay != null) ScoreDisplay.text = Mathf.FloorToInt(displayedScore).ToString();
    }
}
