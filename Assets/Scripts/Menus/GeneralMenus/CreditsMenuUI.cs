using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CreditsMenuUI : SubMenuBase {
    [Serializable]
    public class CreditEntry {
        public string role;
        public string person;
    }

    [Serializable]
    public class CreditGroup {
        public string groupTitle;
        public List<CreditEntry> entries = new List<CreditEntry>();
    }

    [Header("Contenido")]
    [SerializeField] private List<CreditGroup> creditGroups = new List<CreditGroup>();

    [Space]
    [Header("Referencias")]
    [SerializeField] private ScrollRect creditsScrollRect;
    [SerializeField] private GameObject groupHeaderPrefab;
    [SerializeField] private GameObject creditRowPrefab;

    [Header("Parametros")]
    [SerializeField] private float scrollPixelsPerSecond = 45f;
    [SerializeField] private float startDelay = 1.2f;

    private RectTransform contentContainer;
    private float delayTimer;
    private bool isBuilt = false;
    private bool autoScrollFinished = false;

    private void BuildCreditsList() {
        if (isBuilt || creditsScrollRect == null) return;
        contentContainer = creditsScrollRect.content;
        if (contentContainer == null) return;

        isBuilt = true;

        // Limpiar
        foreach (Transform child in contentContainer) 
            if((child.gameObject != backButton.gameObject && !backButton.transform.IsChildOf(child)) &&
               (child.gameObject != creditsScrollRect.gameObject && !creditsScrollRect.transform.IsChildOf(child))) 
                    Destroy(child.gameObject);

        foreach (CreditGroup group in creditGroups) {
            // Titulo de grupo
            if (!string.IsNullOrWhiteSpace(group.groupTitle) && groupHeaderPrefab != null) {
                GameObject headerInstance = Instantiate(groupHeaderPrefab, contentContainer, false);
                TMP_Text headerText = headerInstance.GetComponentInChildren<TMP_Text>(); // Cogemos el texto del hijo (asi podemos ponerle un fondo)
                if (headerText != null) {
                    headerText.text = group.groupTitle;
                }
            }

            // Filas del grupo
            if (creditRowPrefab == null) continue;
            foreach (CreditEntry entry in group.entries) {
                GameObject rowInstance = Instantiate(creditRowPrefab, contentContainer, false);
                TMP_Text[] columns = rowInstance.GetComponentsInChildren<TMP_Text>();

                if (columns.Length >= 2) {
                    columns[0].text = entry.role;
                    columns[1].text = entry.person;
                }
            }
        }
    }
    protected override void Awake() {
        base.Awake();
        BuildCreditsList();
    }
    public override void Open() {
        base.Open();
        delayTimer = 0f;
        autoScrollFinished = false;

        if (creditsScrollRect != null) {
            Canvas.ForceUpdateCanvases();
            creditsScrollRect.verticalNormalizedPosition = 1f;
        }
    }


    private void Update() {
        if(autoScrollFinished || creditsScrollRect == null || contentContainer == null) return;

        if(delayTimer < startDelay){
            delayTimer += Time.unscaledDeltaTime;
            return;
        }

        float viewportHeight = creditsScrollRect.viewport != null? 
            creditsScrollRect.viewport.rect.height:
            ((RectTransform)creditsScrollRect.transform).rect.height;

        float scrollableDistance = contentContainer.rect.height - viewportHeight;
        if(scrollableDistance <= 0f){
            autoScrollFinished = true;
            return;
        }

        float normalizedStep = (scrollPixelsPerSecond / scrollableDistance) * Time.unscaledDeltaTime;
        float nextPosition = creditsScrollRect.verticalNormalizedPosition - normalizedStep;

        if(nextPosition <= 0f){
            creditsScrollRect.verticalNormalizedPosition = 0f;
            autoScrollFinished = true;
        }else creditsScrollRect.verticalNormalizedPosition = nextPosition;
    }
}