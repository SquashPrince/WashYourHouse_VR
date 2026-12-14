using UnityEngine;

[CreateAssetMenu(fileName = "ShopItem", menuName = "Shop/Shop Item")]
public class ShopItem : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField, Min(0)] private int _price;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Sprite _icon;

    public string DisplayName => _displayName;
    public int Price => _price;
    public string Description => _description;
    public GameObject Prefab => _prefab;
    public Sprite Icon => _icon;
}
