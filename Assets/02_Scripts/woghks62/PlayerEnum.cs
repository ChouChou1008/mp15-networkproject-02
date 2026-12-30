public enum PlayerForm
{
    Human,      // 사람
    JellyFish   // 해파리
}

public enum MoveState
{
    Ground,     // 땅
    Diving,     // 잠수
    Airborne,   // 공중
    Climbing    // 벽 오르는 중
}

public enum GroundType
{
    EmptyGround,     // 빈 바닥
    TeamGround,     // 아군 땅
    EnemyGround,    // 적군 땅
}

public enum LifeState
{
    Alive,          // 생존
    Dead,           // 사망
}