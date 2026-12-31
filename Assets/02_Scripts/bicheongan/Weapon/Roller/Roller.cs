using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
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
    [SerializeField] private float _swingDamage;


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
    private bool _isRollReserved; // 휘두르기가 끝나면 굴릴지. 마지막 명령이 가로 공격이면 true (Owner만 사용)
    private bool _isVerticalMode; // 키를 누르면 세로로 공격할지. 플레이어가 정한다 (Owner만 사용)

    private Team _team = Team.Blue;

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

    // ───────── Owner: 플레이어가 정하는 공격 방식 ─────────

    // 플레이어가 자기 상태에 따라 부른다. 롤러는 왜 바뀌었는지 모른다. 매 프레임 불러도 된다.
    public void SetVerticalMode(bool isVertical)
    {
        // TODO: 받은 값을 _isVerticalMode에 저장한다.
        _isVerticalMode = isVertical;
    }

    // ───────── Owner: 공격 ─────────

    // 가로로 휘두르고, 계속 부르고 있으면 휘두른 뒤 굴린다. 누르는 동안 매 프레임 불러도 된다.
    private void HorizontalAttack()
    {
        // TODO 1: Owner가 아니거나 이미 굴리는 중이면 끝낸다.
        if(!IsOwner) return;
        if (_isRolling.Value == true) return;
        // TODO 2: _isRollReserved를 켠다.
        _isRollReserved = true;
        // TODO 3: 가로로 StartSwing을 부른다.
        StartSwing(false);
    }

    // 세로로 휘두른다. 굴리는 중이면 멈추고 휘두른다. 누르는 동안 매 프레임 불러도 된다.
    private void VerticalAttack()
    {
        // TODO 1: Owner가 아니면 끝낸다.
        if (!IsOwner) return;
        // TODO 2: _isRollReserved를 끈다.
        _isRollReserved = false;
        // TODO 3: 굴리는 중이면 StopRoll을 부른다.
        if(_isRolling.Value == true)
        {
            StopRoll();
        }
        // TODO 4: 세로로 StartSwing을 부른다.
        StartSwing(true);
    }

    // 키를 뗐을 때 부른다. 이미 시작한 휘두르기는 끝까지 한다.
    private void StopAttack()
    {
        // TODO 1: Owner가 아니면 끝낸다.
        if(!IsOwner) return;
        // TODO 2: _isRollReserved를 끈다.
        _isRollReserved = false;
        // TODO 3: 굴리는 중이면 StopRoll을 부른다.
        if(_isRolling.Value == true)
        {
            StopRoll();
        }
    }

    // ───────── Owner: 휘두르기와 굴리기, 잉크 ─────────

    // 키를 읽고, 플레이어가 정한 방식으로 공격한다.
    private void HandleInput()
    {
        if (!IsOwner) return;
        // TODO 1: 키를 누르고 있지 않으면 StopAttack을 부르고 끝낸다.
        if(!_inputKey.action.IsPressed())
        {
            StopAttack();
            return;
        }
        // TODO 2: _isVerticalMode가 켜져 있으면 VerticalAttack을 부르고 끝낸다. 굴리다 점프한 경우도 여기서 처리된다.
        if(_isVerticalMode == true)
        {
            VerticalAttack();
            return;
        }
        // TODO 3: 굴리는 중이면 UpdateRoll을 부르고 끝낸다.
        if(_isRolling.Value == true)
        {
            UpdateRoll();
            return;
        }
        // TODO 4: HorizontalAttack을 부른다.
        HorizontalAttack();
    }

    // TODO: [구조 변경] 세로인지(bool isVertical)를 매개변수로 받아 SwingRoutine에 넘긴다.
    private void StartSwing(bool isVertical)
    {
        // TODO 1: 이미 휘두르는 중이면 끝낸다.
        if (_isSwinging) return;
        // TODO 2: 잉크(_swingLikAmount)를 쓴다. 부족하면 끝낸다.
        if (!_likTank.UseLik(_swingLikAmount)) return;
        // TODO 3: SwingRoutine 코루틴을 시작한다.
        StartCoroutine(SwingRoutine(isVertical));
    }

    // 준비 -> 휘두르기 -> 마무리 -> (계속 누르고 있으면) 굴리기
    // TODO: [구조 변경] 세로인지(bool isVertical)를 매개변수로 받는다. 방향은 시작할 때 정해지고 도중에 바뀌지 않는다.
    private IEnumerator SwingRoutine(bool isVertical)
    {
        // TODO 1: _isSwinging을 켠다.
        _isSwinging = true;
        // TODO 2: _swingReadyTime만큼 기다린다.
        yield return new WaitForSeconds(_swingReadyTime);
        // TODO 3: 받은 방향으로 ShowSwingRpc를 부른다.
        ShowSwingRpc(isVertical);
        // TODO 4: _swingEndTime만큼 기다린 뒤 _isSwinging을 끈다.
        yield return new WaitForSeconds(_swingEndTime);
        _isSwinging = false;
        
        // TODO 5: _isRollReserved가 켜져 있으면 StartRoll을 부른다.
        if(_isRollReserved == true)
        {
            StartRoll();
        }
    }

    private void StartRoll()
    {
        // TODO 1: _lastLikPosition을 _rollPoint의 지금 위치로 정한다.
        _lastLikPosition = _rollPoint.position;
        // TODO 2: _isRolling의 값을 true로 바꾼다.
        _isRolling.Value = true;
    }

    private void StopRoll()
    {
        // TODO: _isRolling의 값을 false로 바꾼다.
        _isRolling.Value = false;
    }

    // 굴리는 동안 매 프레임 불린다. 움직인 만큼 잉크를 쓰고, 부족하면 멈춘다.
    private void UpdateRoll()
    {
        // TODO 2: _lastLikPosition에서 _paintRadius만큼 움직이지 않았으면 끝낸다.
        if (Vector3.Distance(_rollPoint.position, _lastLikPosition) < _paintRadius) return;
        // TODO 3: _lastLikPosition을 지금 위치로 바꾼다.
        _lastLikPosition = _rollPoint.position;
        // TODO 4: 잉크(_rollLikAmount)를 쓴다. 부족하면 StopRoll을 부른다.
        if (!_likTank.UseLik(_rollLikAmount))
        {
            StopRoll();
            return;
        }
    }

    // ───────── 모두: 휘두르기 보여주기 ─────────

    // 모든 화면에 덩어리를 만든다. 방장 화면의 덩어리만 판정한다.
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowSwingRpc(bool isVertical)
    {
#if UNITY_EDITOR
        Debug.Log($"판정: {isVertical}");
#endif
        // TODO 1: 이번 휘두르기에 맞은 대상을 담을 HashSet<Playerhealth>를 하나 만든다. 모든 덩어리가 함께 쓴다.
        HashSet<Playerhealth> hitPlayer = new HashSet<Playerhealth>();
        // TODO 2: isVertical 에 따라 전체 각도(_verticalAngle, _horizontalAngle)를 고른다.
        float total = isVertical ? _verticalAngle : _horizontalAngle;

        // TODO 3: _bulletCount만큼 반복하며
        for (int i = 0; i < _bulletCount; i++)
        {
            //   3-1: 이번 덩어리의 각도를 구한다. 첫 번째는 -전체/2, 마지막은 +전체/2이다.
            float result = (-total/2) +  (total / (_bulletCount - 1)* i);
            //   3-2: _muzzle의 회전에 그 각도를 더한다. 세로는 X축, 가로는 Y축으로 돌린다.
            Quaternion offer = isVertical ?  Quaternion.Euler(result, 0,0) :  Quaternion.Euler(0, result, 0);
            Quaternion set = _muzzle.rotation * offer;
            //   3-3: 덩어리를 만들고 Setup을 부른다. 판정 여부에는 IsServer를 넣는다.
            RollerBullet bullet = Instantiate(_bullet, _muzzle.position, set);
            bullet.Setup(this, IsServer, hitPlayer);
        }

    }

    // ───────── 방장: 판정 ─────────

    // RollerBullet이 부딪혔을 때 부른다. 방장의 덩어리만 부른다. 
    public void Hit(Collider other, Vector3 position, Vector3 normal, HashSet<Playerhealth> hitTargets)
    {
        // TODO 1: other에 Playerhealth가 있으면 _swingDamage와 hitTargets로 DamagePlayer를 부르고 끝낸다.
        if (other.TryGetComponent(out Playerhealth health))
        {
            DamagePlayer(health, _swingDamage, hitTargets);
            return;
        }
        // TODO 2: 없으면 지형이므로 Paint를 부른다. 원으로 칠하므로 start와 end가 같다.
        Paint(position, position, normal);
    }

    // 굴리는 동안 방장에서만 매 프레임 판정한다.
    private void JudgeRoll()
    {
        // TODO 1: 방장이 아니거나 굴리는 중이 아니면 끝낸다.
        if(!IsServer) return;
        if (_isRolling.Value == false) return;
        // TODO 2: DamageContacts와 PaintRollPath를 부른다.
        DamageContacts();
        PaintRollPath();
    }

    private void DamageContacts()
    {
        // TODO 1: Physics.OverlapBox로 _rollPoint 주변의 _playerLayer를 찾는다. 상자 크기는 절반을 넣어야 한다.
        Collider[] player = Physics.OverlapBox(_rollPoint.position, _contactSize/2,_rollPoint.rotation , _playerLayer);
        // TODO 2: 찾은 것 중 Playerhealth가 있으면 _rollDamage와 _rollHitTargets로 DamagePlayer를 부른다.
        foreach(Collider players in player)
        {
            if (players.TryGetComponent(out Playerhealth health))
            {
                DamagePlayer(health, _rollDamage, _rollHitTargets);
            }
        }

    }

    private void PaintRollPath()
    {
        // TODO 1: TryGetGround로 바닥을 찾는다. 없으면 끝낸다.
        if (!TryGetGround(out RaycastHit hit)) return;
        // TODO 2: 마지막으로 칠한 위치에서 지금 위치까지의 거리가 _paintRadius 이상인 동안 반복한다.
        while(Vector3.Distance(_lastPaintPosition, _rollPoint.position) > _paintRadius) 
        {
            //   2-1: _lastPaintPosition을 지금 위치 쪽으로 _paintRadius만큼 옮긴다.
            Vector3 direction = (_rollPoint.position - _lastPaintPosition).normalized;
            _lastPaintPosition += direction * _paintRadius;
            //   2-2: 옮긴 위치를 가운데로 하는 롤러의 왼쪽 끝과 오른쪽 끝을 구해 Paint를 부른다.
            Vector3 set = _lastPaintPosition;
            set.y = hit.point.y; // 공중에 뜨는 것 방지.
            Vector3 left = set - _rollPoint.right * _rollWidth / 2;
            Vector3 right = set + _rollPoint.right * _rollWidth / 2;

            Paint(left, right, hit.normal);
        }
        // 주의: 비교하는 두 위치는 같은 기준이어야 한다. HandleRollingChanged에서 정한 시작 위치와도 맞춘다.
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(_rollPoint.position, _rollPoint.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, _contactSize);
    }

    // 휘두르기와 굴리기가 함께 쓴다. hitTargets에 이미 있는 대상은 다시 맞지 않는다.
    private void DamagePlayer(Playerhealth target, float damage, HashSet<Playerhealth> hitTargets)
    {
        // TODO 1: 자기 자신이면 끝낸다. (OwnerClientId 비교)
        if (target.OwnerClientId == OwnerClientId) return;
        // TODO 2: hitTargets에 넣는다. 이미 들어 있으면 끝낸다.
        bool contains = hitTargets.Contains(target);
        if (contains) return;
        hitTargets.Add(target);
        // TODO 3: target에 피해를 준다.
        target.TakeDamage(damage);
        // TODO: [합칠 때] 팀 정보가 생기면 아군도 제외한다.
    }

    private void Paint(Vector3 start, Vector3 end, Vector3 normal)
    {
#if UNITY_EDITOR
        //Debug.Log($"방장 칠하기: {start} ~ {end} / {normal} / 반지름 {_paintRadius}");
#endif
        // TODO: [합칠 때] MapManager.Instance.Paint를 부른다. 팀이 필요하다.
        MapManager.Instance.Paint(start,end, normal, _paintRadius, _team);
    }

    // ───────── 공통 ─────────

    // _rollPoint 아래에 바닥이 있으면 true. 바닥의 위치와 방향은 hit에 담긴다.
    private bool TryGetGround(out RaycastHit hit)
    {
        // TODO: _rollPoint에서 아래로 _groundCheckDistance만큼 _groundLayer에 레이를 쏜 결과를 돌려준다.
        if(Physics.Raycast(_rollPoint.position,Vector3.down,out hit, _groundCheckDistance, _groundLayer))
        {
            return true;
        }
        return false;
    }

    // _isRolling이 바뀌면 모든 플레이어에서 불린다.
    private void HandleRollingChanged(bool previous, bool current)
    {
        // TODO 1: 방장이 아니거나 굴리기를 멈춘 것이면 끝낸다.
        if (!IsServer || _isRolling.Value == false) return;
        // TODO 2: 새로 굴리기 시작했으므로 _rollHitTargets를 비우고 _lastPaintPosition의 시작 위치를 정한다.
        _rollHitTargets.Clear();
        _lastPaintPosition = _rollPoint.position;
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
