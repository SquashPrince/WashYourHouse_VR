using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 손목 진행도 보드. 구역을 누르면 같은 자리에서 그 구역의 미완료 목록(상세 보기)으로 바뀐다
public class ZoneProgressBoard : MonoBehaviour
{
    // 청소 중에는 진행도 이벤트가 자주 오므로 목록은 이 간격(초)보다 자주 다시 만들지 않는다
    private const float DETAIL_REFRESH_INTERVAL = 0.5f;

    [SerializeField] private List<CleanZone> _zones = new();
    [SerializeField] private ZoneProgressItem _itemPrefab;
    [SerializeField] private Transform _content;
    [SerializeField] private TMP_Text _summaryLabel;

    [Header("Zone Detail")]
    [SerializeField] private GameObject _detailView;
    [SerializeField] private TMP_Text _detailTitleLabel;
    [SerializeField] private ZoneTaskRow _taskRowPrefab;
    [SerializeField] private Transform _taskRowContent;
    [SerializeField] private Button _backButton;

    private readonly List<ZoneProgressItem> _items = new();
    private readonly List<ZoneTaskRow> _taskRows = new();
    private readonly List<CleanZone.TaskEntry> _tasks = new();

    private CleanZone _detailZone;
    private int _shownCompletedCount = -1;
    private float _nextDetailRefreshTime;
    private bool _isDetailDirty;

    private void OnEnable()
    {
        BindZoneEvent();
        BindBackButtonEvent();
        RefreshSummary();
    }

    private void OnDisable()
    {
        UnbindZoneEvent();
        UnbindBackButtonEvent();
    }

    private void OnDestroy() => UnbindItemEvent();

    private void Start() => Init();

    private void Update()
    {
        if(_detailZone == null || !_isDetailDirty) return;
        if(Time.time < _nextDetailRefreshTime) return;

        RefreshDetail();
    }

    private void RefreshSummary()
    {
        int completedCount = 0;

        foreach (CleanZone zone in _zones)
        {
            if(zone.IsCompleted) completedCount++;
        }

        if(completedCount == _shownCompletedCount) return;

        _shownCompletedCount = completedCount;
        _summaryLabel.text = $"완료 {completedCount} / {_zones.Count}";
    }

    private void ShowDetail(CleanZone zone)
    {
        _detailZone = zone;
        SetItemsActive(false);
        _detailView.SetActive(true);
        RefreshDetail();
    }

    private void ShowZoneList()
    {
        _detailZone = null;
        _detailView.SetActive(false);
        SetItemsActive(true);
    }

    private void RefreshDetail()
    {
        _isDetailDirty = false;
        _nextDetailRefreshTime = Time.time + DETAIL_REFRESH_INTERVAL;

        // 보던 중에 구역이 완료되면 보여 줄 목록이 없으므로 구역 목록으로 돌아간다
        if(_detailZone.IsCompleted)
        {
            ShowZoneList();
            return;
        }

        _detailTitleLabel.text = _detailZone.ZoneName;
        _detailZone.GetIncompleteTasks(_tasks);

        EnsureTaskRows(_tasks.Count);

        // 행은 바뀐 값만 다시 쓰고(ZoneTaskRow.Bind), 켜고 끄기는 줄 수가 바뀔 때만 레이아웃을 다시 계산하게 한다
        for(int i = 0; i < _taskRows.Count; i++)
        {
            bool hasTask = i < _tasks.Count;
            if(hasTask) _taskRows[i].Bind(_tasks[i]);
            _taskRows[i].gameObject.SetActive(hasTask);
        }
    }

    // 모자란 만큼만 행을 더 만든다. 만든 행은 지우지 않고 재사용한다
    private void EnsureTaskRows(int count)
    {
        while(_taskRows.Count < count)
        {
            ZoneTaskRow row = Instantiate(_taskRowPrefab, _taskRowContent);
            row.gameObject.SetActive(false);
            _taskRows.Add(row);
        }
    }

    // 구역들이 Start 에서 대상을 모은 뒤(한 프레임 뒤) 가장 큰 구역만큼 행을 미리 만들어, 처음 열 때 끊기지 않게 한다
    private IEnumerator PrewarmTaskRows()
    {
        yield return null;

        int maxCount = 0;
        foreach (CleanZone zone in _zones)
        {
            maxCount = Mathf.Max(maxCount, zone.TaskCapacity);
        }

        EnsureTaskRows(maxCount);
    }

    private void SetItemsActive(bool isActive)
    {
        foreach (ZoneProgressItem item in _items)
        {
            item.gameObject.SetActive(isActive);
        }
    }

    private void OnZoneProgressChanged(CleanZone zone)
    {
        RefreshSummary();
        if(zone == _detailZone) _isDetailDirty = true;
    }

    private void OnItemClicked(CleanZone zone) => ShowDetail(zone);

    private void Init()
    {
        foreach (CleanZone zone in _zones)
        {
            ZoneProgressItem item = Instantiate(_itemPrefab, _content);
            item.Bind(zone);
            _items.Add(item);
        }

        BindItemEvent();
        ShowZoneList();
        StartCoroutine(PrewarmTaskRows());
    }

    private void BindZoneEvent()
    {
        UnbindZoneEvent();

        foreach (CleanZone zone in _zones)
        {
            zone.OnProgressChanged += OnZoneProgressChanged;
        }
    }

    private void UnbindZoneEvent()
    {
        foreach (CleanZone zone in _zones)
        {
            if(zone == null) continue;
            zone.OnProgressChanged -= OnZoneProgressChanged;
        }
    }

    private void BindItemEvent()
    {
        UnbindItemEvent();

        foreach (ZoneProgressItem item in _items)
        {
            item.OnClicked += OnItemClicked;
        }
    }

    private void UnbindItemEvent()
    {
        foreach (ZoneProgressItem item in _items)
        {
            if(item == null) continue;
            item.OnClicked -= OnItemClicked;
        }
    }

    private void BindBackButtonEvent()
    {
        UnbindBackButtonEvent();
        _backButton.onClick.AddListener(ShowZoneList);
    }

    private void UnbindBackButtonEvent()
    {
        _backButton.onClick.RemoveListener(ShowZoneList);
    }
}
