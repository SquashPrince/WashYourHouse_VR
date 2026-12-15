using System.Collections.Generic;
using UnityEngine;

// 파티클이 표면에 부딪힌 지점을 칠하는 분사 방식.
// 파티클 시스템의 Collision 모듈(World, Send Collision Messages 켜기)이 필요하다.
// 노즐 · 랜스를 끼우면 그 끝(총구)으로 따라가 그 방향으로 쏘고, 끼운 파츠 배율에 맞춰 분사 모양을 바꾼다.
//  - 속도 배율 → 파티클 속도(사거리), 반경 배율 → 원뿔 퍼짐 각도, 가로 비율 → 좌우로 넓게 퍼짐(확산 노즐)
// 여러 파티클로 된 이펙트의 일부에 붙일 때는 _effectRoot 에 이펙트 최상위를 넣으면 이펙트 전체를 재생 · 정지 · 이동한다
[RequireComponent(typeof(ParticleSystem))]
public class ParticleSprayCleaner : WaterSpray
{
    private const float MAX_CONE_ANGLE = 80f;
    private const float AIM_TIME_STEP = 0.05f;

    [Header("Brush")]
    [SerializeField] private float _radius = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _hardness = 0.85f;
    [Tooltip("파티클 하나가 부딪힐 때 칠하는 세기. 초당 칠하는 양은 이 값 × 초당 충돌 수")]
    [SerializeField, Range(0f, 1f)] private float _strengthPerHit = 0.05f;

    [Header("Effect")]
    [Tooltip("함께 재생 · 정지 · 이동할 이펙트 최상위. 비우면 이 파티클만")]
    [SerializeField] private Transform _effectRoot;
    [Tooltip("보이기만 하는 물줄기 파티클. 청소 파티클과 같이 노즐 배율(속도 · 퍼짐 · 가로 비율)을 받아 모양이 맞춰진다")]
    [SerializeField] private ParticleSystem[] _visualParticles;

    private readonly List<ParticleCollisionEvent> _collisionEvents = new List<ParticleCollisionEvent>();

    private ParticleSystem _particle;

    private ParticleSystem[] _effectParticles;
    private Vector3 _baseLocalPosition;
    private Quaternion _baseLocalRotation;

    // 파츠를 끼우지 않았을 때의 분사 모양 (청소 파티클 + 보이는 물줄기 파티클)
    private ParticleSystem[] _shapedParticles;
    private float[] _baseSpeedMultipliers;
    private float[] _baseConeAngles;
    private float[] _baseEmissionRates;
    private Vector3[] _baseShapeScales;
    // 세제 색을 곱하기 전의 시작 색. 곱한 결과에 다시 곱해 점점 어두워지지 않도록 처음 값을 기준으로 쓴다
    private ParticleSystem.MinMaxGradient[] _baseStartColors;

    private void Awake()
    {
        CacheComponent();
        Init();
    }

    private void LateUpdate() => FollowMuzzle();

    private void OnParticleCollision(GameObject other) => PaintCollisions(other);

    public override void Play()
    {
        ApplyPartsToShape();

        foreach (ParticleSystem effect in _effectParticles) effect.Play(false);
    }

