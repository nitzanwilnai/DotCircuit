using UnityEngine;

public class AssetManager : Singleton<AssetManager>
{
    [SerializeField] GameObject m_dotPrefab;
    [SerializeField] GameObject m_containerPrefab;

    public GameObject GetDotObject(Transform parent) => Instantiate(m_dotPrefab, parent);
    public GameObject GetContainerObject(Transform parent) => Instantiate(m_containerPrefab, parent);
}
