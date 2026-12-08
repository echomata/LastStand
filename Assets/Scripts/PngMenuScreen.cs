using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[RequireComponent(typeof(LastStandGame))]
public abstract class PngMenuScreen : MonoBehaviour
{
    [Tooltip("Drop your finished PNG here. Button regions are measured relative to this image.")]
    [SerializeField] Texture2D artwork;
    [SerializeField] Vector2 referenceResolution = new Vector2(1920, 1080);

    protected LastStandGame Game => GetComponent<LastStandGame>();
    public bool HasArtwork => isActiveAndEnabled && (artwork != null || legacyArtwork != null);
    public RectTransform ArtworkRect => image ? image.rectTransform : null;
    readonly Dictionary<string, Button> buttons = new();
    Canvas canvas;
    RawImage image;
    AspectRatioFitter fitter;
    Texture2D legacyArtwork;
    bool requested;

    public void SetVisible(bool visible, Texture2D fallbackArtwork)
    {
        requested = visible;
        legacyArtwork = fallbackArtwork;
        Refresh();
    }

    void Update()
    {
        if (requested) Refresh();
    }

    void OnDisable()
    {
        if (canvas) canvas.gameObject.SetActive(false);
    }

    void Refresh()
    {
        bool visible = requested && HasArtwork && isActiveAndEnabled;
        if (!visible)
        {
            if (canvas) canvas.gameObject.SetActive(false);
            return;
        }
        if (!canvas) BuildCanvas();
        bool wasVisible = canvas.gameObject.activeSelf;
        canvas.gameObject.SetActive(true);
        image.texture = artwork ? artwork : legacyArtwork;
        fitter.aspectRatio = (float)image.texture.width / image.texture.height;
        ConfigureButtons();
        if (!wasVisible && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void BuildCanvas()
    {
        var root = new GameObject(GetType().Name + " Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = .5f;

        var shade = new GameObject("Background", typeof(RectTransform), typeof(Image));
        var shadeRect = (RectTransform)shade.transform;
        shadeRect.SetParent(root.transform, false);
        shadeRect.anchorMin = Vector2.zero;
        shadeRect.anchorMax = Vector2.one;
        shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
        shade.GetComponent<Image>().color = Color.black;

        var art = new GameObject("PNG Artwork", typeof(RectTransform), typeof(RawImage),
            typeof(AspectRatioFitter));
        art.transform.SetParent(root.transform, false);
        image = art.GetComponent<RawImage>();
        fitter = art.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
        if (!EventSystem.current)
        {
            var events = new GameObject("Menu EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
    }

    protected abstract void ConfigureButtons();

    protected Button Button(string label, Rect region, UnityAction onClick)
    {
        if (!buttons.TryGetValue(label, out var button))
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(image.transform, false);
            var graphic = go.GetComponent<Image>();
            graphic.color = Color.clear;
            button = go.GetComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            buttons.Add(label, button);
        }
        var rect = (RectTransform)button.transform;
        rect.anchorMin = new Vector2(region.xMin, 1f - region.yMax);
        rect.anchorMax = new Vector2(region.xMax, 1f - region.yMin);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return button;
    }

    protected void LabeledButton(string label, Rect region, UnityAction onClick)
    {
        var button = Button(label, region, onClick);
        if (button.transform.childCount > 0) return;
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rect = (RectTransform)go.transform;
        rect.SetParent(button.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = go.GetComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 30;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
    }
}