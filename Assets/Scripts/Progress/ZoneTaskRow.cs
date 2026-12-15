using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 손목 상세 보기의 한 줄 : [상태 아이콘] [이름] [닦은 정도 막대]. 누르는 기능은 없다
// 줄이 많아도 가볍도록, 직전에 표시한 값과 달라진 것만 다시 쓴다
public class ZoneTaskRow : MonoBehaviour
{
    // 막대는 이보다 작은 변화는 다시 그리지 않는다
    private const float FILL_EPSILON = 0.01f;

    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private Image _stateIcon;
    [SerializeField] private Image _fill;

    [Header("State Icons")]
    [SerializeField] private Sprite _needCleanIcon;
    [SerializeField] private Sprite _needReturnIcon;
    [SerializeField] private Color _needCleanColor = new(0.45f, 0.8f, 1f);
    [SerializeField] private Color _needReturnColor = new(1f, 0.6f, 0.2f);

    private string _shownName;
    private float _shownRatio = -1f;
    private bool _hasShownState;
    private CleanZone.TaskState _shownState;

    public void Bind(CleanZone.TaskEntry entry)
    {
        if(entry.Name != _shownName)
        {
            _shownName = entry.Name;
            _nameLabel.text = entry.Name;
        }

        if(!_hasShownState || entry.State != _shownState)
        {
            _hasShownState = true;
            _shownState = entry.State;

            bool needClean = entry.State == CleanZone.TaskState.NeedClean;
            _stateIcon.sprite = needClean ? _needCleanIcon : _needReturnIcon;
            _stateIcon.color = needClean ? _needCleanColor : _needReturnColor;
        }

        // 다 닦인 순간(1)은 작은 변화라도 반영해 막대가 꽉 차 보이게 한다
        bool isFullChanged = entry.CleanRatio >= 1f && _shownRatio < 1f;
        if(isFullChanged || Mathf.Abs(entry.CleanRatio - _shownRatio) >= FILL_EPSILON)
        {
            _shownRatio = entry.CleanRatio;
            _fill.fillAmount = entry.CleanRatio;
        }
    }
}
