using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(BoxCollider))]
public class CleanZone : MonoBehaviour
{
    private const float MAX_INCOMPLETE_PROGRESS = 0.99f;

    [SerializeField] private string _zoneName;

    private readonly List<Paintable> _paintables = new();
    private readonly List<ReturnSpot> _returnSpots = new();

    private BoxCollider _area;
    private bool _isCompleted;

    public string ZoneName => _zoneName;

    public bool IsCompleted => _isCompleted;
    public event Action<CleanZone> OnCompleted;
    public event Action<CleanZone> OnProgressChanged;

    // 닦은 정도의 평균. 원래 자리(ReturnSpot)는 시작부터 차 있어 % 에 넣지 않고 완료 판정에만 쓴다.
    // 완료 전에는 99% 까지만 보여 준다 (다 닦았는데 물건이 제자리에 없으면 99% 에서 멈춤)
    public float Progress
    {
        get
        {
            if(_isCompleted) return 1f;
            if(_paintables.Count == 0) return MAX_INCOMPLETE_PROGRESS;

            float sum = 0f;

            foreach (Paintable paintable in _paintables)
            {
                sum += GetCleanRatio(paintable);
            }

            return Mathf.Min(sum / _paintables.Count, MAX_INCOMPLETE_PROGRESS);
        }
    }

    public static float GetCleanRatio(Paintable paintable)
    {
        return paintable.IsCleanClear ? 1f : Mathf.Clamp01(paintable.Progress / paintable.CleanPercent);
    }

    private void Awake() => CacheComponent();
    private void OnDestroy() => UnbindItemEvent();

    private void Start() => Init();

    private void CollectPaintables()
    {
        Bounds area = _area.bounds;

        Collider[] hits = Physics.OverlapBox(area.center, area.extents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            Paintable paintable = hit.GetComponentInParent<Paintable>();
            if(paintable == null || _paintables.Contains(paintable)) continue;
            if(paintable.TryGetComponent(out Edible _)) continue;
            if(!paintable.TryGetComponent(out Renderer paintableRenderer) || !area.Contains(paintableRenderer.bounds.center)) continue;

            _paintables.Add(paintable);

            if(paintable.TryGetComponent(out XRGrabInteractable grab))
            {
                _returnSpots.Add(ReturnSpot.Create(grab, transform));
            }
        }
    }

    private void CheckCompleted()
    {
        bool isCompleted = IsAllCleaned() && IsAllReturned();
        if(isCompleted == _isCompleted) return;

        _isCompleted = isCompleted;
        if(_isCompleted) OnCompleted?.Invoke(this);
    }

    private bool IsAllCleaned()
    {
        foreach (Paintable paintable in _paintables)
        {
            if(!paintable.IsCleanClear) return false;
        }

        return true;
    }

    private bool IsAllReturned()
    {
        foreach (ReturnSpot returnSpot in _returnSpots)
        {
            if(!returnSpot.IsFilled) return false;
        }

        return true;
    }

    private void NotifyProgressChanged()
    {
        CheckCompleted();
        OnProgressChanged?.Invoke(this);
    }
    private void OnPaintableProgressChanged(Paintable paintable) => NotifyProgressChanged();

    private void OnSpotFilledChanged(ReturnSpot spot) => NotifyProgressChanged();

    private void CacheComponent()
    {
        _area = GetComponent<BoxCollider>();
    }

    private void Init()
    {
        CollectPaintables();
        BindItemEvent();
        CheckCompleted();
    }

    private void BindItemEvent()
    {
        UnbindItemEvent();

        foreach (Paintable paintable in _paintables)
        {
            paintable.OnProgressChanged += OnPaintableProgressChanged;
        }

        foreach (ReturnSpot returnSpot in _returnSpots)
        {
            returnSpot.OnFilledChanged += OnSpotFilledChanged;
        }
    }

    private void UnbindItemEvent()
    {
        foreach (Paintable paintable in _paintables)
        {
            if(paintable == null) continue;
            paintable.OnProgressChanged -= OnPaintableProgressChanged;
        }

        foreach (ReturnSpot returnSpot in _returnSpots)
        {
            if(returnSpot == null) continue;
            returnSpot.OnFilledChanged -= OnSpotFilledChanged;
        }
    }
}
