using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Paintable), typeof(XRGrabInteractable))]
public class Edible : MonoBehaviour
{
    [SerializeField] private AudioClip _eatSound;
    [SerializeField, Range(0f, 1f)] private float _eatVolume = 1f;

    private Paintable _paintable;
    private XRGrabInteractable _grabInteractable;

    private void Awake() => CacheComponent();

    private void OnTriggerEnter(Collider other)
    {
        if(!other.TryGetComponent(out MouthTrigger _)) return;
        if(!_paintable.IsCleanClear || !_grabInteractable.isSelected) return;

        Eat();
    }

    private void Eat()
    {
        if(_eatSound != null) AudioSource.PlayClipAtPoint(_eatSound, transform.position, _eatVolume);

        Destroy(gameObject);
    }

    private void CacheComponent()
    {
        _paintable = GetComponent<Paintable>();
        _grabInteractable = GetComponent<XRGrabInteractable>();
    }
}
