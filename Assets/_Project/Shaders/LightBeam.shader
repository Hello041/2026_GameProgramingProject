// 룸 출구 빛. 세로 사각형에 좌우·위로 옅어지는 빛을 그린다. 배경 안개가 밝아 가산 대신 알파 혼합을 쓴다.
// 면이 X를 향하면 3D에서 보이는 커튼(2D에서는 옆면이라 안 보임), Z를 향하면 2D(직교)에서만 보이는 화면 가장자리 빛.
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half visible : TEXCOORD1; half round : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                bool facesZ = abs(TransformObjectToWorldNormal(input.normalOS).z) > 0.5;
                output.visible = facesZ ? unity_OrthoParams.w : 1;
                output.round = facesZ ? 0 : 1;
                return output;
            }

            // 2D 화면은 PixelGrid가 24색 팔레트로 바꿔서 반투명 빛은 배경색이 되어 사라진다.
            // 그래서 2D 빛은 도트 크기에 맞춘 불투명한 점의 빽빽함으로 옅어짐을 나타낸다 (4x4 Bayer).
            float _OuterPixelSize; // DimensionFX 전역 값
            static const half Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            half4 Frag(Varyings input) : SV_Target
            {
                half side = 1 - abs(input.uv.x * 2 - 1);
                half up = 1 - input.uv.y;
                half pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                // 3D: 아랫변 가운데에서 둥글게 옅어진다. 가로는 4제곱이라 땅 폭을 거의 채우고 모서리만 둥글다.
                half across = 1 - side;
                half dome = smoothstep(0, 0.9, 1 - sqrt(across * across * across * across + input.uv.y * input.uv.y));
                half shape = input.round > 0.5 ? dome : smoothstep(0, 1, side) * up;
                half alpha = _BaseColor.a * shape * pulse * input.visible;
                if (unity_OrthoParams.w > 0.5)
                {
                    uint2 cell = (uint2)(input.positionCS.xy / max(_OuterPixelSize, 1)) % 4;
                    alpha = alpha * _Boost2D > (Bayer[cell.y * 4 + cell.x] + 0.5) / 16;
                }
                return half4(_BaseColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
