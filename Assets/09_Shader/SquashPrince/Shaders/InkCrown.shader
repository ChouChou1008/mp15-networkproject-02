// 튀어 오른 잉크 막을 그리는 셰이더. 막에 구멍이 뚫리고 커지면서 끈적한 가닥과 덩어리로 끊어져 사라진다.
// 파티클의 메시(Ink Crown.fbx)에 쓴다. 메시의 UV는 x가 둘레를 한 바퀴, y가 아래(0)에서 위(1)이다.
//
// 흐름: 파티클의 나이를 받는다 -> 보로노이로 칸을 나누고 칸의 경계까지의 거리를 구한다
//       -> 얼룩 노이즈를 섞어 가닥의 굵기를 다르게 한다 -> 경계에서 먼 곳부터 잘라 구멍을 낸다 -> 남은 가닥을 볼록하게 만들어 빛을 계산한다
//
// 파티클의 Renderer 모듈에서 Custom Vertex Streams를 켜고 순서를 이렇게 맞춘다.
//   Position, Normal, Color, UV, AgePercent, StableRandom.x
Shader "Ink/Crown"
{
    Properties
    {
        // 파티클의 색(Start Color)과 곱해진다. 팀 색은 파티클 쪽에서 넣으므로 흰색으로 둔다.
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.9

        [Header(Hole)]
        // 둘레와 높이를 나누는 칸의 수. 칸 하나가 구멍 하나가 된다. 둘레는 이음새가 맞도록 정수로 반올림한다.
        _HoleColumns ("Hole Columns", Range(3, 24)) = 11
        _HoleRows ("Hole Rows", Range(1, 8)) = 2.5
        // 가닥의 굵기를 들쭉날쭉하게 만드는 정도. 0이면 굵기가 고른 거미줄 모양이고, 높이면 가닥이 끊기고 덩어리가 남는다.
        _Blobbiness ("Blobbiness", Range(0, 1)) = 0.7
        // 구멍이 뚫리기 시작하는 때. 수명에 대한 비율이다. 높이면 막으로 더 오래 남는다.
        _HoleStart ("Hole Start", Range(0, 0.9)) = 0.15
        // 1이면 일정하게 얇아진다. 높이면 구멍이 빨리 커진 뒤 가는 가닥이 오래 남는다.
        _Stickiness ("Stickiness", Range(1, 6)) = 2
        // 위쪽이 아래쪽보다 먼저 찢어지는 정도
        _RimLead ("Rim Lead", Range(0, 1)) = 0.35
        // 막의 윗부분이 들쭉날쭉한 정도
        _RimJag ("Rim Jag", Range(0, 0.8)) = 0.4

        [Header(Shape)]
        // 가닥이 볼록하게 보이는 정도
        _Bulge ("Bulge", Range(0, 1)) = 0.35

        [Header(Preview)]
        // 파티클 없이 모양을 볼 때 쓴다. 파티클의 나이에 더해지므로 다 본 뒤에는 0으로 되돌린다.
        _PreviewProgress ("Preview Progress", Range(0, 1)) = 0
    }

    SubShader
    {
        // 반투명으로 섞지 않고 잘라 내기만 한다. 겹친 막을 정렬할 필요가 없고 가볍다.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }

        Pass
        {
            Name "InkCrown"
            Tags { "LightMode" = "UniversalForward" }

            // 얇은 막이라 안쪽과 바깥쪽이 모두 보여야 한다.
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
                float _HoleColumns;
                float _HoleRows;
                float _Blobbiness;
                float _HoleStart;
                float _Stickiness;
                float _RimLead;
                float _RimJag;
                float _Bulge;
                float _PreviewProgress;
            CBUFFER_END

            // 정점 하나가 가진 입력
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4 color       : COLOR;
                float4 uvAgeRandom : TEXCOORD0; // xy: UV, z: 나이(0~1), w: 파티클마다 다른 난수(0~1)
            };

            // 정점 단계에서 픽셀 단계로 넘기는 값
            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 uvAge       : TEXCOORD2; // xy: UV, z: 나이(0~1)
                half4 color        : COLOR;
                half fogFactor     : TEXCOORD3;
                // nointerpolation은 정점 사이의 값을 섞지 않고 그대로 넘긴다.
                // 섞으면 아주 작은 오차가 생겨 픽셀마다 다른 난수가 나오고 가장자리가 지글거린다.
                nointerpolation float seed : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uvAge = input.uvAgeRandom.xyz;
                // 파티클마다 구멍의 자리를 다르게 하는 번호(0~64)
                output.seed = floor(input.uvAgeRandom.w * 64.0);
                output.color = input.color * _BaseColor;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            // 칸 번호를 0~1 사이의 난수 두 개로 바꾼다. 같은 번호를 넣으면 항상 같은 값이 나온다.
            float2 Hash(float2 cell)
            {
                float3 value = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
                value += dot(value, value.yzx + 33.33);

                return frac((value.xx + value.yz) * value.zy);
            }

            // 보로노이. 칸마다 점을 하나씩 흩어 놓고, 가장 가까운 점과 두 번째로 가까운 점까지의 거리 차이를 구한다.
            // 두 점의 한가운데, 곧 칸의 경계에서 0이고 칸의 안쪽으로 갈수록 커진다. 경계는 그물처럼 이어져 있다.
            float DistanceToWeb(float2 position, float columns, float seed)
            {
                float2 cell = floor(position);
                float2 inside = position - cell;
                float nearest = 8.0;
                float second = 8.0;
                float nearestRandom = 0.0;

                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 offset = float2(x, y);
                        float2 id = cell + offset;
                        // 한 바퀴를 돌면 첫 칸으로 되돌려 둘레의 이음새를 없앤다.
                        id.x -= columns * floor(id.x / columns);

                        float2 random = Hash(id + seed);
                        float pointDistance = length(offset + random - inside);

                        if (pointDistance < nearest)
                        {
                            second = nearest;
                            nearest = pointDistance;
                            nearestRandom = random.x;
                        }
                        else if (pointDistance < second)
                        {
                            second = pointDistance;
                        }
                    }
                }

                // 칸마다 다른 값을 곱해 구멍이 한꺼번에 뚫리지 않게 한다. 경계에서는 0이라 가닥이 끊기지 않는다.
                return (second - nearest) * lerp(0.6, 1.4, nearestRandom);
            }

            // 부드러운 얼룩 노이즈(0~1). 칸의 네 모서리에 난수를 두고 그 사이를 매끄럽게 잇는다.
            // 보로노이와 같은 칸을 쓰므로 둘레의 이음새도 맞는다.
            float SampleBlob(float2 position, float columns, float seed)
            {
                float2 cell = floor(position);
                float2 inside = position - cell;
                float2 blend = inside * inside * (3.0 - 2.0 * inside);

                // x: 왼쪽 모서리의 번호, y: 오른쪽 모서리의 번호. 한 바퀴를 돌면 처음으로 되돌린다.
                float2 column = float2(cell.x, cell.x + 1.0);
                column -= columns * floor(column / columns);

                float bottom = lerp(Hash(float2(column.x, cell.y) + seed).y, Hash(float2(column.y, cell.y) + seed).y, blend.x);
                float top = lerp(Hash(float2(column.x, cell.y + 1.0) + seed).y, Hash(float2(column.y, cell.y + 1.0) + seed).y, blend.x);

                return lerp(bottom, top, blend.y);
            }

            // 막의 위쪽 끝을 얼마나 깎을지 구한다(0~1). 주기가 다른 물결을 더해 불규칙하게 만든다.
            // 각도에 정수를 곱하므로 한 바퀴를 돌면 처음과 이어진다.
            float SampleRim(float around, float seed)
            {
                float angle = around * TWO_PI;
                float wave = sin(angle * 5.0 + seed) + sin(angle * 8.0 - seed * 2.0) * 0.7 + sin(angle * 13.0 + seed * 3.0) * 0.4;

                return saturate(wave / 4.2 + 0.5);
            }

            half4 Frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float2 uv = input.uvAge.xy;
                float progress = saturate(input.uvAge.z + _PreviewProgress);
                float seed = input.seed;

                // 1. 구멍의 자리를 정한다. 물결을 조금 더해 칸이 반듯한 줄로 보이지 않게 한다.
                float columns = max(round(_HoleColumns), 1.0);
                float2 position = float2(uv.x * columns, uv.y * _HoleRows);
                position.y += sin(uv.x * TWO_PI * 3.0 + seed) * 0.25;
                float web = DistanceToWeb(position, columns, seed);

                // 보로노이만 쓰면 가닥의 굵기가 모두 같아 거미줄처럼 보인다. 얼룩 노이즈를 섞으면
                // 얼룩이 밝은 곳의 가닥은 먼저 끊어지고, 어두운 곳은 굵은 덩어리로 남는다.
                float blob = SampleBlob(position, columns, seed + 17.0);
                web = lerp(web, web * 0.5 + blob * 1.1, _Blobbiness);

                // 2. 이 높이가 얼마나 찢어졌는지 구한다(0~1). 위쪽일수록 먼저 진행되고, 수명이 끝나면 모두 1이 된다.
                float tear = saturate((progress - _HoleStart) / (1.0 - _HoleStart));
                tear = saturate(tear * (1.0 + _RimLead) - (1.0 - uv.y) * _RimLead);

                // 3. web이 이 값보다 작은 곳만 남긴다. 2는 web에서 나오지 않는 큰 값이라 처음에는 구멍이 없다.
                //    pow를 쓰면 처음에 빠르게 줄고 나중에 천천히 줄어, 가는 가닥이 오래 남는다.
                float width = 2.0 * pow(1.0 - tear, _Stickiness);
                float remain = width - web;

                // 4. 막의 위쪽 끝을 들쭉날쭉하게 깎는다.
                float rim = (1.0 - _RimJag * SampleRim(uv.x, seed)) - uv.y;
                remain = min(remain, rim * _HoleRows);

                // 5. 잘린 곳에서 멀수록 높은 단면을 만든다. 가닥이 납작한 띠가 아니라 둥근 줄처럼 보인다.
                float slope = 1.0 - saturate(remain / 0.35);
                float height = 1.0 - slope * slope;

                // 6. 높이가 바뀌는 만큼 표면의 방향을 기울인다.
                //    ddx와 ddy는 옆 픽셀, 위아래 픽셀과의 차이를 구한다. clip보다 먼저 계산해야 값이 깨지지 않는다.
                float3 normal = normalize(input.normalWS) * (isFront ? 1.0 : -1.0);
                float3 positionX = ddx(input.positionWS);
                float3 positionY = ddy(input.positionWS);
                float3 crossX = cross(positionY, normal);
                float3 crossY = cross(normal, positionX);
                float area = dot(positionX, crossX);
                float2 cellX = ddx(position);
                float2 cellY = ddy(position);
                // 칸 하나의 실제 크기(m). 이펙트를 크게 키워도 볼록한 정도가 같게 한다.
                float cellSize = sqrt(abs(area) / max(abs(cellX.x * cellY.y - cellX.y * cellY.x), 1e-8));
                float3 gradient = sign(area) * (ddx(height) * crossX + ddy(height) * crossY);
                normal = normalize(abs(area) * normal - _Bulge * cellSize * gradient + normal * 1e-9);

                // 0보다 작으면 이 픽셀을 그리지 않는다. 수명이 끝나면 폭이 0이 되어 모두 사라진다.
                clip(remain - 0.001);

                // 7. URP의 기본 조명 계산을 쓴다. 바닥 잉크와 같은 빛을 받는다.
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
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
