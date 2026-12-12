using System;
using UnityEngine;

// 플레이어 설정 값(햅틱 · 음량 · 회전 방식 · 비네트)을 보관하고 PlayerPrefs 에 기록한다.
// 값이 바뀌면 OnChanged 로 알리고, 실제 적용은 GameSettingsApplier 가 맡는다
public static class GameSettings
{
    private const string HAPTIC_KEY = "Settings.UseHaptic";
    private const string VOLUME_KEY = "Settings.MasterVolume";
    private const string SMOOTH_TURN_KEY = "Settings.UseSmoothTurn";
    private const string VIGNETTE_KEY = "Settings.UseVignette";

    private const bool DEFAULT_HAPTIC = true;
    private const float DEFAULT_VOLUME = 1f;
    private const bool DEFAULT_SMOOTH_TURN = true;
    private const bool DEFAULT_VIGNETTE = false;

    private static bool _useHaptic;
    private static float _masterVolume;
    private static bool _useSmoothTurn;
    private static bool _useVignette;

    public static event Action OnChanged;

    public static bool UseHaptic
    {
        get => _useHaptic;
        set
        {
            if(_useHaptic == value) return;
            _useHaptic = value;
            PlayerPrefs.SetInt(HAPTIC_KEY, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    public static float MasterVolume
    {
        get => _masterVolume;
        set
        {
            float volume = Mathf.Clamp01(value);
            if(Mathf.Approximately(_masterVolume, volume)) return;
            _masterVolume = volume;
            PlayerPrefs.SetFloat(VOLUME_KEY, volume);
            OnChanged?.Invoke();
        }
    }

    public static bool UseSmoothTurn
    {
        get => _useSmoothTurn;
        set
        {
            if(_useSmoothTurn == value) return;
            _useSmoothTurn = value;
            PlayerPrefs.SetInt(SMOOTH_TURN_KEY, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    public static bool UseVignette
    {
        get => _useVignette;
        set
        {
            if(_useVignette == value) return;
            _useVignette = value;
            PlayerPrefs.SetInt(VIGNETTE_KEY, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    // PlayerPrefs 는 메모리에만 기록되다가 정상 종료 때 디스크에 저장된다.
    // 헤드셋은 앱이 강제 종료될 수 있어서, 설정창을 닫을 때 직접 저장한다
    public static void Save() => PlayerPrefs.Save();

    // 씬보다 먼저 저장된 값을 불러온다. 도메인 리로드를 끈 에디터에서도 이전 플레이의 구독이 남지 않도록 이벤트를 비운다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        OnChanged = null;

        _useHaptic = PlayerPrefs.GetInt(HAPTIC_KEY, DEFAULT_HAPTIC ? 1 : 0) == 1;
        _masterVolume = PlayerPrefs.GetFloat(VOLUME_KEY, DEFAULT_VOLUME);
        _useSmoothTurn = PlayerPrefs.GetInt(SMOOTH_TURN_KEY, DEFAULT_SMOOTH_TURN ? 1 : 0) == 1;
        _useVignette = PlayerPrefs.GetInt(VIGNETTE_KEY, DEFAULT_VIGNETTE ? 1 : 0) == 1;
    }
}
