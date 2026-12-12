// 유령 발판 외곽선: 스케일한 기본 Cube에 씌우면 상자 모서리만 그린다(굵기는 m 단위라 스케일과 무관).
Shader "Game/GhostOutline"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _EdgeWidth ("Edge Width (m)", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Pass
        {
            Name "Unlit"
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _EdgeWidth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                float3 d = (0.5 - abs(input.positionOS)) * scale; // 각 축 면까지 거리 (m). 표면 위라 하나는 0
                float secondSmallest = d.x + d.y + d.z - min(d.x, min(d.y, d.z)) - max(d.x, max(d.y, d.z));
                clip(_EdgeWidth - secondSmallest);
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
