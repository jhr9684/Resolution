using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Right-side field-guide drawer, clickable keyword groups, and top-left controls.</summary>
public sealed class FieldGuidePresentation : MonoBehaviour
{
    private static readonly string[] TrackedSpecies = { "robin_01", "raccoon_dog_01", "nuthatch_01", "badger_01" };
    private static readonly string[] Categories = { "분류", "색깔", "형태", "행동", "잎", "발자국", "소리" };
    private static readonly Color[] CategoryAccents =
    {
        new Color32(49, 205, 176, 255), new Color32(255, 129, 105, 255),
        new Color32(245, 183, 74, 255), new Color32(169, 130, 246, 255),
        new Color32(116, 188, 107, 255), new Color32(194, 148, 101, 255),
        new Color32(104, 169, 236, 255)
    };

    private static FieldGuidePresentation instance;
    private static Sprite roundedSprite;
    private static Texture2D roundedTexture;
    private RectTransform canvasRect;
    private CanvasGroup panelCanvasGroup;
    private Button searchButton;
    private Button resetButton;
    private bool opening;
    private float transitionStarted;
    private float transitionFromAlpha;
    private float transitionOffset;
    private float transitionFromOffset;
    private float transitionTargetOffset;
    private const float TransitionDuration = 0.22f;

    public static bool IsAvailable => instance != null;
    public static Sprite RoundedPanelSprite { get { EnsureRoundedSprite(); return roundedSprite; } }

    public static void SetGuideOpen(bool open)
    {
        if (instance != null) instance.Transition(open);
    }
    private RectTransform journalPanel;
    private RectTransform categoryRoot;
    private RectTransform keywordRoot;
    private InputField searchField;
    private Text guideHeader;
    private GameObject iconButton;
    private Button panelTabButton;
    private Text countLabel;
    private int activeCategory;
    private readonly HashSet<string> selectedKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private Button recordsButton;
    private Button recordsCloseButton;
    private RectTransform recordsPanel;
    private RectTransform recordsViewport;
    private RectTransform recordsContent;
    private ScrollRect recordsScroll;
    private InputField memoInput;
    private Text memoTargetText;
    private Text memoStatusText;
    private Button saveMemoButton;
    private bool showingRecords;

    private void Start()
    {
        canvasRect = transform as RectTransform;
        Transform panelTransform = transform.Find("Field notes panel");
        if (panelTransform == null) return;
        journalPanel = panelTransform as RectTransform;
        instance = this;
        panelCanvasGroup = journalPanel.GetComponent<CanvasGroup>();
        if (panelCanvasGroup == null) panelCanvasGroup = journalPanel.gameObject.AddComponent<CanvasGroup>();
        panelCanvasGroup.alpha = 0f;
        journalPanel.gameObject.SetActive(false);
        searchField = journalPanel.GetComponentsInChildren<InputField>(true).FirstOrDefault();
        if (searchField == null) return;
        searchField.onValueChanged.AddListener(_ => TransitionSearch());

        BuildTopLeftNotes();
        BuildGuideIcon();
        BuildKeywordControls();
        BuildRecordsPanel();
        if (GetComponent<FieldGuideExperienceUI>() == null)
            gameObject.AddComponent<FieldGuideExperienceUI>();
        LayoutPanel();
        StyleQuickPanel();
        transitionOffset = PanelWidth();
        transitionFromOffset = transitionTargetOffset = transitionOffset;
        LayoutPanel();
        RefreshCount();
        RevealManager.OnIdRevealed += OnSpeciesRevealed;
        ObservationDatabase.RecordsChanged += OnRecordsChanged;
    }

    private void OnDestroy()
    {
        RevealManager.OnIdRevealed -= OnSpeciesRevealed;
        ObservationDatabase.RecordsChanged -= OnRecordsChanged;
        if (instance == this) instance = null;
        if (roundedSprite != null) Destroy(roundedSprite);
        if (roundedTexture != null) Destroy(roundedTexture);
        roundedSprite = null;
        roundedTexture = null;
    }

    private void Transition(bool open)
    {
        opening = open;
        transitionStarted = Time.unscaledTime;
        transitionFromAlpha = panelCanvasGroup != null ? panelCanvasGroup.alpha : 1f;
        transitionFromOffset = transitionOffset;
        transitionTargetOffset = open ? 0f : PanelWidth();
        if (open)
        {
            journalPanel.gameObject.SetActive(true);
            journalPanel.SetAsLastSibling();
            if (iconButton != null) iconButton.SetActive(false);
            if (panelTabButton != null) panelTabButton.gameObject.SetActive(true);
        }
    }

