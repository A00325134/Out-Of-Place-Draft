using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact field-note HUD driven by the active rotation area.</summary>
public class RotationHUD : MonoBehaviour
{
    private static readonly string[] DirectionNames = { "Q LEFT", "E RIGHT", "R FORWARD", "F BACK" };
    private static readonly Color Ink = new Color(0.045f, 0.075f, 0.075f, 0.94f);
    private static readonly Color Paper = new Color(0.88f, 0.84f, 0.72f, 1f);
    private static readonly Color Muted = new Color(0.57f, 0.66f, 0.61f, 1f);
    private static readonly Color Signal = new Color(0.89f, 0.68f, 0.34f, 1f);
    private static readonly Color Locked = new Color(0.39f, 0.45f, 0.41f, 1f);

    private WorldRotation worldRotation;
    private TMP_Text roomText;
    private TMP_Text objectiveText;
    private TMP_Text countText;
    private TMP_Text memoryText;
    private TMP_Text hintText;
    private GameObject endingCard;
    private TMP_Text[] directionText = new TMP_Text[4];
    private Image[] directionCards = new Image[4];
    private TMP_Text[] objectiveStepText = new TMP_Text[4];
    private Image[] objectiveStepCards = new Image[4];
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

        // Small, glanceable panels leave most of the view open for navigation.
        var status = MakePanel(canvasObject.transform, "Room status", new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(24, -24), new Vector2(350, 96), Ink);
        AddText(status, "OUT OF PLACE   /   ROOM", 12, Muted, new Vector2(14, -10), new Vector2(320, 18), FontStyles.Bold);
        AddText(status, "01   /   THE DROWNED INDEX", 17, Paper, new Vector2(14, -32), new Vector2(320, 25), FontStyles.Bold, out roomText);
        AddText(status, "MEMORIES  0 / 3     TURNS  1", 13, Signal, new Vector2(14, -65), new Vector2(320, 20), FontStyles.Bold, out memoryText);
        countText = memoryText;

        var controls = MakePanel(canvasObject.transform, "Rotation status", new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(24, -132), new Vector2(350, 110), Ink);
        AddText(controls, "ROTATIONS   /   Q E R F", 12, Muted,
            new Vector2(14, -10), new Vector2(320, 18), FontStyles.Bold);
        string[] keys = { "Q", "E", "R", "F" };
        for (int i = 0; i < 4; i++)
        {
            AddText(controls, DirectionNames[i] + "  LOCKED", 11, Locked,
                new Vector2(14 + (i % 2) * 165, -37 - (i / 2) * 29), new Vector2(155, 20), FontStyles.Bold, out directionText[i]);
            directionCards[i] = null;
        }
        var routePanel = MakePanel(canvasObject.transform, "Level route panel", Vector2.one, Vector2.one,
            new Vector2(-24, -24), new Vector2(390, 285), Ink);
        AddText(routePanel, "YOUR WAY THROUGH", 17, Signal,
            new Vector2(16, -14), new Vector2(350, 24), FontStyles.Bold);
        AddText(routePanel, "Find the compass. Lower the wall, gather the three memories, then cross.", 12, Paper,
            new Vector2(16, -40), new Vector2(350, 40), FontStyles.Normal, out objectiveText);
        for (int i = 0; i < objectiveStepText.Length; i++)
        {
            var row = MakePanel(routePanel, "Route step " + (i + 1), Vector2.zero, Vector2.zero,
                new Vector2(16, 154 - i * 48), new Vector2(358, 40), new Color(0.09f, 0.14f, 0.13f, 0.98f));
            objectiveStepCards[i] = row.GetComponent<Image>();
            AddText(row, "", 12, Muted, new Vector2(10, -6), new Vector2(338, 28),
                FontStyles.Normal, out objectiveStepText[i]);
        }

