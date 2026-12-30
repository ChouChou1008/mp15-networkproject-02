using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 롤러 무기. 누르면 휘두르고, 계속 누르고 있으면 굴린다.
// 입력과 잉크 소모는 쏜 사람(Owner)이, 피해와 칠하기는 방장(Server)이 맡는다.
public class Roller : NetworkBehaviour
{
    [Header("연결")]
    [SerializeField] private InputActionReference _inputKey;
    [SerializeField] private RollerBullet _bullet;
    [SerializeField] private Transform _muzzle; // 휘두를 때 덩어리가 나오는 위치
    [SerializeField] private Transform _rollPoint; // 굴리는 롤러의 가운데. 바닥 가까이에 둔다

    [Header("휘두르기")]
    [SerializeField] private float _swingLikAmount;
    [SerializeField] private float _swingReadyTime; // 누른 뒤 덩어리가 나갈 때까지의 준비 시간(초)
    [SerializeField] private float _swingEndTime; // 덩어리가 나간 뒤 다음 행동까지의 시간(초)
    [SerializeField, Min(2)] private int _bulletCount = 5;
    [SerializeField] private float _horizontalAngle; // 지상에서 좌우로 퍼지는 전체 각도
    [SerializeField] private float _verticalAngle; // 공중에서 위아래로 퍼지는 전체 각도
    [SerializeField] private float _maxDamage; // 바로 앞에서 맞았을 때의 피해
    [SerializeField] private float _minDamage; // _damageRange 이상 날아가 맞았을 때의 피해
    [SerializeField, Min(0.1f)] private float _damageRange = 5f; // 피해가 줄어드는 거리(m)

    [Header("굴리기")]
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private LayerMask _playerLayer;
    [SerializeField] private Vector3 _contactSize; // 접촉 피해를 검사할 상자의 크기
    [SerializeField] private float _rollWidth; // 롤러의 폭(m)
    [SerializeField, Min(0.1f)] private float _paintRadius = 0.5f; // 이만큼 움직일 때마다 칠한다(m)
    [SerializeField] private float _groundCheckDistance;
    [SerializeField] private float _rollLikAmount; // _paintRadius만큼 움직일 때마다 쓰는 잉크
    [SerializeField] private float _rollDamage;
    [SerializeField] private float _rollMoveSpeedRate; // 굴리는 동안의 이동 속도 배율

    // 굴리는 중인지. 방장도 알아야 판정할 수 있어서 공유한다. 입력을 받는 Owner만 바꾼다.
    private readonly NetworkVariable<bool> _isRolling = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private readonly HashSet<Playerhealth> _rollHitTargets = new HashSet<Playerhealth>(); // 이번 굴리기에 이미 맞은 대상 (방장만 사용)
    private LikTank _likTank;
    private Vector3 _lastLikPosition; // 마지막으로 잉크를 쓴 위치 (Owner만 사용)
    private Vector3 _lastPaintPosition; // 마지막으로 칠한 위치 (방장만 사용)
    private bool _isSwinging; // 준비 동작부터 휘두르기가 끝날 때까지 true (Owner만 사용)

    // 플레이어 파트가 이동 속도를 정할 때 읽는다.
    public bool IsRolling => _isRolling.Value;
    public float RollMoveSpeedRate => _rollMoveSpeedRate;

    public override void OnNetworkSpawn()
    {
        BindRollingEvent();

        if (!IsOwner) return;
        CacheComponent();
        ActivateInputAction();
    }

    public override void OnNetworkDespawn()
    {
        UnbindRollingEvent();

        if (!IsOwner) return;
        DeactivateInputAction();
    }

    private void Update()
    {
        HandleInput();
        JudgeRoll();
    }

    // ───────── Owner: 입력과 잉크 ─────────

    private void HandleInput()
    {
        if (!IsOwner) return;
        // TODO 2: 굴리는 중이면 UpdateRoll을 부르고 끝낸다.
        // TODO 3: 키를 누르고 있지 않으면 끝낸다.
        // TODO 4: StartSwing을 부른다.
    }

    private void StartSwing()
    {
        // TODO 1: 이미 휘두르는 중이면 끝낸다.
        // TODO 2: 잉크(_swingLikAmount)를 쓴다. 부족하면 끝낸다.
        // TODO 3: SwingRoutine 코루틴을 시작한다.
    }

    // 준비 -> 휘두르기 -> 마무리 -> (계속 누르고 있으면) 굴리기
    private IEnumerator SwingRoutine()
    {
        // TODO 1: _isSwinging을 켠다.
        // TODO 2: _swingReadyTime만큼 기다린다.
        // TODO 3: 바닥이 있는지 TryGetGround로 확인하고 ShowSwingRpc를 부른다. 바닥이 없으면 세로이다.
        // TODO 4: _swingEndTime만큼 기다린 뒤 _isSwinging을 끈다.
        // TODO 5: 키를 아직 누르고 있고 바닥이 있으면 StartRoll을 부른다. 기다리는 동안 바뀌었을 수 있으니 바닥을 다시 확인한다.
        yield break; // TODO를 구현하면 지운다.
    }

    private void StartRoll()
    {
        // TODO 1: _lastLikPosition을 _rollPoint의 지금 위치로 정한다.
        // TODO 2: _isRolling의 값을 true로 바꾼다.
    }

    private void StopRoll()
    {
        // TODO: _isRolling의 값을 false로 바꾼다.
    }

