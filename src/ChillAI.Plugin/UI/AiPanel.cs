using System;
using BepInEx.Logging;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChillAI.Plugin.UI;

internal sealed class AiPanel
{
    private static readonly Color WindowColor = new(0.055f, 0.065f, 0.07f, 0.97f);
    private static readonly Color SurfaceColor = new(0.085f, 0.1f, 0.1f, 0.98f);
    private static readonly Color InputColor = new(0.11f, 0.13f, 0.13f, 1f);
    private static readonly Color PrimaryTextColor = new(0.91f, 0.94f, 0.92f, 1f);
    private static readonly Color SecondaryTextColor = new(0.62f, 0.68f, 0.65f, 1f);
    private static readonly Color BorderColor = new(0.25f, 0.31f, 0.29f, 1f);

    private readonly GameObject _rootObject;
    private readonly ManualLogSource _logger;
    private readonly GameUiResources _resources;
    private readonly ScrollRect _conversation;
    private readonly RectTransform _messageContent;
    private readonly TMP_InputField _input;
    private readonly TMP_Text _inputPlaceholder;
    private readonly Button _sendButton;
    private readonly TMP_Text _sendButtonLabel;
    private bool _bridgeReady;
    private bool _requestPending;
    private string _idleButtonLabel = "...";
    private bool _visible;

    private AiPanel(
        GameObject rootObject,
        ManualLogSource logger,
        GameUiResources resources,
        Button closeButton,
        ScrollRect conversation,
        RectTransform messageContent,
        TMP_InputField input,
        TMP_Text inputPlaceholder,
        Button sendButton,
        TMP_Text sendButtonLabel,
        bool visible)
    {
        _rootObject = rootObject;
        _logger = logger;
        _resources = resources;
        _conversation = conversation;
        _messageContent = messageContent;
        _input = input;
        _inputPlaceholder = inputPlaceholder;
        _sendButton = sendButton;
        _sendButtonLabel = sendButtonLabel;

        closeButton.onClick.AddListener(Hide);
        sendButton.onClick.AddListener(Submit);
        input.onValueChanged.AddListener(OnInputChanged);
        input.onSubmit.AddListener(_ => Submit());

        SetBridgeConnecting();
        SetVisible(visible);
    }

    public bool IsVisible => _visible;

    public event Action<string> MessageSubmitted;

    public static AiPanel Create(bool visible, ManualLogSource logger)
    {
        var resources = GameUiResources.Discover(logger);
        var rootObject = CreateRootCanvas();
        var window = CreateWindow(rootObject.transform);

        var conversation = BuildConversation(window.transform, out var messageContent);
        BuildComposer(
            window.transform,
            resources,
            out var input,
            out var inputPlaceholder,
            out var sendButton,
            out var sendButtonLabel);
        var closeButton = BuildCloseButton(window.transform, resources);

        return new AiPanel(
            rootObject,
            logger,
            resources,
            closeButton,
            conversation,
            messageContent,
            input,
            inputPlaceholder,
            sendButton,
            sendButtonLabel,
            visible);
    }

    public void Toggle()
    {
        SetVisible(!_visible);
    }

    public void Hide()
    {
        SetVisible(false);
    }

    public void SetBridgeConnecting()
    {
        _bridgeReady = false;
        _idleButtonLabel = "...";
        _inputPlaceholder.text = "Connecting to Bridge...";
        RefreshComposer();
    }

    public void SetBridgeReady()
    {
        _bridgeReady = true;
        _idleButtonLabel = "SEND";
        _inputPlaceholder.text = "Type a message...";
        RefreshComposer();
    }

    public void SetBridgeUnavailable()
    {
        _bridgeReady = false;
        _idleButtonLabel = "OFFLINE";
        _inputPlaceholder.text = "Bridge unavailable";
        RefreshComposer();
    }

    public void SetRequestPending(bool pending)
    {
        _requestPending = pending;
        RefreshComposer();
    }

    public void AddAssistantMessage(string message)
    {
        AddMessage("AI", message, false);
    }

    public void AddSystemMessage(string message)
    {
        AddMessage("SYSTEM", message, false);
    }

