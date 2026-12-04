using UnityEngine;
using TMPro;

public class ShieldUpdater : MonoBehaviour
{
    [Header("Referències")]
    [SerializeField] private TextMeshProUGUI ShieldDisplay; // Arrossega aquí el teu component TextMeshPro

    private void OnEnable()
    {
        // Comprovem que la nau existeix a l'escena
        if (ShipStatusController.Instance != null)
        {
            // Ens "apuntem" a l'esdeveniment de les bombes
            ShipStatusController.Instance.OnShieldChanged += UpdateShieldText;
        }
    }

    private void OnDisable()
    {
        // Ens "desapuntem" quan l'objecte es desactiva (per evitar errors)
        if (ShipStatusController.Instance != null)
        {
            ShipStatusController.Instance.OnShieldChanged -= UpdateShieldText;
        }
    }

    // Aquesta funció s'encarregarà d'actualitzar el text amb el número que li passis
    public void UpdateShieldText(object sender, float newVal)
    {
        Debug.Log("Ei, l'escut ha canviat! Ara en queda: " + newVal*100 + "%");
        ShieldDisplay.text = (100*newVal).ToString() + "%";
    }
}
