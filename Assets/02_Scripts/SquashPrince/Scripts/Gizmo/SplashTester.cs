using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 잉크 튀김을 정한 횟수만큼 계속 재생해 부담을 확인한다. 디버그용이며 게임 동작에는 쓰지 않는다.
// 빈 오브젝트에 붙이고 Play한 뒤 Space 키로 켜고 끈다. 오브젝트의 위쪽(Y)으로 튀므로, 돌려 놓으면 벽도 시험할 수 있다.
public class SplashTester : MonoBehaviour
{
    [Tooltip("루트에 Particle System이 있는 튀김 프리팹")]
    [SerializeField] private ParticleSystem _splashPrefab;
    [Tooltip("1초에 재생하는 횟수. 8명이 함께 쏘면 80번쯤으로 예상한다")]
    [SerializeField, Range(1, 300)] private int _countPerSecond = 80;
    [Tooltip("튀김을 흩어 놓을 네모의 한 변(m)")]
    [SerializeField, Range(0f, 30f)] private float _areaSize = 10f;
    [Tooltip("튀김의 크기 배율")]
    [SerializeField, Range(0.1f, 5f)] private float _scale = 1f;

    [Header("색")]
    [SerializeField] private Color _redColor = new Color(0.92f, 1f, 0f);
    [SerializeField] private Color _blueColor = new Color(0.14f, 0f, 0.94f);

#if UNITY_EDITOR
    private const float FRAME_SMOOTHING = 0.05f;    // 낮을수록 표시하는 프레임 시간이 천천히 바뀐다.
    private const float MAX_DELTA_TIME = 0.1f;      // 화면이 멈췄다 풀렸을 때 한꺼번에 재생하지 않게 한다.

    private readonly List<ParticleSystem> _playing = new List<ParticleSystem>();
    private readonly Stack<ParticleSystem> _waiting = new Stack<ParticleSystem>(); // 다 끝나서 다시 쓸 튀김
    private bool _isRunning;
    private bool _isRedTurn;
    private float _pendingCount;
    private float _frameTime;

    private void Update()
    {
        Toggle();
        Collect();
        Spawn();

        _frameTime = Mathf.Lerp(_frameTime, Time.unscaledDeltaTime, FRAME_SMOOTHING);
    }

    private void OnGUI()
    {
        string state = _isRunning ? "켜짐" : "꺼짐";
        int createdCount = _playing.Count + _waiting.Count;

        GUI.Box(new Rect(10f, 10f, 280f, 90f), "SplashTester (Space)");
        GUI.Label(new Rect(20f, 35f, 260f, 60f), $"{state} / 초당 {_countPerSecond}번\n재생 중 {_playing.Count}개 / 만든 개수 {createdCount}개\n프레임 시간 {_frameTime * 1000f:F1}ms");
    }

    private void Toggle()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.spaceKey.wasPressedThisFrame) return;

        _isRunning = !_isRunning;
        _pendingCount = 0f;
    }

    // 다 끝난 튀김을 모은다. 목록에서 빼면 뒤의 번호가 당겨지므로 뒤에서부터 확인한다.
    private void Collect()
    {
        for (int i = _playing.Count - 1; i >= 0; i--)
        {
            // true를 넣으면 자식인 방울까지 모두 끝났는지 확인한다.
            if (_playing[i].IsAlive(true)) continue;

            _playing[i].gameObject.SetActive(false);
            _waiting.Push(_playing[i]);
            _playing.RemoveAt(i);
        }
    }

    // 프레임마다 재생할 개수가 1보다 작을 수 있으므로, 모아 두었다가 1이 넘을 때마다 하나씩 재생한다.
    private void Spawn()
    {
        if (!_isRunning) return;

        _pendingCount += _countPerSecond * Mathf.Min(Time.deltaTime, MAX_DELTA_TIME);

        while (_pendingCount >= 1f)
        {
            _pendingCount -= 1f;
            PlayOne();
        }
    }

    private void PlayOne()
    {
        ParticleSystem splash = _waiting.Count > 0 ? _waiting.Pop() : Instantiate(_splashPrefab, transform);

        float half = _areaSize * 0.5f;
        splash.transform.localPosition = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
        splash.transform.localRotation = Quaternion.identity;
        splash.transform.localScale = Vector3.one * _scale;
        splash.gameObject.SetActive(true);

        // Play On Awake로 이미 재생됐을 수 있으므로, 비우고 색을 넣은 뒤 처음부터 재생한다.
        splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        SetColor(splash, _isRedTurn ? _redColor : _blueColor);
        splash.Play(true);

        _isRedTurn = !_isRedTurn;
        _playing.Add(splash);
    }

    private void SetColor(ParticleSystem splash, Color color)
    {
        foreach (ParticleSystem particle in splash.GetComponentsInChildren<ParticleSystem>())
        {
            ParticleSystem.MainModule main = particle.main;
            main.startColor = color;
        }
    }
#endif
}
