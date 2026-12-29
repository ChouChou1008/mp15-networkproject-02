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
    private int _redCount;
    private int _blueCount;

    // 전체 바닥 칸 수. 점수 비율을 구할 때 나누는 값이다.
    public int FloorCount => _floorKeys.Count;

    private void Awake() => Init();

    // team이 칠한 바닥 칸 수
    public int GetCount(Team team)
    {
        switch(team)
        {
            case Team.Red:
                return _redCount;
                
            case Team.Blue:
                return _blueCount;

            case Team.None:
                return FloorCount - (_redCount + _blueCount);
        }

        // 찾을수 없음
        return -1;
    }

    // 레이가 닿은 곳이 team의 색인지 알려 준다. 바닥과 벽 모두 이 함수를 쓴다.
    // 칸은 위치만 알고 물체는 모르므로 _paintableRoot 아래인지 먼저 확인한다. 빼면 엄폐물도 옆에 묻은 잉크 때문에 오를 수 있다.
    public bool IsPaintedBy(Team team, RaycastHit hit)
    {
        if (!hit.collider.transform.IsChildOf(_paintableRoot)) return false;

        if (!_grid.TryGetKey(hit.point, hit.normal, out long key)) return false;

        if (_cells.TryGetValue(key, out Team resultTeam))
        {
            if (resultTeam == team) return true;
        }
        else
        {
            // 경사면에서는 칸이 하나 어긋날 수 있어, 바닥은 위아래, 벽은 앞뒤로 한 칸씩 더 찾는다.
            int normal = _grid.GetFace(hit.normal);

            if (normal == -1) return false;

            if(normal == 0)
            {
                if (_grid.TryGetKey(hit.point + (Vector3.up * _mapData.CellSize), hit.normal, out long additionKey1))
                {
                    if(_cells.TryGetValue(additionKey1, out Team additionTeam))
                    {
                        if (additionTeam == team) return true;
                    }
                }

                if (_grid.TryGetKey(hit.point + (Vector3.down * _mapData.CellSize), hit.normal, out long additionKey2))
                {
                    if (_cells.TryGetValue(additionKey2, out Team additionTeam))
                    {
                        if (additionTeam == team) return true;
                    }
                }
            }
            else
            {
                if (_grid.TryGetKey(hit.point + (hit.normal * _mapData.CellSize), hit.normal, out long additionKey1))
                {
                    if (_cells.TryGetValue(additionKey1, out Team additionTeam))
                    {
                        if (additionTeam == team) return true;
                    }
                }

                if (_grid.TryGetKey(hit.point + (-hit.normal * _mapData.CellSize), hit.normal, out long additionKey2))
                {
                    if (_cells.TryGetValue(additionKey2, out Team additionTeam))
                    {
                        if (additionTeam == team) return true;
                    }
                }
            }
        }

        return false;
    }

    // start와 end를 이은 선분에서 radius 안에 있는 칸을 모두 team으로 바꾼다.
    // 맵 전체를 확인하지 않도록 선분을 감싸는 상자 안의 칸만 본다.
    public void Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        int face = _grid.GetFace(normal);
        if (face == -1) return;

        float paintRadius = radius * _mapData.RadiusScale;

        Bounds paintBound = new Bounds(start, Vector3.zero);
        paintBound.Encapsulate(end);
        paintBound.Expand(Vector3.one * paintRadius * 2);

        Vector3Int startCell = _grid.GetCell(paintBound.min);
        Vector3Int endCell = _grid.GetCell(paintBound.max);

        for (int z = startCell.z; z <= endCell.z; z++)
        {
            for (int y = startCell.y; y <= endCell.y; y++)
            {
                for (int x = startCell.x; x <= endCell.x; x++)
                {
                    Vector3 cell = _grid.GetCellCenter(new Vector3Int(x, y, z));

                    if (paintRadius < GetDistanceToSegment(cell, start, end)) continue;

                    if (!_grid.TryGetKey(cell, normal, out long key)) continue;

                    if (face != 0)
                    {
                        // 벽 앞뒤의 빈 칸을 뺀다. 맞은 면을 넓게 펼쳤을 때 지나가는 칸만 남긴다.
                        float depth = Vector3.Dot(cell - start, normal);
                        Vector3 surface = cell - normal * depth;

                        if (!_grid.TryGetKey(surface, normal, out long surfaceKey) || surfaceKey != key) continue;
                    }

                    PaintCell(key, face, team);
                }
            }
        }

    }

    // 모든 칸과 점수를 처음으로 되돌린다. 맵은 그대로이므로 바닥을 다시 찾지 않는다.
    // _noScoreKeys도 함께 되돌려야 두 번째 판에서도 그 위에서 잠수할 수 있다.
    public void Clear()
    {
        _cells.Clear();

        _redCount = 0;
        _blueCount = 0;

        foreach (long floorKey in _floorKeys)
        {
            _cells[floorKey] = Team.None;
        }

        foreach (long noScoreKey in _noScoreKeys)
        {
            _cells[noScoreKey] = Team.None;
        }
    }

    // 칸 하나의 팀을 바꾼다. 점수에 넣는 바닥 칸만 칸 수를 바꾼다.
    private void PaintCell(long key, int face, Team team)
    {
        bool hasCell = _cells.TryGetValue(key, out Team prevTeam);

        if (hasCell && prevTeam == team) return;

        // 바닥은 시작할 때 모두 찾았으므로, 없는 번호는 실제로 바닥이 없는 곳이다. 벽은 칠할 때 새로 추가한다.
        if (!hasCell && face == 0) return;

        _cells[key] = team;
        if (face != 0) return;

        if (_noScoreKeys.Contains(key)) return;

        ChangeCount(prevTeam, team);
    }

    // 바뀐 칸만큼만 더하고 뺀다. 전체 칸을 다시 세지 않기 위해서이다. None은 세지 않는다.
    private void ChangeCount(Team previous, Team current)
    {
        if(previous == Team.Red)
        {
            _redCount--;
            if(current == Team.Blue)
            {
                _blueCount++;
            }
        }
        else if(previous == Team.Blue)
        {
            _blueCount--;
            if (current == Team.Red)
            {
                _redCount++;
            }
        }
        else if(previous == Team.None)
        {
            if (current == Team.Red)
            {
                _redCount++;
            }
            else if (current == Team.Blue)
            {
                _blueCount++;
            }
        }
    }

    // 점에서 선분까지의 가장 가까운 거리
    private float GetDistanceToSegment(Vector3 point, Vector3 start, Vector3 end)
    {
        // 길이가 0인 선분은 0으로 나누게 되므로 따로 처리한다.
        if (start == end) return (start - point).magnitude;

        Vector3 toEnd = end - start;
        Vector3 toPoint = point - start;

        float ratio = Vector3.Dot(toPoint, toEnd) / toEnd.sqrMagnitude;

        Vector3 segment = Vector3.Lerp(start, end, ratio);

        return (point - segment).magnitude;
    }

    // 칠할 물체 전체를 감싸는 상자. 빈 Bounds에서 시작하면 원점이 섞이므로 첫 Collider에서 시작한다.
    private Bounds FindArea()
    {
        Collider[] colliders = _paintableRoot.GetComponentsInChildren<Collider>();
        Bounds area = colliders[0].bounds;

        foreach(Collider collider in colliders)
        {
            area.Encapsulate(collider.bounds);   
        }

        return area;
    }

    // 맵 위에서 칸마다 아래로 레이를 쏴 바닥 칸을 모두 찾는다. 게임을 시작할 때 한 번만 한다.
    // 레이 하나가 1층과 2층을 함께 찾는다. 물 표면보다 낮은 바닥은 찾지 않는다.
    private void FindFloors(Bounds area)
    {
        float startCalibrate = _mapData.CellSize * 0.5f;

        RaycastHit[] raycastResults = new RaycastHit[10];

        for (float z = area.min.z + startCalibrate; z < area.max.z; z += _mapData.CellSize)
        {
            for (float x = area.min.x + startCalibrate; x < area.max.x; x += _mapData.CellSize)
            {
                Vector3 start = new Vector3(x, area.max.y, z) + (Vector3.up * _mapData.CellSize);

                int hitCount = Physics.RaycastNonAlloc(start, Vector3.down, raycastResults, (start.y - _water.position.y));

                for(int i = 0; i < hitCount; i++)
                {
                    Vector3 point = raycastResults[i].point;
                    Vector3 normal = raycastResults[i].normal;

                    if (raycastResults[i].collider.transform.IsChildOf(_paintableRoot))
                    {
                        if (FieldGrid.IsFloor(normal))
                        {
                            // 다른 물체 속에 파묻힌 바닥은 칠할 수 없으므로 뺀다. 바로 위에 겹치는 물체가 있으면 파묻힌 것이다.
                            // Box나 Convex 콜라이더만 속이 찬 것으로 확인되므로, 맵에 물체를 추가할 때도 둘 중 하나를 쓴다.
                            Vector3 checkPos = Vector3.up * 0.05f;
                            float checkRadius = 0.02f;

                            if(!Physics.CheckSphere(point + checkPos, checkRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                            {
                                if (_grid.TryGetKey(point, normal, out long key))
                                {
                                    // 같은 칸을 두 번 세지 않는다.
                                    if (_cells.ContainsKey(key)) continue;

                                    _cells[key] = Team.None;

                                    if (raycastResults[i].collider.transform.IsChildOf(_noScoreRoot))
                                    {
                                        _noScoreKeys.Add(key);
                                    }
                                    else
                                    {
                                        _floorKeys.Add(key);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    private void Init()
    {
        // 시작점을 한 칸 바깥에 두어 칸 번호가 음수가 되지 않게 한다.
        Bounds area = FindArea();

        _grid = new FieldGrid(area.min - (Vector3.one * _mapData.CellSize), _mapData.CellSize);

        FindFloors(area);

#if UNITY_EDITOR
        Debug.Log($"InkField : 찾은 칸 수 {FloorCount}");
#endif
    }
}
