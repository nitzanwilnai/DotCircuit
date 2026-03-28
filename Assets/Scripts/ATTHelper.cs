using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Requests App Tracking Transparency authorization on iOS 14.5+.
/// Must be called before initializing AdMob so the IDFA is available.
/// On non-iOS platforms or in the editor, calls the callback immediately.
/// </summary>
public class ATTHelper : MonoBehaviour
{
    static Action s_callback;
    static ATTHelper s_instance;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void _RequestTrackingAuthorization();
#endif

    public static void RequestTracking(Action onComplete)
    {
#if UNITY_IOS && !UNITY_EDITOR
        s_callback = onComplete;

        // Create a temporary GameObject so UnitySendMessage can find us
        if (s_instance == null)
        {
            var go = new GameObject("ATTHelper");
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<ATTHelper>();
        }

        _RequestTrackingAuthorization();
#else
        Debug.Log("[ATTHelper] Not iOS — skipping ATT request");
        onComplete?.Invoke();
#endif
    }

    // Called from native Objective-C via UnitySendMessage("ATTHelper", "OnTrackingResponse", status)
    void OnTrackingResponse(string status)
    {
        Debug.Log($"[ATTHelper] Tracking authorization status: {status}");
        s_callback?.Invoke();
        s_callback = null;

        // Clean up
        Destroy(gameObject);
        s_instance = null;
    }
}
