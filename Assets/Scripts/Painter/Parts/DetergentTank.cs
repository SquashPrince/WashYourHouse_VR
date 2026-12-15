using UnityEngine;

public class DetergentTank : MonoBehaviour
{
    private static readonly int FILL_VOLUME_ID = Shader.PropertyToID("_FillVolume");
    private static readonly int INSIDE_COLOR_ID = Shader.PropertyToID("_InsideColor");
    private static readonly int OUTSIDE_COLOR_ID = Shader.PropertyToID("_OutsideColor");

    [Tooltip("가득 찬 통으로 분사할 수 있는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _capacity = 60f;
    [Tooltip("통 안 액체. Physic Driven Liquid 머티리얼을 쓴다")]
    [SerializeField] private Renderer _liquidRenderer;
    [Tooltip("물줄기에 액체 색이 묻어나는 정도. 0 이면 원래 물 색, 1 이면 액체 색 그대로")]
    [SerializeField, Range(0f, 1f)] private float _sprayTintStrength = 0.3f;

    private MaterialPropertyBlock _block;

    private float _remaining;

    public bool IsEmpty => _remaining <= 0f;
    // 물줄기에 곱할 두 색. 액체 안쪽 · 바깥쪽 색을 흰색 쪽으로 당겨 연하게 쓴다
    public Color SprayColorMin => GetSprayColor(INSIDE_COLOR_ID);
    public Color SprayColorMax => GetSprayColor(OUTSIDE_COLOR_ID);

    private void Awake() => Init();

    private void LateUpdate() => UpdateLiquidHeight();

    public bool Consume(float deltaTime)
    {
        if (IsEmpty) return false;

        _remaining = Mathf.Max(0f, _remaining - deltaTime);

        // 출렁여 기운 수면 한쪽이 바닥 아래로 내려가면 빈 통에도 액체가 보이므로, 다 쓰면 액체를 아예 끈다 (빈 통은 다시 채우지 않는다)
        if (IsEmpty) _liquidRenderer.enabled = false;

        return IsEmpty;
    }

    private void UpdateLiquidHeight()
    {
        Bounds bounds = _liquidRenderer.bounds;

        float fillHeight = Mathf.Lerp(bounds.min.y, bounds.max.y, _remaining / _capacity);

        fillHeight -= _liquidRenderer.transform.position.y;

        _liquidRenderer.GetPropertyBlock(_block);
        _block.SetFloat(FILL_VOLUME_ID, fillHeight);
        _liquidRenderer.SetPropertyBlock(_block);
    }

    private Color GetSprayColor(int colorId)
    {
        Color liquidColor = _liquidRenderer.sharedMaterial.GetColor(colorId);

        if (liquidColor.maxColorComponent > 1f)
        {
            Color newColor = liquidColor / liquidColor.maxColorComponent;
            newColor.a = liquidColor.a;
            liquidColor = newColor;
        }
        liquidColor = Color.Lerp(Color.white, liquidColor, _sprayTintStrength);

        return liquidColor;
    }

    private void Init()
    {
        _block = new MaterialPropertyBlock();
        _remaining = _capacity;
    }
}