    // 굴리는 동안 매 프레임 불린다. 그만 굴릴 조건을 확인하고 잉크를 쓴다.
    private void UpdateRoll()
    {
        // TODO 1: 키를 뗐으면 StopRoll을 부르고 끝낸다.
        // TODO 2: 바닥이 없으면(점프) StopRoll을 부르고, StartSwing으로 휘두르기로 바꾼 뒤 끝낸다.
        // TODO 3: _lastLikPosition에서 _paintRadius만큼 움직이지 않았으면 끝낸다.
        // TODO 4: _lastLikPosition을 지금 위치로 바꾼다.
        // TODO 5: 잉크(_rollLikAmount)를 쓴다. 부족하면 StopRoll을 부른다.
    }

    // ───────── 모두: 휘두르기 보여주기 ─────────

    // 모든 화면에 덩어리를 만든다. 방장 화면의 덩어리만 판정한다.
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowSwingRpc(bool isVertical)
    {
        // TODO 1: 이번 휘두르기에 맞은 대상을 담을 HashSet<Playerhealth>를 하나 만든다. 모든 덩어리가 함께 쓴다.
        // TODO 2: isVertical에 따라 전체 각도(_verticalAngle, _horizontalAngle)를 고른다.
        // TODO 3: _bulletCount만큼 반복하며
        //   3-1: 이번 덩어리의 각도를 구한다. 첫 번째는 -전체/2, 마지막은 +전체/2이다.
        //   3-2: _muzzle의 회전에 그 각도를 더한다. 세로는 X축, 가로는 Y축으로 돌린다.
        //   3-3: 덩어리를 만들고 Setup을 부른다. 판정 여부에는 IsServer를 넣는다.
    }

    // ───────── 방장: 판정 ─────────

    // RollerBullet이 부딪혔을 때 부른다. 방장의 덩어리만 부른다. distance는 날아간 거리(m)이다.
    public void Hit(Collider other, Vector3 position, Vector3 normal, float distance, HashSet<Playerhealth> hitTargets)
    {
        // TODO 1: other에 Playerhealth가 있으면
        //   1-1: distance에 따라 _maxDamage와 _minDamage 사이의 피해를 구한다.
        //   1-2: DamagePlayer를 부르고 끝낸다.
        // TODO 2: 없으면 지형이므로 Paint를 부른다. 원으로 칠하므로 start와 end가 같다.
    }

    // 굴리는 동안 방장에서만 매 프레임 판정한다.
    private void JudgeRoll()
    {
        // TODO 1: 방장이 아니거나 굴리는 중이 아니면 끝낸다.
        // TODO 2: DamageContacts와 PaintRollPath를 부른다.
    }

    private void DamageContacts()
    {
        // TODO 1: Physics.OverlapBox로 _rollPoint 주변의 _playerLayer를 찾는다. 상자 크기는 절반을 넣어야 한다.
        // TODO 2: 찾은 것 중 Playerhealth가 있으면 _rollDamage와 _rollHitTargets로 DamagePlayer를 부른다.
    }

    private void PaintRollPath()
    {
        // TODO 1: TryGetGround로 바닥을 찾는다. 없으면 끝낸다.
        // TODO 2: 마지막으로 칠한 위치에서 지금 위치까지의 거리가 _paintRadius 이상인 동안 반복한다.
        //   2-1: _lastPaintPosition을 지금 위치 쪽으로 _paintRadius만큼 옮긴다.
        //   2-2: 옮긴 위치를 가운데로 하는 롤러의 왼쪽 끝과 오른쪽 끝을 구해 Paint를 부른다.
        // 주의: 비교하는 두 위치는 같은 기준이어야 한다. HandleRollingChanged에서 정한 시작 위치와도 맞춘다.
    }

    // 휘두르기와 굴리기가 함께 쓴다. hitTargets에 이미 있는 대상은 다시 맞지 않는다.
    private void DamagePlayer(Playerhealth target, float damage, HashSet<Playerhealth> hitTargets)
    {
        // TODO 1: 자기 자신이면 끝낸다. (OwnerClientId 비교)
        // TODO 2: hitTargets에 넣는다. 이미 들어 있으면 끝낸다.
        // TODO 3: target에 피해를 준다.
        // TODO: [합칠 때] 팀 정보가 생기면 아군도 제외한다.
    }

    private void Paint(Vector3 start, Vector3 end, Vector3 normal)
    {
#if UNITY_EDITOR
        Debug.Log($"방장 칠하기: {start} ~ {end} / {normal} / 반지름 {_paintRadius}");
#endif
        // TODO: [합칠 때] MapManager.Instance.Paint를 부른다. 팀이 필요하다.
    }

    // ───────── 공통 ─────────

    // _rollPoint 아래에 바닥이 있으면 true. 바닥의 위치와 방향은 hit에 담긴다.
    private bool TryGetGround(out RaycastHit hit)
    {
        // TODO: _rollPoint에서 아래로 _groundCheckDistance만큼 _groundLayer에 레이를 쏜 결과를 돌려준다.
        hit = default; // TODO를 구현하면 아래 줄과 함께 지운다.
        return false;
    }

    // _isRolling이 바뀌면 모든 플레이어에서 불린다.
    private void HandleRollingChanged(bool previous, bool current)
    {
        // TODO 1: 방장이 아니거나 굴리기를 멈춘 것이면 끝낸다.
        // TODO 2: 새로 굴리기 시작했으므로 _rollHitTargets를 비우고 _lastPaintPosition의 시작 위치를 정한다.
    }

    private void BindRollingEvent() => _isRolling.OnValueChanged += HandleRollingChanged;

    private void UnbindRollingEvent() => _isRolling.OnValueChanged -= HandleRollingChanged;

    private void ActivateInputAction() => _inputKey.action.Enable();

    private void DeactivateInputAction() => _inputKey.action.Disable();

    private void CacheComponent()
    {
        _likTank = GetComponentInParent<LikTank>();
    }
}
