using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DOD pattern: artists assign UI element references by string key in the Inspector.
/// Code retrieves them in Init() without using GetComponent or Find at runtime.
/// </summary>
public class GUIRef : MonoBehaviour
{
    [SerializeField] List<string>   m_textKeys      = new List<string>();
    [SerializeField] List<TMP_Text> m_textValues    = new List<TMP_Text>();

    [SerializeField] List<string>   m_buttonKeys    = new List<string>();
    [SerializeField] List<Button>   m_buttonValues  = new List<Button>();

    [SerializeField] List<string>   m_imageKeys     = new List<string>();
    [SerializeField] List<Image>    m_imageValues   = new List<Image>();

    [SerializeField] List<string>      m_goKeys     = new List<string>();
    [SerializeField] List<GameObject>  m_goValues   = new List<GameObject>();

    public TMP_Text GetText(string key)
    {
        int index = m_textKeys.IndexOf(key);
        if (index < 0) { Debug.LogError($"GUIRef: text key '{key}' not found."); return null; }
        return m_textValues[index];
    }

    public Button GetButton(string key)
    {
        int index = m_buttonKeys.IndexOf(key);
        if (index < 0) { Debug.LogError($"GUIRef: button key '{key}' not found."); return null; }
        return m_buttonValues[index];
    }

    public Image GetImage(string key)
    {
        int index = m_imageKeys.IndexOf(key);
        if (index < 0) { Debug.LogError($"GUIRef: image key '{key}' not found."); return null; }
        return m_imageValues[index];
    }

    public GameObject GetGO(string key)
    {
        int index = m_goKeys.IndexOf(key);
        if (index < 0) { Debug.LogError($"GUIRef: gameobject key '{key}' not found."); return null; }
        return m_goValues[index];
    }

#if UNITY_EDITOR
    public void EditorAddText(string key, TMP_Text value)
    {
        m_textKeys.Add(key);
        m_textValues.Add(value);
    }
    public void EditorAddButton(string key, Button value)
    {
        m_buttonKeys.Add(key);
        m_buttonValues.Add(value);
    }
    public void EditorAddImage(string key, Image value)
    {
        m_imageKeys.Add(key);
        m_imageValues.Add(value);
    }
    public void EditorAddGO(string key, GameObject value)
    {
        m_goKeys.Add(key);
        m_goValues.Add(value);
    }
#endif
}
