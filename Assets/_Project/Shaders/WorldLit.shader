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
        // 켜면 UV 대신 월드 좌표(1 m = 타일 1장)로 찍고, 오브젝트 맨 윗줄 1 m만 _TopEdgeMap을 쓴다(_BaseMap은 안쪽 채움).
        [Toggle(_WORLD_TILE)] _WorldTile("World Tile (Top Edge + Fill)", Float) = 0
        [NoScaleOffset] _TopEdgeMap("Top Edge Tile", 2D) = "white" {}
        // TODO(13주차): 가림 오브젝트 디더 투명화
        _DitherFade("Dither Fade", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _DitherFade;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_TopEdgeMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _WORLD_TILE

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
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(_WORLD_TILE)
                // shortcut: 회전 없는 상자만 가정(윗면 = 오브젝트 원점 + 높이 절반), 회전 오브젝트가 생기면 바꾼다.
                float topY = TransformObjectToWorld(float3(0, 0.5, 0)).y;
                float3 n = abs(input.normalWS);
                float3 p = input.positionWS;
                bool topFace = n.y > 0.5;
                float2 tileUV = topFace ? p.xz : float2(n.x > 0.5 ? p.z : p.x, p.y - topY);
                half3 tex = (!topFace && p.y > topY - 1)
                    ? SAMPLE_TEXTURE2D(_TopEdgeMap, sampler_BaseMap, tileUV).rgb
                    : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, tileUV).rgb;
                half3 albedo = tex * _BaseColor.rgb;
                #else
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                #endif
                // 발밑 그림자(DBuffer 데칼)는 3D에서만 켜지므로 조명과 무관하게 바탕색에 바로 입힌다.
                #if defined(_DBUFFER)
                ApplyDecalToBaseColor(input.positionCS, albedo);
                #endif

                float3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(input.positionCS));
                half3 diffuse = mainLight.color * saturate(dot(normalWS, mainLight.direction))
                    * mainLight.shadowAttenuation * ao.directAmbientOcclusion;
                half3 ambient = SampleSH(normalWS) * ao.indirectAmbientOcclusion;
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // URP가 그림자 패스마다 넣어 주는 값
            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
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
                return positionCS;
            }

            half4 Frag() : SV_Target { return 0; }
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

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half Frag() : SV_Target { return 0; }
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
