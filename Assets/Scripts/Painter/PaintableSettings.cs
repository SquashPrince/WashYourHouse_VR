using UnityEngine;

// 모든 Paintable 이 함께 쓰는 설정. 값을 바꾸면 이 데이터를 참조하는 모든 Paintable 에 적용된다
[CreateAssetMenu(fileName = "PaintableSettings", menuName = "Painter/Paintable Settings")]
public class PaintableSettings : ScriptableObject
{
    [Tooltip("마스크에 칠하는 브러시. UV2 를 쓰면 이 머티리얼 에셋의 Use UV2 도 켜 둔다")]
    [SerializeField] private Material _brushMaterial;
    [Tooltip("라이트맵 UV(UV2)로 마스크를 칠한다. UV0 가 겹치거나 반복되는 모델용")]
    [SerializeField] private bool _useUV2 = true;
    [SerializeField] private Color _dirtValue = Color.white;
    [SerializeField] private Color _cleanValue = Color.black;
    [Tooltip("칠하는 중 진행도를 측정하는 간격(초)")]
    [SerializeField, Min(0f)] private float _progressCheckInterval = 0.25f;
    [Tooltip("청소 완료 시 반짝이는 연출 시간(초)")]
    [SerializeField, Min(0f)] private float _clearFlashTime = 1f;

    [Header("Mask Size")]
    [Tooltip("1m 당 마스크 텍셀 수. 클수록 닦인 자국이 선명하고 메모리를 많이 쓴다")]
    [SerializeField, Min(1f)] private float _texelsPerMeter = 128f;
    [SerializeField] private int _minTextureSize = 64;
    [SerializeField] private int _maxTextureSize = 128;

    public Material BrushMaterial => _brushMaterial;
    public bool UseUV2 => _useUV2;
    public Color DirtValue => _dirtValue;
    public Color CleanValue => _cleanValue;
    public float ProgressCheckInterval => _progressCheckInterval;
    public float ClearFlashTime => _clearFlashTime;
    public float TexelsPerMeter => _texelsPerMeter;
    public int MinTextureSize => _minTextureSize;
    public int MaxTextureSize => _maxTextureSize;
}
