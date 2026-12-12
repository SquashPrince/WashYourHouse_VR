using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

public class Paintable : MonoBehaviour
{
    private static readonly int DIRT_MASK_ID = Shader.PropertyToID("_DirtMask");
    private static readonly int NOISE_BLEND_ID = Shader.PropertyToID("_NoiseBlend");
    private static readonly int DIRT_OFFSET_ID = Shader.PropertyToID("_DirtOffset");
    private static readonly int DIRT_OFFSET2_ID = Shader.PropertyToID("_DirtOffset2");
    private static readonly int FLASH_AMOUNT_ID = Shader.PropertyToID("_FlashAmount");
    private static readonly int BRUSH_POS_ID = Shader.PropertyToID("_BrushPos");
    private static readonly int BRUSH_NORMAL_ID = Shader.PropertyToID("_BrushNormal");
    private static readonly int BRUSH_PARAMS_ID = Shader.PropertyToID("_BrushParams");
    private static readonly int BRUSH_COLOR_ID = Shader.PropertyToID("_BrushColor");
    private static readonly int BRUSH_AXIS_ID = Shader.PropertyToID("_BrushAxis");

    private const string USE_UV2_KEYWORD = "_USEUV2";
    private const string USE_FLASH_KEYWORD = "_USEFLASH";

    [SerializeField] private Material _brushMaterial;
    [SerializeField] private int _textureSize = 1024;
    [SerializeField] private bool _useUV2 = true;
    [SerializeField] private Color _dirtValue = new Color(1, 1, 1, 1);
    [SerializeField] private Color _cleanValue = new Color(0, 0, 0, 1);

    [SerializeField] private float _progressCheckInterval;
    [SerializeField, Range(0f, 1f)] private float _cleanPercent;
    [SerializeField, Range(0f, 1f)] private float _currentClean;
    [SerializeField] private float _clearFlashTime;

    private Renderer _renderer;
    private Material _surfaceMaterial;
    private RenderTexture _mask;
    private CommandBuffer _cmd;

    private bool _isDirty;
    private float _progressCheckCurrent;
    private float _startAverage;

    public RenderTexture Mask => _mask;   // 디버그용
    public float Progress => _currentClean;
    public bool IsCleanClear => _currentClean >= _cleanPercent;
    public event Action<Paintable> OnCleaned;

    private void Awake()
    {
        CacheComponent();
        Init();
    }

    private void Update()
    {
        CheckInterval();
        GetPaintProgress();
    }

    private void OnDestroy()
    {
        UnbindCleanedEvent();

        _mask.Release();
        _cmd.Release();

        if(_useUV2) Destroy(_brushMaterial);
        Destroy(_surfaceMaterial);
    }

    // axis : 맞은 면 위의 좌우 방향(길이 1), aspect : 좌우 방향 가로 비율. axis 가 (0,0,0) 이면 원형으로 칠한다
    public void Paint(Vector3 pos, Vector3 normal, float radius, float hardness, float strength, Vector3 axis = default, float aspect = 1f)
    {
        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.SetGlobalVector(BRUSH_POS_ID, new Vector4(pos.x, pos.y, pos.z, radius));
        _cmd.SetGlobalVector(BRUSH_NORMAL_ID, new Vector4(normal.x, normal.y, normal.z, 1));
        _cmd.SetGlobalVector(BRUSH_AXIS_ID, new Vector4(axis.x, axis.y, axis.z, aspect));
        _cmd.SetGlobalVector(BRUSH_PARAMS_ID, new Vector4(hardness, strength, 0, 0));
        _cmd.SetGlobalColor(BRUSH_COLOR_ID, _cleanValue);
        _cmd.DrawRenderer(_renderer, _brushMaterial, 0, 0);

        Graphics.ExecuteCommandBuffer(_cmd);

        _isDirty = true;
    }

    private void SetPropertyUseUv2()
    {
        if(!_useUV2) return;

#if UNITY_EDITOR
        WarnMissingUv2();
#endif

        _brushMaterial = new Material(_brushMaterial);
        _brushMaterial.EnableKeyword(USE_UV2_KEYWORD);

        _surfaceMaterial.EnableKeyword(USE_UV2_KEYWORD);
    }

