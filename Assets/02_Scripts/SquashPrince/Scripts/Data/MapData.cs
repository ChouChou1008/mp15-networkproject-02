using UnityEngine;

// 맵 스크립트들이 함께 쓰는 설정값. 모두가 같은 파일을 읽으므로 게임 중에 값을 바꾸지 않는다.
[CreateAssetMenu(fileName = "MapData", menuName = "Ink/Map Data")]
public class MapData : ScriptableObject
{
    [Header("칸")]
    [Tooltip("칸 하나의 크기(m)")]
    [SerializeField, Range(0.25f, 1f)] private float _cellSize = 0.5f;
    [Tooltip("화면의 잉크는 가장자리가 깎여 작게 보인다. 칸을 칠하는 반지름도 그만큼 줄인다")]
    [SerializeField, Range(0.5f, 1f)] private float _radiusScale = 0.75f;

    [Header("화면")]
    [Tooltip("물체 하나의 마스크 크기(픽셀). 1024로 높이면 선명하지만 메모리를 4배 쓴다")]
    [SerializeField] private int _maskSize = 512;

    [Header("점수")]
    [Tooltip("점수를 공유하는 간격(초)")]
    [SerializeField] private float _scoreInterval = 0.2f;

    [Header("리스폰")]
    [Tooltip("자리가 비었는지 확인할 때 찾을 레이어. 플레이어만 고른다")]
    [SerializeField] private LayerMask _playerLayer;
    [Tooltip("이 반지름 안에 플레이어가 있으면 쓰는 중인 자리로 본다")]
    [SerializeField] private float _spawnCheckRadius = 0.6f;

    public float CellSize => _cellSize;
    public float RadiusScale => _radiusScale;
    public int MaskSize => _maskSize;
    public float ScoreInterval => _scoreInterval;
    public LayerMask PlayerLayer => _playerLayer;
    public float SpawnCheckRadius => _spawnCheckRadius;
}
