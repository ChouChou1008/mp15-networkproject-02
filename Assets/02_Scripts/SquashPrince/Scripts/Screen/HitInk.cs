using UnityEngine;
using UnityEngine.UI;

// 맞으면 내 화면의 가장자리에 상대 팀 색의 잉크를 보여 준다. 맵 씬에 하나만 둔다.
// 네트워크를 쓰지 않으므로, 플레이어는 본인(IsOwner)의 체력이 바뀔 때만 SetHealth를 부른다.
public class HitInk : MonoBehaviour
{
    // 지금 열려 있는 맵의 피격 잉크. 맵 씬이 열리기 전에는 null이다.
    public static HitInk Instance { get; private set; }

    // 셰이더 그래프의 Amount 속성. 0이면 보이지 않고 1이면 가장 많이 번진다.
    private static readonly int AMOUNT_ID = Shader.PropertyToID("_Amount");

    [Tooltip("화면을 덮는 잉크 이미지")]
    [SerializeField] private Image _inkImage;
    [Tooltip("체력을 조금만 잃었을 때 잉크의 양. 많이 잃을수록 1에 가까워진다")]
    [SerializeField, Range(0f, 1f)] private float _minAmount = 0.3f;
    [Tooltip("맞는 순간 더 번지는 양")]
    [SerializeField, Range(0f, 1f)] private float _punchAmount = 0.2f;
    [Tooltip("더 번진 잉크가 1초에 가라앉는 양")]
    [SerializeField] private float _punchFadeSpeed = 0.8f;
    [Tooltip("잉크의 양이 1초에 목표로 다가가는 양. 낮추면 천천히 번지고 천천히 물러난다")]
    [SerializeField] private float _changeSpeed = 1f;

    private Material _material;         // 원본 파일이 바뀌지 않도록 복사해서 쓰는 머티리얼
    private float _healthRatio = 1f;    // 마지막으로 받은 남은 체력의 비율
    private float _targetAmount;        // 체력에 맞는 잉크의 양
    private float _currentAmount;       // 목표로 다가가는 중인 잉크의 양
    private float _punch;               // 맞는 순간 더해졌다가 줄어드는 양

    private void Awake() => Init();
    private void OnEnable() => Instance = this;
    private void Update() => UpdateAmount();

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
    }

    private void OnDestroy()
    {
        // 직접 만든 머티리얼은 씬이 닫혀도 저절로 지워지지 않는다.
        Destroy(_material);
    }

    // 본인의 체력이 바뀔 때 부른다. healthRatio는 남은 체력의 비율(0~1), color는 상대 팀의 색이다.
    public void SetHealth(float healthRatio, Color color)
    {
        // 사망하면 튀는 효과 없이 바로 지운다.
        if (healthRatio <= 0f)
        {
            Clear();
            return;
        }

        // 체력이 줄었을 때만 튀게 한다. 이전 비율과 비교해야 하므로 _healthRatio를 바꾸기 전에 확인한다.
        if(_healthRatio > healthRatio) _punch = _punchAmount;

        _healthRatio = healthRatio;

        _targetAmount = GetAmount(healthRatio);

        _inkImage.color = color;
    }

    // 잉크를 바로 지운다. 사망하면 관전 화면을 가리지 않게 한다.
    private void Clear()
    {
        _targetAmount = 0f;
        _currentAmount = 0f;
        _punch = 0;

        // 리스폰한 뒤 처음 맞을 때도 체력이 줄어든 것으로 비교되게 한다.
        _healthRatio = 1f;
    }

    // 남은 체력의 비율을 잉크의 양으로 바꾼다.
    private float GetAmount(float healthRatio)
    {
        // 다치지 않았으면 _minAmount도 보이지 않게 한다.
        if (healthRatio >= 1f) return 0;

        // 조금만 잃어도 보이도록 _minAmount부터 시작해, 잃은 만큼 1에 가까워진다.
        return Mathf.Lerp(_minAmount, 1f, 1f - healthRatio);
    }

    // 매 프레임 잉크의 양을 목표로 옮기고 셰이더에 넣는다.
    private void UpdateAmount()
    {
        _currentAmount = Mathf.MoveTowards(_currentAmount, _targetAmount, _changeSpeed * Time.deltaTime);
        _punch = Mathf.MoveTowards(_punch, 0f, _punchFadeSpeed * Time.deltaTime);

        // 튄 양이 다 가라앉아도 체력에 맞는 잉크는 남도록 더한다.
        _material.SetFloat(AMOUNT_ID, Mathf.Clamp01(_currentAmount + _punch));
    }

    private void Init()
    {
        // 원본을 그대로 쓰면 m_Screen Ink 파일의 값이 바뀐다.
        _material = new Material(_inkImage.material);

        _inkImage.material = _material;

        // 시작하자마자 잉크가 보이지 않게 한다.
        _material.SetFloat(AMOUNT_ID, 0f);
    }
}
