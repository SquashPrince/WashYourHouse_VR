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

    public float Speed => _speed;
    public float Radius => _radius;
    public float Strength => _strength;
    public float Aspect => _aspect;
}
