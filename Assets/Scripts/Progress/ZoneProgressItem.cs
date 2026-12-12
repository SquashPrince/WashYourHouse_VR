using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ZoneProgressItem : MonoBehaviour
{
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _percentLabel;
    [SerializeField] private Image _fill;

    private CleanZone _zone;
    private int _shownPercent = -1;

    private void OnEnable()
    {
        if(_zone == null) return;

        BindZoneEvent();
        Refresh();
    }

    private void OnDisable() => UnbindZoneEvent();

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
        float progress = _zone.Progress;
        int percent = Mathf.RoundToInt(progress * 100f);
        if(percent == _shownPercent) return;

        _shownPercent = percent;
        _percentLabel.text = $"{percent}%";
        _fill.fillAmount = progress;
    }

    private void OnZoneProgressChanged(CleanZone zone) => Refresh();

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
}
