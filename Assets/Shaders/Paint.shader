Shader "Paint/Brush"
{
    Properties
    {
        [Toggle(_PAINT_UV2)] _UseUV2 ("Use UV2 (Lightmap UV)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Brush"
            Cull Off        // 펼친 메쉬는 앞뒷면 의미 없음
            ZWrite Off
            ZTest Always    // 깊이 비교 없이 전부 그림
            // RGB: 일반 알파 블렌드 / A: 덮인 정도 누적
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _PAINT_UV2
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // C#에서 cmd.SetGlobalXXX로 넣는 값 → CBUFFER 밖에 선언
            float4 _BrushPos;      // xyz = 월드 위치, w = 반경(m)
            float4 _BrushNormal;   // xyz = 맞은 면 노말, w = 뒷면 거르기 (0/1)
            float4 _BrushParams;   // x = hardness, y = strength
            float4 _BrushColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv0        : TEXCOORD0;
                float2 uv1        : TEXCOORD1;   // 라이트맵 UV (uv2)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
            #if defined(_PAINT_UV2)
                float2 uv = v.uv1;
            #else
                float2 uv = v.uv0;
            #endif
                // ① UV(0~1)를 클립 공간(-1~1)으로 → 메쉬가 텍스처 위에 펼쳐져 그려짐
                float2 p = uv * 2.0 - 1.0;
            #if UNITY_UV_STARTS_AT_TOP
                p.y = -p.y;                      // DX/Vulkan/Metal 상하 반전 보정
            #endif
                o.positionCS = float4(p, 0.5, 1.0);

                // ② 화면 위치와 별개로, 이 정점의 "실제 월드 위치"를 픽셀 단계로 전달
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float radius   = _BrushPos.w;
                float hardness = min(_BrushParams.x, 0.999); // 1이면 smoothstep이 0으로 나눔
                float strength = _BrushParams.y;

                // ③ 이 텍셀이 브러시 중심에서 얼마나 떨어져 있나 (월드 거리)
                float dist   = distance(i.positionWS, _BrushPos.xyz);
                float amount = 1.0 - smoothstep(radius * hardness, radius, dist);

                // ④ 반대쪽을 보는 면(얇은 벽 뒷면)은 칠하지 않음
                float facing = saturate(dot(normalize(i.normalWS), _BrushNormal.xyz) * 4.0);
                amount *= lerp(1.0, facing, _BrushNormal.w);

                return half4(_BrushColor.rgb, amount * strength);
            }
            ENDHLSL
        }
    }
}