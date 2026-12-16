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

    private void Start()
    {
        Debug.Log(ShipStatusController.Instance != null);
        
        if (ShipStatusController.Instance != null)
        {
            
            ShipStatusController.Instance.OnShieldChanged += UpdateShieldText;
            ShipStatusController.Instance.OnBombsChanged += UpdateBombsText;
            ShipStatusController.Instance.OnLivesChanged += UpdateLivesText;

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
        }
    }

    public void UpdateShieldText(object sender, float newVal)
    {
        ShieldDisplay.text = (100*newVal).ToString() + "%";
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
}
