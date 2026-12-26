using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float hoverSlideX = 18f;
    [SerializeField] private float animSpeed = 14f;
    [SerializeField] private bool slideOnHover = true;

    private RectTransform rect;
    private Image targetImage;
    private GameObject accentBar;
    private Vector2 baseAnchoredPos;
    private bool baseCaptured;
    private bool isHovered;
    private bool isPressed;

    public void Configure(bool enableSlide, GameObject glowBar = null)
    {
        slideOnHover = enableSlide;
        accentBar = glowBar;
        if (accentBar != null) accentBar.SetActive(false);
    }

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        targetImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (rect != null && !baseCaptured)
        {
            baseAnchoredPos = rect.anchoredPosition;
            baseCaptured = true;
        }
        isHovered = false;
        isPressed = false;
        if (rect != null)
        {
            rect.localScale = Vector3.one;
            if (baseCaptured) rect.anchoredPosition = baseAnchoredPos;
        }
        if (accentBar != null) accentBar.SetActive(false);
    }

    private void Update()
    {
        if (rect == null) return;
        if (!baseCaptured)
        {
            baseAnchoredPos = rect.anchoredPosition;
            baseCaptured = true;
        }

        float dt = Time.unscaledDeltaTime;
        float targetScale = isPressed ? 0.96f : (isHovered ? hoverScale : 1.0f);
        rect.localScale = Vector3.Lerp(rect.localScale, Vector3.one * targetScale, animSpeed * dt);

        if (slideOnHover)
        {
            Vector2 targetPos = baseAnchoredPos + (isHovered ? new Vector2(hoverSlideX, 0f) : Vector2.zero);
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, targetPos, animSpeed * dt);
        }

        if (targetImage != null)
        {
            Color targetTint = isPressed ? new Color(0.88f, 0.88f, 0.88f, 1f) : (isHovered ? new Color(1.12f, 1.12f, 1.12f, 1f) : Color.white);
            targetImage.color = Color.Lerp(targetImage.color, targetTint, animSpeed * dt);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        if (accentBar != null) accentBar.SetActive(true);
        GameManager.Instance?.PlayUiHoverSfx();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
        if (accentBar != null) accentBar.SetActive(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }
}
