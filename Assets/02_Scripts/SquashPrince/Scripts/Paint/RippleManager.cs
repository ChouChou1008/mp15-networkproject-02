using UnityEngine;

// 잠수한 플레이어가 지나간 자리(점)를 모아 잉크 셰이더(InkRipple.hlsl)에 넘긴다. 셰이더가 점마다 둥근 고리를 그린다.
// 화면에만 보이는 효과이며 칸과 점수는 다루지 않는다. 맵에 하나만 두고, 점은 MapManager의 AddRipple로 받는다.
public class RippleManager : MonoBehaviour
{
    // InkRipple.hlsl의 RIPPLE_MAX_COUNT와 같아야 한다.
    private const int MAX_COUNT = 64;

    private static readonly int POINTS_ID = Shader.PropertyToID("_RipplePoints");
    private static readonly int NORMALS_ID = Shader.PropertyToID("_RippleNormals");
    private static readonly int COUNT_ID = Shader.PropertyToID("_RippleCount");
    private static readonly int TIME_ID = Shader.PropertyToID("_RippleTime");
    private static readonly int SHAPE_ID = Shader.PropertyToID("_RippleShape");
    private static readonly int FADE_ID = Shader.PropertyToID("_RippleFade");

    [Header("고리")]
    [Tooltip("고리가 퍼지는 속도(m/s)")]
    [SerializeField, Range(0.1f, 5f)] private float _ringSpeed = 1.5f;
    [Tooltip("고리의 폭(m)")]
    [SerializeField, Range(0.02f, 1f)] private float _ringWidth = 0.4f;
    [Tooltip("고리가 사라지는 시간(초)")]
    [SerializeField, Range(0.1f, 5f)] private float _ringLife = 1f;
    [Tooltip("고리의 높이. 클수록 뚜렷하다")]
    [SerializeField, Range(0f, 20f)] private float _ringHeight = 8f;

    [Header("보이는 거리")]
    [Tooltip("카메라에서 이 거리(m)까지는 뚜렷하다")]
    [SerializeField, Range(0f, 50f)] private float _fadeStart = 8f;
    [Tooltip("카메라에서 이 거리(m)부터는 보이지 않는다. Fade Start보다 커야 한다")]
    [SerializeField, Range(0.1f, 50f)] private float _fadeEnd = 15f;

    // 셰이더에는 Vector4 배열만 넘길 수 있다. 점의 xyz는 위치, w는 남긴 시각이다.
    private Vector4[] _points = new Vector4[MAX_COUNT];
    private Vector4[] _normals = new Vector4[MAX_COUNT];
    private int _nextIndex;

    private void Awake() => Clear();
    private void Update() => SendToShader();
    private void OnDisable() => Hide();

    // position에 점을 하나 남긴다. normal은 그 면의 바깥 방향이다.
    public void Add(Vector3 position, Vector3 normal)
    {
        // 배열의 끝에 닿으면 처음으로 돌아가 가장 오래된 점부터 덮어쓴다.
        _points[_nextIndex] = new Vector4(position.x, position.y, position.z, Time.time);
        _normals[_nextIndex] = new Vector4(normal.x, normal.y, normal.z, Time.time);

        _nextIndex = ++_nextIndex >= MAX_COUNT ? 0 : _nextIndex;
    }

    // 모든 물결을 지운다.
    public void Clear()
    {
        // 시각을 아주 오래전으로 바꾸면 이미 사라진 점이 된다. 0으로 두면 시작한 직후에 원점에 고리가 보인다.
        for(int i = 0; i < MAX_COUNT; i++)
        {
            _points[i].w = -1000f;
            _normals[i].w = -1000f;
        }
    }

    // 점과 고리의 모습을 셰이더에 넘긴다. 시각이 계속 흐르므로 매 프레임 부른다.
    private void SendToShader()
    {
        Shader.SetGlobalVectorArray(POINTS_ID, _points);
        Shader.SetGlobalVectorArray(NORMALS_ID, _normals);
        Shader.SetGlobalFloat(COUNT_ID, MAX_COUNT);
        Shader.SetGlobalFloat(TIME_ID, Time.time);
        Shader.SetGlobalVector(SHAPE_ID, new Vector4(_ringSpeed, _ringWidth, _ringLife, _ringHeight));
        Shader.SetGlobalVector(FADE_ID, new Vector4(_fadeStart, _fadeEnd, 0f, 0f));

    }

    // 셰이더에 넣은 값은 이 오브젝트가 꺼져도 남으므로, 물결이 없는 상태로 되돌린다.
    private void Hide()
    {
        Shader.SetGlobalFloat(COUNT_ID, 0);
    }
}
