using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;
using static PaintShaderProperty;

public class Paintable : MonoBehaviour
{
    [SerializeField] private PaintableSettings _settings;
    // 총 위 UI 에 보여 줄 이름. 비우면 오브젝트 이름에서 번호를 뗀 이름을 쓴다
    [SerializeField] private string _displayName;
    [SerializeField, Range(0.01f, 1f)] private float _cleanPercent;
    [SerializeField, Range(0.01f, 1f)] private float _reachableRatio = 1f;
    [SerializeField, Range(0f, 1f)] private float _currentClean;

    [Header("Surface")]
    [SerializeField] private SurfaceType _surfaceType = SurfaceType.Normal;

    [Header("Reward")]
    [SerializeField] private SizeCategory _sizeCategory = SizeCategory.Small;

    private readonly List<Material> _surfaceMaterials = new();

    private Renderer _renderer;
    private Material[] _materialInstances;
    private int _subMeshCount;
    private bool _isCleared;
    private RenderTexture _mask;
    private CommandBuffer _cmd;

    private bool _isDirty;
    private float _progressCheckCurrent;
    private float _startAverage;

    public RenderTexture Mask => _mask;
    public float Progress => _currentClean;
    public float CleanPercent => _cleanPercent;
    public string DisplayName => _displayName;
    public bool IsCleanClear => _currentClean >= _cleanPercent;
    public SurfaceType SurfaceType => _surfaceType;
    public SizeCategory SizeCategory => _sizeCategory;
    public event Action<Paintable> OnCleaned;
    public event Action<Paintable> OnProgressChanged;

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

        foreach (Material instance in _materialInstances)
        {
            Destroy(instance);
        }
    }

    // 이 분사(끼운 파츠)로 닦을 수 있는지. 닦을 수 없으면 그 이유
    public CleanBlock GetCleanBlock(WaterSpray spray)
    {
        if(_surfaceType == SurfaceType.Fabric && !spray.CanCleanFabric) return CleanBlock.NeedFabricNozzle;
        if(_surfaceType == SurfaceType.Grime && !spray.CanCleanGrime) return CleanBlock.NeedGrimeNozzle;
        if(_surfaceType == SurfaceType.Premium && !spray.CanCleanPremium) return CleanBlock.NeedPremiumDetergent;

        return CleanBlock.None;
    }

    // 표면에 따라 세기에 더 곱하는 배율. 천 전용 파츠(미스트)는 천이 아닌 표면에서 약해진다
    public float GetStrengthScale(WaterSpray spray)
    {
        return _surfaceType == SurfaceType.Fabric ? 1f : spray.NonFabricStrengthMultiplier;
    }

    public void Paint(Vector3 pos, Vector3 normal, float radius, float hardness, float strength, Vector3 axis = default, float aspect = 1f)
    {
        if (_isCleared) return;

        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.SetGlobalVector(BRUSH_POS_ID, new Vector4(pos.x, pos.y, pos.z, radius));
        _cmd.SetGlobalVector(BRUSH_NORMAL_ID, new Vector4(normal.x, normal.y, normal.z, 1));
        _cmd.SetGlobalVector(BRUSH_AXIS_ID, new Vector4(axis.x, axis.y, axis.z, aspect));
        _cmd.SetGlobalVector(BRUSH_PARAMS_ID, new Vector4(hardness, strength, 0, 0));
        _cmd.SetGlobalColor(BRUSH_COLOR_ID, _settings.CleanValue);
        for (int i = 0; i < _subMeshCount; i++)
        {
            _cmd.DrawRenderer(_renderer, _settings.BrushMaterial, i, 0);
        }

        Graphics.ExecuteCommandBuffer(_cmd);

        _isDirty = true;
        enabled = true;
    }

    // 오염 발광 세기 (0 ~ 1). 오염이 남은 부분만 빛난다
    public void SetGlowIntensity(float intensity)
    {
        foreach (Material subMat in _surfaceMaterials)
        {
            subMat.SetFloat(DIRT_GLOW_INTENSITY_ID, intensity);
        }
    }

    private void SetPropertyUseUv2()
    {
        if(!_settings.UseUV2) return;

#if UNITY_EDITOR
        WarnMissingUv2();
#endif
        foreach(Material subMat in _surfaceMaterials)
        {
            subMat.EnableKeyword(USE_UV2_KEYWORD);
        }
    }

    private void InitPaint(Vector3 pos, Vector3 normal, float radius, float hardness, float strength)
    {
        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.SetGlobalVector(BRUSH_POS_ID, new Vector4(pos.x, pos.y, pos.z, radius));
        _cmd.SetGlobalVector(BRUSH_NORMAL_ID, new Vector4(normal.x, normal.y, normal.z, 0));
        _cmd.SetGlobalVector(BRUSH_AXIS_ID, new Vector4(0, 0, 0, 1));
        _cmd.SetGlobalVector(BRUSH_PARAMS_ID, new Vector4(hardness, strength, 0, 0));
        _cmd.SetGlobalColor(BRUSH_COLOR_ID, _settings.DirtValue);
        for (int i = 0; i < _subMeshCount; i++)
        {
            _cmd.DrawRenderer(_renderer, _settings.BrushMaterial, i, 0);
        }
        _cmd.GenerateMips(_mask);
        _cmd.RequestAsyncReadback(_mask, _mask.mipmapCount - 1, TextureFormat.RFloat, OnStartReadback);

        Graphics.ExecuteCommandBuffer(_cmd);
    }

    private void CheckInterval()
    {
        if(_settings.ProgressCheckInterval <= _progressCheckCurrent) return;

        _progressCheckCurrent += Time.deltaTime;
    }

    private void GetPaintProgress()
    {
        if(_settings.ProgressCheckInterval > _progressCheckCurrent) return;

        if (!_isDirty)
        {
            enabled = false;
            return;
        }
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
        float cleaned = 1f - avg / _startAverage;
        _currentClean = Mathf.Clamp01(cleaned / _reachableRatio);
        OnProgressChanged?.Invoke(this);

        if(IsCleanClear) OnCleaned?.Invoke(this);
    }

    private void OnClearEffect(Paintable paintable)
    {
        _isCleared = true;

        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.ClearRenderTarget(false, true, _settings.CleanValue);
        Graphics.ExecuteCommandBuffer(_cmd);

        StartCoroutine(ClearCleanRoutine());
    }

    private IEnumerator ClearCleanRoutine()
    {
        enabled = false;

        float flashTime = 0;
        foreach (Material subMat in _surfaceMaterials)
        {
            subMat.EnableKeyword(USE_FLASH_KEYWORD);
            subMat.SetFloat(FLASH_AMOUNT_ID, 1f);
        }

        while (_settings.ClearFlashTime >= flashTime)
        {
            yield return null;

            flashTime += Time.deltaTime;
            float t = 1f - Mathf.Clamp01(flashTime / _settings.ClearFlashTime);

            foreach (Material subMat in _surfaceMaterials)
            {
                subMat.SetFloat(FLASH_AMOUNT_ID, t);
            }
        }

        foreach (Material subMat in _surfaceMaterials)
        {
            subMat.SetFloat(FLASH_AMOUNT_ID, 0f);
            subMat.DisableKeyword(USE_FLASH_KEYWORD);
        }
    }

