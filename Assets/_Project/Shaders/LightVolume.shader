// 3D 룸 출구 빛. 상자 안을 시선 방향으로 훑어, 출구(로컬 +X) 바닥에서 안쪽·위로 둥글게 옅어지는 빛 덩어리를 그린다.
// 2D(직교)에서는 그리지 않는다(2D 빛은 Game/LightBeam).
Shader "Game/LightVolume"
{
    Properties
    {
        [HDR] _BaseColor ("색 (A = 가장 진할 때)", Color) = (1, 0.8, 0.25, 0.6)
        _Density ("진하기 (1 m당)", Float) = 0.35
        _PulseAmount ("밝기 출렁임", Range(0, 1)) = 0.2
        _PulseSpeed ("출렁임 속도", Float) = 2.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+100" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always // 가림은 아래에서 깊이 텍스처로 처리한다
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Density;
                half _PulseAmount;
                float _PulseSpeed;
            CBUFFER_END

            #define STEPS 16

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS) * (1 - unity_OrthoParams.w);
                return output;
            }

            // p: 상자 로컬 좌표 (-0.5 ~ 0.5). 가로(Z)는 4제곱이라 땅 폭을 거의 채우고 모서리만 둥글다.
            float Light(float3 p)
            {
                float inward = 0.5 - p.x, up = p.y + 0.5, across = 2 * p.z;
                return smoothstep(0, 1, 1 - sqrt(inward * inward + up * up + across * across * across * across));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = input.positionWS - _WorldSpaceCameraPos; // t = 1이 상자 뒷면
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(input.positionCS.xy / _ScaledScreenParams.xy), _ZBufferParams);
                float end = min(1, sceneDepth / input.positionCS.w);

                float3 originOS = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 rayOS = TransformWorldToObject(input.positionWS) - originOS;
                float3 a = (-0.5 - originOS) / rayOS, b = (0.5 - originOS) / rayOS;
                float3 enter = min(a, b);
                float start = max(0, max(enter.x, max(enter.y, enter.z)));
                clip(end - start);

                float stepT = (end - start) / STEPS, sum = 0;
                for (int i = 0; i < STEPS; i++) sum += Light(originOS + rayOS * (start + (i + 0.5) * stepT));

                half pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                return half4(_BaseColor.rgb, _BaseColor.a * (1 - exp(-_Density * pulse * sum * stepT * length(ray))));
            }
            ENDHLSL
        }
    }
}
