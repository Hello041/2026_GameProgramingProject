// 가려진 플레이어 실루엣. Render Objects의 Override Mode = Shader로 쓰면 원래 머티리얼·렌더러 값을 그대로 받는다.
// SpriteRenderer: 스프라이트(_MainTex) 알파로 자르고 flipX를 따른다. WorldLit 판: _AlphaClip이 켜져 있으면 _BaseMap 알파로 자른다.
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
