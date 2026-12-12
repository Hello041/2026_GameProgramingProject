// 도트 격자 풀스크린 셰이더 (URP Full Screen Pass Renderer Feature, Requirements: Color).
// 셀 기준으로 _WaveCenter에서 _WaveRadius 안쪽은 (_PixelSize, _GridLineAlpha),
// 바깥은 (_OuterPixelSize, _OuterGridLineAlpha)로 그린다. 평상시에는 반지름 0이라 전부 바깥 값이다.
// 연출 값은 DimensionFX가 전역 값(Shader.SetGlobal*)으로 넣는다. 머티리얼 Properties에 두면 전역 값이 무시된다.
Shader "Game/PixelGrid"
{
    Properties
    {
        _GridLineWidth("Grid Line Width (px)", Range(1, 4)) = 2
        [NoScaleOffset] _PaletteTex("Palette (24 x 1, Point)", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "PixelGrid"

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag

            float _GridLineWidth;

            float _PixelSize;
            float _GridLineAlpha;
            float _OuterPixelSize;
            float _OuterGridLineAlpha;
            float _WaveRadius;     // px
            float4 _WaveCenter;    // 화면 UV (0 ~ 1)
            float _PaletteBlend;   // 2D 팔레트 양자화 (DimensionFX가 2D 1, 3D 0)
            TEXTURE2D(_PaletteTex);
            float4 _PaletteTex_TexelSize;

            // 가장 가까운 팔레트 색. 사람 눈에 가깝게 감마 공간(제곱근 근사)에서 거리를 잰다.
            half3 NearestPaletteColor(half3 c)
            {
                half3 g = sqrt(max(c, 0));
                half3 best = c;
                half bestDist = 1e5;
                int count = (int)_PaletteTex_TexelSize.z;
                for (int i = 0; i < count; i++)
                {
                    half3 p = LOAD_TEXTURE2D(_PaletteTex, int2(i, 0)).rgb;
                    half3 d = sqrt(p) - g;
                    half dist = dot(d, d);
                    if (dist < bestDist) { bestDist = dist; best = p; }
                }
                return best;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 res = _ScreenParams.xy;
                float2 px = input.texcoord * res;
                float innerSize = max(_PixelSize, 1.0);
                float outerSize = max(_OuterPixelSize, 1.0);

                // 파동 경계가 큰 셀을 자르지 않게, 두 크기 중 큰 셀 중심으로 안팎을 판정한다.
                float judgeSize = max(innerSize, outerSize);
                float2 judgeCenter = (floor(px / judgeSize) + 0.5) * judgeSize;
                bool inside = distance(judgeCenter, _WaveCenter.xy * res) < _WaveRadius;

                float size = inside ? innerSize : outerSize;
                float lineAlpha = inside ? _GridLineAlpha : _OuterGridLineAlpha;

                float2 cell = floor(px / size);
                float2 sampleUV = (cell + 0.5) * size / res;
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, sampleUV);

                float2 local = px - cell * size;
                float onLine = (local.x < _GridLineWidth || local.y < _GridLineWidth) ? 1.0 : 0.0;
                if (_PaletteBlend > 0) color.rgb = lerp(color.rgb, NearestPaletteColor(color.rgb), _PaletteBlend);
                color.rgb *= 1.0 - onLine * lineAlpha;
                return color;
            }
            ENDHLSL
        }
    }
}
