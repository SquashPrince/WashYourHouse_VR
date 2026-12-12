using UnityEngine;

// 입 위치 표시. Main Camera 아래 작은 Trigger 콜라이더에 붙인다.
// 먹을 수 있는 물건(Edible)이 이 Trigger 에 닿으면 먹은 것으로 판정한다
[RequireComponent(typeof(Collider))]
public class MouthTrigger : MonoBehaviour
{
}
