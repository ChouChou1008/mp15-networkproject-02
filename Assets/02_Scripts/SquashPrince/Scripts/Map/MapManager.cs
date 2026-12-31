using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

// 다른 팀원이 맵 기능을 쓸 때 부르는 유일한 입구. MapManager.Instance로 부른다.
// 방장이 받은 칠하기 명령을 모두에게 보내고, 방장이 센 점수를 공유한다.
// 씬에 놓은 오브젝트에 NetworkObject와 함께 붙인다.
public class MapManager : NetworkBehaviour
{
    // 지금 열려 있는 맵. 맵 씬이 열리기 전에는 null이므로 Awake에서 읽지 않고 실제로 쓸 때 읽는다.
    // 맵마다 하나씩 있으므로 DontDestroyOnLoad를 쓰지 않는다.
    public static MapManager Instance { get; private set; }

    [SerializeField] private MapData _mapData;
    [SerializeField] private TeamColorData _teamColorData;
    [SerializeField] private InkField _field;
    [SerializeField] private PaintManager _paintManager;
    [SerializeField] private SplashManager _splashManager;
    [SerializeField] private RippleManager _rippleManager;
    [SerializeField] private SpawnZone _redSpawn;
    [SerializeField] private SpawnZone _blueSpawn;

    [Header("사망")]
    [Tooltip("사망한 자리를 칠하는 반지름(m)")]
    [SerializeField] private float _deathRadius = 2.5f;
    [Tooltip("사망한 위치에서 아래로 바닥을 찾는 거리(m). 이보다 높은 공중에서 죽으면 칠하지 않는다")]
    [SerializeField] private float _deathRayLength = 3f;
    [Tooltip("사망했을 때 칠할 바닥의 레이어")]
    [SerializeField] private LayerMask _groundLayer;

    // 칠한 비율(0~100). 방장만 쓰고 모두가 읽는다.
    private readonly NetworkVariable<float> _redScore = new NetworkVariable<float>();
    private readonly NetworkVariable<float> _blueScore = new NetworkVariable<float>();
    // 이번 경기에 뽑힌 색의 번호. x는 Red, y는 Blue이고, 아직 뽑지 않았으면 -1이다.
    // 각자 뽑으면 플레이어마다 색이 달라지므로 방장이 뽑아 번호만 공유한다. 두 색이 함께 바뀌도록 변수 하나에 담는다.
    private readonly NetworkVariable<Vector2Int> _colorIndex = new NetworkVariable<Vector2Int>(new Vector2Int(-1, -1));
    private bool _isPaintEnabled;
    private float _currentTime;

    // 점수가 바뀌었다는 신호. UI는 이 신호를 받으면 GetScore로 값을 읽는다.
    public event Action OnScoreChanged;

    // 팀 색이 정해졌다는 신호. 플레이어, 총알, UI는 이 신호를 받으면 GetTeamColor로 색을 읽는다.
    public event Action OnTeamColorChanged;

    // 모든 플레이어의 맵 준비가 끝났다는 신호. 방장에서만 울린다. 게임 매니저는 이 신호를 받고 경기를 시작한다.
    public event Action OnMapReady;
    // 신호가 울린 뒤에 구독하면 놓치므로, 구독할 때 이 값도 확인한다.
    public bool IsMapReady { get; private set; }

    private void OnEnable() => Instance = this;

    private void OnDisable()
    {
        // 새 맵이 이미 등록했다면 지우지 않는다.
        if (Instance == this) Instance = null;
    }

    public override void OnNetworkSpawn()
    {
        BindScoreEvent();
        BindColorEvent();
        BindLoadEvent();
        BindGameEvent();

        LogSpawn();
    }

    public override void OnNetworkDespawn()
    {
        LogFieldCount();

        UnbindScoreEvent();
        UnbindColorEvent();
        UnbindLoadEvent();
        UnbindGameEvent();
    }

    private void Update() => ShareScore();

    // ───────── 모든 담당이 쓰는 기능 ─────────

