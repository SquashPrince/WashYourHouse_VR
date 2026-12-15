using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 버그로 벽 · 바닥 밖으로 빠진 물건을 받아 배달 지점으로 돌려보내는 거름망.
// 집 아래에 크게 깐 Trigger 에 닿은 Rigidbody 를 종류 · 레이어와 상관없이 모두 배달 지점에 다시 놓는다
[RequireComponent(typeof(Collider))]
public class ItemBugCatcher : MonoBehaviour
{
    [SerializeField] private DeliverySpot _deliverySpot;

    private void OnTriggerEnter(Collider other) => Catch(other);

    private void Catch(Collider other)
    {
        // Rigidbody 가 없는 것(CharacterController 로 움직이는 플레이어 등)은 옮기지 않는다
        Rigidbody body = other.attachedRigidbody;
        if(body == null) return;

        // 손 · 소켓이 잡고 있는 물건(총에 꽂힌 파츠 등)은 잡고 있는 쪽이 돌아올 때 함께 따라온다
        if(body.TryGetComponent(out IXRSelectInteractable interactable) && interactable.isSelected) return;

        _deliverySpot.Receive(body);
    }
}
