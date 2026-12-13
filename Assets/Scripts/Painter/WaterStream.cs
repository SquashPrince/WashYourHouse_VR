using System.Collections.Generic;
using UnityEngine;

public class WaterStream : WaterSpray
{
    private const int MAX_STAMPS_PER_FRAME = 64;

    [Header("Arc")]
    [SerializeField] private float _speed = 15f;
    [SerializeField] private float _gravityScale = 0.5f;
    [SerializeField] private float _timeStep = 0.05f;
    [SerializeField] private int _maxSegments = 30;
    [SerializeField] private LayerMask _hitLayers = ~0;

    [Header("Brush")]
    [SerializeField] private float _radius = 0.15f;
    [SerializeField, Range(0f, 1f)] private float _hardness = 0.85f;
    [SerializeField] private float _strength = 3f;
    [SerializeField, Range(0.1f, 1f)] private float _stampSpacing = 0.5f;

    [Header("Tube")]
    [SerializeField] private ParticleSystem _beam;
    [SerializeField] private float _tubeRadius = 0.04f;
    [SerializeField] private int _tubeSides = 8;
    [SerializeField] private float _uvRepeatLength = 2f;

    [Header("Impact")]
    [SerializeField] private ParticleSystem _impactEffect;

    private readonly List<Vector3> _points = new List<Vector3>();

    private RaycastHit _hit;
    private bool _hasHit;
    private bool _isSpraying;

    private Paintable _lastTarget;
    private Vector3 _lastPoint;
    private bool _hasLastPoint;

    private TubeMeshBuilder _tubeBuilder;
    private Mesh _tubeMesh;
    private ParticleSystemRenderer _beamRenderer;

    private void Awake()
    {
        CacheComponent();
        Init();
    }
    private void Update() => UpdateArc();
    private void OnDestroy() => Destroy(_tubeMesh);

    public override void Play()
    {
        _isSpraying = true;
        _beam.Play();
    }
    public override void Stop()
    {
        _isSpraying = false;
        _hasLastPoint = false;
        _tubeBuilder.Clear();
        _beam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        _impactEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void UpdateArc()
    {
        if (!_isSpraying) return;

        CalculateArc();
        _tubeBuilder.Build(_points, _beam.transform, _tubeRadius, _tubeSides, _uvRepeatLength);
        UpdateImpact();
        PaintHit();

#if UNITY_EDITOR
        DrawArcDebug();
#endif
    }

    // 물줄기와 같은 포물선으로 맞을 곳을 구한다 (거리 · 레이어는 물줄기 설정을 따른다)
    public override bool TryGetAimHit(float maxDistance, LayerMask hitLayers, out RaycastHit hit)
    {
        return TraceArc(null, out hit);
    }

    private void CalculateArc()
    {
        _points.Clear();
        _hasHit = TraceArc(_points, out _hit);
    }

    // points 가 있으면 지나간 점들을 채운다 (물줄기 메쉬용)
    private bool TraceArc(List<Vector3> points, out RaycastHit hit)
    {
        Vector3 start = Muzzle.position;
        Vector3 velocity = Muzzle.forward * (_speed * SpeedMultiplier);
        Vector3 gravity = Physics.gravity * _gravityScale;
        Vector3 prev = start;

        points?.Add(start);

        for (int i = 1; i <= _maxSegments; i++)
        {
            float t = _timeStep * i;
            Vector3 next = start + (velocity * t) + (0.5f * gravity * t * t);

            if (Physics.Linecast(prev, next, out hit, _hitLayers, QueryTriggerInteraction.Ignore))
            {
                points?.Add(hit.point);
                return true;
            }

            points?.Add(next);
            prev = next;
        }

        hit = default;
        return false;
    }

    private void PaintHit()
    {
        if(!_hasHit)
        {
            _hasLastPoint = false;
            return;
        }

        Paintable target = _hit.collider.GetComponentInParent<Paintable>();
        if(target == null || target.GetCleanBlock(this) != CleanBlock.None)
        {
            _hasLastPoint = false;
            return;
        }

        float radius = _radius * RadiusMultiplier;
        float frameStrength = Mathf.Clamp01(_strength * StrengthMultiplier * target.GetStrengthScale(this) * Time.deltaTime);
        // 확산 노즐처럼 좌우로 긴 영역은 총의 좌우 방향을 맞은 면 위로 눕혀 기준으로 삼는다. 면과 평행하지 않으면 (0,0,0) 이 되어 원형으로 칠해진다
        Vector3 axis = Vector3.ProjectOnPlane(Muzzle.right, _hit.normal).normalized;

        // 같은 대상을 이어서 맞히는 중일 때만 지난 지점부터 이어 칠한다 (다른 물체끼리 선이 이어지지 않게)
        Vector3 from = (_hasLastPoint && target == _lastTarget) ? _lastPoint : _hit.point;
        float spacing = Mathf.Max(radius * _stampSpacing, 0.001f);
        int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, _hit.point) / spacing), 1, MAX_STAMPS_PER_FRAME);

        for (int i = 1; i <= steps; i++)
        {
            Vector3 stampPoint = Vector3.Lerp(from, _hit.point, i / (float)steps);
            target.Paint(stampPoint, _hit.normal, radius, _hardness, frameStrength, axis, Aspect);
        }

        _lastTarget = target;
        _lastPoint = _hit.point;
        _hasLastPoint = true;
    }

    private void UpdateImpact()
    {
        if(!_hasHit)
        {
            _impactEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return;
        }

        _impactEffect.transform.position = _hit.point + _hit.normal * 0.01f;
        _impactEffect.transform.rotation = Quaternion.FromToRotation(Vector3.up, _hit.normal);

        if (!_impactEffect.isPlaying) _impactEffect.Play();
    }

    private void Init()
    {
        _tubeMesh = new Mesh { name = "WaterTube" };
        _beamRenderer.mesh = _tubeMesh;
        _tubeBuilder = new TubeMeshBuilder(_tubeMesh);
    }
    private void CacheComponent()
    {
        _beamRenderer = _beam.GetComponent<ParticleSystemRenderer>();
    }

#if UNITY_EDITOR
    private void DrawArcDebug()
    {
        for(int i = 1; i < _points.Count; i++)
        {
            Debug.DrawLine(_points[i - 1], _points[i], Color.cyan);
        }

        if(_hasHit)
        {
            Debug.DrawLine(_hit.point, _hit.point + _hit.normal * 0.3f, Color.red);
        }
    }
#endif
}