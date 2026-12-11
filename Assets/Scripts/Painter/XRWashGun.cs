using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class XRWashGun : MonoBehaviour
{
    [SerializeField] private WaterStream _waterStream;

    [Header("Haptic")]
    [SerializeField] private bool _useHaptic = false;
    [SerializeField, Range(0f, 1f)] private float _hapticAmplitude = 0.3f;
    [SerializeField] private float _hapticInterval = 0.1f;

    [Header("Audio")]
    [Tooltip("비어 있으면 소리 없이 동작")]
    [SerializeField] private AudioSource _sprayAudio;

    private XRGrabInteractable _grabInteractable;

    private bool _isGrabbed;
    private bool _isTriggered;
    private float _hapticTimer;

    private void Awake() => CacheComponent();
    private void OnDisable() => Grabbed(false);
    private void Update() => UpdateHaptic();

    public void Grabbed(bool value)
    {
        _isGrabbed = value;
        if (value) return;

        Trigger(false);
    }

    public void Trigger(bool value)
    {
        _isTriggered = value && _isGrabbed;
        SetSpray(_isTriggered);
        SetSprayAudio(_isTriggered);
    }

    private void SetSpray(bool isSpraying)
    {
        if (isSpraying)
        {
            _waterStream.Play();
            _hapticTimer = 0;
        }
        else
        {
            _waterStream.Stop();
        }
    }

    private void UpdateHaptic()
    {
        if (!_useHaptic || !_isTriggered) return;

        _hapticTimer -= Time.deltaTime;

        if (_hapticTimer > 0) return;

        _hapticTimer = _hapticInterval;

        if (_grabInteractable.firstInteractorSelecting is XRBaseInputInteractor interactor)
        {
            interactor.SendHapticImpulse(_hapticAmplitude, _hapticInterval * 1.2f);
        }
    }

    private void SetSprayAudio(bool isSpraying)
    {
        if (_sprayAudio == null) return;

        if (isSpraying && !_sprayAudio.isPlaying)
        {
            _sprayAudio.Play();
        }
        else if (!isSpraying)
        {
            _sprayAudio.Stop();
        }
    }

    private void CacheComponent()
    {
        _grabInteractable = GetComponent<XRGrabInteractable>();
    }
}
