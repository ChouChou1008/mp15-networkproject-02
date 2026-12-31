// 터지는 잉크를 그리는 셰이더. 공에서 줄기가 사방으로 뻗고, 줄기 사이의 막이 찢어져 사라진다.
// 파티클의 메시(Burst Sphere.fbx)에 쓴다. 표면을 크게 움직이므로 면이 적은 기본 Sphere를 쓰면 각져 보인다.
//
// 흐름: 파티클의 중심에서 정점으로 가는 방향을 구한다 -> 줄기가 있는 방향에 가까울수록 멀리 밀어낸다
//       -> 줄기에서 먼 곳부터 잘라 구멍을 낸다 -> 잘린 가장자리를 둥글게 만들어 빛을 계산한다
//
// 파티클의 Renderer 모듈에서 Custom Vertex Streams를 켜고 순서를 이렇게 맞춘다. Center는 맨 끝에 추가한다.
//   Position, Normal, Color, UV, AgePercent, StableRandom.x, Center
Shader "Ink/Burst"
{
    Properties
    {
        // 파티클의 색(Start Color)과 곱해진다. 팀 색은 파티클 쪽에서 넣으므로 흰색으로 둔다.
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.85

        [Header(Strand)]
        // 사방으로 뻗는 줄기의 수
        [IntRange] _StrandCount ("Strand Count", Range(6, 32)) = 22
        // 가장 긴 줄기의 길이. 1이면 공의 반지름만큼 뻗는다.
        _StrandLength ("Strand Length", Range(0, 4)) = 1.9
        // 높이면 줄기가 가늘고 뾰족해진다.
        _StrandSharpness ("Strand Sharpness", Range(5, 80)) = 40
        // 수명이 끝날 때 줄기의 끝이 아래로 처지는 정도
        _Droop ("Droop", Range(0, 1)) = 0.25

        [Header(Surface)]
        // 막이 울퉁불퉁한 정도
        _Lump ("Lump", Range(0, 0.5)) = 0.15

        [Header(Hole)]
        // 막이 찢어지기 시작하는 때. 수명에 대한 비율이다.
        _HoleStart ("Hole Start", Range(0, 0.9)) = 0.2
        // 1이면 일정하게 찢어진다. 높이면 막이 빨리 찢어진 뒤 줄기가 오래 남는다.
        _Stickiness ("Stickiness", Range(1, 6)) = 1.3
    }

    SubShader
    {
        // 반투명으로 섞지 않고 잘라 내기만 한다. 겹친 면을 정렬할 필요가 없고 가볍다.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }

        Pass
        {
            Name "InkBurst"
            Tags { "LightMode" = "UniversalForward" }

            // 찢어진 구멍으로 안쪽 면이 보여야 한다.
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // 조명과 그림자 설정에 따라 셰이더를 나눠 만드는 키워드. URP의 Lit 셰이더와 같은 이름을 쓴다.
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // 머티리얼에서 조절하는 값
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Smoothness;
                float _StrandCount;
                float _StrandLength;
                float _StrandSharpness;
                float _Droop;
                float _Lump;
                float _HoleStart;
                float _Stickiness;
            CBUFFER_END

            // 정점 하나가 가진 입력
            struct Attributes
            {
                float4 positionOS  : POSITION;
                half4 color        : COLOR;
                float4 uvAgeRandom : TEXCOORD0; // xy: UV(쓰지 않음), z: 나이(0~1), w: 파티클마다 다른 난수(0~1)
                float3 center      : TEXCOORD1; // 파티클의 중심
            };

            // 정점 단계에서 픽셀 단계로 넘기는 값
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 direction  : TEXCOORD2; // 중심에서 표면으로 가는 방향
                half4 color       : COLOR;
                half fogFactor    : TEXCOORD3;
                // nointerpolation은 정점 사이의 값을 섞지 않고 그대로 넘긴다.
                nointerpolation float2 ageSeed : TEXCOORD4; // x: 나이(0~1), y: 줄기의 자리를 정하는 번호
            };

            // 번호를 0~1 사이의 난수 세 개로 바꾼다. 같은 번호를 넣으면 항상 같은 값이 나온다.
            float3 Hash(float index)
            {
                return frac(sin(float3(index, index + 17.3, index + 41.7) * 12.9898) * 43758.5453);
            }

            // 처음에 빠르게 뻗고 점점 느려지는 정도(0~1)
            float GetGrow(float age)
            {
                return 1.0 - pow(1.0 - saturate(age * 1.15), 2.2);
            }

            // 이 방향이 줄기에 얼마나 가까운지 구한다.
            // x: 줄기로 튀어나온 정도(0~1), y: 가장 가까운 줄기의 세기, z: 두 번째로 가까운 줄기의 세기
            float3 SampleStrands(float3 direction, float grow, float seed)
            {
                int count = (int)_StrandCount;
                // 처음부터 뾰족하면 밤송이처럼 보인다. 둥근 덩어리로 시작해 점점 가늘어지게 한다.
                float sharpness = _StrandSharpness * lerp(0.35, 1.0, grow);
                float strand = 0.0;
                float nearest = 0.0;
                float second = 0.0;

                for (int i = 0; i < count; i++)
                {
                    float3 random = Hash(i + seed * 7.0);

                    // 나선을 따라 점을 놓으면 공 위에 고르게 퍼진다. 난수로 조금씩 어긋나게 한다.
                    float height = clamp(1.0 - 2.0 * (i + 0.5) / count + (random.y - 0.5) * 0.15, -1.0, 1.0);
                    float angle = i * 2.39996 + (random.x - 0.5) * 0.9;
                    float radius = sqrt(1.0 - height * height);
                    float3 axis = float3(cos(angle) * radius, height, sin(angle) * radius);

                    // 줄기의 한가운데에서 0이고, 멀어질수록 작아진다.
                    float away = dot(direction, axis) - 1.0;

                    strand += exp(2.0 * sharpness * lerp(0.7, 1.7, random.z) * away) * lerp(0.4, 1.0, random.x);

                    float weight = exp(lerp(5.0, 9.0, grow) * away) * lerp(0.88, 1.08, random.y);
                    second = max(second, min(nearest, weight));
                    nearest = max(nearest, weight);
                }

                return float3(min(strand, 1.0), nearest, second);
            }

            // 반지름이 1인 공을 기준으로, 이 방향의 표면이 있을 자리를 구한다.
            float3 GetSurface(float3 direction, float age, float seed)
            {
                float grow = GetGrow(age);
                float strand = SampleStrands(direction, grow, seed).x;
                float lump = sin(direction.x * 6.0 + seed) * sin(direction.y * 7.0 + seed * 2.0) * sin(direction.z * 6.5 + seed * 3.0);

                // 줄기로 잉크가 몰리는 만큼 가운데의 공은 조금 작아진다.
                float radius = (1.0 + lump * _Lump) * lerp(1.0, 0.8, grow) + strand * _StrandLength * grow;

                float3 position = direction * radius;
                position.y -= _Droop * age * age * radius * radius * 0.3;

                return position;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;

                float age = saturate(input.uvAgeRandom.z);
                float seed = floor(input.uvAgeRandom.w * 64.0);

                float3 center = TransformObjectToWorld(input.center);
                float3 offset = TransformObjectToWorld(input.positionOS.xyz) - center;
                float size = max(length(offset), 1e-5);
                float3 direction = offset / size;

                // 바로 옆 두 곳의 자리도 구해, 움직인 표면이 향하는 방향을 다시 계산한다.
                float3 up = abs(direction.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0);
                float3 sideX = normalize(cross(direction, up));
                float3 sideY = cross(direction, sideX);
                float3 surface = GetSurface(direction, age, seed);
                float3 surfaceX = GetSurface(normalize(direction + sideX * 0.03), age, seed);
                float3 surfaceY = GetSurface(normalize(direction + sideY * 0.03), age, seed);
                float3 normal = cross(surfaceX - surface, surfaceY - surface);

                output.positionWS = center + surface * size;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = normalize(dot(normal, direction) < 0.0 ? -normal : normal);
                output.direction = direction;
                output.ageSeed = float2(age, seed);
                output.color = input.color * _BaseColor;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            half4 Frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float age = input.ageSeed.x;
                float3 strands = SampleStrands(normalize(input.direction), GetGrow(age), input.ageSeed.y);

                // 1. 얼마나 찢어졌는지 구한다(0~1).
                float tear = saturate((age - _HoleStart) / (1.0 - _HoleStart));
                float cut = 1.0 - pow(1.0 - tear, _Stickiness);

                // 2. 줄기 사이를 잇는 막은 두 줄기에 모두 가까운 곳이다. 찢어질수록 막은 빠지고 줄기만 남는다.
                float web = lerp(strands.y * 0.6 + strands.z * 0.5, strands.y, saturate(tear * 1.5));

                // 3. 이 값이 0보다 큰 곳만 남긴다. 수명이 끝나면 모두 0보다 작아져 사라진다.
                float remain = web - cut * 1.09 + (tear <= 0.0 ? 1.0 : 0.0);

                // 4. 잘린 가장자리를 둥글게 기울인다. ddx와 ddy는 옆 픽셀, 위아래 픽셀과의 차이를 구한다.
                //    clip보다 먼저 계산해야 값이 깨지지 않는다.
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 normal = normalize(input.normalWS) * (isFront ? 1.0 : -1.0);
                float slope = 1.0 - saturate(remain / 0.1);
                float3 positionX = ddx(input.positionWS);
                float3 positionY = ddy(input.positionWS);
                float3 crossX = cross(positionY, normal);
                float3 crossY = cross(normal, positionX);
                float area = dot(positionX, crossX);
                float3 gradient = sign(area) * (ddx(remain) * crossX + ddy(remain) * crossY);
                normal -= gradient / max(length(gradient), 1e-9) * slope * slope * 0.7;

                // 표면이 카메라 반대쪽을 향하면 가장자리에 하늘이 하얗게 비친다. 옆을 향하는 데까지만 기울인다.
                normal = normalize(normal);
                normal = normalize(normal + view * max(0.2 - dot(normal, view), 0.0));

                // 0보다 작으면 이 픽셀을 그리지 않는다.
                clip(remain - 0.001);

                // 5. URP의 기본 조명 계산을 쓴다. 바닥 잉크와 같은 빛을 받는다.
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = view;
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.bakedGI = SampleSH(normal);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = input.color.rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;

                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, input.fogFactor);

                return half4(color.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
