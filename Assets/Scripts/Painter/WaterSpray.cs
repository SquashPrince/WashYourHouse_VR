using System.Collections.Generic;
using UnityEngine;

// 분사 방식(포물선 · 파티클 충돌)의 공통 부모. 총은 이 타입만 알고 분사를 켜고 끈다.
// 끼운 파츠의 배율을 모두 곱해 최종 배율을 만들고, 물이 나가는 끝(총구)을 정한다.
public abstract class WaterSpray : MonoBehaviour
{
    private readonly List<WashPart> _parts = new List<WashPart>();

    private Transform _tipMuzzle;

    public float SpeedMultiplier { get; private set; } = 1f;
    public float RadiusMultiplier { get; private set; } = 1f;
    public float StrengthMultiplier { get; private set; } = 1f;
    public float Aspect { get; private set; } = 1f;
    public float ParticleRateMultiplier { get; private set; } = 1f;
    // 천이 아닌 표면에 곱하는 세기 배율
    public float NonFabricStrengthMultiplier { get; private set; } = 1f;
    // 끼운 파츠 중 하나라도 해당 표면 청소가 되면 true
    public bool CanCleanFabric { get; private set; }
    public bool CanCleanGrime { get; private set; }
    public bool CanCleanPremium { get; private set; }
    // 물줄기에 곱할 색. 효과가 남은 세제가 없으면 흰색(원래 물 색)
    public Color SprayTintMin { get; private set; } = Color.white;
    public Color SprayTintMax { get; private set; } = Color.white;

    // 끼운 파츠 중 가장 앞쪽 끝(노즐 > 랜스). 끼운 파츠가 없으면 이 오브젝트가 총구다
    protected Transform Muzzle => _tipMuzzle != null ? _tipMuzzle : transform;

    public abstract void Play();
    public abstract void Stop();

    // 지금 물을 쏘면 맞을 곳. 기본은 총구(끼운 노즐 끝 포함)에서 직선. 궤적이 다른 분사 방식은 재정의한다
    public virtual bool TryGetAimHit(float maxDistance, LayerMask hitLayers, out RaycastHit hit)
    {
        return Physics.Raycast(Muzzle.position, Muzzle.forward, out hit, maxDistance, hitLayers, QueryTriggerInteraction.Ignore);
    }

    public void AddPart(WashPart part)
    {
        if (_parts.Contains(part)) return;

        _parts.Add(part);
        RefreshParts();
    }

    public void RemovePart(WashPart part)
    {
        if (!_parts.Remove(part)) return;

        RefreshParts();
    }

    // 분사하는 동안 총이 매 프레임 부른다. 끼운 세제를 줄이고, 다 쓴 세제가 생기면 배율을 다시 계산한다
    public void Consume(float deltaTime)
    {
        bool hasEmptied = false;

        foreach (WashPart part in _parts)
        {
            if (part.Tank == null) continue;

            hasEmptied |= part.Tank.Consume(deltaTime);
        }

        if (hasEmptied) RefreshParts();
    }

    private void RefreshParts()
    {
        SpeedMultiplier = 1f;
        RadiusMultiplier = 1f;
        StrengthMultiplier = 1f;
        Aspect = 1f;
        ParticleRateMultiplier = 1f;
        NonFabricStrengthMultiplier = 1f;
        CanCleanFabric = false;
        CanCleanGrime = false;
        CanCleanPremium = false;

        SprayTintMin = SprayTintMax = Color.white;

        _tipMuzzle = null;
        int tipPriority = -1;

        foreach (WashPart part in _parts)
        {
            if (!part.IsEffective) continue;

            SprayModifier modifier = part.Modifier;

            SpeedMultiplier *= modifier.Speed;
            RadiusMultiplier *= modifier.Radius;
            StrengthMultiplier *= modifier.Strength;
            Aspect *= modifier.Aspect;
            ParticleRateMultiplier *= modifier.ParticleRate;
            NonFabricStrengthMultiplier *= modifier.NonFabricStrength;
            CanCleanFabric |= modifier.CanCleanFabric;
            CanCleanGrime |= modifier.CanCleanGrime;
            CanCleanPremium |= modifier.CanCleanPremium;

            if(part.Tank != null)
            {
                SprayTintMin = part.Tank.SprayColorMin;
                SprayTintMax = part.Tank.SprayColorMax;
            }

            if (part.Tip == null || part.TipPriority <= tipPriority) continue;

            _tipMuzzle = part.Tip;
            tipPriority = part.TipPriority;
        }

        OnPartsChanged();
    }

    // 파츠를 끼우거나 뺀 뒤 배율이 다시 계산되면 불린다. 분사 모양을 배율에 맞추는 분사 방식이 재정의한다
    protected virtual void OnPartsChanged() { }
}
