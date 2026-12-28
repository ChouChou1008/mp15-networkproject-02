using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    [SerializeField] private SpawnZone _alphaSpawn;
    [SerializeField] private SpawnZone _bravoSpawn;

    // 칠한 비율(0~100). 방장만 쓰고 모두가 읽는다.
    private readonly NetworkVariable<float> _alphaScore = new NetworkVariable<float>();
    private readonly NetworkVariable<float> _bravoScore = new NetworkVariable<float>();
    // 이번 경기에 뽑힌 색의 번호. x는 Alpha, y는 Bravo이고, 아직 뽑지 않았으면 -1이다.
    // 각자 뽑으면 플레이어마다 색이 달라지므로 방장이 뽑아 번호만 공유한다. 두 색이 함께 바뀌도록 변수 하나에 담는다.
    private readonly NetworkVariable<Vector2Int> _colorIndex = new NetworkVariable<Vector2Int>(new Vector2Int(-1, -1));
    private bool _isPaintEnabled;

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
    }

    public override void OnNetworkDespawn()
    {
        UnbindScoreEvent();
        UnbindColorEvent();
        UnbindLoadEvent();
        UnbindGameEvent();
    }

    private void Update() => ShareScore();

    // ───────── 모든 담당이 쓰는 기능 ─────────

    // 이번 경기의 팀 색. 색이 정해지기 전에 부를 수 있으므로 OnTeamColorChanged도 구독한다.
    public Color GetTeamColor(Team team)
    {
        // TODO 1: 아직 뽑지 않았거나(-1) team이 None이면 Color.white를 반환한다.
        // TODO 2: _colorIndex의 번호로 _teamColorData의 AlphaColors나 BravoColors에서 색을 꺼내 반환한다.
        return Color.white;
    }

    // ───────── 플레이어 담당이 쓰는 기능 ─────────

    // 이 바닥이나 벽이 team의 색인지 알려 준다. true일 때만 잠수하거나 벽을 오른다.
    // 바닥은 발밑으로, 벽은 앞쪽으로 레이를 짧게 쏘고 그 결과(hit)를 그대로 넣는다.
    public bool IsPaintedBy(Team team, RaycastHit hit)
    {
        // TODO 1: 리스폰 구역의 바닥에는 칸이 없다. hit.point가 team의 리스폰 구역 안이고 바닥이면 true를 반환한다.
        // TODO 2: 그 밖의 곳은 _field.IsPaintedBy의 결과를 반환한다.
        return false;
    }

    // 리스폰할 위치와 바라볼 방향. index는 같은 팀 안에서의 순서(0부터)이다. 자리에 누가 있으면 다음 자리를 준다.
    public Transform GetSpawnPoint(Team team, int index)
    {
        // TODO: team에 맞는 SpawnZone을 골라 GetSpawnPoint의 결과를 반환한다.
        return null;
    }

    // ───────── 무기, 체력 담당이 쓰는 기능 ─────────

    // start와 end를 이은 선분에서 radius 안을 team 색으로 칠한다. 두 위치가 같으면 원이 된다.
    // 판정용 총알은 방장에서만 날아가므로 방장만 부른다. 총알이 맞은 hit.point와 hit.normal을 넣는다.
    public void Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        // TODO 1: 방장이 아니거나(IsServer) 칠하기가 꺼져 있으면(_isPaintEnabled) 바로 끝낸다.
        // TODO 2: PaintRpc로 모두에게 명령을 보낸다. 여기서 직접 칠하면 방장만 두 번 칠하게 된다.
    }

    // position이 team에게 적 리스폰 구역인지 알려 준다.
    // 무기는 총알 위치를 넣어 true면 총알을 없애고, 체력은 맞은 사람의 위치를 넣어 true면 피해를 무시한다.
    public bool IsEnemySpawn(Team team, Vector3 position)
    {
        // TODO: 상대 팀 SpawnZone의 Contains 결과를 반환한다.
        return false;
    }

    // ───────── UI, 게임 진행 담당이 쓰는 기능 ─────────

    // team이 칠한 바닥의 비율(0~100)
    public float GetScore(Team team)
    {
        // TODO: team에 맞는 NetworkVariable의 Value를 반환한다.
        return 0f;
    }

    // 더 많이 칠한 팀. None이면 무승부이다.
    // 공유하는 점수는 조금 늦으므로, 방장이 불러서 결과를 모두에게 보내야 한다.
    public Team GetWinner()
    {
        // TODO: 비율이 아니라 _field의 칸 수로 비교한다. 비율은 소수점 오차가 생길 수 있다.
        return Team.None;
    }

    // 칠하기와 점수 계산을 켜거나 끈다. 방장만 부른다.
    public void SetPaintEnabled(bool isEnabled)
    {
        // TODO 1: 방장이 아니면 바로 끝낸다.
        // TODO 2: _isPaintEnabled를 바꾼다.
        // TODO 3: 끌 때는 다음 공유 시간을 기다리지 않고 UpdateScore로 최종 점수를 바로 공유한다.
    }

    // 모두의 칸, 점수, 화면의 잉크를 지운다. 경기를 시작하기 전에 방장만 부른다.
    public void ResetMap()
    {
        // TODO 1: 방장이 아니면 바로 끝낸다.
        // TODO 2: ResetRpc로 모두에게 초기화 신호를 보낸다.
        // TODO 3: 공유하는 점수도 0으로 되돌린다.
    }

    // ───────── 네트워크 ─────────

    // 모든 플레이어에서 실행된다. 기본값이 Reliable이라 보낸 순서대로 도착한다.
    // 순서가 바뀌면 플레이어마다 칸의 팀이 달라지므로 Unreliable로 바꾸지 않는다.
    [Rpc(SendTo.ClientsAndHost)]
    private void PaintRpc(Vector3 start, Vector3 end, Vector3 normal, float radius, Team team)
    {
        // TODO 1: _paintManager.Paint로 화면을 칠한다. false면 엄폐물처럼 칠할 수 없는 곳에만 맞은 것이므로 끝낸다.
        // TODO 2: _field.Paint로 칸을 갱신한다.
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ResetRpc()
    {
        // TODO 1: _field.Clear로 칸을 지운다.
        // TODO 2: _paintManager.Clear로 화면의 잉크를 지운다.
    }

    // 정해진 간격(_mapData.ScoreInterval)마다 방장의 점수를 공유한다.
    private void ShareScore()
    {
        // TODO 1: 방장이 아니거나 칠하기가 꺼져 있으면 바로 끝낸다. 스폰 전에는 IsServer가 false이다.
        // TODO 2: 시간을 더하다가 _mapData.ScoreInterval이 지나면 UpdateScore를 부르고 시간을 0으로 되돌린다.
    }

    private void UpdateScore()
    {
        // TODO: _field의 칸 수로 비율(0~100)을 구해 _alphaScore와 _bravoScore에 넣는다. 전체 칸이 0개일 때를 조심한다.
    }

    // 팀마다 색을 하나씩 무작위로 뽑는다. 방장만 부른다.
    // 두 팀의 후보가 나뉘어 있어 같은 색이나 비슷한 색이 뽑히지 않는다.
    private void PickTeamColors()
    {
        // TODO: AlphaColors와 BravoColors에서 번호를 하나씩 뽑아(Random.Range(0, Count)) _colorIndex에 한 번에 넣는다.
        //       using System이 있어 Random이 겹치므로 UnityEngine.Random으로 쓴다.
    }

    // 뽑힌 색을 잉크와 리스폰 구역에 넣는다. 모든 플레이어에서 실행된다.
    private void ApplyTeamColors()
    {
        // TODO 1: 아직 뽑지 않았으면(-1) 끝낸다.
        // TODO 2: GetTeamColor로 두 색을 구해 _paintManager.SetColors에 넣는다.
        // TODO 3: _alphaSpawn과 _bravoSpawn의 SetColor에 각 팀의 색을 넣는다.
        // TODO 4: OnTeamColorChanged를 울린다.
    }

    // ───────── 이벤트 ─────────

    // NetworkVariable은 값이 바뀌면 모든 플레이어에서 OnValueChanged를 부른다.
    private void HandleScoreChanged(float previous, float current) => OnScoreChanged?.Invoke();

    private void BindScoreEvent()
    {
        _alphaScore.OnValueChanged += HandleScoreChanged;
        _bravoScore.OnValueChanged += HandleScoreChanged;
    }

    private void UnbindScoreEvent()
    {
        _alphaScore.OnValueChanged -= HandleScoreChanged;
        _bravoScore.OnValueChanged -= HandleScoreChanged;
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
    private void HandleLoadCompleted(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
    {
        // TODO 1: 방장이 아니거나, sceneName이 이 오브젝트가 있는 씬의 이름과 다르면 끝낸다.
        // TODO 2: ResetMap으로 맵을 초기화한다.
        // TODO 3: PickTeamColors로 이번 경기의 팀 색을 뽑는다.
        // TODO 4: IsMapReady를 true로 바꾸고 OnMapReady를 울린다.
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
}
