// 룸 출구 빛기둥. 세로 사각형 하나에 좌우·위로 옅어지는 빛을 그린다. 배경 안개가 밝아 가산 대신 알파 혼합을 쓴다.
Shader "Game/LightBeam"
{
    Properties
    {
        [HDR] _BaseColor ("색 (A = 진하기)", Color) = (1, 0.88, 0.4, 0.85)
        _PulseAmount ("밝기 출렁임", Range(0, 1)) = 0.2
        _PulseSpeed ("출렁임 속도", Float) = 2.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _PulseAmount;
                float _PulseSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half side = 1 - abs(input.uv.x * 2 - 1);
                half up = 1 - input.uv.y;
                half pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                return half4(_BaseColor.rgb, _BaseColor.a * smoothstep(0, 0.8, side) * up * pulse);
            }
            ENDHLSL
        }
    }
}
