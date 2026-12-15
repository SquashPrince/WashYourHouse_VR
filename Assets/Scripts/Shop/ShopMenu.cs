using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class ShopMenu : MonoBehaviour
{
    [SerializeField] private InputActionReference _openShopAction;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _head;

    [Header("Shop")]
    [SerializeField] private Wallet _wallet;
    [SerializeField] private List<ShopItem> _shopItems = new();
    [SerializeField] private ShopItemButton _buttonPrefab;
    [SerializeField] private Transform _content;
    [SerializeField] private TextMeshProUGUI _moneyText;
    [SerializeField] private DeliverySpot _deliverySpot;

    // 손가락(Poke)으로 누를 수 있도록 팔이 닿는 거리에 띄운다
    [Header("Placement")]
    [SerializeField] private float _distance = 0.45f;
    [SerializeField] private float _heightOffset = -0.2f;

    private readonly List<ShopItemButton> _buttons = new();
    private readonly HashSet<ShopItem> _purchased = new();

    private void OnEnable() => BindToggleActionEvent();
    private void OnDisable() => UnbindToggleActionEvent();
    private void Start() => Init();
    private void OnDestroy() => UnbindWalletEvent();

    private void OnToggleActionPerformed(InputAction.CallbackContext context)
    {
        if (_panel.activeSelf) Close();
        else Open();
    }

    private void Open()
    {
        PlaceInFrontOfHead();
        Refresh();
        _panel.SetActive(true);
    }

    public void Close() => _panel.SetActive(false);

    private void Purchase(ShopItem item)
    {
        if (_purchased.Contains(item)) return;
        if (!_wallet.TrySpend(item.Price)) return;

        // 소모품은 구매 완료로 잠그지 않아 다시 살 수 있다
        if (!item.IsConsumable) _purchased.Add(item);
        Refresh();

        _deliverySpot.Deliver(item);
    }

    private void Refresh()
    {
        _moneyText.text = $"{_wallet.Money} G";

        for(int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Refresh(_wallet.Money >= _shopItems[i].Price, _purchased.Contains(_shopItems[i]));
        }
    }

    private void OnMoneyChanged(int money) => Refresh();

    private void Init()
    {
        foreach(ShopItem item in _shopItems)
        {
            ShopItemButton targetItem = Instantiate(_buttonPrefab, _content);
            targetItem.Bind(item, Purchase);
            _buttons.Add(targetItem);
        }

        BindWalletEvent();
        Close();
    }

    private void PlaceInFrontOfHead()
    {
        Vector3 forward = Vector3.ProjectOnPlane(_head.forward, Vector3.up);
        if(forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(_head.up, Vector3.up);
        forward.Normalize();

        _panel.transform.position = _head.position + forward * _distance + Vector3.up * _heightOffset;
        _panel.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    private void BindToggleActionEvent()
    {
        UnbindToggleActionEvent();

        _openShopAction.action.performed += OnToggleActionPerformed;
    }

    private void BindWalletEvent()
    {
        _wallet.OnMoneyChanged += OnMoneyChanged;
    }

    private void UnbindToggleActionEvent()
    {
        _openShopAction.action.performed -= OnToggleActionPerformed;
    }

    private void UnbindWalletEvent()
    {
        _wallet.OnMoneyChanged -= OnMoneyChanged;
    }
}