#if UNITY_EDITOR
    private void WarnMissingUv2()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        if(mesh.HasVertexAttribute(VertexAttribute.TexCoord1)) return;

        Debug.LogWarning($"[Paintable] {name} : 메쉬에 UV2(라이트맵 UV)가 없습니다. 모델 Import 설정에서 Generate Lightmap UVs 를 켜거나 PaintableSettings 의 Use UV2 를 꺼 주세요.", this);
    }
#endif

    private void CacheComponent()
    {
        _renderer = GetComponent<Renderer>();
        _subMeshCount = GetComponent<MeshFilter>().sharedMesh.subMeshCount;
        _materialInstances = _renderer.materials;

        foreach (Material material in _materialInstances)
        {
            if (!material.HasProperty(DIRT_MASK_ID)) continue;

            _surfaceMaterials.Add(material);
        }
    }

    private void Init()
    {
        _cmd = new CommandBuffer() { name = "Paint" };

        int textureSize = GetTextureSize();
        _mask = new RenderTexture(textureSize, textureSize, 0, RenderTextureFormat.RHalf, RenderTextureReadWrite.Linear)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = true,
            autoGenerateMips = false
        };
        _mask.Create();

        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.ClearRenderTarget(false, true, _settings.CleanValue);
        Graphics.ExecuteCommandBuffer(_cmd);

        SetPropertyUseUv2();
        InitPaint(transform.position, transform.forward, 1000f, 0.99f, 1f);

        foreach (Material subMat in _surfaceMaterials)
        {
            subMat.SetTexture(DIRT_MASK_ID, _mask);

            subMat.SetFloat(NOISE_BLEND_ID, Random.Range(0.01f, 1f));
            subMat.SetVector(DIRT_OFFSET_ID, new Vector4(Random.value, Random.value, 0, 0));
            subMat.SetVector(DIRT_OFFSET2_ID, new Vector4(Random.value, Random.value, 0, 0));
        }

        BindCleanedEvent();

        enabled = false;
    }

    private int GetTextureSize()
    {
        Vector3 worldSize = _renderer.bounds.size;
        float roughSize = 2 * ((worldSize.x * worldSize.y) + (worldSize.y * worldSize.z) + (worldSize.z * worldSize.x));
        float texelCount = Mathf.Sqrt(roughSize) * _settings.TexelsPerMeter;
        int result = Mathf.NextPowerOfTwo((int)texelCount);

        return Mathf.Clamp(result, _settings.MinTextureSize, _settings.MaxTextureSize);
    }

    private void BindCleanedEvent() => OnCleaned += OnClearEffect;

    private void UnbindCleanedEvent() => OnCleaned -= OnClearEffect;
}
