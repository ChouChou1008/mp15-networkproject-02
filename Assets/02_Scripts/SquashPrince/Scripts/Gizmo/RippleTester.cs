using UnityEngine;
using UnityEngine.InputSystem;

// 가상의 플레이어를 원을 따라 움직여 잠수 잔물결의 모습과 부담을 확인한다. 디버그용이며 게임 동작에는 쓰지 않는다.
// 빈 오브젝트를 잉크가 칠해진 면 위에 놓고 Play한 뒤 Space 키로 켜고 끈다.
// 오브젝트의 아래쪽(-Y)에 있는 면에 물결을 만들므로, 돌려 놓으면 벽도 시험할 수 있다.
public class RippleTester : MonoBehaviour
{
    // InkRipple.hlsl의 RIPPLE_MAX_COUNT와 같아야 한다.
    private const int MAX_COUNT = 64;

    [Header("움직임")]
    [Tooltip("가상의 플레이어 수")]
    [SerializeField, Range(1, 8)] private int _swimmerCount = 8;
    [Tooltip("헤엄치는 속도(m/s)")]
    [SerializeField, Range(0f, 15f)] private float _swimSpeed = 6f;
    [Tooltip("가장 바깥쪽 플레이어가 도는 원의 반지름(m)")]
    [SerializeField, Range(0.5f, 10f)] private float _areaRadius = 4f;
    [Tooltip("이 거리(m)를 움직일 때마다 점을 하나 남긴다")]
    [SerializeField, Range(0.1f, 3f)] private float _spacing = 0.8f;

    [Header("고리")]
    [Tooltip("셰이더에 넘길 점의 최대 개수. 줄이면 가벼워지지만 고리가 일찍 끊길 수 있다")]
    [SerializeField, Range(1, MAX_COUNT)] private int _pointCount = MAX_COUNT;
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
    [Tooltip("카메라에서 이 거리(m)부터는 보이지 않는다")]
    [SerializeField, Range(0.1f, 50f)] private float _fadeEnd = 15f;

#if UNITY_EDITOR
    private const float FRAME_SMOOTHING = 0.05f;    // 낮을수록 표시하는 프레임 시간이 천천히 바뀐다.
    private const float RAY_HEIGHT = 1f;            // 면을 찾는 레이를 쏘기 시작하는 높이(m)
    private const float RAY_LENGTH = 3f;

    private static readonly int POINTS_ID = Shader.PropertyToID("_RipplePoints");
    private static readonly int NORMALS_ID = Shader.PropertyToID("_RippleNormals");
    private static readonly int COUNT_ID = Shader.PropertyToID("_RippleCount");
    private static readonly int TIME_ID = Shader.PropertyToID("_RippleTime");
    private static readonly int SHAPE_ID = Shader.PropertyToID("_RippleShape");
    private static readonly int FADE_ID = Shader.PropertyToID("_RippleFade");

    // 셰이더에 넘기는 배열의 길이는 처음 넘길 때 정해지므로, 항상 최대 길이로 넘긴다.
    private readonly Vector4[] _points = new Vector4[MAX_COUNT];
    private readonly Vector4[] _normals = new Vector4[MAX_COUNT];
    private int _nextIndex;
    private float _swimDistance;
    private float _lastDropDistance;
    private bool _isRunning;
    private float _frameTime;

    private void Update()
    {
        Toggle();
        Swim();
        SendToShader();

        _frameTime = Mathf.Lerp(_frameTime, Time.unscaledDeltaTime, FRAME_SMOOTHING);
    }

    // 셰이더에 넣은 값은 Play를 멈춰도 남으므로, 물결이 없는 상태로 되돌린다.
    private void OnDisable() => Shader.SetGlobalFloat(COUNT_ID, 0f);

    private void OnGUI()
    {
        string state = _isRunning ? "켜짐" : "꺼짐";

        GUI.Box(new Rect(10f, 110f, 280f, 90f), "RippleTester (Space)");
        GUI.Label(new Rect(20f, 135f, 260f, 60f), $"{state} / 플레이어 {_swimmerCount}명\n보이는 점 {CountAlive()}개 / 최대 {_pointCount}개\n프레임 시간 {_frameTime * 1000f:F1}ms");
    }

    private void Toggle()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.spaceKey.wasPressedThisFrame) return;

        _isRunning = !_isRunning;
        ClearPoints();
    }

    // 이미 사라진 시각을 넣어 모든 점을 지운다.
    private void ClearPoints()
    {
        for (int i = 0; i < MAX_COUNT; i++)
        {
            _points[i] = new Vector4(0f, 0f, 0f, -1000f);
        }

        _nextIndex = 0;
    }

    // 모두 같은 속도로 움직이므로, 한 명이 움직인 거리만 재서 함께 점을 남긴다.
    private void Swim()
    {
        if (!_isRunning) return;

        _swimDistance += _swimSpeed * Time.deltaTime;
        if (_swimDistance - _lastDropDistance < _spacing) return;

        _lastDropDistance = _swimDistance;

        for (int i = 0; i < _swimmerCount; i++)
        {
            DropPoint(i);
        }
    }

    private void DropPoint(int swimmerIndex)
    {
        // 안쪽부터 바깥쪽까지 서로 다른 원을 돌고, 이웃끼리 반대로 돈다.
        float circleRadius = _areaRadius * (swimmerIndex + 1) / _swimmerCount;
        float direction = swimmerIndex % 2 == 0 ? 1f : -1f;
        float angle = direction * _swimDistance / circleRadius + swimmerIndex;

        Vector3 localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * circleRadius;
        Vector3 origin = transform.position + transform.rotation * localPosition + transform.up * RAY_HEIGHT;
        if (!Physics.Raycast(origin, -transform.up, out RaycastHit hit, RAY_LENGTH, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

        // 배열이 꽉 차면 가장 오래된 점부터 덮어쓴다.
        _nextIndex %= _pointCount;
        _points[_nextIndex] = new Vector4(hit.point.x, hit.point.y, hit.point.z, Time.time);
        _normals[_nextIndex] = hit.normal;
        _nextIndex++;
    }

    private void SendToShader()
    {
        Shader.SetGlobalVectorArray(POINTS_ID, _points);
        Shader.SetGlobalVectorArray(NORMALS_ID, _normals);
        Shader.SetGlobalFloat(COUNT_ID, _isRunning ? _pointCount : 0f);
        Shader.SetGlobalFloat(TIME_ID, Time.time);
        Shader.SetGlobalVector(SHAPE_ID, new Vector4(_ringSpeed, _ringWidth, _ringLife, _ringHeight));
        // 두 거리가 같거나 뒤집히면 서서히 사라지는 계산을 할 수 없으므로, 끝 거리를 조금이라도 멀게 한다.
        Shader.SetGlobalVector(FADE_ID, new Vector4(_fadeStart, Mathf.Max(_fadeEnd, _fadeStart + 0.01f), 0f, 0f));
    }

    private int CountAlive()
    {
        if (!_isRunning) return 0;

        int count = 0;
        for (int i = 0; i < _pointCount; i++)
        {
            if (Time.time - _points[i].w < _ringLife) count++;
        }

        return count;
    }
#endif
}
