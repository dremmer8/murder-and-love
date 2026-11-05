using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scrolls credit names from below the screen off the top, then fades in a thank-you line.
/// </summary>
[DisallowMultipleComponent]
public class CreditsRoller : MonoBehaviour
{
    const string ThankYouFallback = "Thank you so much for playing!";

    [SerializeField] RectTransform background;
    [SerializeField] float scrollSpeed = 90f;
    [SerializeField] float edgePadding = 80f;
    [SerializeField] float thankYouFadeDuration = 0.8f;
    [SerializeField] float thankYouHoldDuration = 3.5f;
    [SerializeField] int thankYouFontSize = 28;

    RectTransform _scrollRoot;
    CanvasGroup _thankYouGroup;
    bool _prepared;

    public IEnumerator Play()
    {
        Prepare();
        yield return ScrollRoutine();
        yield return ThankYouRoutine();
    }

    void Prepare()
    {
        if (_prepared)
            return;

        _prepared = true;

        if (GetComponent<RectMask2D>() == null)
            gameObject.AddComponent<RectMask2D>();

        if (background == null)
        {
            Transform panel = transform.Find("Panel");
            if (panel != null)
                background = panel as RectTransform;
        }

        var scrollGo = new GameObject("CreditsScroll", typeof(RectTransform));
        _scrollRoot = scrollGo.GetComponent<RectTransform>();
        _scrollRoot.SetParent(transform, false);
        _scrollRoot.anchorMin = new Vector2(0.5f, 0.5f);
        _scrollRoot.anchorMax = new Vector2(0.5f, 0.5f);
        _scrollRoot.pivot = new Vector2(0.5f, 0.5f);
        _scrollRoot.anchoredPosition = Vector2.zero;
        _scrollRoot.sizeDelta = Vector2.zero;

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child == _scrollRoot)
                continue;
            if (background != null && child == background)
                continue;

            child.SetParent(_scrollRoot, true);
        }

        _scrollRoot.SetAsLastSibling();
        CreateThankYou();
    }

    void CreateThankYou()
    {
        var go = new GameObject("ThankYou", typeof(RectTransform), typeof(CanvasRenderer));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(900f, 120f);

        var label = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset localeFont = LocalizationService.CurrentFont;
        if (localeFont != null)
            label.font = localeFont;
        else
        {
            TMP_Text sample = GetComponentInChildren<TMP_Text>(true);
            if (sample != null)
            {
                label.font = sample.font;
                label.fontSharedMaterial = sample.fontSharedMaterial;
            }
        }

        label.fontSize = thankYouFontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        label.text = LocalizationService.Get(LocalizationKeys.CreditsThankYou, ThankYouFallback);

        _thankYouGroup = go.AddComponent<CanvasGroup>();
        _thankYouGroup.alpha = 0f;
        _thankYouGroup.blocksRaycasts = false;
        _thankYouGroup.interactable = false;
        go.SetActive(false);

        LocalizedFontApplier.ApplyNow();
    }

    IEnumerator ScrollRoutine()
    {
        if (_scrollRoot == null)
            yield break;

        Canvas.ForceUpdateCanvases();

        RectTransform view = transform as RectTransform;
        float viewHeight = view != null ? view.rect.height : 1080f;
        GetContentVerticalRange(_scrollRoot, out float contentMinY, out float contentMaxY);

        float startY = -viewHeight * 0.5f - edgePadding - contentMaxY;
        float endY = viewHeight * 0.5f + edgePadding - contentMinY;
        if (endY < startY)
            endY = startY;

        _scrollRoot.anchoredPosition = new Vector2(0f, startY);

        float distance = endY - startY;
        float duration = scrollSpeed > 0.01f ? distance / scrollSpeed : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            _scrollRoot.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, t));
            yield return null;
        }

        _scrollRoot.anchoredPosition = new Vector2(0f, endY);
        _scrollRoot.gameObject.SetActive(false);
    }

    IEnumerator ThankYouRoutine()
    {
        if (_thankYouGroup == null)
            yield break;

        _thankYouGroup.gameObject.SetActive(true);
        yield return FadeThankYou(1f, thankYouFadeDuration);

        if (thankYouHoldDuration > 0f)
            yield return new WaitForSeconds(thankYouHoldDuration);
    }

    IEnumerator FadeThankYou(float target, float duration)
    {
        float start = _thankYouGroup.alpha;
        if (duration <= 0f)
        {
            _thankYouGroup.alpha = target;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _thankYouGroup.alpha = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }

        _thankYouGroup.alpha = target;
    }

    static void GetContentVerticalRange(RectTransform root, out float minY, out float maxY)
    {
        minY = 0f;
        maxY = 0f;
        if (root == null)
            return;

        var corners = new Vector3[4];
        bool any = false;
        minY = float.MaxValue;
        maxY = float.MinValue;

        for (int i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i) as RectTransform;
            if (child == null || !child.gameObject.activeInHierarchy)
                continue;

            child.GetWorldCorners(corners);
            for (int c = 0; c < 4; c++)
            {
                Vector3 local = root.InverseTransformPoint(corners[c]);
                if (local.y < minY)
                    minY = local.y;
                if (local.y > maxY)
                    maxY = local.y;
                any = true;
            }
        }

        if (!any)
        {
            minY = 0f;
            maxY = 0f;
        }
    }
}
