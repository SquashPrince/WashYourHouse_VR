Shader "Paint/Brush"
{
    Properties
    {
        [Toggle(_USEUV2)] _UseUV2 ("Use UV2 (Lightmap UV)", Float) = 0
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
            // multi_compile 은 머티리얼 에셋에서 켜지 않은 버전도 빌드에 항상 넣는다.
            // UV2 버전은 실행 중 머티리얼 사본에서만 켜므로, shader_feature 를 쓰면 빌드에서 빠질 수 있다.
            #pragma multi_compile_local _ _USEUV2
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // C#에서 cmd.SetGlobalXXX로 넣는 값 → CBUFFER 밖에 선언
            float4 _BrushPos;      // xyz = 월드 위치, w = 반경(m)
            float4 _BrushNormal;   // xyz = 맞은 면 노말, w = 뒷면 거르기 (0/1)
            float4 _BrushParams;   // x = hardness, y = strength
            float4 _BrushColor;
            float4 _BrushAxis;     // xyz = 맞은 면 위의 좌우 방향(길이 1), w = 가로 비율 (1 = 원형)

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
            #if defined(_USEUV2)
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
                //    offset 은 중심 → 텍셀로 향하는 화살표(float3 = x,y,z 세 숫자)다.
                float3 offset = i.positionWS - _BrushPos.xyz;

                // ③-1 좌우로 긴 영역(타원) 만들기
                //    dot(offset, axis) 는 화살표 중 "좌우 방향" 성분의 길이다.
                //    그 성분만 가로 비율로 나누면, 좌우로는 비율만큼 멀리 떨어져도 가깝다고 판정되어
                //    영역이 좌우로 늘어난다. 예) 비율 3 → 좌우 3m 떨어진 점을 1m 로 취급
                //    좌우 방향이 (0,0,0) 이면 along 이 0 이 되어 지금까지와 같은 원형이 된다.
                float  aspect = max(_BrushAxis.w, 0.001);   // 0 으로 나누기 방지
                float  along  = dot(offset, _BrushAxis.xyz);
                float3 rest   = offset - _BrushAxis.xyz * along;  // 좌우 성분을 뺀 나머지(앞뒤 · 위아래)
                float  scaled = along / aspect;
                float  dist   = sqrt(scaled * scaled + dot(rest, rest));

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