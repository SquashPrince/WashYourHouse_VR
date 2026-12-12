using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ZoneProgressBoard : MonoBehaviour
{
    [SerializeField] private List<CleanZone> _zones = new();
    [SerializeField] private ZoneProgressItem _itemPrefab;
    [SerializeField] private Transform _content;
    [SerializeField] private TMP_Text _summaryLabel;

    private int _shownCompletedCount = -1;

    private void OnEnable()
    {
        BindZoneEvent();
        RefreshSummary();
    }

    private void OnDisable() => UnbindZoneEvent();

    private void Start() => Init();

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

    private void OnZoneProgressChanged(CleanZone zone) => RefreshSummary();

    private void Init()
    {
        foreach (CleanZone zone in _zones)
        {
            ZoneProgressItem item = Instantiate(_itemPrefab, _content);
            item.Bind(zone);
        }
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
}
