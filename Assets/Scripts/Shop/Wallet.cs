using System;
using UnityEngine;

public class Wallet : MonoBehaviour
{
    [Tooltip("시작 금액. 플레이 중에는 현재 금액을 보여 준다")]
    [SerializeField, Min(0)] private int _money;

    public int Money => _money;
    public event Action<int> OnMoneyChanged;

    public void Add(int amount)
    {
        if(amount <= 0) return;

        _money += amount;
        OnMoneyChanged?.Invoke(_money);
    }

    public bool TrySpend(int price)
    {
        if (_money < price) return false;

        _money -= price;
        OnMoneyChanged?.Invoke(_money);

        return true;
    }
}