    private void LateUpdate()
    {
        if (journalPanel == null) return;
        bool active = journalPanel.gameObject.activeSelf;
        if (!active) return;
        float t = Mathf.Clamp01((Time.unscaledTime - transitionStarted) / TransitionDuration);
        float eased = t * t * (3f - 2f * t);
        float targetAlpha = opening ? 1f : 0f;
        if (panelCanvasGroup != null) panelCanvasGroup.alpha = Mathf.Lerp(transitionFromAlpha, targetAlpha, eased);
        transitionOffset = Mathf.Lerp(transitionFromOffset, transitionTargetOffset, eased);
        LayoutPanel();
        if (t >= 1f && !opening)
        {
            journalPanel.gameObject.SetActive(false);
            if (iconButton != null) iconButton.SetActive(true);
        }
    }

    private void TransitionSearch()
    {
        ExplorerHud hud = GetComponent<ExplorerHud>();
        if (hud != null) hud.PerformSearch();
    }

    private void ResetSearch()
    {
        selectedKeywords.Clear();
        if (searchField != null) searchField.text = "";
        TransitionSearch();
        ShowCategory(activeCategory);
        if (showingRecords) ToggleRecords();
    }

    private void BuildTopLeftNotes()
    {
        var panel = new GameObject("Field Notes Controls", typeof(RectTransform), typeof(Image));
        var rect = panel.GetComponent<RectTransform>(); rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(24f, -22f); rect.sizeDelta = new Vector2(570f, 214f);
        var image = panel.GetComponent<Image>(); image.color = new Color(0.10f, 0.16f, 0.14f, 0.84f); image.raycastTarget = false;
        countLabel = MakeText("Field Notes Count", rect, "Field Notes 0/4", 21, ColorHex("#F7EBD2"), new Vector2(16f, -10f), new Vector2(538f, 30f), TextAnchor.MiddleLeft);
        var subtitle = MakeText("Field Notes Objective", rect, "Walk in a golden marker to study a discovery", 15, ColorHex("#E7D7B8"), new Vector2(16f, -44f), new Vector2(538f, 24f), TextAnchor.MiddleLeft);
        subtitle.fontStyle = FontStyle.Italic;
        var controls = MakeText("Field Notes Controls", rect,
            "WASD : 이동\nQ : 1인칭·3인칭 시점 전환\nB : 쌍안경 관찰\n쌍안경 좌클릭 : 생물 포착·기록\nV : 도감 열기·닫기\nE : 잎·발자국 조사\nL : 주변 소리 듣기\nG : 간이 검색 닫기",
            13, ColorHex("#F7EBD2"), new Vector2(16f, -72f), new Vector2(538f, 132f), TextAnchor.UpperLeft);
        controls.horizontalOverflow = HorizontalWrapMode.Wrap;
    }

    private void BuildGuideIcon()
    {
        var buttonObject = new GameObject("Field Guide Dot", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = buttonObject.GetComponent<RectTransform>(); rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f); rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-4f, 0f); rect.sizeDelta = new Vector2(48f, 76f);
        var image = buttonObject.GetComponent<Image>(); image.color = ColorHex("#181A20EC"); image.raycastTarget = true;
        var button = buttonObject.GetComponent<Button>(); button.targetGraphic = image;
        button.onClick.AddListener(OpenGuide);
        ApplyRounded(image);
        var dot = MakeText("Guide Dot", rect, "V\n›", 18, ColorHex("#00D2B8"), Vector2.zero, rect.sizeDelta, TextAnchor.MiddleCenter);
        dot.raycastTarget = false;
        iconButton = buttonObject;

