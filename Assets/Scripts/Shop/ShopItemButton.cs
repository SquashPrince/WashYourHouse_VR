using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemButton : MonoBehaviour
{
    [SerializeField] private Button _itemButton;
    [SerializeField] private TextMeshProUGUI _nameLabel;
    [SerializeField] private TextMeshProUGUI _priceLabel;
    [SerializeField] private TextMeshProUGUI _descriptionLabel;
    [Tooltip("소모품(세제)에만 켜는 \"재구매 가능\" 표시")]
    [SerializeField] private TextMeshProUGUI _consumableLabel;
    [SerializeField] private Image _iconImage;

    // 살 수 있음 / 돈 부족 / 이미 삼 을 가격 글자색과 아이콘 밝기로 구분한다
    [Header("State")]
    [SerializeField] private Color _affordableColor = new(1f, 0.82f, 0.35f);
    [SerializeField] private Color _shortColor = new(1f, 0.42f, 0.38f);
    [SerializeField] private Color _purchasedColor = new(0.45f, 0.9f, 0.55f);
    [SerializeField, Range(0f, 1f)] private float _purchasedIconAlpha = 0.4f;

    private ShopItem _item;
    private Action<ShopItem> _onClick;

    private void OnDestroy() => UnbindClickEvent();

    public void Bind(ShopItem item, Action<ShopItem> onClick)
    {
        _item = item;
        _onClick = onClick;

        _nameLabel.text = _item.DisplayName;
        _priceLabel.text = $"{_item.Price} G";
        _descriptionLabel.text = _item.Description;
        _iconImage.sprite = _item.Icon;
        _consumableLabel.gameObject.SetActive(_item.IsConsumable);

        BindClickEvent();
    }

    public void Refresh(bool canAfford, bool isPurchased)
    {
        _itemButton.interactable = !isPurchased && canAfford;
        _iconImage.color = new Color(1f, 1f, 1f, isPurchased ? _purchasedIconAlpha : 1f);

        if(isPurchased)
        {
            _priceLabel.text = "구매 완료";
            _priceLabel.color = _purchasedColor;
        }
        else if(canAfford)
        {
            _priceLabel.text = $"{_item.Price} G";
            _priceLabel.color = _affordableColor;
        }
        else
        {
            // 얼마가 필요한지 보이도록 위에 작은 구매 불가, 아래에 가격을 두 줄로 보여 준다.
            // Auto Size 로 글자가 줄어도 같은 비율을 유지하도록 크기를 % 로 준다 (최대 16pt 일 때 12pt)
            _priceLabel.text = $"<size=75%>구매 불가</size>\n{_item.Price} G";
            _priceLabel.color = _shortColor;
        }
    }

    private void OnButtonClicked() => _onClick?.Invoke(_item);

    private void BindClickEvent()
    {
        UnbindClickEvent();
        _itemButton.onClick.AddListener(OnButtonClicked);
    }

    private void UnbindClickEvent()
    {
        _itemButton.onClick.RemoveListener(OnButtonClicked);
    }
}