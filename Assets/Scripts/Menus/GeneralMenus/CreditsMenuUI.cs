using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CreditsMenuUI : SubMenuBase{
    [Serializable]
    public class CreditEntry{
        public string role;
        public string person;
    }
    [Serializable]
    public class CreditGroup{
        public string groupTitle;
        public List<CreditEntry> entries = new List<CreditEntry>();
    }

    [Header("Contenido")]
    [SerializeField] private List<CreditGroup> creditGroups = new List<CreditGroup>();

    [Space]
    [Header("Referencias")]
    [SerializeField] private ScrollRect creditsScrollRect;
    [SerializeField] private RectTransform contentContainer;
    [SerializeField] private TMP_Text groupHeaderPrefab;
    [SerializeField] private GameObject creditRowPrefab;

    [Header("Parametros")]
    [SerializeField] private float scrollPixelsPerSecond = 45f;
    [SerializeField] private float startDelay = 1.2f;

    private float delayTimer;
    private bool isBuilt = false;


    private void BuildCreditsList(){
        if (isBuilt || contentContainer == null) return;
        isBuilt = true;

        // Limpiar
        foreach (Transform child in contentContainer) if(child.gameObject != backButton.gameObject && !backButton.transform.IsChildOf(child)) Destroy(child.gameObject);

        foreach (CreditGroup group in creditGroups){
            // Titulo grupo
            if (!string.IsNullOrWhiteSpace(group.groupTitle) && groupHeaderPrefab != null){
                TMP_Text headerInstance = Instantiate(groupHeaderPrefab, contentContainer);
                headerInstance.text = group.groupTitle;
            }

            // Linias del grupo
            if (creditRowPrefab == null) continue;
            foreach (CreditEntry entry in group.entries){
                GameObject rowInstance = Instantiate(creditRowPrefab, contentContainer);
                TMP_Text[] columns = rowInstance.GetComponentsInChildren<TMP_Text>();

                if (columns.Length >= 2){
                    columns[0].text = entry.role;
                    columns[1].text = entry.person;
                }
            }
        }
    }
    protected override void Awake(){
        base.Awake();
        BuildCreditsList();
    }
    public override void Open(){
        base.Open();
        delayTimer = 0f;

        if (creditsScrollRect != null){
            Canvas.ForceUpdateCanvases();
            creditsScrollRect.verticalNormalizedPosition = 1f;
        }
    }


    private void Update(){
        if (creditsScrollRect == null || contentContainer == null) return;
        if (delayTimer < startDelay){
            delayTimer += Time.unscaledDeltaTime;
            return;
        }

        float viewportHeight = creditsScrollRect.viewport != null
            ? creditsScrollRect.viewport.rect.height
            : ((RectTransform)creditsScrollRect.transform).rect.height;

        float scrollableDistance = contentContainer.rect.height - viewportHeight;
        if (scrollableDistance > 0f && creditsScrollRect.verticalNormalizedPosition > 0f){
            float normalizedStep = (scrollPixelsPerSecond / scrollableDistance) * Time.unscaledDeltaTime;
            creditsScrollRect.verticalNormalizedPosition = Mathf.Max(0f, creditsScrollRect.verticalNormalizedPosition - normalizedStep);
        }
    }
}
