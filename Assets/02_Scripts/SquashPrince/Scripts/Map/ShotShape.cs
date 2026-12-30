using UnityEngine;

// 날아온 총알이 맞았을 때 칠할 모양을 계산한다. 비스듬히 맞을수록 날아가던 방향으로 길쭉해진다.
// 계산만 하고 칠하지 않는다. MapManager와 시험용 PaintClicker가 함께 써서 시험한 모양과 게임의 모양이 같다.
public static class ShotShape
{
    // point에서 end까지 이은 선분을 strokeRadius로 칠하면 된다. end가 point와 같으면 원이다.
    // direction은 총알이 날아가던 방향, normal은 맞은 면이 바라보는 방향이다.
    // 배율은 폭에 대한 길이이다. 1이면 원, 2면 길이가 폭의 두 배이다.
    public static void GetStroke(MapData mapData, Vector3 point, Vector3 direction, Vector3 normal, float radius, out Vector3 end, out float strokeRadius)
    {
        // 아래 TODO를 채우기 전에는 원으로 칠한다.
        end = point;
        strokeRadius = radius;

        // TODO 1: direction에서 면을 따라가는 방향만 남긴다(Vector3.ProjectOnPlane).
        //         길이가 거의 0이면 똑바로 맞아 늘릴 방향이 없으므로 원인 채로 끝낸다.
        Vector3 strokeVector = Vector3.ProjectOnPlane(direction, normal);

        if (strokeVector.magnitude < 0.0001f) return;

        // TODO 2: direction과 TODO 1의 방향 사이의 각도를 구한다(Vector3.Angle). 0도면 스치듯, 90도면 똑바로 맞은 것이다.
        float strokeAngle = Vector3.Angle(direction, strokeVector);

        // TODO 3: 각도가 최대가 되는 각도와 최소가 되는 각도 사이의 어디쯤인지 0~1로 구한다(Mathf.InverseLerp).
        //         그 값으로 최대 배율과 최소 배율 사이의 배율을 구한다(Mathf.Lerp).
        float ratio = Mathf.InverseLerp(mapData.MinAngle, mapData.MaxAngle, strokeAngle);

        float strength = Mathf.Lerp(mapData.MinExtend, mapData.MaxExtend, ratio);

        // TODO 4: 넓이 유지가 켜져 있으면 strokeRadius를 줄인다.
        //         원의 넓이는 π × r², 늘어난 모양의 넓이는 r² × (π + 4 × (배율 - 1))이다. 두 넓이가 같아지는 r을 구한다.
        if(mapData.IsHoldArea)
        {
            strokeRadius = radius * Mathf.Sqrt(Mathf.PI / (Mathf.PI + 4f * (strength - 1f)));
        }

        // TODO 5: 선분의 길이는 (배율 - 1) × 2 × strokeRadius이다.
        //         point에서 TODO 1의 반대 방향으로 그만큼 옮긴 곳을 end에 넣는다. 방향은 길이를 1로 맞춰서 쓴다.
        float distance = (strength - 1) * 2 * strokeRadius;
        end = point + strokeVector.normalized * distance;
    }
}
