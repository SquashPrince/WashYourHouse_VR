using UnityEngine;

// 세제 통의 남은 양. 총에 끼워 분사하는 동안 줄고, 다 쓰면 세제 효과가 빠진다 (상점에서 새 통을 다시 산다).
// 남은 양은 통 안 액체(Physic Driven Liquid)의 높이로 보여 준다
public class DetergentTank : MonoBehaviour
{
    private static readonly int FILL_VOLUME_ID = Shader.PropertyToID("_FillVolume");

    [Tooltip("가득 찬 통으로 분사할 수 있는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _capacity = 60f;
    [Tooltip("통 안 액체. Physic Driven Liquid 머티리얼을 쓴다")]
    [SerializeField] private Renderer _liquidRenderer;
    [Tooltip("다 썼을 때 액체 윗면 높이. 액체 오브젝트 위치 기준 월드 높이(m)")]
    [SerializeField] private float _emptyHeight = -0.05f;
    [Tooltip("가득 찼을 때 액체 윗면 높이. 액체 오브젝트 위치 기준 월드 높이(m)")]
    [SerializeField] private float _fullHeight = 0.05f;

    // 흔들림(LiquidWobble)과 같은 렌더러에 값을 함께 넣으므로, 머티리얼 복사본 대신 블록을 읽고 덧써서 서로 지우지 않게 한다
    private MaterialPropertyBlock _block;

    private float _remaining;

    public bool IsEmpty => _remaining <= 0f;

    private void Awake() => Init();

    // 분사한 시간만큼 줄인다. 이번 호출로 비게 되면 true
    public bool Consume(float deltaTime)
    {
        if (IsEmpty) return false;

        _remaining = Mathf.Max(0f, _remaining - deltaTime);
        UpdateLiquidHeight();

        return IsEmpty;
    }

    private void UpdateLiquidHeight()
    {
        float height = Mathf.Lerp(_emptyHeight, _fullHeight, _remaining / _capacity);

        _liquidRenderer.GetPropertyBlock(_block);
        _block.SetFloat(FILL_VOLUME_ID, height);
        _liquidRenderer.SetPropertyBlock(_block);
    }

    private void Init()
    {
        _block = new MaterialPropertyBlock();
        _remaining = _capacity;

        UpdateLiquidHeight();
    }
}
