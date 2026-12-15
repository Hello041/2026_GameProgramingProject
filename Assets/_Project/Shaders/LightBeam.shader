// 2D 룸 출구 빛 (3D 빛은 Game/LightVolume). 화면 끝 출구에서 안쪽·위로 옅어진다. 3D(원근)에서는 그리지 않는다.
Shader "Game/LightBeam"
{
    Properties
    {
        [HDR] _BaseColor ("색 (A = 진하기)", Color) = (1, 0.88, 0.4, 0.85)
        _PulseAmount ("밝기 출렁임", Range(0, 1)) = 0.2
        _PulseSpeed ("출렁임 속도", Float) = 2.5
        _Boost2D ("2D 점 빽빽함 배율", Float) = 0.9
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
                half _Boost2D;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz) * unity_OrthoParams.w;
                output.uv = input.uv;
                return output;
            }

            // 2D 화면은 PixelGrid가 24색 팔레트로 바꿔서 반투명 빛은 배경색이 되어 사라진다.
            // 그래서 도트 크기에 맞춘 불투명한 점의 빽빽함으로 옅어짐을 나타낸다 (4x4 Bayer).
            float _OuterPixelSize; // DimensionFX 전역 값
            static const half Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            half4 Frag(Varyings input) : SV_Target
            {
                half side = 1 - abs(input.uv.x * 2 - 1);
                half pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                half amount = _BaseColor.a * _Boost2D * smoothstep(0, 1, side) * (1 - input.uv.y) * pulse;
                uint2 cell = (uint2)(input.positionCS.xy / max(_OuterPixelSize, 1)) % 4;
                clip(amount - (Bayer[cell.y * 4 + cell.x] + 0.5) / 16);
                return half4(_BaseColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
