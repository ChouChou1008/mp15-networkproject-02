using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// InkField가 만든 칸을 Scene 뷰에 그려 눈으로 확인한다. 디버그용이며 게임 동작에는 쓰지 않는다.
// 아무 오브젝트에나 붙이고, Play 중에 그 오브젝트를 선택하면 보인다.
public class InkFieldGizmo : MonoBehaviour
{
    [Tooltip("아직 칠하지 않은 칸")]
    [SerializeField] private Color _emptyColor = new Color(1f, 1f, 1f, 0.4f);
    [Tooltip("점수에 넣지 않는, 아직 칠하지 않은 칸")]
    [SerializeField] private Color _noScoreColor = new Color(1f, 0.9f, 0f, 0.6f);
    [SerializeField] private Color _redColor = new Color(1f, 0.1f, 0.1f, 0.8f);
    [SerializeField] private Color _blueColor = new Color(0.1f, 0.3f, 1f, 0.8f);

#if UNITY_EDITOR
    private const float CELL_FILL = 0.9f;       // 칸 사이가 구분되게 조금 작게 그린다.
    private const float CELL_THICKNESS = 0.02f;

    private static readonly Vector3[] FACE_NORMALS =
    {
        Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back
    };

    private readonly Dictionary<long, Vector3> _positions = new Dictionary<long, Vector3>(); // 칸 번호 -> 그릴 위치
    private Dictionary<long, Team> _cells;
    private HashSet<long> _noScoreKeys;
    private FieldGrid _grid;
    private float _cellSize;
    private float _inset;
    private int _yBits;
    private int _zBits;
    private int _faceBits;

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;
        if (_grid == null && !TryLoad()) return;

        foreach (KeyValuePair<long, Team> cell in _cells)
        {
            int face = (int)(cell.Key & GetMask(_faceBits));
            Vector3 normal = FACE_NORMALS[face];

            if (!_positions.TryGetValue(cell.Key, out Vector3 position))
            {
                position = FindSurface(cell.Key, normal);
                _positions[cell.Key] = position;
            }

            Gizmos.color = GetColor(cell.Key, cell.Value);
            Gizmos.DrawCube(position, GetSize(normal));
        }
    }

    // 게임 코드를 public으로 열지 않도록 리플렉션으로 읽는다. InkField나 FieldGrid의 필드 이름을 바꾸면 여기도 바꿔야 한다.
    private bool TryLoad()
    {
        InkField field = FindFirstObjectByType<InkField>();
        if (field == null) return false;

        _grid = (FieldGrid)GetValue(field, "_grid");
        if (_grid == null) return false;

        _cells = (Dictionary<long, Team>)GetValue(field, "_cells");
        _noScoreKeys = (HashSet<long>)GetValue(field, "_noScoreKeys");

        _cellSize = (float)GetValue(_grid, "_cellSize");
        _inset = (float)GetConstant("SURFACE_INSET") * _cellSize;
        _yBits = (int)GetConstant("CELL_Y_BITS");
        _zBits = (int)GetConstant("CELL_Z_BITS");
        _faceBits = (int)GetConstant("CELL_FACE_BITS");

        return true;
    }

    private static object GetValue(object target, string fieldName)
    {
        return target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static object GetConstant(string constantName)
    {
        return typeof(FieldGrid).GetField(constantName, BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
    }

    // 칸은 실제 면의 높이를 모르므로, 칸의 가운데에서 짧은 레이를 쏴 면 위의 위치를 찾는다. 못 찾으면 칸의 가운데에 그린다.
    private Vector3 FindSurface(long key, Vector3 normal)
    {
        Vector3 center = _grid.GetCellCenter(Unpack(key));
        Vector3 start = center + normal * (_cellSize * 0.5f + _inset + CELL_THICKNESS);
        float length = _cellSize + CELL_THICKNESS * 2f;

        if (Physics.Raycast(start, -normal, out RaycastHit hit, length, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.point + normal * CELL_THICKNESS;
        }

        return center;
    }

    // FieldGrid.TryPack을 거꾸로 한다. 아래부터 방향, Z, Y, X 순서이다.
    private Vector3Int Unpack(long key)
    {
        int z = (int)((key >> _faceBits) & GetMask(_zBits));
        int y = (int)((key >> (_faceBits + _zBits)) & GetMask(_yBits));
        int x = (int)(key >> (_faceBits + _zBits + _yBits));

        return new Vector3Int(x, y, z);
    }

    private static long GetMask(int bits) => (1L << bits) - 1;

    // 면을 따라 넓고, 면의 방향으로는 얇은 네모
    private Vector3 GetSize(Vector3 normal)
    {
        Vector3 size = Vector3.one * (_cellSize * CELL_FILL);

        if (normal.x != 0f) size.x = CELL_THICKNESS;
        else if (normal.y != 0f) size.y = CELL_THICKNESS;
        else size.z = CELL_THICKNESS;

        return size;
    }

    private Color GetColor(long key, Team team)
    {
        if (team == Team.Red) return _redColor;
        if (team == Team.Blue) return _blueColor;

        return _noScoreKeys.Contains(key) ? _noScoreColor : _emptyColor;
    }
#endif
}
