using System.Collections.Generic;
using UnityEngine;

// 청소 대상을 다 닦으면 크기 칸에 맞는 금액을 지갑에 넣는다. 대상마다 한 번만 준다
public class CleanReward : MonoBehaviour
{
    [SerializeField] private Wallet _wallet;
    [SerializeField] private CleanRewardTable _rewardTable;

    private readonly List<Paintable> _targets = new();

    private void Start() => Init();

    private void OnDestroy() => UnbindCleanedEvent();

    // 완료 알림이 한 번 더 와도 다시 주지 않도록, 받은 대상은 바로 구독을 끊는다
    private void OnPaintableCleaned(Paintable paintable)
    {
        paintable.OnCleaned -= OnPaintableCleaned;
        _targets.Remove(paintable);

        _wallet.Add(_rewardTable.GetReward(paintable.SizeCategory));
    }

    private void Init()
    {
        _targets.AddRange(FindObjectsByType<Paintable>(FindObjectsSortMode.None));
        BindCleanedEvent();
    }

    private void BindCleanedEvent()
    {
        foreach (Paintable paintable in _targets)
        {
            paintable.OnCleaned += OnPaintableCleaned;
        }
    }

    private void UnbindCleanedEvent()
    {
        foreach (Paintable paintable in _targets)
        {
            if(paintable == null) continue;
            paintable.OnCleaned -= OnPaintableCleaned;
        }
    }
}
