using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 꺾임 노즐의 잡기와 꺾기 손잡이가 겹치지 않게 나눈다.
// 총에 장착돼 있을 때만 꺾을 수 있고 (노즐은 목 부분으로만 뽑힘), 그 밖(손 · 보관대 · 바닥)에서는 노즐 전체가 잡기다
[RequireComponent(typeof(WashPart))]
public class NozzleKnobSwitch : MonoBehaviour
{
    [SerializeField] private XRBaseInteractable _knob;
    [Tooltip("꺾기 손잡이가 잡히는 영역")]
    [SerializeField] private Collider _knobCollider;
    [Tooltip("총에 장착돼 있을 때 잡기에서 빼는 꺾인 부분 충돌체")]
    [SerializeField] private Collider[] _bendColliders;

    private WashPart _part;
    private bool _knobMode;

    private void Awake() => CacheComponent();

    private void Start() => Init();

    // 랜스 위 노즐은 랜스가 총에 끼워질 때 뒤늦게 연결되므로 장착 상태를 매 프레임 확인한다
    private void Update()
    {
        if(_part.IsAttached != _knobMode) SetKnobMode(_part.IsAttached);
    }

    private void SetKnobMode(bool knobMode)
    {
        _knobMode = knobMode;
        _knob.enabled = knobMode;
        _knobCollider.enabled = knobMode;

        foreach (Collider bendCollider in _bendColliders)
        {
            bendCollider.enabled = !knobMode;
        }
    }

    private void CacheComponent()
    {
        _part = GetComponent<WashPart>();
    }

    private void Init() => SetKnobMode(_part.IsAttached);
}
