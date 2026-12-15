using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ZoneProgressItem : MonoBehaviour
{
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _percentLabel;
    [SerializeField] private Image _fill;
    [Tooltip("누르면 이 구역의 미완료 목록을 연다. 구역이 완료되면 꺼진다")]
    [SerializeField] private Button _button;

    private CleanZone _zone;
    private int _shownPercent = -1;

    public event Action<CleanZone> OnClicked;

    private void OnEnable()
    {
        BindButtonEvent();
        if(_zone == null) return;

        BindZoneEvent();
        Refresh();
    }

    private void OnDisable()
    {
        UnbindButtonEvent();
        UnbindZoneEvent();
    }

    public void Bind(CleanZone zone)
    {
        UnbindZoneEvent();

        _zone = zone;
        _nameLabel.text = zone.ZoneName;
        _shownPercent = -1;

        BindZoneEvent();
        Refresh();
    }

    private void Refresh()
    {
        // 완료된 구역은 보여 줄 미완료 목록이 없으므로 누를 수 없다
        _button.interactable = !_zone.IsCompleted;

        float progress = _zone.Progress;
        int percent = Mathf.RoundToInt(progress * 100f);
        if(percent == _shownPercent) return;

        _shownPercent = percent;
        _percentLabel.text = $"{percent}%";
        _fill.fillAmount = progress;
    }

    private void OnZoneProgressChanged(CleanZone zone) => Refresh();

    private void OnButtonClicked()
    {
        if(_zone == null) return;
        OnClicked?.Invoke(_zone);
    }

    private void BindZoneEvent()
    {
        UnbindZoneEvent();
        _zone.OnProgressChanged += OnZoneProgressChanged;
    }

    private void UnbindZoneEvent()
    {
        if(_zone == null) return;
        _zone.OnProgressChanged -= OnZoneProgressChanged;
    }

    private void BindButtonEvent()
    {
        UnbindButtonEvent();
        _button.onClick.AddListener(OnButtonClicked);
    }

    private void UnbindButtonEvent()
    {
        _button.onClick.RemoveListener(OnButtonClicked);
    }
}
