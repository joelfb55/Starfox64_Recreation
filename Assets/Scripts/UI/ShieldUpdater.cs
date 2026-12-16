using UnityEngine;
using TMPro;

public class ShieldUpdater : MonoBehaviour
{
    [Header("Referències")]
    [SerializeField] private TextMeshProUGUI ShieldDisplay;

    private void OnEnable()
    {
        if (ShipStatusController.Instance != null)
        {
            ShipStatusController.Instance.OnShieldChanged += UpdateShieldText;
        }
    }

    private void OnDisable()
    {
        if (ShipStatusController.Instance != null)
        {
            ShipStatusController.Instance.OnShieldChanged -= UpdateShieldText;
        }
    }

    public void UpdateShieldText(object sender, float newVal)
    {
        ShieldDisplay.text = (100*newVal).ToString() + "%";
    }
}