        panelTabButton = MakeButton("Quick Guide Edge Toggle", journalPanel, "‹");
        RectTransform tabRect = panelTabButton.GetComponent<RectTransform>();
        tabRect.anchorMin = tabRect.anchorMax = new Vector2(0f, .5f); tabRect.pivot = new Vector2(1f, .5f);
        tabRect.anchoredPosition = new Vector2(2f, 0f); tabRect.sizeDelta = new Vector2(34f, 76f);
        panelTabButton.onClick.AddListener(() => Transition(false));
        panelTabButton.gameObject.SetActive(false);
    }

    private void BuildKeywordControls()
    {
        guideHeader = journalPanel.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.name == "Objective");
        var categoryObject = new GameObject("Keyword Categories", typeof(RectTransform));
        categoryRoot = categoryObject.GetComponent<RectTransform>(); categoryRoot.SetParent(journalPanel, false);
        ConfigureTopLeft(categoryRoot, new Vector2(18f, -100f), Vector2.zero);

        var choicesObject = new GameObject("Keyword Choices", typeof(RectTransform));
        keywordRoot = choicesObject.GetComponent<RectTransform>(); keywordRoot.SetParent(journalPanel, false);
        ConfigureTopLeft(keywordRoot, new Vector2(18f, -140f), Vector2.zero);

        for (int i = 0; i < Categories.Length; i++)
        {
            int captured = i;
            var button = MakeButton("Keyword Category • " + Categories[i], categoryRoot, Categories[i]);
            ApplyCategoryPalette(button, captured, captured == activeCategory);
            button.onClick.AddListener(() => ShowCategory(captured));
        }
        searchButton = MakeButton("Search Keywords Button", journalPanel, "검색");
        resetButton = MakeButton("Reset Keywords Button", journalPanel, "초기화");
        searchButton.onClick.AddListener(TransitionSearch);
        resetButton.onClick.AddListener(ResetSearch);
        ShowCategory(0);
    }

    private void BuildRecordsPanel()
    {
        recordsButton = MakeButton("My Observation Records Button", journalPanel, "내 관찰 기록");
        recordsButton.onClick.AddListener(ToggleRecords);
        recordsPanel = new GameObject("My Observation Records", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        recordsPanel.SetParent(journalPanel, false);
        var image = recordsPanel.GetComponent<Image>(); image.color = ColorHex("#20252DEE"); ApplyRounded(image);
        MakeText("Observation Records Heading", recordsPanel, "나의 현장 기록", 19, ColorHex("#F0F2F5"), new Vector2(14f, -10f), new Vector2(360f, 34f), TextAnchor.MiddleLeft);
        GameObject scrollObject = new GameObject("Observation Records Scroll", typeof(RectTransform), typeof(ScrollRect));
        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>(); scrollRect.SetParent(recordsPanel, false);
        GameObject viewportObject = new GameObject("Observation Records Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        recordsViewport = viewportObject.GetComponent<RectTransform>(); recordsViewport.SetParent(scrollRect, false);
        recordsViewport.anchorMin = Vector2.zero; recordsViewport.anchorMax = Vector2.one; recordsViewport.offsetMin = Vector2.zero; recordsViewport.offsetMax = Vector2.zero;
        Image viewportImage = viewportObject.GetComponent<Image>(); viewportImage.color = new Color(1f,1f,1f,.01f); viewportImage.raycastTarget = true;
        viewportObject.GetComponent<Mask>().showMaskGraphic = false;
        GameObject contentObject = new GameObject("Observation Records Content", typeof(RectTransform));
        recordsContent = contentObject.GetComponent<RectTransform>(); recordsContent.SetParent(recordsViewport, false);
        recordsContent.anchorMin = new Vector2(0f,1f); recordsContent.anchorMax = new Vector2(1f,1f); recordsContent.pivot = new Vector2(.5f,1f);
        recordsContent.sizeDelta = new Vector2(0f, 240f);
        recordsScroll = scrollObject.GetComponent<ScrollRect>(); recordsScroll.content = recordsContent; recordsScroll.viewport = recordsViewport;
        recordsScroll.horizontal = false; recordsScroll.vertical = true; recordsScroll.movementType = ScrollRect.MovementType.Clamped;
        recordsCloseButton = MakeButton("Close Observation Records", recordsPanel, "닫기");
        recordsCloseButton.onClick.AddListener(ToggleRecords);
        memoTargetText = MakeText("Memo Target", recordsPanel, "메모 대상: 선택된 생물", 12, ColorHex("#00D2B8"), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
        memoInput = BuildMemoInput(recordsPanel);
        saveMemoButton = MakeButton("Save Observation Memo", recordsPanel, "기록 저장");
        saveMemoButton.onClick.AddListener(SaveObservationMemo);
        memoStatusText = MakeText("Memo Save Status", recordsPanel, "", 11, ColorHex("#FFB800"), Vector2.zero, Vector2.zero, TextAnchor.MiddleRight);
        recordsPanel.gameObject.SetActive(false);
        RefreshRecords();
    }

    private InputField BuildMemoInput(Transform parent)
    {
        GameObject go = new GameObject("Observation Memo Input", typeof(RectTransform), typeof(Image), typeof(InputField));
        RectTransform rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        Image image = go.GetComponent<Image>(); image.color = ColorHex("#11151B"); ApplyRounded(image);
        InputField input = go.GetComponent<InputField>(); input.targetGraphic = image; input.lineType = InputField.LineType.MultiLineNewline;
        Text value = MakeText("Memo Text", rect, "", 13, ColorHex("#F0F2F5"), new Vector2(12f, -8f), new Vector2(340f, 74f), TextAnchor.UpperLeft);
        value.rectTransform.anchorMin = Vector2.zero; value.rectTransform.anchorMax = Vector2.one;
        value.rectTransform.offsetMin = new Vector2(12f, 8f); value.rectTransform.offsetMax = new Vector2(-12f, -8f);
        value.supportRichText = false; input.textComponent = value;
        Text hint = MakeText("Memo Placeholder", rect, "이 대상에 대해 발견한 특징이나 공략 메모를 남겨보세요...", 12, ColorHex("#8C96A5"), new Vector2(12f, -8f), new Vector2(340f, 74f), TextAnchor.UpperLeft);
        hint.rectTransform.anchorMin = Vector2.zero; hint.rectTransform.anchorMax = Vector2.one;
        hint.rectTransform.offsetMin = new Vector2(12f, 8f); hint.rectTransform.offsetMax = new Vector2(-12f, -8f);
        hint.raycastTarget = false; input.placeholder = hint;
        return input;
    }

    private void ToggleRecords()
    {
        showingRecords = !showingRecords;
        if (recordsPanel != null) recordsPanel.gameObject.SetActive(showingRecords);
        if (showingRecords) { RefreshRecords(); recordsPanel.SetAsLastSibling(); }
        else if (journalPanel != null && keywordRoot != null) keywordRoot.SetAsLastSibling();
    }

    private void StyleQuickPanel()
    {
        Image panelImage = journalPanel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = ColorHex("#181A20ED");
            ApplyRounded(panelImage);
            Outline outline = panelImage.GetComponent<Outline>();
            if (outline == null) outline = panelImage.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, .82f, .72f, .20f);
            outline.effectDistance = new Vector2(-1f, -1f);
            outline.useGraphicAlpha = true;
        }

        Image searchBackground = journalPanel.Find("Search Background") != null
            ? journalPanel.Find("Search Background").GetComponent<Image>() : null;
        if (searchBackground != null)
        {
            searchBackground.color = ColorHex("#252A33");
            ApplyRounded(searchBackground);
        }
        StyleButton(recordsButton, ColorHex("#24413F"), ColorHex("#00D2B8"));
        StyleButton(searchButton, ColorHex("#303640"), ColorHex("#00D2B8"));
        StyleButton(resetButton, ColorHex("#303640"), ColorHex("#FFB800"));
        StyleButton(recordsCloseButton, ColorHex("#303640"), ColorHex("#00D2B8"));
        StyleButton(saveMemoButton, ColorHex("#00D2B8"), ColorHex("#FFB800"));
        StyleButton(panelTabButton, ColorHex("#20252D"), ColorHex("#00D2B8"));
        if (guideHeader != null) guideHeader.color = ColorHex("#F0F2F5");
        if (memoInput != null)
        {
            Image image = memoInput.GetComponent<Image>(); if (image != null) { image.color = ColorHex("#11151B"); ApplyRounded(image); }
            if (memoInput.textComponent != null) memoInput.textComponent.color = ColorHex("#F0F2F5");
            Text placeholder = memoInput.placeholder as Text; if (placeholder != null) placeholder.color = ColorHex("#8C96A5");
        }

        foreach (string buttonName in new[] { "Close Journal Button", "Add Species Button" })
        {
            Transform child = journalPanel.Find(buttonName);
            Button button = child != null ? child.GetComponent<Button>() : null;
            if (button != null) StyleButton(button, buttonName == "Add Species Button" ? ColorHex("#FFB800") : ColorHex("#303640"), ColorHex("#00D2B8"));
        }
        Text status = journalPanel.Find("Identification Status") != null ? journalPanel.Find("Identification Status").GetComponent<Text>() : null;
        if (status != null) status.color = ColorHex("#C4CCD7");
        ShowCategory(activeCategory);
        RefreshRecords();
    }

    private static void StyleButton(Button button, Color normal, Color highlight)
    {
        if (button == null) return;
        Image image = button.GetComponent<Image>();
        if (image != null) { image.color = normal; ApplyRounded(image); }
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(highlight.r, highlight.g, highlight.b, .9f);
        colors.pressedColor = ColorHex("#FFB800");
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(normal.r, normal.g, normal.b, .45f);
        button.colors = colors;
        Text label = button.GetComponentInChildren<Text>();
        if (label != null) label.color = highlight.r > .9f && highlight.g > .5f ? ColorHex("#171A1E") : ColorHex("#F0F2F5");
    }

    private static void ApplyRounded(Image image)
    {
        if (image == null) return;
        EnsureRoundedSprite();
        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
    }

    private static void EnsureRoundedSprite()
    {
        if (roundedSprite != null) return;
        const int size = 64;
        roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        roundedTexture.name = "Codex rounded 9-slice";
        roundedTexture.filterMode = FilterMode.Bilinear;
        roundedTexture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + .5f - size * .5f) - (size * .5f - 14f);
                float py = Mathf.Abs(y + .5f - size * .5f) - (size * .5f - 14f);
                float distance = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f) - 14f;
                float alpha = 1f - Mathf.Clamp01(distance + .5f);
                roundedTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        roundedTexture.Apply(false, true);
        roundedSprite = Sprite.Create(roundedTexture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), size, 0,
            SpriteMeshType.FullRect, new Vector4(18f, 18f, 18f, 18f));
        roundedSprite.name = "Codex rounded 9-slice";
    }

    private float PanelWidth()
    {
        float canvasWidth = canvasRect != null ? canvasRect.rect.width : Screen.width;
        return Mathf.Min(850f, Mathf.Max(360f, canvasWidth * .44f));
    }

    private void RefreshRecords()
    {
        if (recordsContent != null)
        {
            for (int i = recordsContent.childCount - 1; i >= 0; i--)
            {
                recordsContent.GetChild(i).gameObject.SetActive(false);
                Destroy(recordsContent.GetChild(i).gameObject);
            }

            List<ObservationRecord> saved = ObservationDatabase.Instance != null
                ? ObservationDatabase.Instance.Records.OrderByDescending(record => record.recordedAtUtc).ToList()
                : new List<ObservationRecord>();
            if (saved.Count == 0)
            {
                Text empty = MakeText("Empty Observation Records", recordsContent,
                    "아직 저장된 기록이 없습니다.\n쌍안경으로 생물을 포착해 클릭해 보세요.",
                    13, ColorHex("#A8B2BE"), Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
                empty.rectTransform.anchorMin = Vector2.zero; empty.rectTransform.anchorMax = Vector2.one;
                empty.rectTransform.offsetMin = new Vector2(10f, 0f); empty.rectTransform.offsetMax = new Vector2(-10f, 0f);
            }
            else
            {
                for (int i = 0; i < saved.Count; i++) BuildRecordButton(saved[i], i);
            }
            float height = Mathf.Max(240f, saved.Count * 58f + 12f);
            recordsContent.sizeDelta = new Vector2(0f, height);
        }
        string targetId = ExplorerHud.CurrentObservationTargetId;
        if (memoTargetText != null) memoTargetText.text = string.IsNullOrWhiteSpace(targetId)
            ? "메모 대상: 검색 결과를 선택하거나 현장 표본을 조사하세요"
            : "메모 대상: " + ExplorerHud.CurrentObservationTargetName;
        if (memoInput != null && !memoInput.isFocused)
            memoInput.text = ObservationDatabase.Instance != null && !string.IsNullOrWhiteSpace(targetId)
                ? ObservationDatabase.Instance.MemoFor(targetId) : string.Empty;
        if (saveMemoButton != null) saveMemoButton.interactable = !string.IsNullOrWhiteSpace(targetId);
    }

    private void BuildRecordButton(ObservationRecord record, int index)
    {
        string title = string.IsNullOrWhiteSpace(record.displayName) ? record.targetId : record.displayName;
        string features = record.features != null && record.features.Count > 0
            ? string.Join(" · ", record.features.Take(4))
            : (record.fieldNote ?? string.Empty).Replace("\n", " ");
        if (features.Length > 72) features = features.Substring(0, 69) + "…";
        string labelText = title + "  ·  " + RecordKindLabel(record.kind) + "\n" + record.targetId +
            (string.IsNullOrWhiteSpace(features) ? string.Empty : "  ·  " + features);
        Button button = MakeButton("Observation Record " + index, recordsContent, labelText,
            Vector2.zero, Vector2.one, () => OpenObservationRecord(record),
            ColorHex("#252A33E8"), ColorHex("#E4E8EE"), 11);
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(.5f, 1f); rect.anchoredPosition = new Vector2(0f, -6f - index * 58f);
        rect.sizeDelta = new Vector2(0f, 52f);
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(12f, 3f);
            label.rectTransform.offsetMax = new Vector2(-10f, -3f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = 12;
        }
    }

    private static string RecordKindLabel(ObservationKind kind)
    {
        switch (kind)
        {
            case ObservationKind.Leaf: return "잎";
            case ObservationKind.Tracks: return "발자국";
            case ObservationKind.Sound: return "소리";
            case ObservationKind.Behavior: return "행동";
            default: return "쌍안경";
        }
    }

    private void OpenObservationRecord(ObservationRecord record)
    {
        if (record == null || string.IsNullOrWhiteSpace(record.targetId)) return;
        if (RevealManager.Instance != null) RevealManager.Instance.SetIdentificationTarget(record.targetId);
        ExplorerHud.SetCodexPanelOpen(false);
        ToggleRecords();
        Transition(false);
        FieldGuideExperienceUI.OpenWithSpecies(record.targetId);
    }

    private void SaveObservationMemo()
    {
        string targetId = ExplorerHud.CurrentObservationTargetId;
        if (string.IsNullOrWhiteSpace(targetId) || ObservationDatabase.Instance == null)
        {
            if (memoStatusText != null) memoStatusText.text = "먼저 대상 생물을 선택하세요.";
            return;
        }
        ObservationDatabase.Instance.SaveMemo(targetId, ExplorerHud.CurrentObservationTargetName, memoInput != null ? memoInput.text : string.Empty);
        if (memoStatusText != null) memoStatusText.text = "관찰 메모를 저장했습니다.";
    }

    private void OnRecordsChanged()
    {
        RefreshCount(); RefreshRecords(); ShowCategory(activeCategory);
        ExplorerHud hud = GetComponent<ExplorerHud>(); if (hud != null) hud.PerformSearch();
    }

    private static string[] GetKeywords(int category)
    {
        if (category < 4) return ExplorerHud.GetKeywordsForCategory(category);
        ObservationKind kind = category == 4 ? ObservationKind.Leaf : category == 5 ? ObservationKind.Tracks : ObservationKind.Sound;
        return ObservationDatabase.KeywordsFor(kind);
    }

    private static Color GetCategoryAccent(int category)
    {
        return CategoryAccents[Mathf.Clamp(category, 0, CategoryAccents.Length - 1)];
    }

    private static void ApplyCategoryPalette(Button button, int category, bool selected)
    {
        if (button == null) return;
        Color accent = GetCategoryAccent(category);
        Color idle = Color.Lerp(ColorHex("#181A20"), accent, .30f);
        ColorBlock colors = button.colors;
        colors.normalColor = selected ? accent : idle;
        colors.highlightedColor = Color.Lerp(accent, Color.white, .14f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Color.Lerp(accent, Color.black, .18f);
        button.colors = colors;
        Image image = button.GetComponent<Image>();
        if (image != null) image.color = Color.white;
    }

    private static void ApplyKeywordPalette(Button button, int category, bool selected)
    {
        if (button == null) return;
        Color accent = GetCategoryAccent(category);
        Color idle = Color.Lerp(ColorHex("#181A20"), accent, .24f);
        ColorBlock colors = button.colors;
        colors.normalColor = selected ? accent : idle;
        colors.highlightedColor = Color.Lerp(accent, Color.white, selected ? .12f : .36f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Color.Lerp(accent, Color.black, .16f);
        button.colors = colors;
        Image image = button.GetComponent<Image>();
        if (image != null) image.color = Color.white;
    }

    private void ShowCategory(int category)
    {
        activeCategory = category;
        foreach (Transform child in keywordRoot) Destroy(child.gameObject);
        for (int i = 0; i < categoryRoot.childCount; i++)
        {
            Button categoryButton = categoryRoot.GetChild(i).GetComponent<Button>();
            ApplyCategoryPalette(categoryButton, i, i == activeCategory);
            var label = categoryRoot.GetChild(i).GetComponentInChildren<Text>();
            if (label != null) label.color = i == activeCategory ? ColorHex("#10171A") : Color.Lerp(GetCategoryAccent(i), Color.white, .35f);
        }

        int columns = 4;
        string[] keywords = GetKeywords(category);
        for (int i = 0; i < keywords.Length; i++)
        {
            string keyword = keywords[i];
            var button = MakeButton("Keyword • " + keyword, keywordRoot, keyword);
            var rect = button.GetComponent<RectTransform>();
            int column = i % columns, row = i / columns;
            rect.anchoredPosition = new Vector2(column * 106f, -row * 29f);
            rect.sizeDelta = new Vector2(100f, 25f);
            bool selected = selectedKeywords.Contains(keyword);
            ApplyKeywordPalette(button, category, selected);
            var label = button.GetComponentInChildren<Text>();
            if (label != null) label.color = selected ? ColorHex("#10171A") : Color.Lerp(GetCategoryAccent(category), Color.white, .38f);
            button.onClick.AddListener(() => ToggleKeyword(keyword));
        }
    }

    private void ToggleKeyword(string keyword)
    {
        if (selectedKeywords.Contains(keyword)) selectedKeywords.Remove(keyword);
        else selectedKeywords.Add(keyword);
        ShowCategory(activeCategory);

        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string token in searchField.text.Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = token.Trim();
            if (trimmed.Length > 0) tokens.Add(trimmed);
        }
        if (tokens.Contains(keyword)) tokens.Remove(keyword); else tokens.Add(keyword);
        selectedKeywords.Clear();
        foreach (string selected in tokens)
            if (Enumerable.Range(0, Categories.Length).SelectMany(GetKeywords).Contains(selected)) selectedKeywords.Add(selected);
        searchField.text = string.Join(", ", tokens.OrderBy(x => x, StringComparer.Ordinal));
        ShowCategory(activeCategory);
    }

    private Button MakeButton(string objectName, Transform parent, string labelText)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(100f, 30f);
        var image = go.GetComponent<Image>(); image.color = ColorHex("#303640"); image.raycastTarget = true; ApplyRounded(image);
        var button = go.GetComponent<Button>(); button.targetGraphic = image;
        ColorBlock colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(.7f, 1f, .95f); colors.pressedColor = ColorHex("#FFB800"); button.colors = colors;
        var label = MakeText("Keyword Label", rect, labelText, 12, ColorHex("#E4E8EE"), Vector2.zero, rect.sizeDelta, TextAnchor.MiddleCenter);
        label.raycastTarget = false;
        return button;
    }

    private Button MakeButton(string objectName, Transform parent, string labelText,
        Vector2 anchorMin, Vector2 anchorMax, Action onClick, Color backgroundColor, Color labelColor, int fontSize)
    {
        Button button = MakeButton(objectName, parent, labelText);
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;

        Image image = button.GetComponent<Image>();
        if (image != null) image.color = backgroundColor;

        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.color = labelColor;
            label.fontSize = fontSize;
        }

        if (onClick != null) button.onClick.AddListener(() => onClick());
        return button;
    }
    private void LayoutPanel()
    {
        if (journalPanel == null) return;
        journalPanel.anchorMin = new Vector2(1f, 0f);
        journalPanel.anchorMax = new Vector2(1f, 1f);
        journalPanel.pivot = new Vector2(1f, 0.5f);
        journalPanel.anchoredPosition = new Vector2(transitionOffset, 0f);
        journalPanel.sizeDelta = new Vector2(PanelWidth(), 0f);

        float width = journalPanel.rect.width;
        Place("Search Background", new Vector2(18f, -66f), new Vector2(width - 36f, 42f));
        Place("Search Keywords Button", new Vector2(18f, -334f), new Vector2((width - 41f) * 0.5f, 32f));
        Place("Reset Keywords Button", new Vector2(23f + (width - 41f) * 0.5f, -334f), new Vector2((width - 41f) * 0.5f, 32f));
        Place("Compact Search Results", new Vector2(18f, -376f), new Vector2(width - 36f, 132f));
        Place("Identification Status", new Vector2(18f, -514f), new Vector2(width - 36f, 40f));
        Place("Add Species Button", new Vector2(18f, -562f), new Vector2(width - 36f, 38f));
        Place("Close Journal Button", new Vector2(width - 54f, -14f), new Vector2(38f, 38f));
        Place("Objective", new Vector2(18f, -14f), new Vector2(width - 245f, 36f));
        Place("Discoveries", new Vector2(18f, -46f), new Vector2(width - 36f, 24f));

        RectTransform search = journalPanel.Find("Search Background") as RectTransform;
        if (search != null)
        {
            var input = search.GetComponent<InputField>(); if (input != null) input.characterLimit = 180;
            foreach (Transform child in search)
            {
                var rect = child as RectTransform; if (rect == null) continue;
                rect.anchoredPosition = new Vector2(12f, -4f); rect.sizeDelta = new Vector2(width - 60f, 28f);
            }
        }
        if (categoryRoot != null)
        {
            float gap = 5f, buttonWidth = (width - 36f - gap * 3f) / 4f;
            categoryRoot.anchoredPosition = new Vector2(18f, -118f);
            for (int i = 0; i < categoryRoot.childCount; i++)
            {
                var rect = categoryRoot.GetChild(i) as RectTransform;
                rect.anchoredPosition = new Vector2((i % 4) * (buttonWidth + gap), -(i / 4) * 36f);
                rect.sizeDelta = new Vector2(buttonWidth, 32f);
                var label = rect.GetComponentInChildren<Text>(); if (label != null) label.rectTransform.sizeDelta = rect.sizeDelta;
            }
        }
        if (keywordRoot != null)
        {
            keywordRoot.anchoredPosition = new Vector2(18f, -196f);
            int columns = 4; float gap = 5f, buttonWidth = (width - 36f - gap * (columns - 1)) / columns;
            for (int i = 0; i < keywordRoot.childCount; i++)
            {
                var rect = keywordRoot.GetChild(i) as RectTransform;
                rect.anchoredPosition = new Vector2((i % columns) * (buttonWidth + gap), -(i / columns) * 29f);
                rect.sizeDelta = new Vector2(buttonWidth, 25f);
                var label = rect.GetComponentInChildren<Text>(); if (label != null) label.rectTransform.sizeDelta = rect.sizeDelta;
            }
        }
        if (guideHeader != null) guideHeader.text = "생태 및 관찰 도감";
        if (recordsButton != null)
        {
            var r = recordsButton.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(1f, 1f); r.anchoredPosition = new Vector2(-106f, -14f); r.sizeDelta = new Vector2(142f, 34f);
        }
        if (recordsPanel != null)
        {
            float height = Mathf.Min(650f, canvasRect.rect.height - 96f);
            recordsPanel.anchorMin = recordsPanel.anchorMax = new Vector2(0f, 1f); recordsPanel.pivot = new Vector2(0f, 1f); recordsPanel.anchoredPosition = new Vector2(14f, -52f); recordsPanel.sizeDelta = new Vector2(width - 28f, height);
            if (recordsScroll != null) { var r = recordsScroll.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0f, .39f); r.anchorMax = Vector2.one; r.offsetMin = new Vector2(14f, 10f); r.offsetMax = new Vector2(-14f, -48f); }
            if (recordsCloseButton != null) { var r = recordsCloseButton.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(1f, 1f); r.anchoredPosition = new Vector2(-10f, -10f); r.sizeDelta = new Vector2(64f, 30f); }
            if (memoTargetText != null) { var r = memoTargetText.rectTransform; r.anchorMin = new Vector2(0f, .32f); r.anchorMax = new Vector2(1f, .38f); r.offsetMin = new Vector2(14f, 0f); r.offsetMax = new Vector2(-14f, 0f); }
            if (memoInput != null) { var r = memoInput.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0f, .08f); r.anchorMax = new Vector2(1f, .32f); r.offsetMin = new Vector2(14f, 0f); r.offsetMax = new Vector2(-14f, 0f); }
            if (saveMemoButton != null) { var r = saveMemoButton.GetComponent<RectTransform>(); r.anchorMin = new Vector2(1f, 0f); r.anchorMax = new Vector2(1f, 0f); r.pivot = new Vector2(1f, 0f); r.anchoredPosition = new Vector2(-14f, 12f); r.sizeDelta = new Vector2(128f, 34f); }
            if (memoStatusText != null) { var r = memoStatusText.rectTransform; r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(1f, 0f); r.pivot = new Vector2(0f, 0f); r.anchoredPosition = new Vector2(14f, 12f); r.sizeDelta = new Vector2(width - 184f, 34f); }
        }
        if (panelTabButton != null) { var r = panelTabButton.GetComponent<RectTransform>(); r.anchoredPosition = new Vector2(2f, 0f); }
        LayoutSearchResults(width);
    }

    private void LayoutSearchResults(float width)
    {
        Transform results = journalPanel.Find("Compact Search Results");
        if (results == null) return;
        foreach (Transform child in results)
        {
            var rect = child as RectTransform;
            rect.sizeDelta = new Vector2(width - 36f, rect.sizeDelta.y);
            if (child.name.StartsWith("Candidate - "))
            {
                Transform label = child.Find("Species Candidate");
                if (label != null) (label as RectTransform).sizeDelta = new Vector2(width - 78f, 20f);
            }
            else rect.sizeDelta = new Vector2(width - 44f, 118f);
        }
    }

    private void Place(string childName, Vector2 position, Vector2 size)
    {
        Transform child = journalPanel.Find(childName);
        if (child == null) return;
        var rect = child as RectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void ConfigureTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void OpenGuide()
    {
        MethodInfo closeQuick = typeof(ExplorerHud).GetMethod("SetJournalOpen", BindingFlags.Instance | BindingFlags.NonPublic);
        if (closeQuick != null) closeQuick.Invoke(GetComponent<ExplorerHud>(), new object[] { false });
        FieldGuideExperienceUI.SetOpen(true);
    }

    private void OnSpeciesRevealed(string id) => RefreshCount();

    private void RefreshCount()
    {
        if (countLabel == null) return;
        int count = Mathf.Clamp(Mathf.Max(TrackedSpecies.Count(id => RevealManager.RevealedIds.Contains(id)), FieldGuideExperienceUI.CompletedPageCount), 0, 4);
        countLabel.text = "Field Notes " + count + "/4";
    }

    private static Text MakeText(string name, Transform parent, string value, int size, Color color, Vector2 position, Vector2 dimensions, TextAnchor alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position; rect.sizeDelta = dimensions;
        var text = go.GetComponent<Text>(); text.text = value; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.color = color; text.alignment = alignment; text.raycastTarget = false;
        return text;
    }

    private static Color ColorHex(string value)
    {
        Color color; return ColorUtility.TryParseHtmlString(value, out color) ? color : Color.white;
    }
}

