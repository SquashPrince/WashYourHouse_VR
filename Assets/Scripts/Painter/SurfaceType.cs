// 표면 종류. 찌든 때는 찌든 때용 노즐(집중), 천은 천용 노즐(미스트), 고급은 고급 세제로만 닦인다
public enum SurfaceType
{
    Normal,
    Grime,
    Fabric,
    Premium,
}

// 지금 끼운 파츠로 닦을 수 없는 이유
public enum CleanBlock
{
    None,
    NeedGrimeNozzle,
    NeedFabricNozzle,
    NeedPremiumDetergent,
}
