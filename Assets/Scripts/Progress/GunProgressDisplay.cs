using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 총을 든 동안, 물을 쏘면 맞을 대상의 이름 · 닦은 % · 막대를 총 위 패널에 보여 준다. 대상이 없으면 패널을 숨긴다.
// 조준점은 분사 방식(WaterSpray)에서 받아오므로 노즐을 바꿔도 물이 닿는 대상과 같다.
// 지금 파츠로 닦을 수 없는 표면(찌든 때 · 천)이면 % 대신 필요한 노즐을 안내한다
public class GunProgressDisplay : MonoBehaviour
{
    private const float CHECK_INTERVAL = 0.1f;
    // 완료 전에는 반올림해도 100% 로 보이지 않게 한다
    private const int MAX_INCOMPLETE_PERCENT = 99;
    private const int CLEARED_PERCENT = 100;

    // 표시 이름이 없을 때 에셋 이름 뒤의 번호를 뗀다 : "Book_01 (10)" -> "Book"
    private static readonly Regex NAME_SUFFIX = new Regex(@"(_\d+)?(\s*\(\d+\))?$");

    [SerializeField] private XRGrabInteractable _grabInteractable;
    [SerializeField] private WaterSpray _waterSpray;
    [SerializeField] private float _maxDistance = 10f;
    [SerializeField] private LayerMask _hitLayers = 129;

    [Header("UI")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _percentLabel;
    [SerializeField] private Image _fill;

    // 지금 조준하고 있는 대상. 총을 들지 않았거나 대상이 없으면 null
    public Paintable CurrentTarget => _shownTarget;

    private float _checkTimer;
    private Paintable _shownTarget;
    private int _shownPercent = -1;
    private CleanBlock _shownBlock;

    private void Awake() => Init();
    private void Update() => UpdateDisplay();

    private void UpdateDisplay()
    {
        if(!_grabInteractable.isSelected)
        {
            Show(null);
            return;
        }

        _checkTimer -= Time.deltaTime;
        if(_checkTimer > 0f) return;

        _checkTimer = CHECK_INTERVAL;

        Paintable target = null;
        if(_waterSpray.TryGetAimHit(_maxDistance, _hitLayers, out RaycastHit hit))
        {
            target = hit.collider.GetComponentInParent<Paintable>();
        }

        Show(target);
    }

    // 대상이나 % 가 바뀔 때만 UI 를 갱신한다
    private void Show(Paintable target)
    {
        float ratio = target == null ? 0f : CleanZone.GetCleanRatio(target);
        int percent = GetPercent(target, ratio);
        CleanBlock block = target == null || target.IsCleanClear ? CleanBlock.None : target.GetCleanBlock(_waterSpray);
        if(target == _shownTarget && percent == _shownPercent && block == _shownBlock) return;

        _panel.SetActive(target != null);
        if(target != null && target != _shownTarget) _nameLabel.text = GetDisplayName(target);
        if(target != null)
        {
            _percentLabel.text = GetPercentText(percent, block);
            _fill.fillAmount = ratio;
        }

        _shownTarget = target;
        _shownPercent = percent;
        _shownBlock = block;
    }

    private static string GetPercentText(int percent, CleanBlock block)
    {
        switch (block)
        {
            case CleanBlock.NeedGrimeNozzle: return "집중 노즐 필요";
            case CleanBlock.NeedPremiumDetergent: return "고급 세제 필요";
            case CleanBlock.NeedFabricNozzle: return "미스트 노즐 필요";
        }

        return percent == CLEARED_PERCENT ? "완료" : $"{percent}%";
    }

    // 대상 없음 -1, 완료 100, 그 외 0 ~ 99
    private static int GetPercent(Paintable target, float ratio)
    {
        if(target == null) return -1;
        if(target.IsCleanClear) return CLEARED_PERCENT;

        return Mathf.Min(Mathf.RoundToInt(ratio * 100f), MAX_INCOMPLETE_PERCENT);
    }

    private static string GetDisplayName(Paintable target)
    {
        return string.IsNullOrWhiteSpace(target.DisplayName) ? NAME_SUFFIX.Replace(target.name, string.Empty) : target.DisplayName;
    }

    private void Init() => _panel.SetActive(false);
}
