using DG.Tweening;
using TMPro;
using UnityEngine;

// 맞은 위치에 대미지 숫자를 띄워 튀어나오고, 떠오르고, 흐려진 뒤 풀로 돌아가는 클래스
public class DamageFloater : MonoBehaviour, ISpawnable
{
    [Header("글자")]
    [SerializeField] private TextMeshPro _text;

    [Header("직접 클릭 (Manual)")]
    [SerializeField] private Color _manualColor = Color.white;
    [SerializeField] private float _manualScale = 1f;

    [Header("자동 공격 (Auto)")]
    [SerializeField] private Color _autoColor = new Color(0.53f, 0.81f, 0.98f);
    [SerializeField] private float _autoScale = 0.85f;

    [Header("튀어나오기 (Ease.OutBack)")]
    [SerializeField] private float _popDuration = 0.2f;
    [SerializeField] private float _popStartScale = 0.3f;

    [Header("떠오르기")]
    [SerializeField] private float _riseDuration = 0.8f;
    [SerializeField] private float _riseDistance = 1f;

    [Header("흐려지기")]
    [SerializeField] private float _fadeStartTime = 0.4f;
    [SerializeField] private float _fadeDuration = 0.4f;

    private Sequence _sequence;

    private void OnDestroy()
    {
        // 오브젝트가 먼저 사라지면 남은 트윈을 끊는다
        _sequence?.Kill();
    }

    public void OnSpawned()
    {
        // 상태 초기화는 Show에서 한다
    }

    public void OnDespawned()
    {
        // 풀로 돌아갈 때 남은 트윈을 끊는다
        _sequence?.Kill();
        _sequence = null;
    }

    public void Show(ClickInfo clickInfo)
    {
        // 글자 칸이 비어 있으면 이유를 남기고 띄우지 않는다. 남아 쌓이지 않게 풀로 돌려보낸다
        if (_text == null)
        {
            Debug.LogError("DamageText(TextMeshPro) 칸이 비어 있다.", this);
            ObjectSpawnManager.DespawnOrDestroy(gameObject);
            return;
        }

        // 이미 재생 중인 연출이 있으면 끊는다
        _sequence?.Kill();

        // 클릭 종류에 따라 색과 크기를 고른다
        bool isManual = clickInfo.ClickType == ClickType.Manual;
        Color color = isManual ? _manualColor : _autoColor;
        float targetScale = isManual ? _manualScale : _autoScale;

        // 맞은 위치에 "+대미지"를 쓴다
        transform.position = new Vector3(clickInfo.HitPosition.x, clickInfo.HitPosition.y, transform.position.z);
        _text.text = "+" + clickInfo.Damage.ToFormattedString();
        _text.color = color;

        // 목표 크기의 일부에서 시작한다
        transform.localScale = Vector3.one * targetScale * _popStartScale;

        // 튀어나오기, 떠오르기, 흐려지기를 한 시퀀스로 엮는다
        _sequence = DOTween.Sequence();
        _sequence.Insert(0f, transform.DOScale(Vector3.one * targetScale, _popDuration).SetEase(Ease.OutBack));
        _sequence.Insert(0f, transform.DOMoveY(clickInfo.HitPosition.y + _riseDistance, _riseDuration));
        _sequence.Insert(_fadeStartTime, DOTween.ToAlpha(() => _text.color, value => _text.color = value, 0f, _fadeDuration));

        // 연출이 끝나면 풀로 돌려보낸다(매니저가 없으면 지운다)
        _sequence.OnComplete(() =>
        {
            _sequence = null;
            ObjectSpawnManager.DespawnOrDestroy(gameObject);
        });
    }
}