    private void InitPaint(Vector3 pos, Vector3 normal, float radius, float hardness, float strength)
    {
        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.SetGlobalVector(BRUSH_POS_ID, new Vector4(pos.x, pos.y, pos.z, radius));
        _cmd.SetGlobalVector(BRUSH_NORMAL_ID, new Vector4(normal.x, normal.y, normal.z, 0));
        _cmd.SetGlobalVector(BRUSH_AXIS_ID, new Vector4(0, 0, 0, 1));
        _cmd.SetGlobalVector(BRUSH_PARAMS_ID, new Vector4(hardness, strength, 0, 0));
        _cmd.SetGlobalColor(BRUSH_COLOR_ID, _dirtValue);
        _cmd.DrawRenderer(_renderer, _brushMaterial, 0, 0);
        _cmd.GenerateMips(_mask);
        _cmd.RequestAsyncReadback(_mask, _mask.mipmapCount - 1, TextureFormat.RFloat, OnStartReadback);

        Graphics.ExecuteCommandBuffer(_cmd);
    }

    private void CheckInterval()
    {
        if(_progressCheckInterval <= _progressCheckCurrent) return;

        _progressCheckCurrent += Time.deltaTime;
    }

    private void GetPaintProgress()
    {
        if(_progressCheckInterval > _progressCheckCurrent) return;

        if(!_isDirty) return;

        _progressCheckCurrent = 0f;

        _cmd.Clear();
        _cmd.GenerateMips(_mask);
        _cmd.RequestAsyncReadback(_mask, _mask.mipmapCount - 1, TextureFormat.RFloat, OnReadback);
        Graphics.ExecuteCommandBuffer(_cmd);

        _isDirty = false;
    }

    private void OnStartReadback(AsyncGPUReadbackRequest request)
    {
        if(this == null || request.hasError) return;

        _startAverage = request.GetData<float>()[0];
    }

    private void OnReadback(AsyncGPUReadbackRequest request)
    {
        if(this == null || request.hasError) return;

        if(_startAverage <= 0) return;

        float avg = request.GetData<float>()[0];
        _currentClean = Mathf.Clamp01(1f - avg / _startAverage);

        if(IsCleanClear) OnCleaned?.Invoke(this);
    }

    private void OnClearEffect(Paintable paintable)
    {
        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.ClearRenderTarget(false, true, _cleanValue);
        Graphics.ExecuteCommandBuffer(_cmd);

        StartCoroutine(ClearCleanRoutine());
    }

    private IEnumerator ClearCleanRoutine()
    {
        enabled = false;

        float flashTime = 0;
        _surfaceMaterial.EnableKeyword(USE_FLASH_KEYWORD);
        _surfaceMaterial.SetFloat(FLASH_AMOUNT_ID, 1f);

        while (_clearFlashTime >= flashTime)
        {
            yield return null;

            flashTime += Time.deltaTime;
            float t = 1f - Mathf.Clamp01(flashTime / _clearFlashTime);

            _surfaceMaterial.SetFloat(FLASH_AMOUNT_ID, t);
        }

        _surfaceMaterial.SetFloat(FLASH_AMOUNT_ID, 0f);
        _surfaceMaterial.DisableKeyword(USE_FLASH_KEYWORD);
    }

#if UNITY_EDITOR
    // UV2가 없으면 메쉬 전체가 마스크의 한 점에 몰려 칠하기가 조용히 실패하므로 경고로 알린다
    private void WarnMissingUv2()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if(mesh.HasVertexAttribute(VertexAttribute.TexCoord1)) return;

        Debug.LogWarning($"[Paintable] {name} : 메쉬에 UV2(라이트맵 UV)가 없습니다. 모델 Import 설정에서 Generate Lightmap UVs 를 켜거나 Use UV2 를 꺼 주세요.", this);
    }
#endif

    private void CacheComponent()
    {
        _renderer = GetComponent<Renderer>();
        _surfaceMaterial = _renderer.material;
    }

    private void Init()
    {
        _cmd = new CommandBuffer() { name = "Paint" };

        _mask = new RenderTexture(_textureSize, _textureSize, 0, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = true,
            autoGenerateMips = false
        };
        _mask.Create();

        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.ClearRenderTarget(false, true, _cleanValue);
        Graphics.ExecuteCommandBuffer(_cmd);

        SetPropertyUseUv2();
        InitPaint(transform.position, transform.forward, 1000f, 0.99f, 1f);

        _surfaceMaterial.SetTexture(DIRT_MASK_ID, _mask);

        _surfaceMaterial.SetFloat(NOISE_BLEND_ID, Random.Range(0.01f, 1f));
        _surfaceMaterial.SetVector(DIRT_OFFSET_ID, new Vector4(Random.value, Random.value, 0, 0));
        _surfaceMaterial.SetVector(DIRT_OFFSET2_ID, new Vector4(Random.value, Random.value, 0, 0));

        BindCleanedEvent();
    }

    private void BindCleanedEvent() => OnCleaned += OnClearEffect;

    private void UnbindCleanedEvent() => OnCleaned -= OnClearEffect;
}
