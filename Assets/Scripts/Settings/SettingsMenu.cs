using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private InputActionReference _toggleAction;
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _head;

    [Header("UI")]
    [SerializeField] private Toggle _hapticToggle;
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private Toggle _smoothTurnToggle;
    [SerializeField] private Toggle _vignetteToggle;
    [SerializeField] private Button _tutorialButton;

    [Header("Tutorial")]
    [SerializeField] private TutorialPanel _tutorialPanel;

    [Header("Placement")]
    [SerializeField] private float _distance = 0.8f;
    [SerializeField] private float _heightOffset = -0.1f;

    private void OnEnable()
    {
        BindToggleActionEvent();
        BindUIEvent();
    }

    private void OnDisable()
    {
        UnbindToggleActionEvent();
        UnbindUIEvent();
    }

    private void Start() => Init();

    private void OnToggleActionPerformed(InputAction.CallbackContext context)
    {
        if(_panel.activeSelf) Close();
        else Open();
    }

    private void Open()
    {
        PanelPlacement.PlaceInFrontOfHead(_panel.transform, _head, _distance, _heightOffset);
        SyncUI();
        _panel.SetActive(true);
    }

    public void Close()
    {
        _panel.SetActive(false);
        GameSettings.Save();
    }

    private void SyncUI()
    {
        _hapticToggle.SetIsOnWithoutNotify(GameSettings.UseHaptic);
        _volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        _smoothTurnToggle.SetIsOnWithoutNotify(GameSettings.UseSmoothTurn);
        _vignetteToggle.SetIsOnWithoutNotify(GameSettings.UseVignette);
    }

    private void OnHapticChanged(bool isOn) => GameSettings.UseHaptic = isOn;

    private void OnVolumeChanged(float value) => GameSettings.MasterVolume = value;

    private void OnSmoothTurnChanged(bool isOn) => GameSettings.UseSmoothTurn = isOn;

    private void OnVignetteChanged(bool isOn) => GameSettings.UseVignette = isOn;

    // 설정창을 닫고 튜토리얼을 첫 장부터 다시 띄운다
    private void OnTutorialClicked()
    {
        Close();
        _tutorialPanel.Open();
    }

    private void Init()
    {
        _volumeSlider.minValue = 0f;
        _volumeSlider.maxValue = 1f;
        _panel.SetActive(false);
    }

    private void BindToggleActionEvent()
    {
        UnbindToggleActionEvent();
        _toggleAction.action.performed += OnToggleActionPerformed;
    }

    private void UnbindToggleActionEvent()
    {
        _toggleAction.action.performed -= OnToggleActionPerformed;
    }

    private void BindUIEvent()
    {
        UnbindUIEvent();
        _hapticToggle.onValueChanged.AddListener(OnHapticChanged);
        _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        _smoothTurnToggle.onValueChanged.AddListener(OnSmoothTurnChanged);
        _vignetteToggle.onValueChanged.AddListener(OnVignetteChanged);
        _tutorialButton.onClick.AddListener(OnTutorialClicked);
    }

    private void UnbindUIEvent()
    {
        _hapticToggle.onValueChanged.RemoveListener(OnHapticChanged);
        _volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        _smoothTurnToggle.onValueChanged.RemoveListener(OnSmoothTurnChanged);
        _vignetteToggle.onValueChanged.RemoveListener(OnVignetteChanged);
        _tutorialButton.onClick.RemoveListener(OnTutorialClicked);
    }
}
