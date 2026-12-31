#ifndef INK_RIPPLE_INCLUDED
#define INK_RIPPLE_INCLUDED

// 잠수한 플레이어가 지나간 자리마다 퍼지는 둥근 고리의 높이를 계산한다.
// Shader Graph의 Custom Function 노드가 부른다. 노드의 Name은 InkRipple이고, 뒤의 _float는 계산 정밀도를 뜻한다.
// 흐름: 카메라에서 먼 픽셀은 끝낸다 -> 점마다 고리의 높이를 구한다 -> 모두 더해 내보낸다.
// 그래프가 이 높이를 잉크 무늬의 높이에 더하고 노멀로 바꾸면, 빛이 휘어 물결처럼 보인다.

// 한 번에 셰이더로 넘기는 점의 최대 개수. 스크립트의 배열 길이와 같아야 한다.
#define RIPPLE_MAX_COUNT 64

// 스크립트가 Shader.SetGlobal...로 넣는 값. 머티리얼마다 넣지 않아도 모든 잉크가 함께 읽는다.
float4 _RipplePoints[RIPPLE_MAX_COUNT];     // xyz: 지나간 월드 위치, w: 지나간 시각(초)
float4 _RippleNormals[RIPPLE_MAX_COUNT];    // xyz: 그 자리의 면이 바라보는 방향(길이 1)
float _RippleCount;                         // 쓰고 있는 점의 개수. 0이면 물결이 없다.
float _RippleTime;                          // 지금 시각(초). 점의 시각과 같은 시계로 넣는다.
float4 _RippleShape;                        // x: 퍼지는 속도(m/s), y: 고리의 폭(m), z: 사라지는 시간(초), w: 높이
float4 _RippleFade;                         // x: 이 거리(m)까지 뚜렷함, y: 이 거리(m)부터 안 보임

// PositionWS: 지금 그리는 픽셀의 월드 위치, NormalWS: 그 면이 바라보는 방향
// out이 붙은 Height는 함수가 밖으로 내보내는 값이며, 노드의 출력 포트가 된다.
void InkRipple_float(float3 PositionWS, float3 NormalWS, out float Height)
{
    Height = 0.0;

    // 카메라에서 멀면 물결이 보이지 않으므로 계산하지 않고 끝낸다.
    // [branch]는 조건에 맞는 쪽만 실제로 실행해 달라는 요청이다.
    float cameraDistance = distance(PositionWS, _WorldSpaceCameraPos);
    [branch]
    if (_RippleCount < 0.5 || cameraDistance >= _RippleFade.y) return;

    for (int i = 0; i < (int)_RippleCount; i++)
    {
        float age = _RippleTime - _RipplePoints[i].w;
        if (age < 0.0 || age >= _RippleShape.z) continue;

        // dot은 두 방향이 비슷할수록 1에 가깝다. 얇은 벽의 반대쪽처럼 다른 방향을 보는 면은 건너뛴다.
        if (dot(NormalWS, _RippleNormals[i].xyz) < 0.5) continue;

        // 고리의 반지름은 시간이 지날수록 커진다. offset은 고리의 한가운데 선에서 떨어진 정도이며,
        // 0이면 선 위, -1과 1이면 고리의 안쪽 끝과 바깥쪽 끝이다.
        float ringRadius = age * _RippleShape.x;
        float offset = (distance(PositionWS, _RipplePoints[i].xyz) - ringRadius) / _RippleShape.y;
        if (abs(offset) >= 1.0) continue;

        // cos로 가운데가 솟고 양옆이 파인 물결을 만든다. edge는 고리의 끝에서 0이 되어 경계가 끊기지 않게 한다.
        float edge = 1.0 - offset * offset;
        float wave = cos(offset * 6.2831853) * edge * edge;

        // 나이가 들수록 약해진다. 제곱하면 처음에 빨리, 끝에서 천천히 사라진다.
        float life = 1.0 - age / _RippleShape.z;
        Height += wave * life * life;
    }

    // 가까우면 1, 멀면 0. 먼 물결이 갑자기 끊기지 않고 서서히 사라지게 한다.
    float visibility = 1.0 - smoothstep(_RippleFade.x, _RippleFade.y, cameraDistance);
    Height *= _RippleShape.w * visibility;
}

#endif
