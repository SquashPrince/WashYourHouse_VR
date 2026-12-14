using TMPro;
using UnityEngine;

// 품목 이름 · 설명을 보여 주는 World Space 패널. 대상 물체 위에 떠서 머리를 바라본다 (씬에 하나)
public class ItemInfoPanel : MonoBehaviour
{
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _descriptionLabel;
    [SerializeField] private Transform _head;
    [Tooltip("대상 물체 윗면에서 띄우는 높이(m)")]
    [SerializeField] private float _heightOffset = 0.15f;

    private Transform _target;
    private Renderer[] _targetRenderers;

    private void Start() => Init();

    private void LateUpdate() => FollowTarget();

    public void Show(ShopItem item, Transform target)
    {
        _target = target;
        _targetRenderers = target.GetComponentsInChildren<Renderer>();

        _nameLabel.text = item.DisplayName;
        _descriptionLabel.text = item.Description;

        FollowTarget();
        _panel.SetActive(true);
    }

    // 다른 물체로 이미 넘어갔다면 숨기지 않는다
    public void Hide(Transform target)
    {
        if(_target != target) return;

        _target = null;
        _panel.SetActive(false);
    }

    private void FollowTarget()
    {
        if(_target == null) return;

        _panel.transform.position = GetTopCenter() + Vector3.up * _heightOffset;

        Vector3 toPanel = _panel.transform.position - _head.position;
        _panel.transform.rotation = Quaternion.LookRotation(toPanel, Vector3.up);
    }

    private Vector3 GetTopCenter()
    {
        Bounds bounds = new(_target.position, Vector3.zero);

        foreach (Renderer targetRenderer in _targetRenderers)
        {
            bounds.Encapsulate(targetRenderer.bounds);
        }

        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    private void Init() => _panel.SetActive(false);
}
