using UnityEngine;

// 한 팀의 리스폰 구역. 리스폰 위치를 알려 주고, 어떤 위치가 구역 안인지 확인한다.
// 팀마다 하나씩 놓는다.
public class SpawnZone : MonoBehaviour
{
    [SerializeField] private MapData _mapData;
    [SerializeField] private Team _team;
    [Tooltip("리스폰 위치. 4v4까지 늘릴 수 있게 4개를 넣고 서로 2m 이상 띄운다. 파란 화살표(Z)가 바라볼 방향이다")]
    [SerializeField] private Transform[] _spawnPoints;
    [Tooltip("구역의 범위. Is Trigger를 켠 콜라이더를 넣는다. 레이에 걸리지 않게 Ignore Raycast 레이어로 둔다")]
    [SerializeField] private Collider[] _areas;
    [Tooltip("팀 색으로 바꿀 바닥과 가림막")]
    [SerializeField] private Renderer[] _colorRenderers;

    // TODO: [합칠 때] 적의 이동 막기
    // 1. 출입구 두 곳(정면, 뒷문)에 보이지 않는 콜라이더를 둔다. Is Trigger는 끈다.
    // 2. 팀별 플레이어 레이어와 벽 레이어를 만들고, Physics의 충돌 표(Layer Collision Matrix)에서 우리 팀만 통과시킨다.
    // 3. 총알은 MapManager.IsEnemySpawn으로 막으므로, 총알의 레이는 이 벽을 무시해야 안에서 밖으로 쏠 수 있다.
    // 플레이어 담당과 레이어 이름을 정하고, 실제 이동 방식에서 막히는지 확인한다.

    public Team Team => _team;

    // 바닥과 가림막을 이번 경기의 팀 색으로 바꾼다.
    public void SetColor(Color color)
    {
        // TODO 1: MaterialPropertyBlock을 만들어 "_BaseColor"에 color를 넣는다.
        // TODO 2: _colorRenderers마다 SetPropertyBlock으로 넣는다.
        //         sharedMaterial의 색을 바꾸면 게임을 꺼도 머티리얼 파일에 남으므로 쓰지 않는다.
    }

    // index는 같은 팀 안에서의 순서(0부터)이다. 팀원마다 자기 자리가 있어 동시에 부활해도 겹치지 않는다.
    // 자기 자리에 누가 서 있으면 다음 자리를 준다.
    public Transform GetSpawnPoint(int index)
    {
        // TODO 1: index번 자리부터 _spawnPoints의 개수만큼 반복한다. 끝을 넘으면 나머지(%)로 0번부터 이어서 본다.
        // TODO 2: IsOccupied가 false인 첫 자리를 반환한다.
        // TODO 3: 모두 차 있으면 원래 자리를 반환한다. 자리를 2m 이상 띄우면 4명까지는 생기지 않는다.
        return null;
    }

    // 다른 플레이어가 이 자리에 서 있는지 확인한다.
    private bool IsOccupied(Transform spawnPoint)
    {
        // TODO: 자리보다 1m 위(몸통 높이)에서 Physics.CheckSphere로 _mapData.SpawnCheckRadius 안에 _mapData.PlayerLayer가 있는지 확인한다.
        return false;
    }

    // position이 구역 안인지 알려 준다.
    public bool Contains(Vector3 position)
    {
        // TODO: _areas 중 하나라도 bounds 안에 position이 있으면 true이다.
        // 발 위치는 구역 아랫면과 딱 맞닿아 오차로 벗어날 수 있으므로 bounds를 조금 넓혀(Expand) 확인한다.
        return false;
    }

#if UNITY_EDITOR
    // 리스폰 위치와 방향을 씬 화면에 보여 준다.
    private void OnDrawGizmos()
    {
        // TODO: _spawnPoints마다 DrawWireSphere로 위치를, DrawRay로 바라볼 방향을 그린다.
    }
#endif
}