    // 이번 경기의 팀 색. 색이 정해지기 전에 부를 수 있으므로 OnTeamColorChanged도 구독한다.
    // 아직 뽑지 않았거나 team이 None이면 흰색이다.
    public Color GetTeamColor(Team team)
    {
        Color result = Color.white;
        if (_colorIndex.Value.x == -1 || _colorIndex.Value.y == -1 || team == Team.None) return result;

        switch(team)
        {
            case Team.Red:
                result = _teamColorData.RedColors[_colorIndex.Value.x];
                break;

            case Team.Blue:
                result = _teamColorData.BlueColors[_colorIndex.Value.y];
                break;
        }

        return result;
    }

    // ───────── 플레이어 담당이 쓰는 기능 ─────────

    // 이 바닥이나 벽이 team의 색인지 알려 준다. true일 때만 잠수하거나 벽을 오른다.
    // 바닥은 발밑으로, 벽은 앞쪽으로 레이를 짧게 쏘고 그 결과(hit)를 그대로 넣는다.
    // 리스폰 구역의 바닥에는 칸이 없으므로, 자기 팀 구역의 바닥이면 칸을 보지 않고 true이다.
    public bool IsPaintedBy(Team team, RaycastHit hit)
    {
        switch (team)
        {
            case Team.Red:
                if (_redSpawn.Contains(hit.point) && FieldGrid.IsFloor(hit.normal)) return true;
                break;
            case Team.Blue:
                if (_blueSpawn.Contains(hit.point) && FieldGrid.IsFloor(hit.normal)) return true;
                break;
        }

        return _field.IsPaintedBy(team, hit);
    }

    // 리스폰할 위치와 바라볼 방향. index는 같은 팀 안에서의 순서(0부터)이다. 자리에 누가 있으면 다음 자리를 준다.
    public Transform GetSpawnPoint(Team team, int index)
    {
        Transform result = null;

        switch (team)
        {
            case Team.Red:
                result = _redSpawn.GetSpawnPoint(index);
                break;
            case Team.Blue:
                result = _blueSpawn.GetSpawnPoint(index);
                break;
        }

        return result;
    }

    // 칠하지 않고 튀김만 모두의 화면에 재생한다. 잠수와 등장처럼 바닥을 칠하지 않는 튀김에 쓴다.
    // 방장이 아니어도 부를 수 있다. 명령이 모두에게 가므로, 튀김을 일으킨 본인만 한 번 부른다.
    // position은 튀김이 나올 위치, normal은 그 면의 바깥 방향이다. wasDiving은 방금까지 잠수 중이었는지이며, false면 잠수, true면 등장 튀김이다.
    public void PlaySplash(Vector3 position, Vector3 normal, Team team, bool wasDiving)
    {
        // 잠수한 본인이 부르므로 방장인지 확인하지 않는다. 여기서 직접 재생하면 부른 사람의 화면에만 나온다.
        PlaySplashRpc(position, normal, team, wasDiving);
    }

    // 잠수한 플레이어가 지나간 자리에 잔물결을 남긴다. RippleEmitter가 부르므로 직접 부르지 않는다.
    // 모두에게 보내지 않고 부른 사람의 화면에만 나온다. normal은 그 면의 바깥 방향이다.
    public void AddRipple(Vector3 position, Vector3 normal)
    {
        _rippleManager.Add(position, normal);
    }

    // ───────── 무기, 체력 담당이 쓰는 기능 ─────────

    // start와 end를 이은 선분에서 radius 안을 team 색으로 칠한다. 두 위치가 같으면 원이 된다.
    // 판정용 총알은 방장에서만 날아가므로 방장만 부른다. 총알이 맞은 hit.point와 hit.normal을 넣는다.
    // 칠하기가 꺼져 있으면 무시한다. 여기서 직접 칠하면 방장만 두 번 칠하게 되므로 명령만 보낸다.
    public void Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        if (!IsServer || !_isPaintEnabled) return;

