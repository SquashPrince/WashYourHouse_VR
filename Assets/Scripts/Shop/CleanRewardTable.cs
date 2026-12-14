using UnityEngine;

// 청소 대상을 다 닦았을 때 크기 칸별로 받는 금액(G)
[CreateAssetMenu(fileName = "CleanRewardTable", menuName = "Shop/Clean Reward Table")]
public class CleanRewardTable : ScriptableObject
{
    [SerializeField, Min(0)] private int _small = 15;
    [SerializeField, Min(0)] private int _medium = 45;
    [SerializeField, Min(0)] private int _large = 120;
    [SerializeField, Min(0)] private int _extraLarge = 300;

    public int GetReward(SizeCategory category)
    {
        return category switch
        {
            SizeCategory.Medium => _medium,
            SizeCategory.Large => _large,
            SizeCategory.ExtraLarge => _extraLarge,
            _ => _small,
        };
    }
}
