// 표면의 잉크 마스크(_InkMask)에 잉크를 캡슐 모양으로 찍는 브러시 셰이더.
// 화면에 그리는 셰이더가 아니다. InkSurface.cs가 이 셰이더로 마스크 텍스처에 그린다.
//
// 흐름: 메시를 UV 모양으로 펼친다 -> 텍셀마다 브러시 선분과의 거리를 잰다
//       -> 노이즈로 가장자리를 잘라 낸다 -> 잉크 색과 덮인 정도를 마스크에 쌓는다
Shader "Ink/Brush"
{
    Properties
    {
        [NoScaleOffset] _InkNoise ("Ink Noise (Wave)", 2D) = "gray" {}
        [NoScaleOffset] _InkNoise2 ("Ink Noise 2 (Blob)", 2D) = "gray" {}
        _NoiseBlend ("Noise Blend", Range(0, 1)) = 0.3
        // 1m 안에서 노이즈가 반복되는 횟수. 낮추면 가장자리 굴곡이 큼직해진다.
        _NoisePerMeter ("Noise Per Meter", Float) = 1
        _NoisePerMeter2 ("Noise Per Meter 2", Float) = 1.7
        // 잘린 경계의 흐린 폭. 낮추면 두 팀 색의 경계가 또렷해지고, 너무 낮추면 계단처럼 보인다.
        _EdgeSoftness ("Edge Softness", Range(0.005, 0.2)) = 0.03
        // 켜면 라이트맵 UV(UV2)로 칠한다. UV가 겹치는 모델에 쓴다. InkSurface.cs가 표면 머티리얼도 같게 맞춘다.
        [Toggle(_USEUV2)] _UseUV2 ("Use UV2", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "InkBrush"

            // 펼친 메시를 텍스처에 그리므로 앞뒤 구분과 깊이 비교가 필요 없다.
            Cull Off
            ZWrite Off
            ZTest Always

            // 삼각형에 조금이라도 걸친 픽셀까지 칠한다. 평소에는 픽셀 가운데가 걸쳐야만 칠해서,
            // UV 조각의 가장자리가 비고 모서리에 바닥색이 가는 선으로 비친다.
            // 지원하지 않는 그래픽 카드에서는 무시된다.
            Conservative True

            // Blend는 새 값과 이미 있던 값을 섞는 방법이다. 쉼표 앞은 RGB, 뒤는 A에 적용한다.
            // RGB: 새 색 x 덮인 정도 + 이전 색 x (1 - 덮인 정도)
            // A  : 덮인 정도를 쌓는다. 1을 넘지 않는다.
            // 이렇게 쌓인 RGB에는 덮인 정도가 곱해져 있어서, 표면 셰이더 그래프가 RGB를 A로 나눠 쓴다.
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _USEUV2

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_InkNoise);
            SAMPLER(sampler_InkNoise);
            TEXTURE2D(_InkNoise2);
            SAMPLER(sampler_InkNoise2);

            // 머티리얼에서 조절하는 값
            CBUFFER_START(UnityPerMaterial)
                float _NoiseBlend;
                float _NoisePerMeter;
                float _NoisePerMeter2;
                float _EdgeSoftness;
                float _UseUV2;
            CBUFFER_END

            // InkSurface.cs가 칠할 때마다 넣는 값
            float4 _BrushStart;     // xyz: 선분이 시작하는 월드 위치, w: 반지름(m)
            float4 _BrushEnd;       // xyz: 선분이 끝나는 월드 위치. 총알은 시작과 같다.
            float4 _BrushNormal;    // xyz: 맞은 면이 바라보는 방향(길이 1)
            float4 _BrushColor;     // rgb: 잉크 색
            float _BrushHardness;   // 0~1. 낮을수록 노이즈가 깎는 폭이 넓어져 굴곡이 깊어진다.

            // 정점 하나가 가진 입력
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv0        : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
            };

            // 정점 단계에서 픽셀 단계로 넘기는 값
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

            #if defined(_USEUV2)
                float2 uv = input.uv1;
            #else
                float2 uv = input.uv0;
            #endif

                // 정점을 원래 위치 대신 UV 위치에 그린다. 메시가 텍스처 위에 펼쳐진다.
                // UV는 0~1이고 그리기 좌표는 -1~1이라 범위를 바꾼다.
                float2 position = uv * 2.0 - 1.0;

            #if UNITY_UV_STARTS_AT_TOP
                // 텍스처의 위아래가 반대인 그래픽 API(DirectX 등)에 맞춘다.
                position.y = -position.y;
            #endif

                output.positionCS = float4(position, 0.5, 1.0);

                // 거리를 재려면 펼치기 전의 실제 월드 위치와 방향이 필요하다.
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);

                return output;
            }

            // 맞은 면 위의 위치로 노이즈를 읽는다. 결과는 0~1이다.
            // UV 대신 월드 위치를 쓰므로 물체 크기나 UV 이음새와 상관없이 굴곡 크기가 일정하다.
            // 난수를 쓰지 않아 같은 곳에 칠하면 모든 플레이어 화면에서 같은 모양이 나온다.
            float SampleInkNoise(float3 positionWS)
            {
                // cross는 두 방향에 모두 직각인 방향을 구한다. 맞은 면 위의 가로, 세로 방향을 만든다.
                float3 up = abs(_BrushNormal.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
                float3 tangent = normalize(cross(up, _BrushNormal.xyz));
                float3 bitangent = cross(_BrushNormal.xyz, tangent);

                // dot은 위치가 그 방향으로 몇 m 떨어져 있는지 구한다.
                float2 planePosition = float2(dot(positionWS, tangent), dot(positionWS, bitangent));

                float noise = SAMPLE_TEXTURE2D_LOD(_InkNoise, sampler_InkNoise, planePosition * _NoisePerMeter, 0).r;
                float noise2 = SAMPLE_TEXTURE2D_LOD(_InkNoise2, sampler_InkNoise2, planePosition * _NoisePerMeter2, 0).r;

                return lerp(noise, noise2, _NoiseBlend);
            }

            // 점에서 선분까지의 가장 가까운 거리를 구한다. 시작과 끝이 같으면 점까지의 거리가 되어 원이 된다.
            float DistanceToSegment(float3 position, float3 start, float3 end)
            {
                float3 segment = end - start;
                // 선분에서 가장 가까운 곳이 어디쯤인지 0(시작)~1(끝)로 구한다. max는 0으로 나누는 것을 막는다.
                float ratio = saturate(dot(position - start, segment) / max(dot(segment, segment), 1e-6));

                return distance(position, start + segment * ratio);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = _BrushStart.w;
                float hardness = min(_BrushHardness, 0.99);

                // 1. 선분 위는 1, 반지름 밖은 0인 부드러운 캡슐을 만든다.
                //    smoothstep(a, b, x)는 x가 a 이하면 0, b 이상이면 1, 그 사이면 부드럽게 이어진 값이다.
                float distanceToBrush = DistanceToSegment(input.positionWS, _BrushStart.xyz, _BrushEnd.xyz);
                float amount = 1.0 - smoothstep(radius * hardness, radius, distanceToBrush);

                // 2. 맞은 면과 반대쪽을 보는 면은 칠하지 않는다. 얇은 벽의 뒷면에 잉크가 묻는 것을 막는다.
                amount *= saturate(dot(normalize(input.normalWS), _BrushNormal.xyz) * 4.0);

                // 3. 부드러운 가장자리를 노이즈로 잘라 울퉁불퉁하고 또렷한 경계로 바꾼다.
                //    amount가 1이면 항상 칠하고, 0이면 항상 칠하지 않는다.
                //    그 사이에서는 노이즈가 threshold보다 밝은 곳만 칠한다.
                float threshold = (1.0 - amount) * (1.0 + 2.0 * _EdgeSoftness) - _EdgeSoftness;
                float noise = SampleInkNoise(input.positionWS);
                float coverage = smoothstep(threshold - _EdgeSoftness, threshold + _EdgeSoftness, noise);

                // 4. 색과 덮인 정도를 내보낸다. 위의 Blend가 마스크에 있던 값과 섞는다.
                return half4(_BrushColor.rgb, coverage);
            }
            ENDHLSL
        }
    }
}
