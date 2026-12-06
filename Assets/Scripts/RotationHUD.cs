using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact field-note HUD driven by the active rotation area.</summary>
public class RotationHUD : MonoBehaviour
{
    private static readonly Color Ink = new Color(0.045f, 0.075f, 0.075f, 0.94f);
    private static readonly Color Paper = new Color(0.88f, 0.84f, 0.72f, 1f);
    private static readonly Color Muted = new Color(0.57f, 0.66f, 0.61f, 1f);
    private static readonly Color Signal = new Color(0.89f, 0.68f, 0.34f, 1f);

    private WorldRotation worldRotation;
    private TMP_Text roomText;
    private TMP_Text memoryText;
    private TMP_Text hintText;
    private GameObject endingCard;
    private float nextRefresh;
    private float hintUntil;
    private string transientHint;

    private void Start()
    {
        worldRotation = FindAnyObjectByType<WorldRotation>();
        BuildCanvas();
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.15f;
            Refresh();
        }

        if (hintText != null && Time.unscaledTime > hintUntil && !string.IsNullOrEmpty(transientHint))
        {
            transientHint = null;
            RefreshHint();
        }
    }

    public void ShowHint(string message)
    {
        transientHint = message;
        hintUntil = Time.unscaledTime + 3.25f;
        RefreshHint();
    }

    private void BuildCanvas()
    {
        var canvasObject = new GameObject("Field Notes HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var status = MakePanel(canvasObject.transform, "Room status", new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(20, -20), new Vector2(300, 64), Ink);
        AddText(status, "01   /   THE DROWNED INDEX", 15, Paper,
            new Vector2(12, -9), new Vector2(276, 22), FontStyles.Bold, out roomText);
        AddText(status, "MEMORIES   0 / 3", 12, Signal,
            new Vector2(12, -36), new Vector2(276, 18), FontStyles.Bold, out memoryText);

        hintText = AddText(canvasObject.transform, "", 15, Paper, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 26), new Vector2(720, 30), FontStyles.Bold);

        endingCard = new GameObject("Memory restored", typeof(RectTransform), typeof(Image));
        endingCard.transform.SetParent(canvasObject.transform, false);
        var endingRect = endingCard.GetComponent<RectTransform>();
        endingRect.anchorMin = Vector2.zero;
        endingRect.anchorMax = Vector2.one;
        endingRect.offsetMin = Vector2.zero;
        endingRect.offsetMax = Vector2.zero;
        endingCard.GetComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.97f);
        AddText(endingCard.transform, "THE ROOM LET GO", 36, Paper,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, 12),
            new Vector2(600, 60), FontStyles.Bold);
        AddText(endingCard.transform, "Some places only open when remembered.\n\nA   /   RETURN TO THE FIRST ROOM",
            19, Muted, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -42),
            new Vector2(600, 74), FontStyles.Normal);
        endingCard.SetActive(false);
    }

    public void ShowEnding()
    {
        if (endingCard != null)
            endingCard.SetActive(true);
    }

    public void HideEnding()
    {
        if (endingCard != null)
            endingCard.SetActive(false);
    }

    private void Refresh()
    {
        if (worldRotation == null || roomText == null)
            return;

        RotationArea area = worldRotation.CurrentArea;
        if (area != null)
            roomText.text = area.areaTitle;
        memoryText.text = area == null
            ? "MEMORIES   —"
            : $"MEMORIES   {area.CollectedMemoryFragments} / {area.requiredMemoryFragments}";
        RefreshHint();
    }

    private void RefreshHint()
    {
        if (hintText == null || worldRotation == null)
            return;

        if (!string.IsNullOrEmpty(transientHint) && Time.unscaledTime <= hintUntil)
        {
            hintText.text = transientHint;
            hintText.color = Signal;
            return;
        }

        RotationArea area = worldRotation.CurrentArea;
        if (area == null)
        {
            hintText.text = "WASD  MOVE     MOUSE  LOOK";
            hintText.color = Paper;
            return;
        }

        if (area.CollectedMemoryFragments < area.requiredMemoryFragments)
        {
            hintText.text = !area.IsPlayerAtRotationAnchor(worldRotation.player)
                ? "FOLLOW THE BRASS INLAY TO THE COMPASS"
                : worldRotation.RotationsUsedInArea == 0
                    ? ((area.allowedRotations & WorldRotation.RotationDirection.Right) != 0 ? "E   /   LOWER THE WALL" : "Q   /   LOWER THE WALL")
                    : "FOLLOW THE LIT SLABS TO THE MEMORIES";
            hintText.color = Signal;
            return;
        }

        hintText.text = worldRotation.RotationsUsedInArea == 0
            ? "TURN THE WALL TO OPEN THE WAY"
            : "THE DOORWAY IS OPEN";
        hintText.color = Paper;
    }

    private static RectTransform MakePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin == Vector2.zero ? Vector2.zero : anchorMin;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text AddText(Transform parent, string value, float size, Color color,
        Vector2 position, Vector2 dimensions, FontStyles style, out TMP_Text result)
    {
        var go = new GameObject("Text — " + value, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        var text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
        result = text;
        return text;
    }

    private static TMP_Text AddText(Transform parent, string value, float size, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions, FontStyles style)
    {
        var text = AddText(parent, value, size, color, position, dimensions, style, out TMP_Text result);
        var rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        rect.anchoredPosition = position;
        return result;
    }

    private static TMP_Text AddText(Transform parent, string value, float size, Color color,
        Vector2 position, Vector2 dimensions, FontStyles style)
    {
        return AddText(parent, value, size, color, position, dimensions, style, out _);
    }
}
