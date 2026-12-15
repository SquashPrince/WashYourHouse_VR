using UnityEngine;

// 칠하기 셰이더(브러시 · 표면)의 프로퍼티 ID 와 Keyword 이름을 한곳에 모은다.
// 셰이더에서 이름을 바꾸면 여기만 고친다. 사용하는 쪽은 using static PaintShaderProperty; 로 이름만 쓴다
public static class PaintShaderProperty
{
    // 브러시 (Paint.shader 전역 값)
    public static readonly int BRUSH_POS_ID = Shader.PropertyToID("_BrushPos");
    public static readonly int BRUSH_NORMAL_ID = Shader.PropertyToID("_BrushNormal");
    public static readonly int BRUSH_PARAMS_ID = Shader.PropertyToID("_BrushParams");
    public static readonly int BRUSH_COLOR_ID = Shader.PropertyToID("_BrushColor");
    public static readonly int BRUSH_AXIS_ID = Shader.PropertyToID("_BrushAxis");

    // 표면 (Paint Surface Shader Graph)
    public static readonly int DIRT_MASK_ID = Shader.PropertyToID("_DirtMask");
    public static readonly int NOISE_BLEND_ID = Shader.PropertyToID("_NoiseBlend");
    public static readonly int DIRT_NOISE_ID = Shader.PropertyToID("_DirtNoise");
    public static readonly int DIRT_COLOR_ID = Shader.PropertyToID("_DirtColor");
    public static readonly int DIRT_OFFSET_ID = Shader.PropertyToID("_DirtOffset");
    public static readonly int DIRT_NOISE2_ID = Shader.PropertyToID("_DirtNoise2");
    public static readonly int DIRT_COLOR2_ID = Shader.PropertyToID("_DirtColor2");
    public static readonly int DIRT_OFFSET2_ID = Shader.PropertyToID("_DirtOffset2");
    public static readonly int FLASH_AMOUNT_ID = Shader.PropertyToID("_FlashAmount");

    // 오염 발광. 세기는 머티리얼마다(Per Material), 색은 전역(Global)
    public static readonly int DIRT_GLOW_INTENSITY_ID = Shader.PropertyToID("_DirtGlowIntensity");
    public static readonly int DIRT_GLOW_COLOR_ID = Shader.PropertyToID("_DirtGlowColor");

    public const string USE_UV2_KEYWORD = "_USEUV2";
    public const string USE_FLASH_KEYWORD = "_USEFLASH";
}