    public override void Stop()
    {
        foreach (ParticleSystem effect in _effectParticles) effect.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    // 조준(총 패널)은 파티클과 같은 포물선으로 구한다 : 총구 방향 · 파티클 평균 속도 · 파티클 중력
    public override bool TryGetAimHit(float maxDistance, LayerMask hitLayers, out RaycastHit hit)
    {
        Transform aim = AimTransform;
        ParticleSystem.MainModule main = _particle.main;

        Vector3 start = aim.position;
        Vector3 velocity = aim.forward * (GetAverage(main.startSpeed) * main.startSpeedMultiplier);
        Vector3 gravity = Physics.gravity * GetAverage(main.gravityModifier);
        float lifetime = Mathf.Max(GetAverage(main.startLifetime), AIM_TIME_STEP);
        Vector3 prev = start;
        float travelled = 0f;

        for (float time = AIM_TIME_STEP; time <= lifetime && travelled < maxDistance; time += AIM_TIME_STEP)
        {
            Vector3 next = start + (velocity * time) + (0.5f * gravity * time * time);

            if(Physics.Linecast(prev, next, out hit, hitLayers, QueryTriggerInteraction.Ignore)) return true;

            travelled += Vector3.Distance(prev, next);
            prev = next;
        }

        hit = default;
        return false;
    }

    // 분사 중에 파츠를 바꿔도 바로 모양이 바뀐다
    protected override void OnPartsChanged()
    {
        if(_particle == null) return;

        ApplyPartsToShape();
    }

    private Transform AimTransform => Muzzle != transform || EffectRoot.parent == null ? Muzzle : EffectRoot.parent;

    private Transform EffectRoot => _effectRoot != null ? _effectRoot : transform;

    // 끼운 파츠 배율을 분사 모양에 반영한다. 청소 반경 · 세기 · 가로 비율은 칠할 때(PaintCollisions)도 같은 배율을 쓴다
    private void ApplyPartsToShape()
    {
        for (int i = 0; i < _shapedParticles.Length; i++)
        {
            ParticleSystem.MainModule main = _shapedParticles[i].main;
            main.startSpeedMultiplier = _baseSpeedMultipliers[i] * SpeedMultiplier;

            // 광역 노즐처럼 방출량이 적으면 듬성듬성 맞아 빈틈이 남는다
            ParticleSystem.EmissionModule emission = _shapedParticles[i].emission;
            emission.rateOverTimeMultiplier = _baseEmissionRates[i] * ParticleRateMultiplier;

            ParticleSystem.ShapeModule shape = _shapedParticles[i].shape;
            shape.angle = Mathf.Min(_baseConeAngles[i] * RadiusMultiplier, MAX_CONE_ANGLE);
            // 확산 노즐 : 좌우(X)로만 넓혀 부채꼴처럼 퍼지게 한다
            Vector3 scale = _baseShapeScales[i];
            shape.scale = new Vector3(scale.x * Aspect, scale.y, scale.z);

            main.startColor = TintColor(_baseStartColors[i], SprayTintMin, SprayTintMax);
        }
    }

    // 시작 색에 두 물줄기 색을 곱해, 파티클마다 두 색 사이에서 무작위로 물들게 한다.
    // 단색 · 두 색 사이 무작위 모드만 곱하고, 그라디언트 모드는 그대로 둔다
    private static ParticleSystem.MinMaxGradient TintColor(ParticleSystem.MinMaxGradient baseColor, Color tintMin, Color tintMax)
    {
        switch(baseColor.mode)
        {
            case ParticleSystemGradientMode.Color:
                baseColor = new ParticleSystem.MinMaxGradient(baseColor.color * tintMin, baseColor.color * tintMax);
                break;

            case ParticleSystemGradientMode.TwoColors:
                baseColor = new ParticleSystem.MinMaxGradient(baseColor.colorMin * tintMin, baseColor.colorMax * tintMax);
                break;
            default:
                break;
        }

        return baseColor;
    }

    // 끼운 파츠의 끝이 있으면 그 위치 · 방향으로 옮기고, 없으면 처음 자리(총 기본 총구)로 돌아간다.
    // 이펙트는 처음 부모(총 기본 총구) 기준 자세를 유지한 채, 그 기준만 파츠 끝으로 바꾼다
    private void FollowMuzzle()
    {
        Transform mover = EffectRoot;
        Transform muzzle = Muzzle;
        if(muzzle == transform)
        {
            mover.SetLocalPositionAndRotation(_baseLocalPosition, _baseLocalRotation);
            return;
        }

        mover.SetPositionAndRotation(muzzle.position, muzzle.rotation * _baseLocalRotation);
    }

    private void PaintCollisions(GameObject other)
    {
        Paintable target = other.GetComponentInParent<Paintable>();
        if(target == null || target.GetCleanBlock(this) != CleanBlock.None) return;

        int count = _particle.GetCollisionEvents(other, _collisionEvents);
        float radius = _radius * RadiusMultiplier;
        float strength = Mathf.Clamp01(_strengthPerHit * StrengthMultiplier * target.GetStrengthScale(this));

        for (int i = 0; i < count; i++)
        {
            ParticleCollisionEvent hit = _collisionEvents[i];
            Vector3 axis = Vector3.ProjectOnPlane(AimTransform.right, hit.normal).normalized;

            target.Paint(hit.intersection, hit.normal, radius, _hardness, strength, axis, Aspect);
        }
    }

    // 상수 · 두 상수 사이 무작위 값의 가운데. 곡선이면 곡선 배율을 쓴다
    private static float GetAverage(ParticleSystem.MinMaxCurve curve)
    {
        switch (curve.mode)
        {
            case ParticleSystemCurveMode.TwoConstants: return (curve.constantMin + curve.constantMax) * 0.5f;
            case ParticleSystemCurveMode.Constant: return curve.constant;
        }

        return curve.curveMultiplier;
    }

    private void CacheComponent()
    {
        _particle = GetComponent<ParticleSystem>();
    }

    private void Init()
    {
        List<ParticleSystem> shaped = new List<ParticleSystem> { _particle };
        if(_visualParticles != null)
        {
            foreach (ParticleSystem visual in _visualParticles)
            {
                if(visual != null && !shaped.Contains(visual)) shaped.Add(visual);
            }
        }

        _shapedParticles = shaped.ToArray();
        _baseSpeedMultipliers = new float[_shapedParticles.Length];
        _baseConeAngles = new float[_shapedParticles.Length];
        _baseEmissionRates = new float[_shapedParticles.Length];
        _baseShapeScales = new Vector3[_shapedParticles.Length];
        _baseStartColors = new ParticleSystem.MinMaxGradient[_shapedParticles.Length];

        for (int i = 0; i < _shapedParticles.Length; i++)
        {
            _baseSpeedMultipliers[i] = _shapedParticles[i].main.startSpeedMultiplier;
            _baseConeAngles[i] = _shapedParticles[i].shape.angle;
            _baseEmissionRates[i] = _shapedParticles[i].emission.rateOverTimeMultiplier;
            _baseShapeScales[i] = _shapedParticles[i].shape.scale;
            _baseStartColors[i] = _shapedParticles[i].main.startColor;
        }

        // 최상위에 파티클이 없는 이펙트도 있으므로 아래의 파티클을 모두 모아 함께 재생한다.
        // 서브 이미터(맞은 곳 물보라 등)는 부딪힐 때 저절로 나오므로 직접 재생하지 않는다
        List<ParticleSystem> effects = new List<ParticleSystem>(EffectRoot.GetComponentsInChildren<ParticleSystem>(true));
        ParticleSystem.SubEmittersModule subEmitters = _particle.subEmitters;
        for (int i = 0; i < subEmitters.subEmittersCount; i++) effects.Remove(subEmitters.GetSubEmitterSystem(i));
        _effectParticles = effects.ToArray();
        EffectRoot.GetLocalPositionAndRotation(out _baseLocalPosition, out _baseLocalRotation);
    }
}