    private static GameObject CreateRootCanvas()
    {
        var rootObject = new GameObject(
            "ChillAI.Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
        {
            rootObject.layer = uiLayer;
        }

        UnityEngine.Object.DontDestroyOnLoad(rootObject);

        var canvas = rootObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 10000;

        var scaler = rootObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return rootObject;
    }

    private static GameObject CreateWindow(Transform parent)
    {
        var window = CreateUiObject("ChillAI.Window", parent, typeof(Image));
        var rect = window.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 88f);
        rect.sizeDelta = new Vector2(760f, 220f);

        var image = window.GetComponent<Image>();
        image.color = WindowColor;
        image.raycastTarget = true;
        return window;
    }

    private static Button BuildCloseButton(Transform parent, GameUiResources resources)
    {
        var closeButton = CreateButton("Close", parent, resources, "X", out var closeRect, out _);
        closeRect.anchorMin = Vector2.one;
        closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-8f, -8f);
        closeRect.sizeDelta = new Vector2(30f, 30f);
        return closeButton;
    }

    private static ScrollRect BuildConversation(
        Transform parent,
        out RectTransform contentRect)
    {
        var conversationObject = CreateUiObject(
            "Conversation",
            parent,
            typeof(Image),
            typeof(ScrollRect));
        SetStretch(conversationObject.GetComponent<RectTransform>(), 10f, 10f, 10f, 72f);

        var background = conversationObject.GetComponent<Image>();
        background.color = SurfaceColor;
        background.raycastTarget = true;

        var viewport = CreateUiObject("Viewport", conversationObject.transform, typeof(Image), typeof(Mask));
        SetStretch(viewport.GetComponent<RectTransform>(), 10f, 38f, 10f, 10f);
        var viewportImage = viewport.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = CreateUiObject(
            "Messages",
            viewport.transform,
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        var messageLayout = content.GetComponent<VerticalLayoutGroup>();
        messageLayout.spacing = 8f;
        messageLayout.childAlignment = TextAnchor.UpperLeft;
        messageLayout.childControlWidth = true;
        messageLayout.childControlHeight = true;
        messageLayout.childForceExpandWidth = true;
        messageLayout.childForceExpandHeight = false;

        var contentFitter = content.GetComponent<ContentSizeFitter>();
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scrollRect = conversationObject.GetComponent<ScrollRect>();
        scrollRect.viewport = viewport.GetComponent<RectTransform>();
        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;
        return scrollRect;
    }

    private static void BuildComposer(
        Transform parent,
        GameUiResources resources,
        out TMP_InputField input,
        out TMP_Text placeholder,
        out Button sendButton,
        out TMP_Text sendButtonLabel)
    {
        var composer = CreateUiObject("Composer", parent);
        SetBottomStretch(composer.GetComponent<RectTransform>(), 10f, 10f, 10f, 52f);

        var inputObject = CreateUiObject("Input", composer.transform, typeof(Image), typeof(TMP_InputField));
        var inputRect = inputObject.GetComponent<RectTransform>();
        SetStretch(inputRect, 0f, 100f, 0f, 0f);
        var inputBackground = inputObject.GetComponent<Image>();
        inputBackground.color = InputColor;

        var textArea = CreateUiObject("Text Area", inputObject.transform, typeof(RectMask2D));
        SetStretch(textArea.GetComponent<RectTransform>(), 12f, 12f, 8f, 8f);

        placeholder = CreateText(
            "Placeholder",
            textArea.transform,
            resources,
            "Type a message...",
            15f,
            SecondaryTextColor);
        SetStretch(placeholder.rectTransform, 0f, 0f, 0f, 0f);
        placeholder.fontStyle = FontStyles.Italic;
        placeholder.alignment = TextAlignmentOptions.TopLeft;

        var inputText = CreateText("Text", textArea.transform, resources, string.Empty, 15f, PrimaryTextColor);
        SetStretch(inputText.rectTransform, 0f, 0f, 0f, 0f);
        inputText.alignment = TextAlignmentOptions.TopLeft;

        input = inputObject.GetComponent<TMP_InputField>();
        input.targetGraphic = inputBackground;
        input.textViewport = textArea.GetComponent<RectTransform>();
        input.textComponent = inputText;
        input.placeholder = placeholder;
        input.lineType = TMP_InputField.LineType.MultiLineSubmit;
        input.characterLimit = 4000;
        input.richText = false;
        input.caretColor = PrimaryTextColor;
        input.selectionColor = new Color(0.25f, 0.45f, 0.4f, 0.65f);

        sendButton = CreateButton(
            "Send",
            composer.transform,
            resources,
            "...",
            out var sendRect,
            out sendButtonLabel);
        sendRect.anchorMin = new Vector2(1f, 0f);
        sendRect.anchorMax = Vector2.one;
        sendRect.pivot = new Vector2(1f, 0.5f);
        sendRect.anchoredPosition = Vector2.zero;
        sendRect.sizeDelta = new Vector2(88f, 0f);
        sendButton.interactable = false;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        GameUiResources resources,
        string label,
        out RectTransform rect,
        out TMP_Text labelText)
    {
        var buttonObject = CreateUiObject(name, parent, typeof(Image), typeof(Button));
        rect = buttonObject.GetComponent<RectTransform>();

        var image = buttonObject.GetComponent<Image>();
        image.color = resources.ButtonSprite != null ? Color.white : BorderColor;
        if (resources.ButtonSprite != null)
        {
            image.sprite = resources.ButtonSprite;
            image.type = Image.Type.Sliced;
        }

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        if (resources.ButtonActiveSprite != null)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = resources.ButtonActiveSprite,
                pressedSprite = resources.ButtonActiveSprite,
                selectedSprite = resources.ButtonActiveSprite
            };
        }

        labelText = CreateText("Label", buttonObject.transform, resources, label, 14f, PrimaryTextColor);
        SetStretch(labelText.rectTransform, 4f, 4f, 2f, 2f);
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.fontStyle = FontStyles.Bold;
        return button;
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        GameUiResources resources,
        string value,
        float fontSize,
        Color color)
    {
        var textObject = CreateUiObject(name, parent, typeof(TextMeshProUGUI));
        var text = textObject.GetComponent<TextMeshProUGUI>();
        if (resources.Font != null)
        {
            text.font = resources.Font;
        }

        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.raycastTarget = false;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }

    private void OnInputChanged(string value)
    {
        RefreshComposer();
    }

    private void Submit()
    {
        var message = _input.text?.Trim();
        if (string.IsNullOrEmpty(message) || !_bridgeReady || _requestPending)
        {
            return;
        }

        AddMessage("YOU", message, true);
        _input.SetTextWithoutNotify(string.Empty);
        SetRequestPending(true);
        MessageSubmitted?.Invoke(message);
        _logger?.LogInfo("Bridge chat message submitted");
    }

    private void RefreshComposer()
    {
        _input.interactable = !_requestPending;
        _sendButton.interactable =
            _bridgeReady &&
            !_requestPending &&
            !string.IsNullOrWhiteSpace(_input.text);
        _sendButtonLabel.text = _requestPending ? "..." : _idleButtonLabel;
    }

    private void AddMessage(string author, string message, bool userMessage)
    {
        var bubble = CreateUiObject(
            userMessage ? "UserMessage" : "SystemMessage",
            _messageContent,
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(LayoutElement));

        var image = bubble.GetComponent<Image>();
        image.color = userMessage
            ? new Color(0.12f, 0.19f, 0.17f, 1f)
            : new Color(0.12f, 0.14f, 0.14f, 1f);
        image.raycastTarget = false;

        var layout = bubble.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 9, 10);
        layout.spacing = 3f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = bubble.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        bubble.GetComponent<LayoutElement>().minHeight = 44f;

        var authorText = CreateText("Author", bubble.transform, _resources, author, 11f, SecondaryTextColor);
        authorText.fontStyle = FontStyles.Bold;
        authorText.richText = false;

        var messageText = CreateText("Message", bubble.transform, _resources, message, 15f, PrimaryTextColor);
        messageText.richText = false;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_messageContent);
        _conversation.verticalNormalizedPosition = 0f;
    }

    private void SetVisible(bool visible)
    {
        _visible = visible;
        _rootObject.SetActive(visible);
        if (!visible && EventSystem.current != null)
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(_rootObject.transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }

    private static GameObject CreateUiObject(string name, Transform parent, params Type[] components)
    {
        var componentTypes = new Type[components.Length + 1];
        componentTypes[0] = typeof(RectTransform);
        Array.Copy(components, 0, componentTypes, 1, components.Length);

        var gameObject = new GameObject(name, componentTypes);
        gameObject.layer = parent.gameObject.layer;
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static void SetStretch(
        RectTransform rect,
        float left,
        float right,
        float top,
        float bottom)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void SetBottomStretch(
        RectTransform rect,
        float left,
        float right,
        float bottom,
        float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, bottom + height);
    }
}
