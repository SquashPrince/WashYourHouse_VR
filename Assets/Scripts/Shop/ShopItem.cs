using UnityEngine;

[CreateAssetMenu(fileName = "ShopItem", menuName = "Shop/Shop Item")]
public class ShopItem : ScriptableObject
{
    [SerializeField] private string _displayName;
    [SerializeField, Min(0)] private int _price;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Sprite _icon;
    [Tooltip("소모품. 구매 완료로 잠기지 않고 여러 번 살 수 있다 (세제)")]
    [SerializeField] private bool _isConsumable;

    public string DisplayName => _displayName;
    public int Price => _price;
    public string Description => _description;
    public GameObject Prefab => _prefab;
    public Sprite Icon => _icon;
    public bool IsConsumable => _isConsumable;
}
