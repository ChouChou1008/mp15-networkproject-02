using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using static UnityEngine.ParticleSystem;

// 잉크 튀김을 재생한다. 다 끝난 튀김은 지우지 않고 모아 두었다가 다시 쓴다.
// 화면에만 보이는 효과이며 칸과 점수는 다루지 않는다. MapManager가 모든 플레이어에서 부른다.
public class SplashManager : MonoBehaviour
{
    [Tooltip("루트에 Particle System이 있는 튀김 프리팹. 프리팹의 위쪽(Y)이 맞은 면의 바깥 방향이다")]
    [SerializeField] private ParticleSystem _splashPrefab;
    [Tooltip("칠하는 반지름이 1m일 때 튀김의 크기 배율")]
    [SerializeField] private float _scalePerRadius = 1.5f;

    // 쉬고 있는 튀김을 모아 두는 풀과, 재생 중인 튀김의 목록
    private ObjectPool<ParticleSystem> _particlePools;
    private List<ParticleSystem> _particlePlayLists;

    private void Awake() => Init();
    private void Update() => ReturnFinished();

    // position에서 normal 방향으로 튀김을 재생한다. radius는 칠하는 반지름, color는 팀 색이다.
    public void Play(Vector3 position, Vector3 normal, float radius, Color color)
    {
        // 다시 쓰는 튀김은 지난번 방향으로 돌아가 있으므로, 항상 Vector3.up을 기준으로 돌린다.
        ParticleSystem get = _particlePools.Get();
        get.transform.position = position;
        get.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
        get.transform.localScale = Vector3.one * radius * _scalePerRadius;

        // 막과 방울은 파티클이 따로이므로 모두 팀 색으로 바꾼다.
        ParticleSystem[] components = get.transform.GetComponentsInChildren<ParticleSystem>();
        for (int i = 0; i < components.Length; i++)
        {
            MainModule main = components[i].main;
            main.startColor = color;
        }

        // Play On Awake로 이미 재생됐을 수 있으므로, 남은 파티클을 비우고 처음부터 재생한다.
        get.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        get.Play();
        _particlePlayLists.Add(get);
    }

    // 다 끝난 튀김을 풀에 돌려놓는다.
    private void ReturnFinished()
    {
        // 막과 방울이 모두 끝난 튀김만 돌려놓는다. 빼면 뒤의 번호가 당겨지므로 뒤에서부터 확인한다.
        for(int i = _particlePlayLists.Count - 1; i >= 0; i--)
        {
            if (!_particlePlayLists[i].IsAlive(true))
            {
                _particlePools.Release(_particlePlayLists[i]);
                _particlePlayLists.RemoveAt(i);
            }
        }
    }

    private void Init()
    {
        // 튀김은 이 오브젝트의 자식으로 만들고, 꺼낼 때 켜고 돌려놓을 때 끈다.
        _particlePools = new ObjectPool<ParticleSystem>
            (
                createFunc: () => Instantiate(_splashPrefab, transform),
                actionOnGet: splash => splash.transform.gameObject.SetActive(true),
                actionOnRelease: splash => splash.transform.gameObject.SetActive(false)
            );

        _particlePlayLists = new();
    }
}
