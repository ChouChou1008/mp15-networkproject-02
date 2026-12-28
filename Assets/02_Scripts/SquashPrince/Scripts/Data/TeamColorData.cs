using System.Collections.Generic;
using UnityEngine;

// 팀 색 후보. 경기를 시작할 때 MapManager가 팀마다 하나씩 무작위로 고른다.
// Alpha는 파랑~보라의 어두운 색, Bravo는 초록~노랑의 밝은 색만 넣는다. 이렇게 나누면 어떤 색끼리 만나도 구분된다.
// 이번 경기에 뽑힌 색은 여기가 아니라 MapManager.GetTeamColor로 읽는다.
[CreateAssetMenu(fileName = "TeamColorData", menuName = "Ink/Team Color Data")]
public class TeamColorData : ScriptableObject
{
    [Tooltip("Alpha 팀의 색 후보. 파랑~보라의 어두운 색만 넣는다")]
    [SerializeField] private Color[] _alphaColors;
    [Tooltip("Bravo 팀의 색 후보. 초록~노랑의 밝은 색만 넣는다")]
    [SerializeField] private Color[] _bravoColors;

    // 읽기만 할 수 있게 내보낸다. 개수는 Count로 구한다.
    public IReadOnlyList<Color> AlphaColors => _alphaColors;
    public IReadOnlyList<Color> BravoColors => _bravoColors;
}
