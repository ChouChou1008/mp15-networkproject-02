using UnityEngine;
using UnityEngine.InputSystem;

// 칠 테스트용. Host로 시작한 뒤 P 키를 누르면 팀 색을 넣고 칠하기를 켠다.
// 게임 매니저가 경기 시작 때 칠하기를 켜게 되면 이 스크립트는 지운다.
public class PaintTestStarter : MonoBehaviour
{
    [SerializeField] private PaintManager _paintManager; // 씬에 있는 Map 안의 PaintManager
    [SerializeField] private Color _redColor = Color.red;
    [SerializeField] private Color _blueColor = Color.blue;

    private void Update() => HandleInput();

    private void HandleInput()
    {
        // TODO 1: 이번 프레임에 P 키를 누르지 않았으면 끝낸다. 누르고 있는 동안이 아니라 누른 순간만 확인한다.
        // TODO 2: StartPaint를 부른다.
    }

    private void StartPaint()
    {
        // TODO 1: _paintManager에 두 팀의 색을 넣는다. 색은 칠하는 순간에 쓰이므로 칠하기를 켜기 전에 넣는다.
        // TODO 2: MapManager의 칠하기를 켠다. Host로 시작하기 전에 부르면 무시된다.
    }
}
