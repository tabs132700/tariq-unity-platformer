using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HUDController : MonoBehaviour
{
    public static HUDController instance;
    [SerializeField] Image[] images;
    [SerializeField] Sprite fullHeart, brokenHeart;
    [SerializeField] Vector3 worldOffset = new Vector3(0f, 1.35f, 0f);
    [SerializeField] int sortingOrder = 50;
    [SerializeField] Vector2 heartSize = new Vector2(0.42f, 0.42f);
    [SerializeField] float heartSpacing = 0.36f;

    Canvas canvas;
    RectTransform rectTransform;

    private void Awake()
    {
        instance = this;
        canvas = GetComponent<Canvas>();
        rectTransform = transform as RectTransform;
        ApplyLayout();
        LayoutHearts();
    }

    void LateUpdate()
    {
        if (canvas != null && canvas.worldCamera == null && Camera.main != null)
            canvas.worldCamera = Camera.main;
    }

    void ApplyLayout()
    {
        if (rectTransform != null)
        {
            rectTransform.localPosition = worldOffset;
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
        }

        if (canvas == null)
            return;

        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingOrder = sortingOrder;
        if (Camera.main != null)
            canvas.worldCamera = Camera.main;
    }

    void LayoutHearts()
    {
        EnsureHeartImages();
        if (images == null || images.Length == 0)
            return;

        var heartsRoot = images[0].transform.parent as RectTransform;
        float totalWidth = heartSize.x + heartSpacing * (images.Length - 1);
        if (heartsRoot != null)
        {
            var layoutGroup = heartsRoot.GetComponent<HorizontalLayoutGroup>();
            if (layoutGroup != null)
                layoutGroup.enabled = false;

            heartsRoot.anchorMin = new Vector2(0.5f, 0.5f);
            heartsRoot.anchorMax = new Vector2(0.5f, 0.5f);
            heartsRoot.pivot = new Vector2(0.5f, 0.5f);
            heartsRoot.anchoredPosition = Vector2.zero;
            heartsRoot.sizeDelta = new Vector2(totalWidth + heartSize.x, heartSize.y + heartSize.y * 0.4f);
        }

        if (rectTransform != null)
            rectTransform.sizeDelta = new Vector2(totalWidth + heartSize.x * 1.4f, heartSize.y * 1.8f);

        float startX = -heartSpacing * (images.Length - 1) * 0.5f;
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] == null)
                continue;

            images[i].enabled = true;
            images[i].preserveAspect = true;
            var heartRect = images[i].rectTransform;
            heartRect.anchorMin = new Vector2(0.5f, 0.5f);
            heartRect.anchorMax = new Vector2(0.5f, 0.5f);
            heartRect.pivot = new Vector2(0.5f, 0.5f);
            heartRect.anchoredPosition = new Vector2(startX + heartSpacing * i, 0f);
            heartRect.sizeDelta = heartSize;
            heartRect.localScale = Vector3.one;
        }
    }

    void EnsureHeartImages()
    {
        if (images == null || images.Length == 0)
        {
            images = GetComponentsInChildren<Image>(true);
            SortImagesBySibling();
        }

        PlayerController player = GetComponentInParent<PlayerController>();
        int expectedHeartCount = player != null ? player.MaxHealth : 0;
        if (expectedHeartCount <= 0 || images == null || images.Length == 0 || images.Length >= expectedHeartCount)
            return;

        var buffer = new List<Image>(images);
        Image template = buffer[0];
        RectTransform parent = template.transform.parent as RectTransform;
        if (parent == null)
            return;

        while (buffer.Count < expectedHeartCount)
        {
            Image clone = Instantiate(template.gameObject, parent).GetComponent<Image>();
            clone.name = $"Image ({buffer.Count})";
            clone.sprite = fullHeart != null ? fullHeart : template.sprite;
            clone.color = template.color;
            buffer.Add(clone);
        }

        images = buffer.ToArray();
        SortImagesBySibling();
    }

    void SortImagesBySibling()
    {
        if (images == null)
            return;

        System.Array.Sort(images, (left, right) =>
        {
            if (left == null && right == null)
                return 0;
            if (left == null)
                return 1;
            if (right == null)
                return -1;

            return left.transform.GetSiblingIndex().CompareTo(right.transform.GetSiblingIndex());
        });
    }

    public void Repaint(int health)
    {
        EnsureHeartImages();
        if (images == null || images.Length == 0)
            return;

        LayoutHearts();

        for (int i = 0; i < images.Length; i++)
            images[i].sprite = brokenHeart;

        int clampedHealth = Mathf.Clamp(health, 0, images.Length);
        for (int i = 0; i < clampedHealth; i++)
            images[i].sprite = fullHeart;
    }
}
