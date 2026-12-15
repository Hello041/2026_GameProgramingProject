// 공통 월드 셰이더. 모든 월드 머티리얼이 쓴다.
// 전역 값 _LightingBlend(DimensionShadows가 넣음): 0 = 텍스처 × 색 그대로(2D 평면), 1 = 메인 라이트 음영·그림자·SSAO(3D).
// _LightingBlend를 Properties에 두면 전역 값이 무시되므로 넣지 않는다.
// _BaseMap·_BaseColor는 URP Lit과 같은 이름이라 셰이더만 바꿔도 머티리얼 색이 유지된다.
Shader "Game/WorldLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map (Palette)", 2D) = "white" {}
        [MainColor] _BaseColor("Color (Multiply)", Color) = (1, 1, 1, 1)
        // 켜면 UV 대신 월드 좌표로 찍고, 오브젝트 맨 윗줄 _TopEdgeHeight만 _TopEdgeMap을 쓴다(_BaseMap은 안쪽 채움).
        // 이때 Tiling·Offset은 텍스처에서 잘라 쓸 영역(UV 크기·시작), 영역은 _PixelsPerMeter 기준으로 반복된다.
        [Toggle(_WORLD_TILE)] _WorldTile("World Tile (Top Edge + Fill)", Float) = 0
        _TopEdgeMap("Top Edge Tile", 2D) = "white" {}
        _PixelsPerMeter("World Tile Pixels Per Meter", Float) = 16
        _TopEdgeHeight("World Tile Top Edge Height (m)", Float) = 1
        // 켜면 윗면도 _TopEdgeMap으로 칠한다(지형 덩어리의 잔디 윗면). 끄면 윗면은 _BaseMap(픽셀 타일셋 시험용).
        [ToggleUI] _TopEdgeOnTop("World Tile Top Face Uses Top Edge", Float) = 0
        // 판 그림(플레이어 스프라이트 등)의 투명한 부분을 모든 패스(그림자·깊이 포함)에서 잘라낸다.
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        // 보이는 픽셀에 쓰는 스텐실 값. 플레이어 = 1이면 실루엣(SilhouetteCutout)이 자기 몸에 가린 곳엔 안 그려진다.
        [IntRange] _StencilRef("Stencil Ref", Range(0, 255)) = 0
        // 켜면 옆면(수평 법선)을 월드 Y가 _SideShadeTop보다 아래로 갈수록 _SideShadeRange에 걸쳐 _SideShadeStrength까지 어둡게 한다.
        [Toggle(_SIDE_SHADE)] _SideShade("Side Shade By World Y", Float) = 0
        // 켜면 그림자·SSAO를 받지 않는다(장식 숲처럼 화면을 많이 덮는 배경: 3D 픽셀 비용 절약).
        [Toggle(_BACKDROP)] _Backdrop("Backdrop (No Shadow / AO)", Float) = 0
        _SideShadeTop("Side Shade Start Y (world)", Float) = 0
        _SideShadeRange("Side Shade Range (m)", Float) = 3
        _SideShadeStrength("Side Shade Strength", Range(0, 1)) = 0.5
        // 가림 투명화 (OcclusionFader가 렌더러별로 넣음)
        _DitherFade("Dither Fade", Range(0, 1)) = 0
        // 풀·꽃 흔들림 (m, 오브젝트 높이 1 m에서). 0이면 안 흔들림. 정적 배칭 오브젝트에는 쓰지 않는다(오브젝트 공간이 사라짐).
        _WindStrength("Wind Strength", Float) = 0
        _WindSpeed("Wind Speed", Float) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseMap_TexelSize;
            float4 _TopEdgeMap_ST;
            float4 _TopEdgeMap_TexelSize;
            float _PixelsPerMeter;
            float _TopEdgeHeight;
            half _TopEdgeOnTop;
            half _Cutoff;
            half4 _BaseColor;
            half _DitherFade;
            float _SideShadeTop;
            float _SideShadeRange;
            half _SideShadeStrength;
            float _WindStrength;
            float _WindSpeed;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_TopEdgeMap);

        void ClipAlpha(float2 uv)
        {
            #if defined(_ALPHATEST_ON)
            clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff);
            #endif
        }

        // 바람: 위로 갈수록 많이(높이 제곱) X·Z로 흔든다. 위상은 오브젝트 위치로 달라 한 포기씩 따로 흔들린다.
        // 모든 패스가 같은 위치를 써야 깊이·그림자가 어긋나지 않는다.
        float3 WindWS(float3 positionOS)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            float3 origin = TransformObjectToWorld(float3(0, 0, 0));
            float phase = _Time.y * _WindSpeed + origin.x * 0.7 + origin.z * 0.4;
            // 실제(월드) 높이로 잰다. 모델 높이로 재면 줄여 놓은 풀이 제 키보다 크게 흔들린다.
            float height = positionWS.y - origin.y;
            float bend = _WindStrength * height * height;
            positionWS.x += sin(phase) * bend;
            positionWS.z += sin(phase * 0.8 + 1.3) * bend * 0.5;
            return positionWS;
        }

        // 가림 투명화(OcclusionFader가 렌더러별로 넣음): 4x4 베이어 디더로 _DitherFade 비율만큼 픽셀을 버린다.
        void ClipDither(float4 positionCS)
        {
            static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            uint2 p = (uint2)positionCS.xy % 4;
            clip((bayer[p.y * 4 + p.x] + 0.5) / 16 - _DitherFade);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref [_StencilRef] Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _WORLD_TILE
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SIDE_SHADE
            #pragma shader_feature_local_fragment _BACKDROP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"

            float _LightingBlend;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = WindWS(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // rect.xy = 영역의 UV 크기, rect.zw = 시작 UV. 영역 픽셀 크기 / _PixelsPerMeter 미터마다 반복.
            float2 TileRect(float2 worldUV, float4 rect, float4 texel)
            {
                float2 sizeMeters = rect.xy * texel.zw / _PixelsPerMeter;
                return rect.zw + frac(worldUV / sizeMeters) * rect.xy;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipDither(input.positionCS);
                ClipAlpha(input.uv);
                #if defined(_WORLD_TILE)
                // shortcut: 회전 없는 상자만 가정(윗면 = 오브젝트 원점 + 높이 절반), 회전 오브젝트가 생기면 바꾼다.
                float topY = TransformObjectToWorld(float3(0, 0.5, 0)).y;
                float3 n = abs(input.normalWS);
                float3 p = input.positionWS;
                bool topFace = n.y > 0.5;
                float2 tileUV = topFace ? p.xz : float2(n.x > 0.5 ? p.z : p.x, p.y - topY);
                // 잘라 쓴 영역 경계에서 frac이 끊겨 밉맵이 튀지 않게 LOD 0으로 읽는다.
                bool topEdge = topFace ? _TopEdgeOnTop > 0.5 : p.y > topY - _TopEdgeHeight;
                half3 tex = topEdge
                    ? SAMPLE_TEXTURE2D_LOD(_TopEdgeMap, sampler_BaseMap, TileRect(tileUV, _TopEdgeMap_ST, _TopEdgeMap_TexelSize), 0).rgb
                    : SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, TileRect(tileUV, _BaseMap_ST, _BaseMap_TexelSize), 0).rgb;
                half3 albedo = tex * _BaseColor.rgb;
                #else
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                #endif
                #if defined(_SIDE_SHADE)
                // 2D·3D 모두 같은 바탕색에 입힌다. 윗면(법선 Y 1)은 0, 옆면(법선 Y 0)은 1.
                half side = 1 - abs(normalize(input.normalWS).y);
                half below = saturate((_SideShadeTop - input.positionWS.y) / max(_SideShadeRange, 0.001));
                albedo *= 1 - _SideShadeStrength * below * side;
                #endif
                // 발밑 그림자(DBuffer 데칼)는 3D에서만 켜지므로 조명과 무관하게 바탕색에 바로 입힌다.
                #if defined(_DBUFFER)
                ApplyDecalToBaseColor(input.positionCS, albedo);
                #endif

                float3 normalWS = normalize(input.normalWS);
                #if defined(_BACKDROP)
                Light mainLight = GetMainLight();
                half3 diffuse = mainLight.color * saturate(dot(normalWS, mainLight.direction));
                half3 ambient = SampleSH(normalWS);
                #else
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half3 diffuse = mainLight.color * saturate(dot(normalWS, mainLight.direction))
                    * mainLight.shadowAttenuation * ao.directAmbientOcclusion;
                half3 ambient = SampleSH(normalWS) * ao.indirectAmbientOcclusion;
                #endif
                half3 lit = albedo * (ambient + diffuse);

                half3 color = lerp(albedo, lit, _LightingBlend);
                return half4(MixFog(color, input.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // URP가 그림자 패스마다 넣어 주는 값
            float3 _LightDirection;
            float3 _LightPosition;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                float3 positionWS = WindWS(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirection = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                Varyings output;
                output.positionCS = positionCS;
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipAlpha(input.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local_fragment _ALPHATEST_ON

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformWorldToHClip(WindWS(positionOS.xyz));
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                return output;
            }

            half Frag(Varyings input) : SV_Target
            {
                ClipDither(input.positionCS);
                ClipAlpha(input.uv);
                return 0;
            }
            ENDHLSL
        }

        // SSAO와 DBuffer 데칼이 쓰는 깊이·노멀 프리패스
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local_fragment _ALPHATEST_ON

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformWorldToHClip(WindWS(positionOS.xyz));
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                ClipDither(input.positionCS);
                ClipAlpha(input.uv);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
