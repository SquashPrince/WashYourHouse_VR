using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(BoxCollider))]
public class CleanZone : MonoBehaviour
{
    // 손목 상세 보기에 표시할 상태. 하나만 표시하며 청소 필요가 우선이다
    public enum TaskState
    {
        NeedClean,
        NeedReturn,
    }

    // 손목 상세 보기의 한 줄 : 이름(구역 이름 제외), 상태, 닦은 비율(묶음은 평균)
    public readonly struct TaskEntry
    {
        public readonly string Name;
        public readonly TaskState State;
        public readonly float CleanRatio;

        public TaskEntry(string name, TaskState state, float cleanRatio)
        {
            Name = name;
            State = state;
            CleanRatio = cleanRatio;
        }
    }

    // 같은 이름(같은 묶음) 대상들의 상태를 모으는 값
    private struct TaskAccumulator
    {
        public bool NeedClean;
        public bool NeedReturn;
        public float RatioSum;
        public int Count;
    }

    private const float MAX_INCOMPLETE_PROGRESS = 0.99f;

    [SerializeField] private string _zoneName;

    private readonly List<Paintable> _paintables = new();
    private readonly List<ReturnSpot> _returnSpots = new();
    private readonly List<string> _taskNames = new();
    private readonly Dictionary<Paintable, ReturnSpot> _spotByPaintable = new();
    private readonly Dictionary<string, TaskAccumulator> _taskAccumulators = new();

    private BoxCollider _area;
    private bool _isCompleted;

    public string ZoneName => _zoneName;

    public bool IsCompleted => _isCompleted;
    // 손목 상세 보기에 나올 수 있는 최대 줄 수 (대상 수)
    public int TaskCapacity => _paintables.Count;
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

    // 덜 닦였거나 제자리에 없는 대상만 이름순으로 담는다. 완료된 대상은 넣지 않는다
    // 같은 이름(같은 묶음)은 한 줄로 합치며, 하나라도 덜 닦였으면 청소 필요로 본다
    public void GetIncompleteTasks(List<TaskEntry> results)
    {
        results.Clear();
        _taskNames.Clear();
        _taskAccumulators.Clear();

        foreach (Paintable paintable in _paintables)
        {
            string name = TrimZoneName(paintable.DisplayName);
            if(!_taskAccumulators.TryGetValue(name, out TaskAccumulator accumulator)) _taskNames.Add(name);

            accumulator.NeedClean |= !paintable.IsCleanClear;
            accumulator.NeedReturn |= IsWaitingReturn(paintable);
            accumulator.RatioSum += GetCleanRatio(paintable);
            accumulator.Count++;
            _taskAccumulators[name] = accumulator;
        }

        _taskNames.Sort(StringComparer.Ordinal);

        foreach (string name in _taskNames)
        {
            TaskAccumulator accumulator = _taskAccumulators[name];
            if(!accumulator.NeedClean && !accumulator.NeedReturn) continue;

            TaskState state = accumulator.NeedClean ? TaskState.NeedClean : TaskState.NeedReturn;
            results.Add(new TaskEntry(name, state, accumulator.RatioSum / accumulator.Count));
        }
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
                ReturnSpot spot = ReturnSpot.Create(grab, transform);
                _returnSpots.Add(spot);
                _spotByPaintable.Add(paintable, spot);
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

    private bool IsWaitingReturn(Paintable paintable)
    {
        return _spotByPaintable.TryGetValue(paintable, out ReturnSpot spot) && !spot.IsFilled;
    }

    // "1층 거실 책 3" → "책 3" (손목 상세 보기 제목에 구역 이름이 이미 있음)
    private string TrimZoneName(string name)
    {
        if(string.IsNullOrEmpty(_zoneName) || !name.StartsWith(_zoneName)) return name;

        string trimmed = name.Substring(_zoneName.Length).TrimStart();
        return trimmed.Length > 0 ? trimmed : name;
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
        ZoneItemNaming.Assign(_paintables);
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
