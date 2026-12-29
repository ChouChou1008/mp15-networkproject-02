using UnityEngine;

// 월드 위치를 칸 번호로 바꾸는 계산만 맡는다. 칸이 어느 팀인지는 모른다.
// 칸 번호(X, Y, Z)와 면의 방향을 숫자 하나(key)로 합쳐 Dictionary에서 빠르게 찾는다.
public class FieldGrid
{
    private const int CELL_X_BITS = 12;
    private const int CELL_Y_BITS = 12;
    private const int CELL_Z_BITS = 12;
    private const int CELL_FACE_BITS = 4;

    // 면이 위를 향한 정도가 이 값보다 크면 바닥으로 본다. 0.5는 60도 경사이다.
    private const float FLOOR_NORMAL_Y = 0.5f;
    // 칸 경계에서 번호가 흔들리지 않게 면 안쪽으로 밀어 넣는 비율
    private const float SURFACE_INSET = 0.2f;

    private readonly Vector3 _origin;
    private readonly float _cellSize;

    public FieldGrid(Vector3 origin, float cellSize)
    {
        _origin = origin;
        _cellSize = cellSize;
    }

    public static bool IsFloor(Vector3 normal) => normal.y > FLOOR_NORMAL_Y;

    // 면의 방향 번호. 바닥 0, 벽 1~4(+X, -X, +Z, -Z), 아래를 향해 칠할 수 없는 면 -1
    public int GetFace(Vector3 normal)
    {
        // 살짝 기운 벽도 칠할 수 있게, 아래로 많이 기운 면만 뺀다.
        if (IsFloor(normal)) return 0;
        if (normal.y < -FLOOR_NORMAL_Y) return -1;

        // 더 많이 기운 축을 절댓값으로 고르고, 부호로 방향을 정한다.
        if(Mathf.Abs(normal.x) >= Mathf.Abs(normal.z))
        {
            if(normal.x >= 0)
            {
                return 1;
            }
            else
            {
                return 2;
            }
        }
        else if (Mathf.Abs(normal.x) < Mathf.Abs(normal.z))
        {
            if (normal.z >= 0)
            {
                return 3;
            }
            else
            {
                return 4;
            }
        }
        return -1;
    }

    // 위치가 속한 칸의 번호. 시작점에서 떨어진 거리를 칸 크기로 나누고 내림한다.
    public Vector3Int GetCell(Vector3 position)
    {
        return Vector3Int.FloorToInt((position - _origin) / _cellSize);
    }

    // 칸의 가운데 위치. GetCell을 거꾸로 계산하면 칸의 모서리가 나오므로 절반을 더한다.
    public Vector3 GetCellCenter(Vector3Int cell)
    {
        return ((Vector3)cell * _cellSize) + _origin + Vector3.one * _cellSize * 0.5f;
    }

    // 표면 위의 한 점이 속한 칸의 key를 구한다. 칸 생성, 칠하기, 조회가 모두 이 함수를 써야 번호가 어긋나지 않는다.
    public bool TryGetKey(Vector3 position, Vector3 normal, out long key)
    {
        int face = GetFace(normal);

        if (face == -1)
        {
            key = default;
            return false;
        }
        // 면이 칸 경계에 있어도 번호가 흔들리지 않게 안쪽으로 밀어 넣고 구한다.
        Vector3Int cell = GetCell(position + (-normal * (SURFACE_INSET * _cellSize)));

        return TryPack(cell, face, out key);
    }

    // X, Y, Z, 방향을 숫자 하나로 합친다. 맵 범위를 벗어나면 false이다.
    public bool TryPack(Vector3Int cell, int face, out long key)
    {
        // n비트에는 0부터 2^n - 1까지 들어간다. 벗어난 번호는 다른 번호의 자리를 덮어쓰므로 막는다.
        if(0 > cell.x || cell.x >= 1 << CELL_X_BITS
            || 0 > cell.y || cell.y >= 1 << CELL_Y_BITS
            || 0 > cell.z || cell.z >= 1 << CELL_Z_BITS
            || 0 > face || face >= 1 << CELL_FACE_BITS
            )
        {
            key = default;
            return false;
        }

        // 아래부터 방향, Z, Y, X 순서로 자리를 나눈다. 모두 40비트라 int를 넘으므로 long으로 바꾼 뒤 민다.
        long shiftFace = face;
        long shiftZ = (long)cell.z << CELL_FACE_BITS;
        long shiftY = (long)cell.y << CELL_FACE_BITS + CELL_Z_BITS;
        long shiftX = (long)cell.x << CELL_FACE_BITS + CELL_Z_BITS + CELL_Y_BITS;

        key = shiftX | shiftY | shiftZ | shiftFace;

        return true;
    }
}
