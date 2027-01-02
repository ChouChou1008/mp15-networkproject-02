using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 마우스 입력으로 카메라가 따라가는 기준점(CameraTarget)을 회전시킨다.
// 따라가기, 거리, 벽 충돌은 Cinemachine이 맡는다.
public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private InputActionReference _aimAction;
    [SerializeField] private Transform _cameraTarget;

    [SerializeField] private float _sensitivity = 0.1f;
    [SerializeField] private float _minPitch = -40f;
    [SerializeField] private float _maxPitch = 60f;

    private float _yaw;     // 좌우 각도
    private float _pitch;   // 상하 각도

    public float Yaw => _yaw;

    public override void OnNetworkSpawn()
    {
        Init();
        EnableAim();
        FindCinemachineCamera();
    }

    // 몸이 회전한 뒤에 기준점을 돌리기 위해 LateUpdate를 쓴다.
    private void LateUpdate()
    {
        UpdateAngles();
        RotateTarget();
    }

    public override void OnNetworkDespawn() => DisableAim();

    private void FindCinemachineCamera()
    {
        if(!IsOwner) return;
        CinemachineCamera cam = FindFirstObjectByType<CinemachineCamera>();
        cam.Follow = _cameraTarget;
    }

    private void EnableAim()
    {
        if(!IsOwner) return;
        
        // _aimAction의 액션을 켠다.
        _aimAction.action.Enable();
        // 커서를 화면 중앙에 잠그고 보이지 않게 한다.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void DisableAim()
    {
        if(!IsOwner) return;

        // _aimAction의 액션을 끈다.
        _aimAction.action.Disable();
        // 다른 화면에서 마우스를 쓸 수 있도록 커서 잠금을 풀고 보이게 한다.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void UpdateAngles()
    {
        if(!IsOwner) return;

        // _aimAction에서 이번 프레임의 마우스 이동량(Vector2)을 읽는다.
        Vector2 mouseDelta = _aimAction.action.ReadValue<Vector2>();
        // 이동량에 _sensitivity를 곱한다.
        mouseDelta *= _sensitivity;
        // 가로 이동량을 _yaw에 더한다.
        _yaw += mouseDelta.x;
        // 세로 이동량을 _pitch에 반영한다. 마우스를 위로 움직이면 위를 봐야 한다.
        _pitch -= mouseDelta.y;
        // 카메라가 뒤집히지 않도록 _pitch를 _minPitch와 _maxPitch 사이로 제한한다.
        if (_pitch > _maxPitch) _pitch = _maxPitch;
        if (_pitch < _minPitch) _pitch = _minPitch;
    }

    private void RotateTarget()
    {
        if(!IsOwner) return;

        // _pitch와 _yaw로 회전값(Quaternion)을 만든다.
        Quaternion target = Quaternion.Euler(_pitch, _yaw, 0.0f);
        // 부모인 플레이어의 회전이 더해지지 않도록, _cameraTarget의 월드 회전에 넣는다.
        Vector3 eulerAngles = target.eulerAngles;
        _cameraTarget.rotation =  Quaternion.Euler(eulerAngles);
    }

    private void Init()
    {
        if(!IsOwner) return;

        // 시작할 때 플레이어가 보던 방향을 유지하도록, 현재 Y 회전 각도를 _yaw에 넣는다.
        _yaw = transform.rotation.eulerAngles.y;
    }
}
