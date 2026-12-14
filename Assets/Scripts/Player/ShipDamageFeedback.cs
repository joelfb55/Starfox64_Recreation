using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ShipDamageFeedback : MonoBehaviour
{
    [Header("Blink")]
    [SerializeField] private Renderer[] renderers;
    [SerializeField] private float blinkDuration = 1.2f;
    [SerializeField] private float blinkInterval = 0.08f;

    [Header("Screen flash")]
    [SerializeField] private Image flashOverlay;      
    [SerializeField] private float flashAlpha = 0.4f;
    [SerializeField] private float flashFadeTime = 0.3f;

    [Header("Camera shake")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float shakeDuration = 0.25f;
    [SerializeField] private float shakeMagnitude = 0.3f;

    public bool IsInvulnerable { get; private set; }

    private Vector3 currentShakeOffset;

    private Vector3 cameraStartLocalPos;

    private void Reset()
    {
        renderers = GetComponentsInChildren<Renderer>();
    }

    private void Start()
    {
        if (flashOverlay != null)
            SetOverlayAlpha(0f);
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
        IsInvulnerable = true;
        float t = 0f;
        bool visible = true;

        while (t < blinkDuration)
        {
            visible = !visible;
            SetRenderersEnabled(visible);
            yield return new WaitForSeconds(blinkInterval);
            t += blinkInterval;
        }

        SetRenderersEnabled(true);
        IsInvulnerable = false;
    }

    private IEnumerator FlashRoutine()
    {
        float t = 0f;
        while (t < flashFadeTime)
        {
            float a = Mathf.Lerp(flashAlpha, 0f, t / flashFadeTime);
            SetOverlayAlpha(a);
            t += Time.deltaTime;
            yield return null;
        }
        SetOverlayAlpha(0f);
    }

    private IEnumerator ShakeRoutine()
    {
        float t = 0f;
        while (t < shakeDuration)
        {
            float strength = shakeMagnitude * (1f - t / shakeDuration);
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