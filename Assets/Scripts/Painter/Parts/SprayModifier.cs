using UnityEngine;

// 파츠 하나가 분사 성능에 곱하는 배율. 1 이면 변화 없음
[CreateAssetMenu(fileName = "SprayModifier", menuName = "Water Gun/Spray Modifier")]
public class SprayModifier : ScriptableObject
{
    [Tooltip("물줄기 속도(사거리) 배율")]
    [SerializeField, Min(0f)] private float _speed = 1f;
    [Tooltip("청소 반경 배율")]
    [SerializeField, Min(0f)] private float _radius = 1f;
    [Tooltip("청소 세기 배율")]
    [SerializeField, Min(0f)] private float _strength = 1f;
    [Tooltip("청소 영역의 좌우 가로 비율. 1 = 원형, 클수록 좌우로 길어진다")]
    [SerializeField, Min(0.1f)] private float _aspect = 1f;
    [Tooltip("파티클 방출량 배율. 작을수록 듬성듬성 맞아 세밀한 청소가 어렵다")]
    [SerializeField, Min(0.1f)] private float _particleRate = 1f;
    [Tooltip("천이 아닌 표면을 닦을 때 곱하는 세기 배율. 미스트 노즐처럼 천 전용 파츠만 낮춘다")]
    [SerializeField, Min(0f)] private float _nonFabricStrength = 1f;
    [Tooltip("천 표면(침대 · 소파)을 닦을 수 있는지. 미스트 노즐만 켠다")]
    [SerializeField] private bool _canCleanFabric;
    [Tooltip("찌든 때 표면을 닦을 수 있는지. 집중 노즐만 켠다")]
    [SerializeField] private bool _canCleanGrime;
    [Tooltip("고급 세제 전용 표면을 닦을 수 있는지. 고급 세제만 켠다")]
    [SerializeField] private bool _canCleanPremium;

    public float Speed => _speed;
    public float Radius => _radius;
    public float Strength => _strength;
    public float Aspect => _aspect;
    public float ParticleRate => _particleRate;
    public float NonFabricStrength => _nonFabricStrength;
    public bool CanCleanFabric => _canCleanFabric;
    public bool CanCleanGrime => _canCleanGrime;
    public bool CanCleanPremium => _canCleanPremium;
}
