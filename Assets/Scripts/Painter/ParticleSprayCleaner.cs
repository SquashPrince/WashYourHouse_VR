using System.Collections.Generic;
using UnityEngine;

// 파티클이 표면에 부딪힌 지점을 칠하는 분사 방식.
// 파티클 시스템의 Collision 모듈(World, Send Collision Messages 켜기)이 필요하다
[RequireComponent(typeof(ParticleSystem))]
public class ParticleSprayCleaner : WaterSpray
{
    [Header("Brush")]
    [SerializeField] private float _radius = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _hardness = 0.85f;
    [Tooltip("파티클 하나가 부딪힐 때 칠하는 세기. 초당 칠하는 양은 이 값 × 초당 충돌 수")]
    [SerializeField, Range(0f, 1f)] private float _strengthPerHit = 0.05f;

    private readonly List<ParticleCollisionEvent> _collisionEvents = new List<ParticleCollisionEvent>();

    private ParticleSystem _particle;

    private float _baseSpeedMultiplier;

    private void Awake()
    {
        CacheComponent();
        Init();
    }

    private void OnParticleCollision(GameObject other) => PaintCollisions(other);

    // 파츠 속도 배율은 분사를 시작할 때 반영한다
    public override void Play()
    {
        ParticleSystem.MainModule main = _particle.main;
        main.startSpeedMultiplier = _baseSpeedMultiplier * SpeedMultiplier;

        _particle.Play();
    }

    public override void Stop() => _particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);

    private void PaintCollisions(GameObject other)
    {
        Paintable target = other.GetComponentInParent<Paintable>();
        if(target == null) return;

        int count = _particle.GetCollisionEvents(other, _collisionEvents);
        float radius = _radius * RadiusMultiplier;
        float strength = Mathf.Clamp01(_strengthPerHit * StrengthMultiplier);

        for (int i = 0; i < count; i++)
        {
            ParticleCollisionEvent hit = _collisionEvents[i];
            Vector3 axis = Vector3.ProjectOnPlane(Muzzle.right, hit.normal).normalized;

            target.Paint(hit.intersection, hit.normal, radius, _hardness, strength, axis, Aspect);
        }
    }

    private void CacheComponent()
    {
        _particle = GetComponent<ParticleSystem>();
    }

    private void Init()
    {
        _baseSpeedMultiplier = _particle.main.startSpeedMultiplier;
    }
}
