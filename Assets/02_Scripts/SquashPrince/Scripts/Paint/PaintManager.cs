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
    // 이번 경기의 팀 색. MapManager가 정해지면 넣어 준다.
    private Color _alphaColor;
    private Color _bravoColor;

    private void Awake() => Init();
    private void OnDestroy() => Release();

    // 이번 경기의 팀 색을 정한다. 이미 칠한 잉크의 색은 바뀌지 않으므로 경기를 시작하기 전에 부른다.
    public void SetColors(Color alphaColor, Color bravoColor)
    {
        // TODO: 받은 색을 _alphaColor와 _bravoColor에 넣는다.
    }

    // 잉크가 닿은 모든 물체를 칠한다. 맞은 물체만 칠하면 이음새에서 잉크가 끊긴다.
    // 칠한 물체가 하나도 없으면 false이다. 엄폐물에만 맞았을 때 칸도 바꾸지 않기 위해서이다.
    public bool Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        // TODO 1: Physics.OverlapCapsuleNonAlloc으로 범위 안의 콜라이더를 찾는다.
        // TODO 2: _surfaces에 있는 콜라이더만 team에 맞는 색으로 Paint를 부른다. 엄폐물은 _surfaces에 없어 저절로 빠진다.
        // TODO 3: 하나라도 칠했으면 true를 반환한다.
        return false;
    }

    // 화면의 잉크를 모두 지운다.
    public void Clear()
    {
        // TODO: 모든 InkSurface의 Clear를 부른다.
    }

    private void Release()
    {
        // TODO: 모든 InkSurface의 Release를 부른다.
    }

    private void Init()
    {
        // TODO: _paintableRoot 아래의 콜라이더마다 InkSurface를 만들어 _surfaces에 넣는다. 마스크 크기는 _mapData.MaskSize이다. Renderer는 같은 오브젝트에 있다.
    }
}
