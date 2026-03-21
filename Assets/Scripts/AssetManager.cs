using UnityEngine;

public class AssetManager : Singleton<AssetManager>
{
    [SerializeField] GameObject m_dotPrefab;
    [SerializeField] GameObject m_containerPrefab;
    [SerializeField] Sprite m_trackSprite;
    [SerializeField] Sprite m_trackDeadlockSprite;
    [SerializeField] Sprite m_containerBlockSprite;
    [SerializeField] Sprite m_containerBlockActiveSprite;

    public GameObject GetDotObject(Transform parent) => Instantiate(m_dotPrefab, parent);
    public GameObject GetContainerObject(Transform parent) => Instantiate(m_containerPrefab, parent);
    public Sprite TrackSprite => m_trackSprite;
    public Sprite TrackDeadlockSprite => m_trackDeadlockSprite;
    public Sprite ContainerBlockSprite => m_containerBlockSprite;
    public Sprite ContainerBlockActiveSprite => m_containerBlockActiveSprite;
}
