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
    [Tooltip("잠수할 때 튀김의 크기 배율. Y는 높이, X와 Z는 넓이이다")]
    [SerializeField] private Vector3 _diveScale = new Vector3(1.5f, 0.7f, 1.5f);
    [Tooltip("잠수에서 나올 때 튀김의 크기 배율. Y는 높이, X와 Z는 넓이이다")]
    [SerializeField] private Vector3 _comeOutScale = new Vector3(1.2f, 1.6f, 1.2f);
    [Tooltip("사망할 때 터지는 프리팹. 다 끝나면 스스로 지워지도록 루트의 Stop Action을 Destroy로 둔다")]
    [SerializeField] private ParticleSystem _burstPrefab;

    // 쉬고 있는 튀김을 모아 두는 풀과, 재생 중인 튀김의 목록
    private ObjectPool<ParticleSystem> _particlePools;
    private List<ParticleSystem> _particlePlayLists;

    private void Awake() => Init();
    private void Update() => ReturnFinished();

    // position에서 normal 방향으로 튀김을 재생한다. radius는 칠하는 반지름, color는 팀 색이다.
    public void Play(Vector3 position, Vector3 normal, float radius, Color color)
    {
        PlayScaled(position, normal, Vector3.one * radius * _scalePerRadius, color);
    }

    // 잠수나 등장 튀김을 재생한다. wasDiving은 방금까지 잠수 중이었는지이며, false면 잠수, true면 등장이다. 크기는 Inspector에서 정한 값을 쓴다.
    public void PlayDive(Vector3 position, Vector3 normal, Color color, bool wasDiving)
    {
        switch (wasDiving)
        {
            case true:
                PlayScaled(position, normal, _comeOutScale, color);
                break;

            case false:
                PlayScaled(position, normal, _diveScale, color);
                break;

        }
    }

    // position에서 사방으로 터지는 잉크를 재생한다. color는 처치한 팀의 색이다.
    // 사망은 가끔 일어나므로 풀을 쓰지 않는다. 프리팹이 끝나면 스스로 지워진다.
    public void PlayBurst(Vector3 position, Color color)
    {
        ParticleSystem burst = Instantiate(_burstPrefab, position, Quaternion.identity);

        // 막과 방울은 파티클이 따로이므로 모두 팀 색으로 바꾼다. Play On Awake로 재생되므로 Play를 부르지 않는다.
        ParticleSystem[] components = burst.transform.GetComponentsInChildren<ParticleSystem>();
        for (int i = 0; i < components.Length; i++)
        {
            MainModule main = components[i].main;
            main.startColor = color;
        }
    }

    // scale 크기로 튀김을 재생한다. 총알, 잠수, 등장 튀김이 함께 쓴다.
    private void PlayScaled(Vector3 position, Vector3 normal, Vector3 scale, Color color)
    {
        // 다시 쓰는 튀김은 지난번 방향으로 돌아가 있으므로, 항상 Vector3.up을 기준으로 돌린다.
        ParticleSystem get = _particlePools.Get();
        get.transform.position = position;
        get.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal);
        get.transform.localScale = scale;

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
