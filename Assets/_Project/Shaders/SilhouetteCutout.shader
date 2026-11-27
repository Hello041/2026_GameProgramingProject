// 가려진 플레이어 실루엣. Render Objects의 Override Mode = Material(M_Silhouette)로 쓴다.
// Shader 모드는 원래 머티리얼(Sprite-Unlit-Default)에 _Cutoff·_SilhouetteColor가 없어 아무것도 그려지지 않았다.
// SpriteRenderer는 _MainTex·flipX를 렌더러 값으로 넘기므로 Material 모드에서도 스프라이트 모양으로 잘린다.
Shader "Game/SilhouetteCutout"
{
    Properties
    {
        _MainTex("Sprite Texture", 2D) = "white" {}
        _BaseMap("Base Map", 2D) = "white" {}
        [Toggle] _AlphaClip("Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        _SilhouetteColor("Silhouette Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Silhouette"
            ZWrite Off
            Cull Off // flipX는 정점을 뒤집어 면 방향이 바뀐다
            // 플레이어가 보이는 픽셀(스텐실 1)은 건너뛴다: 겹친 판끼리 가려 실루엣이 생기지 않게.
            Stencil { Ref 1 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _AlphaClip;
                half _Cutoff;
                half4 _SilhouetteColor;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 baseUV : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                // SpriteRenderer는 flipX/Y를 unity_SpriteProps.xy(±1)로 넘긴다. 일반 메시는 0이 올 수 있어 그때는 뒤집지 않는다.
                float2 flip = unity_SpriteProps.xy;
                positionOS.xy *= float2(flip.x != 0 ? flip.x : 1, flip.y != 0 ? flip.y : 1);
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.uv = uv;
                output.baseUV = TRANSFORM_TEX(uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                if (_AlphaClip > 0.5) alpha *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.baseUV).a;
                clip(alpha - _Cutoff);
                return _SilhouetteColor;
            }
            ENDHLSL
        }
    }
}