        hintText = AddText(canvasObject.transform, "", 18, Paper, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 38), new Vector2(620, 38), FontStyles.Bold);
        var hintBg = MakePanel(canvasObject.transform, "Prompt backing", new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 34), new Vector2(640, 46), new Color(Ink.r, Ink.g, Ink.b, 0.88f));
        hintBg.transform.SetAsFirstSibling();
        hintText.transform.SetAsLastSibling();

        endingCard = new GameObject("Memory restored", typeof(RectTransform), typeof(Image));
        endingCard.transform.SetParent(canvasObject.transform, false);
        var endingRect = endingCard.GetComponent<RectTransform>();
        endingRect.anchorMin = Vector2.zero;
        endingRect.anchorMax = Vector2.one;
        endingRect.offsetMin = Vector2.zero;
        endingRect.offsetMax = Vector2.zero;
        endingCard.GetComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.97f);
        AddText(endingCard.transform, "OUT OF PLACE    /    A SHORT JOURNEY", 20, Signal,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, 82),
            new Vector2(600, 34), FontStyles.Bold);
        AddText(endingCard.transform, "THE ROOM LET GO", 42, Paper,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, 12),
            new Vector2(600, 60), FontStyles.Bold);
        AddText(endingCard.transform, "You turned the quiet places until they made a way home.\n\nThe story can keep growing from here.",
            23, Muted, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -64),
            new Vector2(600, 110), FontStyles.Normal);
        endingCard.SetActive(false);
    }

    public void ShowEnding()
    {
        if (endingCard != null)
            endingCard.SetActive(true);
    }

    private void Refresh()
    {
        if (worldRotation == null || roomText == null)
            return;

        RotationArea area = worldRotation.CurrentArea;
        if (area != null)
        {
            roomText.text = area.areaTitle;
            objectiveText.text = area.objective;
        }

        var flags = worldRotation.allowedRotations;
        WorldRotation.RotationDirection[] directions =
        {
            WorldRotation.RotationDirection.Left,
            WorldRotation.RotationDirection.Right,
            WorldRotation.RotationDirection.Forward,
            WorldRotation.RotationDirection.Backward
        };

        for (int i = 0; i < directions.Length; i++)
        {
            bool allowed = (flags & directions[i]) != 0;
            bool spent = worldRotation.RotationsRemaining == 0;
            string state = !allowed ? "LOCKED" : spent ? "USED" :
                area != null && !area.IsPlayerAtRotationAnchor(worldRotation.player) ? "GO TO DAIS" : "READY";
            directionText[i].text = DirectionNames[i] + "  " + state;
            directionText[i].color = !allowed ? Locked : spent ? Muted : Signal;
            if (directionCards[i] != null)
                directionCards[i].color = !allowed
                    ? new Color(0.075f, 0.105f, 0.10f, 0.92f)
                    : spent ? new Color(0.10f, 0.12f, 0.11f, 0.94f)
                    : new Color(0.16f, 0.18f, 0.14f, 0.98f);
        }

        string turns = worldRotation.RotationsRemaining < 0 ? "UNLIMITED" : worldRotation.RotationsRemaining.ToString();
        memoryText.text = area == null
            ? $"MEMORIES  —     TURNS  {turns}"
            : $"MEMORIES  {area.CollectedMemoryFragments} / {area.requiredMemoryFragments}     TURNS  {turns}";

        RefreshObjectives(area);

        RefreshHint();
    }

    private void RefreshObjectives(RotationArea area)
    {
        for (int i = 0; i < objectiveStepText.Length; i++)
        {
            if (area == null || area.orderedObjectives == null || i >= area.orderedObjectives.Length || area.orderedObjectives[i] == null)
            {
                objectiveStepText[i].text = "";
                objectiveStepCards[i].enabled = false;
                continue;
            }

            objectiveStepCards[i].enabled = true;
            var step = area.orderedObjectives[i];
            bool complete = IsObjectiveComplete(area, step);
            bool current = !complete;
            for (int previous = 0; previous < i; previous++)
            {
                var previousStep = area.orderedObjectives[previous];
                if (previousStep == null) continue;
                bool previousComplete = IsObjectiveComplete(area, previousStep);
                if (!previousComplete)
                {
                    current = false;
                    break;
                }
            }

            string marker = complete ? "✓" : current ? "›" : "·";
            objectiveStepText[i].text = $"{marker}   {i + 1:00}   {step.description}";
            objectiveStepText[i].color = complete ? Muted : current ? Paper : Muted;
            objectiveStepText[i].fontStyle = complete ? FontStyles.Strikethrough : FontStyles.Normal;
            objectiveStepCards[i].color = current
                ? new Color(0.18f, 0.19f, 0.14f, 1f)
                : new Color(0.09f, 0.14f, 0.13f, 0.92f);
        }
    }

    private bool IsObjectiveComplete(RotationArea area, RotationArea.ObjectiveMilestone step)
    {
        return worldRotation.RotationsUsedInArea >= step.rotationsRequired &&
               area.CollectedMemoryFragments >= step.memoriesRequired &&
               (!step.rotationAnchorRequired || area.HasReachedRotationAnchor);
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
            hintText.text = "WASD MOVE   ·   FIND THE BRASS TURN MARK";
            hintText.color = Paper;
            return;
        }

        if (area.CollectedMemoryFragments < area.requiredMemoryFragments)
        {
            hintText.text = !area.IsPlayerAtRotationAnchor(worldRotation.player)
                ? "REACH THE BRASS COMPASS   ·   ROTATION WORKS FROM THE DAIS"
                : worldRotation.RotationsUsedInArea == 0
                    ? ((area.allowedRotations & WorldRotation.RotationDirection.Right) != 0 ? "E   LOWER THE WALL   ·   STEP ONTO THE FOLDED SHELVES" : "Q   LOWER THE WALL   ·   STEP ONTO THE FOLDED TRELLIS")
                    : "FOLLOW THE TURNED WALL   ·   FIND THE THREE MEMORY LIGHTS";
            hintText.color = Signal;
            return;
        }

        hintText.text = worldRotation.RotationsUsedInArea == 0
            ? "THE PASSAGE IS VISIBLE   ·   TURN TO LAY ITS WALL DOWN"
            : "MEMORIES GATHERED   ·   CROSS THE OPEN THRESHOLD";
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
