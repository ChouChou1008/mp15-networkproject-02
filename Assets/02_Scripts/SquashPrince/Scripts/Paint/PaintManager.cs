using System.Collections.Generic;
using UnityEngine;

// 화면의 잉크를 모두 관리한다. 시작할 때 칠할 물체를 찾아 두므로 물체마다 스크립트를 붙이지 않는다.
public class PaintManager : MonoBehaviour
{
    [SerializeField] private MapData _mapData;
    [Tooltip("이 오브젝트 아래에 있는 물체만 칠할 수 있다. InkField와 같은 것을 넣는다")]
    [SerializeField] private Transform _paintableRoot;
    [Tooltip("캡슐 모양으로 칠하는 브러시 셰이더를 쓰는 머티리얼")]
    [SerializeField] private Material _brushMaterial;

    // 콜라이더 -> 그 물체의 잉크. 범위 안에서 찾은 콜라이더로 바로 꺼내 쓴다.
    private readonly Dictionary<Collider, InkSurface> _surfaces = new Dictionary<Collider, InkSurface>();
    private Collider[] _hitResults = new Collider[20];
    // 이번 경기의 팀 색. MapManager가 정해지면 넣어 준다.
    private Color _redColor;
    private Color _blueColor;

    private void Awake() => Init();
    private void OnDestroy() => Release();

    // 이번 경기의 팀 색을 정한다. 이미 칠한 잉크의 색은 바뀌지 않으므로 경기를 시작하기 전에 부른다.
    public void SetColors(Color redColor, Color blueColor)
    {
        _redColor = redColor;
        _blueColor = blueColor;
    }

    // 잉크가 닿은 모든 물체를 칠한다. 맞은 물체만 칠하면 이음새에서 잉크가 끊긴다.
    // 칠한 물체가 하나도 없으면 false이다. 엄폐물에만 맞았을 때 칸도 바꾸지 않기 위해서이다.
    public bool Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        bool isPainted = false;

        int hitCount = Physics.OverlapCapsuleNonAlloc(start, end, radius, _hitResults);

        // 배열이 꽉 차면 담지 못한 물체가 있을 수 있으므로, 두 배로 늘려 다시 찾는다.
        while(hitCount == _hitResults.Length)
        {
            _hitResults = new Collider[_hitResults.Length * 2];
            hitCount = Physics.OverlapCapsuleNonAlloc(start, end, radius, _hitResults);
        }

        // 엄폐물은 _surfaces에 없어 저절로 빠진다.
        for (int i = 0; i < hitCount; i++)
        {
            if (_surfaces.TryGetValue(_hitResults[i], out InkSurface value))
            {
                switch (team)
                {
                    case Team.Red:
                        value.Paint(start, end, normal, radius, _redColor);
                        break;

                    case Team.Blue:
                        value.Paint(start, end, normal, radius, _blueColor);
                        break;
                }

                isPainted = true;
            }
        }

        return isPainted;
    }

    // 화면의 잉크를 모두 지운다.
    public void Clear()
    {
        foreach(KeyValuePair<Collider, InkSurface> child in _surfaces)
        {
            child.Value.Clear();
        }
    }

    private void Release()
    {
        // InkSurface는 일반 클래스라 OnDestroy가 없으므로 여기서 대신 해제한다.
        foreach (KeyValuePair<Collider, InkSurface> child in _surfaces)
        {
            child.Value.Release();
        }
    }

    private void Init()
    {
        Collider[] colliders = _paintableRoot.GetComponentsInChildren<Collider>();

        foreach (Collider collider in colliders)
        {
            // Renderer가 없으면 칠할 표면이 없으므로 등록하지 않는다.
            if (!collider.TryGetComponent(out Renderer rend)) continue;

            InkSurface surface = new InkSurface(rend, _brushMaterial, _mapData.MaskSize);

            _surfaces.Add(collider, surface);
        }

    }
}
