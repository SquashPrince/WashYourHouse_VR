using UnityEngine;

// 청소총에 끼우는 파츠. 장착되면 분사 기능에 자신을 등록하고, 자기 위의 소켓(랜스 끝 노즐 자리)도 같은 총에 연결한다
public class WashPart : MonoBehaviour
{
    private const int NOZZLE_TIP_PRIORITY = 2;
    private const int LANCE_TIP_PRIORITY = 1;

    [SerializeField] private WashPartType _type;
    [SerializeField] private SprayModifier _modifier;
    [Tooltip("물이 나가는 끝. 랜스 · 노즐만 지정하고 나머지는 비워 둔다")]
    [SerializeField] private Transform _tip;
    [Tooltip("이 파츠 위에 다른 파츠를 끼우는 소켓 (예: 랜스 끝의 노즐 자리)")]
    [SerializeField] private WashPartSocket[] _childSockets;

    // 세제 통이면 남은 양. 세제가 아니면 null
    private DetergentTank _tank;

    public WashPartType Type => _type;
    public SprayModifier Modifier => _modifier;
    public Transform Tip => _tip;
    public DetergentTank Tank => _tank;
    // 분사 배율에 반영할지. 다 쓴 세제 통은 끼워져 있어도 효과가 없다
    public bool IsEffective => _tank == null || !_tank.IsEmpty;
    // 총의 분사에 연결된 상태인지 (총 · 총에 끼운 랜스에 장착). 보관대에 꽂혀 있을 때는 false
    public bool IsAttached => _attachedSpray != null;

    private WaterSpray _attachedSpray;
    // 노즐과 랜스가 함께 끼워지면 노즐 끝에서 물이 나가도록 노즐을 우선한다
    public int TipPriority => _type == WashPartType.Nozzle ? NOZZLE_TIP_PRIORITY : LANCE_TIP_PRIORITY;

    private void Awake() => CacheComponent();

    public void Attach(WaterSpray spray)
    {
        _attachedSpray = spray;
        spray.AddPart(this);

        foreach (WashPartSocket socket in _childSockets)
        {
            socket.Connect(spray);
        }
    }

    public void Detach(WaterSpray spray)
    {
        // 랜스를 빼면 랜스 끝에 달린 노즐의 효과도 함께 빠진다
        foreach (WashPartSocket socket in _childSockets)
        {
            socket.Disconnect();
        }

        spray.RemovePart(this);
        _attachedSpray = null;
    }

    private void CacheComponent()
    {
        _tank = GetComponent<DetergentTank>();
    }
}
