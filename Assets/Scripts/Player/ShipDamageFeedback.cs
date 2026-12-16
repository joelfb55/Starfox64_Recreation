using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ShipDamageFeedback : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private Image flashOverlay;
    [SerializeField] private Transform cameraTransform;

    private Vector3 currentShakeOffset;

    private void Reset()
    {
        renderers = GetComponentsInChildren<Renderer>();
    }

    private void Start()
    {
        if (flashOverlay != null)
            SetOverlayAlpha(0f);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        RestoreVisuals();
    }

    public void PlayDamageFeedback()
    {

        StopAllCoroutines();
        RestoreVisuals();

        StartCoroutine(BlinkRoutine());
        if (flashOverlay != null) StartCoroutine(FlashRoutine());
        if (cameraTransform != null) StartCoroutine(ShakeRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        float t = 0f;
        bool visible = true;

        while (t < 1.2f)
        {
            visible = !visible;
            SetRenderersEnabled(visible);
            yield return new WaitForSeconds(0.08f);
            t += 0.08f;
        }

        SetRenderersEnabled(true);
    }

    private IEnumerator FlashRoutine()
    {
        float t = 0f;
        while (t < 0.3f)
        {
            float a = Mathf.Lerp(0.4f, 0f, t / 0.3f);
            SetOverlayAlpha(a);
            t += Time.deltaTime;
            yield return null;
        }
        SetOverlayAlpha(0f);
    }

    private IEnumerator ShakeRoutine()
    {
        float t = 0f;
        while (t < 0.25f)
        {
            float strength = 0.3f * (1f - t / 0.25f);
            Vector3 newOffset = Random.insideUnitSphere * strength;

            cameraTransform.localPosition += newOffset - currentShakeOffset;
            currentShakeOffset = newOffset;

            t += Time.deltaTime;
            yield return null;
        }
        cameraTransform.localPosition -= currentShakeOffset;
        currentShakeOffset = Vector3.zero;
    }

    private void RestoreVisuals()
    {
        SetRenderersEnabled(true);
        if (flashOverlay != null) SetOverlayAlpha(0f);

        if (cameraTransform != null)
        {
            cameraTransform.localPosition -= currentShakeOffset;
            currentShakeOffset = Vector3.zero;
        }
    }

    private void SetRenderersEnabled(bool value)
    {
        foreach (var r in renderers)
            if (r != null) r.enabled = value;
    }

    private void SetOverlayAlpha(float a)
    {
        Color c = flashOverlay.color;
        c.a = a;
        flashOverlay.color = c;
    }
}