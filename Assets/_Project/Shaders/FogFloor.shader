// 절벽 아래에 평평하게 까는 구름 바다. 판 뒤(아래)에 있는 것과의 깊이 차로 진하기를 정해
// 절벽이 판을 뚫는 곳은 부드럽게 녹고, 아래가 빈 곳은 _Color 알파까지 덮는다.
// 월드 XZ 노이즈로 밝은 뭉게구름과 어두운 골을 만들고 천천히 흘린다. 골도 _Hollow만큼 덮어 바닥은 안 보인다.
Shader "Game/FogFloor"
{
    Properties
    {
        _Color("Cloud Color (Alpha = Max Opacity)", Color) = (0.7, 0.8, 0.88, 0.9)
        _ShadeColor("Hollow Color", Color) = (0.45, 0.56, 0.64, 1)
        _FadeDistance("Fade Distance (m)", Float) = 6
        _CloudSize("Cloud Size (m)", Float) = 12
        _Hollow("Hollow Opacity (0 ~ 1)", Range(0, 1)) = 0.7
        _Wind("Wind (XZ m/s)", Vector) = (0.6, 0, 0.25, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadeColor;
                float _FadeDistance;
                float _CloudSize;
                half _Hollow;
                float4 _Wind;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float2 worldXZ : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.worldXZ = positionWS.xz;
                return output;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            // 3옥타브: 큰 덩어리 + 가장자리 뭉게
            float Clouds(float2 p)
            {
                return ValueNoise(p) * 0.55 + ValueNoise(p * 2.1 + 5.3) * 0.3 + ValueNoise(p * 4.3 + 9.1) * 0.15;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float fogDepth = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                half soft = saturate((sceneDepth - fogDepth) / _FadeDistance);

                float2 p = (input.worldXZ - _Wind.xz * _Time.y) / _CloudSize;
                float n = Clouds(p);
                half puff = smoothstep(0.3, 0.7, n);
                // 빛 쪽(화면 위·왼쪽)으로 조금 옮긴 값과의 차로 볼록한 덩어리처럼 밝은 면·그늘을 낸다.
                half relief = saturate(0.5 + (n - Clouds(p + float2(-0.12, 0.12))) * 4);
                half3 color = lerp(_ShadeColor.rgb, _Color.rgb, puff * 0.6 + relief * 0.4);
                half alpha = _Color.a * soft * lerp(_Hollow, 1, puff);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
