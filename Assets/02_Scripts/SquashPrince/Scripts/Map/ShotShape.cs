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
        end = point;
        strokeRadius = radius;

        // 면을 따라가는 방향만 남긴다. 길이가 거의 0이면 똑바로 맞아 늘릴 방향이 없으므로 원인 채로 끝낸다.
        Vector3 strokeVector = Vector3.ProjectOnPlane(direction, normal);

        if (strokeVector.magnitude < 0.0001f) return;

        // 총알과 면이 이루는 각도. 0도면 스치듯, 90도면 똑바로 맞은 것이다.
        float strokeAngle = Vector3.Angle(direction, strokeVector);

        // 각도가 작을수록 배율이 커진다.
        float ratio = Mathf.InverseLerp(mapData.MinAngle, mapData.MaxAngle, strokeAngle);

        float strength = Mathf.Lerp(mapData.MinExtend, mapData.MaxExtend, ratio);

        // 어떤 각도로 맞아도 원과 같은 넓이를 칠하도록, 길어진 만큼 폭을 줄인다.
        // 원의 넓이는 π × r², 늘어난 모양의 넓이는 r² × (π + 4 × (배율 - 1))이다.
        strokeRadius = radius * Mathf.Sqrt(Mathf.PI / (Mathf.PI + 4f * (strength - 1f)));

        // 맞은 곳에서 날아가던 방향으로 선분을 늘린다. 전체 길이는 양 끝의 반지름까지 더해 폭 × 배율이다.
        float distance = (strength - 1) * 2 * strokeRadius;
        end = point + strokeVector.normalized * distance;
    }
}
