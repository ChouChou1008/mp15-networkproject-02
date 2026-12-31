using UnityEngine;
using UnityEngine.InputSystem;

// 클릭한 곳을 칠해 잉크와 칸을 눈으로 확인한다. 디버그용이며 게임 동작에는 쓰지 않는다.
// 아무 오브젝트에나 붙이고 Play한다. 왼쪽 클릭은 Red, 오른쪽 클릭은 Blue, R 키는 모두 지우기이다.
// 1 키는 마우스가 가리키는 곳에 잠수 튀김, 2 키는 등장 튀김을 Red 색으로 재생한다. 칠하지는 않는다.
// 3 키는 마우스가 가리키는 곳에서 사망한 것처럼 Red 색으로 터뜨리고 주변을 칠한다.
// 네트워크 없이 확인하려고 MapManager를 거치지 않고 바로 칠한다.
public class PaintClicker : MonoBehaviour
{
    [SerializeField] private PaintManager _paintManager;
    [SerializeField] private InkField _field;
    [Tooltip("클릭한 위치를 찾을 카메라. 비워 두면 MainCamera를 쓴다")]
    [SerializeField] private Camera _camera;
    [SerializeField] private Vector3 _initPos = new Vector3(0f, 15f, -15f);
    [SerializeField] private Vector3 _initRot = new Vector3(45f, 0f, 0f);
    [Tooltip("칠하는 반지름(m)")]
    [SerializeField, Range(0.1f, 5f)] private float _radius = 1f;
    [Header("총알 자국")]
    [Tooltip("카메라가 클릭한 곳을 보는 방향을 총알이 날아온 방향으로 삼아 길쭉하게 칠한다. 끄면 원으로 칠한다")]
    [SerializeField] private bool _isShot = true;
    [Tooltip("늘리는 배율과 각도를 읽을 설정 파일")]
    [SerializeField] private MapData _mapData;
    [Tooltip("총알 자국을 칠할 때와 1, 2, 3 키를 누를 때 튀김을 재생한다. 비워 두면 칠하기만 한다")]
    [SerializeField] private SplashManager _splashManager;
    [Tooltip("3 키로 사망을 흉내 낼 때 칠하는 반지름(m). MapManager의 값과 맞춘다")]
    [SerializeField] private float _deathRadius = 2.5f;

    [Header("색")]
    [SerializeField] private Color _redColor = new Color(0.92f, 1f, 0f);
    [SerializeField] private Color _blueColor = new Color(0.14f, 0f, 0.94f);

#if UNITY_EDITOR
    private Vector3 _lastPoint;

    private void Start() => Init();

    private void Update()
    {
        ClickPaint();
        ClickClear();
        PressDive();
        PressDeath();
    }

    private void ClickPaint()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Team team = Team.None;
        if (mouse.leftButton.isPressed) team = Team.Red;
        else if (mouse.rightButton.isPressed) team = Team.Blue;

        if (team == Team.None) return;

        Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

        // 누르고 있는 동안 같은 자리를 매 프레임 칠하지 않도록, 반지름의 절반만큼 움직였을 때만 칠한다.
        bool isClicked = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
        if (!isClicked && Vector3.Distance(_lastPoint, hit.point) < _radius * 0.5f) return;

        _lastPoint = hit.point;

        Vector3 end = hit.point;
        float radius = _radius;
        if (_isShot) ShotShape.GetStroke(_mapData, hit.point, ray.direction, hit.normal, _radius, out end, out radius);

        // MapManager의 PaintShot처럼 총알 자국일 때만, 엄폐물에 맞아도 튀김이 나오게 한다.
        if (_isShot && _splashManager != null)
        {
            _splashManager.Play(hit.point, hit.normal, radius, team == Team.Red ? _redColor : _blueColor);
        }

        // 엄폐물에만 맞았으면 칸도 바꾸지 않는다.
        if (!_paintManager.Paint(hit.point, end, hit.normal, radius, team)) return;

        _field.Paint(hit.point, end, hit.normal, radius, team);

        Debug.Log($"PaintClicker : Red {_field.GetCount(Team.Red)}칸, Blue {_field.GetCount(Team.Blue)}칸, 전체 {_field.FloorCount}칸");
    }

    private void ClickClear()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.rKey.wasPressedThisFrame) return;

        _paintManager.Clear();
        _field.Clear();
    }

    private void PressDive()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        if (mouse == null || keyboard == null || _splashManager == null) return;

        bool wasDiving = keyboard.digit2Key.wasPressedThisFrame;
        if (!wasDiving && !keyboard.digit1Key.wasPressedThisFrame) return;

        Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

        _splashManager.PlayDive(hit.point, hit.normal, _redColor, wasDiving);
    }

    private void PressDeath()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;
        if (mouse == null || keyboard == null || _splashManager == null) return;
        if (!keyboard.digit3Key.wasPressedThisFrame) return;

        Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

        _splashManager.PlayBurst(hit.point, _redColor);

        if (!_paintManager.Paint(hit.point, hit.point, hit.normal, _deathRadius, Team.Red)) return;

        _field.Paint(hit.point, hit.point, hit.normal, _deathRadius, Team.Red);
    }

    private void Init()
    {
        if (_camera == null) _camera = Camera.main;

        _camera.transform.position = _initPos;
        _camera.transform.eulerAngles = _initRot;

        _paintManager.SetColors(_redColor, _blueColor);
    }
#endif
}
