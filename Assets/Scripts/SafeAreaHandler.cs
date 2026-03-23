using UnityEngine;

/// <summary>
/// Adjusts a RectTransform to fit within Screen.safeArea.
/// Attach to the root content panel of each UI screen.
/// Handles iPhone notch/Dynamic Island, Android cutouts, etc.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaHandler : MonoBehaviour
{
    RectTransform m_rect;
    Rect m_lastSafeArea;

    void Awake()
    {
        m_rect = GetComponent<RectTransform>();
        ApplySafeArea();
    }

    void Update()
    {
        if (m_lastSafeArea != Screen.safeArea)
            ApplySafeArea();
    }

    void ApplySafeArea()
    {
        Rect safeArea = Screen.safeArea;
        m_lastSafeArea = safeArea;

        // Convert safe area from screen pixels to anchors (0-1)
        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        m_rect.anchorMin = anchorMin;
        m_rect.anchorMax = anchorMax;
        m_rect.offsetMin = Vector2.zero;
        m_rect.offsetMax = Vector2.zero;
    }
}
