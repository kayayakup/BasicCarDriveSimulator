using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Virtual joystick for mobile touch input.
/// Creates a circular joystick UI that responds to touch/drag.
/// Returns normalized Vector2 input direction.
/// </summary>
public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    // ── Visual components ─────────────────────────────────────────────────
    private Image _background;
    private Image _handle;

    // ── Input state ───────────────────────────────────────────────────────
    private Vector2 _inputVector;
    private RectTransform _backgroundRect;
    private RectTransform _handleRect;

    // ── Configuration ─────────────────────────────────────────────────────
    private const float HANDLE_RANGE = 40f;  // Max distance handle can move from center
    private const float DEAD_ZONE = 0.15f; // Minimum input before registering movement

    // ── Public accessors ──────────────────────────────────────────────────
    public Vector2 Direction => _inputVector.magnitude > DEAD_ZONE ? _inputVector : Vector2.zero;
    public bool IsActive { get; private set; }

    // ─────────────────────────────────────────────────────────────────────
    // Setup (called by UIManager)
    // ─────────────────────────────────────────────────────────────────────
    public void Initialize(Image background, Image handle)
    {
        _background = background;
        _handle = handle;
        _backgroundRect = background.GetComponent<RectTransform>();
        _handleRect = handle.GetComponent<RectTransform>();

        IsActive = false;
        ResetHandle();
    }

    // ─────────────────────────────────────────────────────────────────────
    // Touch event handlers
    // ─────────────────────────────────────────────────────────────────────
    public void OnPointerDown(PointerEventData eventData)
    {
        IsActive = true;
        OnDrag(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        IsActive = false;
        ResetHandle();
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 position;

        // Convert touch position to local position within the joystick background
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _backgroundRect,
            eventData.position,
            eventData.pressEventCamera,
            out position))
        {
            // Normalize position relative to background size
            Vector2 normalized = position / (_backgroundRect.sizeDelta / 2f);

            // Clamp to unit circle
            _inputVector = normalized.magnitude > 1f ? normalized.normalized : normalized;

            // Update handle visual position
            _handleRect.anchoredPosition = _inputVector * HANDLE_RANGE;
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    private void ResetHandle()
    {
        _inputVector = Vector2.zero;
        if (_handleRect != null)
            _handleRect.anchoredPosition = Vector2.zero;
    }

    // ─────────────────────────────────────────────────────────────────────
    // Alternative: Update with raw touch input (fallback if EventSystem fails)
    // ─────────────────────────────────────────────────────────────────────
    private void Update()
    {
        // Fallback: Detect raw touch input if EventSystem isn't working
        if (Input.touchCount > 0 && !IsActive)
        {
            Touch touch = Input.GetTouch(0);

            // Check if touch is within joystick area
            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _backgroundRect,
                touch.position,
                null,
                out localPoint))
            {
                float distance = localPoint.magnitude;
                float bgRadius = _backgroundRect.sizeDelta.x / 2f;

                if (distance < bgRadius * 1.5f) // Touch is near joystick
                {
                    if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved)
                    {
                        IsActive = true;
                        Vector2 normalized = localPoint / bgRadius;
                        _inputVector = normalized.magnitude > 1f ? normalized.normalized : normalized;
                        _handleRect.anchoredPosition = _inputVector * HANDLE_RANGE;
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        IsActive = false;
                        ResetHandle();
                    }
                }
            }
        }
    }
}