        PaintRpc(start, end, normal, radius, team, false);
    }

    // 날아온 총알이 맞은 곳을 칠한다. 비스듬히 맞을수록 날아가던 방향으로 길쭉해진다. 방장만 부른다.
    // direction은 총알이 날아가던 방향이다. 롤러처럼 양 끝을 직접 정하는 무기는 Paint를 쓴다.
    public void PaintShot(Vector3 point, Vector3 direction, Vector3 normal, float radius, Team team)
    {
        if (!IsServer || !_isPaintEnabled) return;

        ShotShape.GetStroke(_mapData, point,direction, normal, radius, out Vector3 end, out float strokeRadius);

        // Paint를 거치면 튀김이 나오지 않으므로 명령을 직접 보낸다.
        PaintRpc(point, end, normal, strokeRadius, team, true);
    }

    // 사망한 자리에서 잉크를 터뜨리고 주변 바닥을 칠한다. 방장만 한 번 부른다. 바다에 빠져 죽으면 부르지 않는다.
    // position은 죽은 사람의 발밑, team은 처치한 팀이다. 아래에 바닥이 없으면 터지기만 하고 칠하지 않는다.
    public void PaintDeath(Vector3 position, Team team)
    {
        if (!IsServer || !_isPaintEnabled) return;

        // 높은 공중에서 죽어도 터지는 모습은 나오도록 바닥을 찾기 전에 부른다.
        PlayBurstRpc(position, team);

        // 발밑은 바닥과 거의 붙어 있어 레이가 바닥 안에서 시작할 수 있다. 조금 위에서 쏘고, 올린 만큼 길이도 늘린다.
        float calibrate = 0.5f;
        if (Physics.Raycast(position + Vector3.up * calibrate, Vector3.down, out RaycastHit hit, _deathRayLength + calibrate, _groundLayer))
        {
            Vector3 point = hit.point;

            // 양 끝이 같으면 원으로 칠한다. 모두에게 보내는 일은 Paint가 한다.
            Paint(point, point, hit.normal, _deathRadius, team);
        }
    }

    // position이 team에게 적 리스폰 구역인지 알려 준다.
    // 무기는 총알 위치를 넣어 true면 총알을 없애고, 체력은 맞은 사람의 위치를 넣어 true면 피해를 무시한다.
    public bool IsEnemySpawn(Team team, Vector3 position)
    {
        bool result = false;

        switch (team)
        {
            case Team.Red:
                result = _blueSpawn.Contains(position);
                break;
            case Team.Blue:
                result = _redSpawn.Contains(position);
                break;
        }

        return result;
    }

    // ───────── UI, 게임 진행 담당이 쓰는 기능 ─────────

    // team이 칠한 바닥의 비율(0~100)
    public float GetScore(Team team)
    {
        float result = 0f;

        switch (team)
        {
            case Team.Red:
                result = _redScore.Value;
                break;
            case Team.Blue:
                result = _blueScore.Value;
                break;
        }

        return result;
    }

    // 더 많이 칠한 팀. None이면 무승부이다.
    // 공유하는 점수는 조금 늦으므로, 방장이 불러서 결과를 모두에게 보내야 한다.
    // 비율은 소수점 오차가 생길 수 있어 칸 수로 비교한다.
    public Team GetWinner()
    {
        Team winnerTeam = Team.None;

        int redCount = _field.GetCount(Team.Red);
        int blueCount = _field.GetCount(Team.Blue);

        if (redCount > blueCount)
        {
            winnerTeam = Team.Red;
        }
        else if (redCount < blueCount)
        {
            winnerTeam = Team.Blue;
        }

        return winnerTeam;
    }

    // 칠하기와 점수 계산을 켜거나 끈다. 방장만 부른다.
    // 끌 때는 다음 공유 시간을 기다리지 않고 최종 점수를 바로 공유한다.
    public void SetPaintEnabled(bool isEnabled)
    {
        if (!IsServer) return;

        _isPaintEnabled = isEnabled;

        if(!_isPaintEnabled)
        {
            UpdateScore();
        }

        LogPaintState();
    }

    // 모두의 칸, 점수, 화면의 잉크를 지운다. 경기를 시작하기 전에 방장만 부른다.
    public void ResetMap()
    {
        if (!IsServer) return;

        ResetRpc();

        _redScore.Value = 0f;
        _blueScore.Value = 0f;
    }

    // ───────── 네트워크 ─────────

    // 모든 플레이어에서 실행된다. 기본값이 Reliable이라 보낸 순서대로 도착한다.
    // 순서가 바뀌면 플레이어마다 칸의 팀이 달라지므로 Unreliable로 바꾸지 않는다.
    [Rpc(SendTo.ClientsAndHost)]
    private void PaintRpc(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team, bool isShot)
    {
        // 총알이면 맞은 곳에 팀 색 튀김을 재생한다. 엄폐물에 맞아도 나오도록 칠하기보다 먼저 한다.
        if(isShot) _splashManager.Play(start, normal, radius, GetTeamColor(team));

        // false면 엄폐물처럼 칠할 수 없는 곳에만 맞은 것이므로 칸도 바꾸지 않는다.
        if (!_paintManager.Paint(start, end, normal, radius, team)) return;

        _field.Paint(start, end, normal, radius, team);
    }

    // 모든 플레이어에서 실행된다. 칸과 점수는 바꾸지 않는다.
    [Rpc(SendTo.ClientsAndHost)]
    private void PlaySplashRpc(Vector3 position, Vector3 normal, Team team, bool wasDiving)
    {
        _splashManager.PlayDive(position, normal, GetTeamColor(team), wasDiving);
    }

    // 모든 플레이어에서 실행된다. 터지는 모습만 재생하고, 칠하기는 PaintRpc가 맡는다.
    [Rpc(SendTo.ClientsAndHost)]
    private void PlayBurstRpc(Vector3 position, Team team)
    {
        _splashManager.PlayBurst(position, GetTeamColor(team));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ResetRpc()
    {
        _field.Clear();

        _paintManager.Clear();

        _rippleManager.Clear();
    }

    // 정해진 간격(_mapData.ScoreInterval)마다 방장의 점수를 공유한다.
    private void ShareScore()
    {
        if (!IsServer || !_isPaintEnabled) return;

        _currentTime += Time.deltaTime;

        if(_currentTime >= _mapData.ScoreInterval)
        {
            UpdateScore();
            _currentTime = 0f;
        }
    }

    // 방장이 센 칸 수를 비율(0~100)로 바꿔 공유한다. 전체 칸이 0개면 나눌 수 없으므로 끝낸다.
    private void UpdateScore()
    {
        if (_field.FloorCount == 0)
        {
            Debug.LogError($"MapManager : 전체 칸 수가 0개임 - {_field.FloorCount}");
            return;
        }

        _redScore.Value = _field.GetCount(Team.Red) * 100 / (float)_field.FloorCount;
        _blueScore.Value = _field.GetCount(Team.Blue) * 100 / (float)_field.FloorCount;
    }

    // 팀마다 색을 하나씩 무작위로 뽑는다. 방장만 부른다.
    // 두 팀의 후보가 나뉘어 있어 같은 색이나 비슷한 색이 뽑히지 않는다.
    private void PickTeamColors()
    {
        int redTeamColor = Random.Range(0, _teamColorData.RedColors.Count);
        int blueTeamColor = Random.Range(0, _teamColorData.BlueColors.Count);

        _colorIndex.Value = new Vector2Int(redTeamColor, blueTeamColor);

    }

    // 뽑힌 색을 잉크와 리스폰 구역에 넣는다. 모든 플레이어에서 실행된다.
    // 아직 뽑지 않았으면 흰색이 적용되지 않게 끝낸다. 다 넣은 뒤 OnTeamColorChanged를 울린다.
    private void ApplyTeamColors()
    {
        if (_colorIndex.Value.x == -1 || _colorIndex.Value.y == -1) return;

        Color redColor = GetTeamColor(Team.Red);
        Color blueColor = GetTeamColor(Team.Blue);

        _paintManager.SetColors(redColor, blueColor);

        _redSpawn.SetColor(redColor);
        _blueSpawn.SetColor(blueColor);

        OnTeamColorChanged?.Invoke();
    }

    // ───────── 이벤트 ─────────

    // NetworkVariable은 값이 바뀌면 모든 플레이어에서 OnValueChanged를 부른다.
    private void HandleScoreChanged(float previous, float current) => OnScoreChanged?.Invoke();

    private void BindScoreEvent()
    {
        _blueScore.OnValueChanged += HandleScoreChanged;
        _redScore.OnValueChanged += HandleScoreChanged;
    }

    private void UnbindScoreEvent()
    {
        _blueScore.OnValueChanged -= HandleScoreChanged;
        _redScore.OnValueChanged -= HandleScoreChanged;
    }

    private void HandleColorChanged(Vector2Int previous, Vector2Int current) => ApplyTeamColors();

    private void BindColorEvent()
    {
        _colorIndex.OnValueChanged += HandleColorChanged;

        // 접속하기 전에 이미 뽑힌 색은 OnValueChanged가 불리지 않으므로 직접 한 번 적용한다.
        ApplyTeamColors();
    }

    private void UnbindColorEvent() => _colorIndex.OnValueChanged -= HandleColorChanged;

    // 모든 플레이어의 씬 로딩이 끝나면 불린다. 칸은 Awake에서 나누므로 이때는 모두의 칸도 준비되어 있다.
    // 씬을 NetworkManager.SceneManager.LoadScene으로 열어야 불린다.
    // 방장이 맵을 초기화하고 팀 색을 뽑은 뒤 OnMapReady를 울린다. 다른 씬이 열린 신호는 무시한다.
    private void HandleLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
    {
        if (!IsServer || sceneName != gameObject.scene.name) return;

        LogLoadResult(completed, timedOut);

        ResetMap();

        PickTeamColors();

        IsMapReady = true;
        OnMapReady?.Invoke();

        // timedOut은 로딩이 너무 오래 걸린 플레이어이다. 어떻게 할지는 게임 진행 담당이 정한다.
    }

    private void BindLoadEvent() => NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadCompleted;

    private void UnbindLoadEvent()
    {
        // 접속을 끊는 중에는 SceneManager가 먼저 사라질 수 있다.
        if (NetworkManager.SceneManager == null) return;

        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadCompleted;
    }

    private void BindGameEvent()
    {
        // TODO: [합칠 때] 게임 매니저의 이벤트를 구독한다.
        // 경기 시작 -> SetPaintEnabled(true). 초기화는 시작 전에 HandleLoadCompleted에서 끝낸다.
        // 경기 종료 -> SetPaintEnabled(false)
        // 씬을 다시 열지 않고 재시작한다면, 다음 경기를 시작하기 전에 ResetMap과 PickTeamColors를 부를 곳이 필요하다.
        // 구독하기 전에 경기가 이미 시작됐을 수 있으므로, 구독한 뒤 현재 상태도 한 번 확인한다.
    }

    private void UnbindGameEvent()
    {
        // TODO: [합칠 때] BindGameEvent에서 구독한 것을 모두 해제한다.
    }

    // ───────── 로그 ─────────
    // 네트워크 문제를 찾기 위한 로그. 빌드한 게임에서도 볼 수 있게 전처리로 감싸지 않는다.

    // 맵이 네트워크에 연결됐을 때의 상태. 모든 플레이어에서 실행된다.
    // 전체 칸 수가 플레이어마다 다르면 점수와 잠수 판정도 달라진다.
    private void LogSpawn()
    {
        Debug.Log($"MapManager : 방장 인가?: {IsServer} / ID: {NetworkManager.LocalClientId} / 전체 칸 수: {_field.FloorCount}");
    }

    // 맵 씬을 연 결과. 방장에서만 실행된다. 시간이 초과된 사람이 있을 때만 경고를 남긴다.
    private void LogLoadResult(List<ulong> completed, List<ulong> timedOut)
    {
        Debug.Log($"MapManager : 로딩 완료 - {completed.Count} / ID: {string.Join("/--/ ", completed)}");

        if(timedOut.Count != 0)
        {
            Debug.LogWarning($"MapManager : 시간 초과 - {timedOut.Count} / ID: {string.Join("/--/ ", timedOut)}");
        }
    }

    // 칠하기를 켜거나 끈 순간의 상태. 방장에서만 실행된다.
    private void LogPaintState()
    {
        Debug.Log($"MapManager : 색칠 가능 여부 - {_isPaintEnabled} / Red 팀 칸 수 - {_field.GetCount(Team.Red)} / Blue 팀 칸 수 - {_field.GetCount(Team.Blue)}");
    }

    // 맵이 닫힐 때 내 컴퓨터의 칸 수. 모든 플레이어에서 실행된다.
    // 창끼리 비교해 다르면, 칠하기 명령을 놓쳤거나 서로 다르게 칠한 것이다.
    private void LogFieldCount()
    {
        Debug.Log($"MapManager : 내 ID - {NetworkManager.Singleton.LocalClientId} / Red 팀 칸 수 - {_field.GetCount(Team.Red)} / Blue 팀 칸 수 - {_field.GetCount(Team.Blue)}");
    }
}
