using System.Collections.Generic;
using UnityEngine;

// 맵을 칸으로 나누고, 칸마다 어느 팀 색인지 기억하며 점수를 센다.
// 모든 플레이어가 같은 맵으로 각자 만들므로 칸 목록을 주고받지 않는다.
public class InkField : MonoBehaviour
{
    [SerializeField] private MapData _mapData;
    [Tooltip("이 오브젝트 아래에 있는 물체만 칠할 수 있다")]
    [SerializeField] private Transform _paintableRoot;
    [Tooltip("이 오브젝트 아래에 있는 물체는 칠하고 오를 수 있지만 점수에는 넣지 않는다. Paintable 안에 둔다")]
    [SerializeField] private Transform _noScoreRoot;
    [Tooltip("물 표면. 이보다 낮은 바닥에는 칸을 만들지 않는다")]
    [SerializeField] private Transform _water;

    private readonly Dictionary<long, Team> _cells = new Dictionary<long, Team>(); // 칸 번호 -> 팀
    private readonly List<long> _floorKeys = new List<long>();                     // 점수에 넣는 바닥 칸
    private readonly HashSet<long> _noScoreKeys = new HashSet<long>();             // 칠할 수 있지만 점수에 넣지 않는 바닥 칸
    private FieldGrid _grid;
    private int _alphaCount;
    private int _bravoCount;

    // 전체 바닥 칸 수. 점수 비율을 구할 때 나누는 값이다.
    public int FloorCount => _floorKeys.Count;

    private void Awake() => Init();

    // team이 칠한 바닥 칸 수
    public int GetCount(Team team)
    {
        // TODO: team에 맞는 칸 수를 반환한다.
        return 0;
    }

    // 레이가 닿은 곳이 team의 색인지 알려 준다. 바닥과 벽 모두 이 함수를 쓴다.
    public bool IsPaintedBy(Team team, RaycastHit hit)
    {
        // TODO 1: 맞은 물체가 _paintableRoot 아래에 없으면 false이다. (hit.collider.transform.IsChildOf)
        //         칸은 위치만 알고 물체는 모른다. 이 검사가 없으면 엄폐물이나 리스폰 벽도 옆에 묻은 잉크 때문에 오를 수 있다.
        // TODO 2: _grid.TryGetKey에 hit.point와 hit.normal을 넣어 칸 번호를 구한다. 구할 수 없으면 false이다.
        // TODO 3: _cells에 그 번호가 있고 값이 team이면 true이다. 벽은 칠하기 전에는 _cells에 없다.
        // TODO 4: 경사면에서는 칸이 하나 어긋날 수 있다. 못 찾으면 바닥은 위아래, 벽은 앞뒤로 한 칸씩 더 찾는다.
        return false;
    }

    // start와 end를 이은 선분에서 radius 안에 있는 칸을 모두 team으로 바꾼다.
    public void Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        // TODO 1: _grid.GetFace로 면의 방향을 구한다. 칠할 수 없는 면(-1)이면 끝낸다.
        // TODO 2: 칸을 칠하는 반지름을 구한다. radius * _mapData.RadiusScale
        // TODO 3: 선분을 감싸는 상자의 양 끝을 _grid.GetCell로 칸 번호로 바꾼다. 맵 전체를 확인하지 않기 위해서이다.
        // TODO 4: 상자 안의 칸(X, Y, Z 반복문)마다 GetDistanceToSegment로 거리를 재고, 반지름 안이면 PaintCell을 부른다.
    }

    // 모든 칸과 점수를 처음으로 되돌린다. 맵은 그대로이므로 바닥을 다시 찾지 않는다.
    public void Clear()
    {
        // TODO 1: _cells를 비우고 칸 수를 0으로 되돌린다.
        // TODO 2: _floorKeys와 _noScoreKeys의 칸을 모두 Team.None으로 다시 넣는다.
        //         _noScoreKeys를 빠뜨리면 두 번째 판부터 그 위에서 잠수할 수 없다.
    }

    private void PaintCell(long key, int face, Team team)
    {
        // TODO 1: 이미 team의 칸이면 끝낸다.
        // TODO 2: _cells에 없는 바닥이면 끝낸다. 바닥은 시작할 때 모두 찾았으므로 실제로는 바닥이 없는 곳이다.
        // TODO 3: _cells에 없는 벽은 새로 추가한다. 단, 벽 앞뒤의 빈 칸은 빼야 한다.
        //         맞은 면을 넓게 펼쳤을 때 지나가는 칸만 고르려면 매개변수가 더 필요하다.
        // TODO 4: 칸의 팀을 바꾸고, 바닥이면 ChangeCount를 부른다. 단, _noScoreKeys에 있는 칸은 부르지 않는다.
    }

    // 바뀐 칸만큼만 더하고 뺀다. 전체 칸을 다시 세지 않기 위해서이다.
    private void ChangeCount(Team previous, Team current)
    {
        // TODO: previous 팀은 1을 빼고, current 팀은 1을 더한다. None은 세지 않는다.
    }

    // 점에서 선분까지의 가장 가까운 거리
    private float GetDistanceToSegment(Vector3 point, Vector3 start, Vector3 end)
    {
        // TODO 1: start와 end가 같으면 두 점 사이의 거리를 반환한다. 0으로 나누는 것을 막는다.
        // TODO 2: 선분에서 point와 가장 가까운 곳의 비율(0~1)을 내적(Vector3.Dot)으로 구한다.
        // TODO 3: 그 위치와 point 사이의 거리를 반환한다.
        return float.MaxValue;
    }

    // 칠할 물체 전체를 감싸는 상자
    private Bounds FindArea()
    {
        // TODO: _paintableRoot 아래 모든 Collider의 bounds를 Encapsulate로 합친다. 빈 Bounds에서 시작하면 원점이 섞인다.
        return default;
    }

    // 맵 위에서 칸마다 아래로 레이를 쏴 바닥 칸을 모두 찾는다. 게임을 시작할 때 한 번만 한다.
    private void FindFloors(Bounds area)
    {
        // TODO 1: X와 Z를 _mapData.CellSize 간격으로 옮기며 위에서 아래로 RaycastNonAlloc을 쏜다. 길이는 물 표면까지이다.
        // TODO 2: 맞은 것 중 _paintableRoot 아래에 있고 면이 위를 향한 것만 고른다. 1층과 2층이 함께 나온다.
        // TODO 3: 다른 물체 속에 파묻힌 바닥은 뺀다. 칠할 수 없는 칸이 점수에 들어가기 때문이다.
        //         바닥보다 5cm 위에서 아주 작은 Physics.CheckSphere를 써서 겹치는 물체가 있으면 파묻힌 것이다. Trigger는 무시한다.
        //         Box나 Convex 콜라이더만 속이 찬 것으로 확인되므로, 맵에 물체를 추가할 때도 둘 중 하나를 쓴다.
        // TODO 4: 칸 번호를 구해 _cells에 Team.None으로 넣는다. 같은 칸이 두 번 들어가지 않게 한다.
        // TODO 5: 맞은 물체가 _noScoreRoot 아래에 있으면 _noScoreKeys에, 아니면 _floorKeys에 넣는다.
    }

    private void Init()
    {
        // TODO 1: FindArea로 범위를 구하고 _mapData.CellSize로 FieldGrid를 만든다. 시작점은 한 칸 바깥에 두어 번호가 음수가 되지 않게 한다.
        // TODO 2: FindFloors로 바닥 칸을 찾는다.
        // TODO 3: 찾은 칸 수를 Debug.Log로 확인한다. (#if UNITY_EDITOR 사용)
    }
}
