using UnityEngine;

// 통을 움직이거나 기울이면 액체 윗면이 출렁이다 가라앉는다 (Unity Learn : Create a physics-driven liquid shader).
// 이동 속도 · 회전 변화로 출렁임 크기를 키우고, 사인파로 흔들며 점점 줄여 _WobbleX · _WobbleZ 에 넣는다
public class LiquidWobble : MonoBehaviour
{
    private static readonly int WOBBLE_X_ID = Shader.PropertyToID("_WobbleX");
    private static readonly int WOBBLE_Z_ID = Shader.PropertyToID("_WobbleZ");

    // 회전 변화(도)를 이동 속도와 같은 크기로 맞추는 비율 (튜토리얼 값)
    private const float ROTATION_FORCE_SCALE = 0.2f;

    [Tooltip("출렁임의 최대 크기. 액체 윗면이 기울어지는 정도")]
    [SerializeField, Min(0f)] private float _maxWobble = 1f;
    [Tooltip("출렁이는 빠르기 (초당 왕복 수). 진한 액체일수록 작게")]
    [SerializeField, Min(0f)] private float _wobbleSpeed = 1f;
    [Tooltip("출렁임이 가라앉는 빠르기. 진한 액체일수록 크게")]
    [SerializeField, Min(0f)] private float _recovery = 1f;

    private Renderer _renderer;
    // 남은 양(DetergentTank)과 같은 렌더러에 값을 함께 넣으므로 블록을 읽고 덧쓴다
    private MaterialPropertyBlock _block;

    private Vector3 _lastPosition;
    private Vector3 _lastEuler;
    private float _wobbleAmountX;
    private float _wobbleAmountZ;
    private float _elapsed;

    private void Awake()
    {
        CacheComponent();
        Init();
    }

    private void Update() => Wobble();

    private void Wobble()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f) return;

        _elapsed += deltaTime;

        _wobbleAmountX = Mathf.Lerp(_wobbleAmountX, 0f, deltaTime * _recovery);
        _wobbleAmountZ = Mathf.Lerp(_wobbleAmountZ, 0f, deltaTime * _recovery);

        float wave = Mathf.Sin(2f * Mathf.PI * _wobbleSpeed * _elapsed);
        SetWobble(_wobbleAmountX * wave, _wobbleAmountZ * wave);

        AddForce(deltaTime);
    }

    private void AddForce(float deltaTime)
    {
        Vector3 velocity = (transform.position - _lastPosition) / deltaTime;
        Vector3 euler = transform.rotation.eulerAngles;

        // 359° → 0° 처럼 각도가 한 바퀴 넘어갈 때 큰 값이 튀지 않도록 최단 각도 차이를 쓴다
        float rotationDeltaX = Mathf.DeltaAngle(_lastEuler.x, euler.x);
        float rotationDeltaZ = Mathf.DeltaAngle(_lastEuler.z, euler.z);

        float forceX = velocity.x + rotationDeltaZ * ROTATION_FORCE_SCALE;
        float forceZ = velocity.z + rotationDeltaX * ROTATION_FORCE_SCALE;

        _wobbleAmountX = Mathf.Clamp(_wobbleAmountX + forceX * _maxWobble, -_maxWobble, _maxWobble);
        _wobbleAmountZ = Mathf.Clamp(_wobbleAmountZ + forceZ * _maxWobble, -_maxWobble, _maxWobble);

        _lastPosition = transform.position;
        _lastEuler = euler;
    }

    private void SetWobble(float wobbleX, float wobbleZ)
    {
        _renderer.GetPropertyBlock(_block);
        _block.SetFloat(WOBBLE_X_ID, wobbleX);
        _block.SetFloat(WOBBLE_Z_ID, wobbleZ);
        _renderer.SetPropertyBlock(_block);
    }

    private void CacheComponent()
    {
        _renderer = GetComponent<Renderer>();
    }

    private void Init()
    {
        _block = new MaterialPropertyBlock();
        _lastPosition = transform.position;
        _lastEuler = transform.rotation.eulerAngles;
    }
}
