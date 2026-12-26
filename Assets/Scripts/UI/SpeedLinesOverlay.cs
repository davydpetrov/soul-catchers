using UnityEngine;
using UnityEngine.UI;

public class SpeedLinesOverlay : MonoBehaviour
{
    private Image overlayImage;
    private RectTransform rectTransform;
    private float currentAlpha;
    private float frameTimer;
    private int frameState;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        overlayImage = GetComponent<Image>();
        if (overlayImage != null)
        {
            overlayImage.raycastTarget = false;
            overlayImage.sprite = SoulCatchersUITheme.SpeedLinesSpriteA;
            SetAlpha(0f);
        }
    }

    private void Update()
    {
        if (overlayImage == null) return;

        bool boostActive = GameManager.Instance != null
                        && GameManager.Instance.IsRunning
                        && GameManager.Instance.IsSpeedBoostActive;

        float targetAlpha = boostActive ? 0.85f : 0f;
        currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, (boostActive ? 5.5f : 3.5f) * Time.deltaTime);
        SetAlpha(currentAlpha);

        if (currentAlpha <= 0.005f) return;

        // Rapid 22 Hz anime speed-line frame alternation + subtle scale pulse
        frameTimer += Time.deltaTime;
        if (frameTimer >= 0.045f)
        {
            frameTimer = 0f;
            frameState = (frameState + 1) % 4;
            overlayImage.sprite = (frameState % 2 == 0)
                ? SoulCatchersUITheme.SpeedLinesSpriteA
                : SoulCatchersUITheme.SpeedLinesSpriteB;

            if (rectTransform != null)
            {
                float flipX = (frameState >= 2) ? -1f : 1f;
                float pulse = 1.0f + (frameState % 2) * 0.04f;
                rectTransform.localScale = new Vector3(flipX * pulse, pulse, 1f);
            }
        }
    }

    private void SetAlpha(float a)
    {
        Color c = overlayImage.color;
        c.r = 1f;
        c.g = 1f;
        c.b = 1f;
        c.a = a;
        overlayImage.color = c;
    }
}
