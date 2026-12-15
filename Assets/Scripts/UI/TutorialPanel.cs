using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 실행할 때마다 머리 앞에 게임 규칙을 페이지로 보여 주고, 설정창에서 다시 열 수 있다
// 페이지마다 아이콘과 글을 배치한 오브젝트를 두고, 넘길 때 그 페이지만 켠다
public class TutorialPanel : MonoBehaviour
{
    [Serializable]
    private class Page
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private string _title;

        public GameObject Root => _root;
        public string Title => _title;
    }

    private const string NEXT_TEXT = "다음";
    private const string START_TEXT = "시작하기";

    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _head;

    [SerializeField] private List<Page> _pages = new();

    [Header("UI")]
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _pageLabel;
    [SerializeField] private Button _prevButton;
    [SerializeField] private Button _nextButton;
    [SerializeField] private TMP_Text _nextButtonLabel;
    [SerializeField] private Button _closeButton;

    [Header("Placement")]
    [SerializeField] private float _distance = 0.8f;
    [SerializeField] private float _heightOffset = -0.1f;
    [Tooltip("시작 직후 머리 추적이 잡힐 때까지 기다렸다가 띄우는 시간(초)")]
    [SerializeField, Min(0f)] private float _openDelay = 0.5f;

    private int _pageIndex;

    private bool IsLastPage => _pageIndex >= _pages.Count - 1;

    private void OnEnable() => BindUIEvent();
    private void OnDisable() => UnbindUIEvent();

    private void Start() => Init();

    // 첫 장부터 머리 앞에 띄운다 (설정창의 "튜토리얼 다시 보기" 에서도 호출)
    public void Open()
    {
        if(_pages.Count == 0) return;

        PanelPlacement.PlaceInFrontOfHead(_panel.transform, _head, _distance, _heightOffset);
        ShowPage(0);
        _panel.SetActive(true);
    }

    public void Close() => _panel.SetActive(false);

    private IEnumerator OpenAfterDelay()
    {
        yield return new WaitForSeconds(_openDelay);
        Open();
    }

    private void ShowPage(int index)
    {
        _pageIndex = Mathf.Clamp(index, 0, _pages.Count - 1);
        Page page = _pages[_pageIndex];

        for(int i = 0; i < _pages.Count; i++)
        {
            _pages[i].Root.SetActive(i == _pageIndex);
        }

        _titleLabel.text = page.Title;

        _pageLabel.text = $"{_pageIndex + 1} / {_pages.Count}";
        _prevButton.interactable = _pageIndex > 0;
        _nextButtonLabel.text = IsLastPage ? START_TEXT : NEXT_TEXT;
    }

    private void OnPrevClicked() => ShowPage(_pageIndex - 1);

    // 마지막 장의 "시작하기" 는 닫기로 동작한다
    private void OnNextClicked()
    {
        if(IsLastPage) Close();
        else ShowPage(_pageIndex + 1);
    }

    private void Init()
    {
        _panel.SetActive(false);
        StartCoroutine(OpenAfterDelay());
    }

    private void BindUIEvent()
    {
        UnbindUIEvent();
        _prevButton.onClick.AddListener(OnPrevClicked);
        _nextButton.onClick.AddListener(OnNextClicked);
        _closeButton.onClick.AddListener(Close);
    }

    private void UnbindUIEvent()
    {
        _prevButton.onClick.RemoveListener(OnPrevClicked);
        _nextButton.onClick.RemoveListener(OnNextClicked);
        _closeButton.onClick.RemoveListener(Close);
    }
}
