using FitCheck.Core;
using FitCheck.CameraSystem;
using FitCheck.Data;
using FitCheck.Overlay;
using FitCheck.Tracking;
using UnityEngine;
using UnityEngine.UI;

namespace FitCheck.UI
{
    [RequireComponent(typeof(PreviewImageController))]
    [RequireComponent(typeof(ManualUpperBodyAnchor))]
    [RequireComponent(typeof(UpperBodyGuideOverlay))]
    public sealed class MainFlowPresenter : MonoBehaviour
    {
        private const string BrowseScreenState = "ProductBrowse";
        private const string FittingScreenState = "Fitting";
        private const string CartResultScreenState = "CartResult";

        [SerializeField] private GameObject productBrowseScreen;
        [SerializeField] private GameObject fittingScreen;
        [SerializeField] private GameObject cartResultScreen;
        [SerializeField] private ProductBrowsePanel productBrowsePanel;
        [SerializeField] private ProductDefinition fallbackProduct;
        [SerializeField] private ManualUpperBodyAnchor manualUpperBodyAnchor;
        [SerializeField] private UpperBodyGuideOverlay upperBodyGuideOverlay;

        private readonly FitSessionState sessionState = new FitSessionState();

        private bool fittingUiBuilt;
        private Text fittingTitleText;
        private Text fittingProductNameText;
        private Text fittingPriceText;
        private Text fittingSizesText;
        private Text fittingHintText;
        private Text previewStatusText;
        private Text overlayGateText;
        private Text previewGuideText;
        private RawImage previewImage;
        private RectTransform previewFrameRect;
        private Button retryPreviewButton;
        private Button backButton;
        private PreviewImageController previewImageController;
        private bool fittingTransitionInProgress;

        private void Awake()
        {
            EnsurePreviewController();
            BuildFittingUiIfNeeded();
            EnsureFallbackProduct();
            ShowBrowseScreen();
        }

        private void Update()
        {
            ProcessStartFittingRequest();
            RefreshPreviewTransform();
        }

        private void LateUpdate()
        {
            ProcessStartFittingRequest();
        }

        public void OpenFittingFromBrowse()
        {
            if (fittingTransitionInProgress || sessionState.LastScreenState == FittingScreenState)
            {
                return;
            }

            fittingTransitionInProgress = true;

            var selectedProduct = productBrowsePanel != null ? productBrowsePanel.Product : null;
            if (selectedProduct == null)
            {
                selectedProduct = fallbackProduct;
            }

            if (selectedProduct == null)
            {
                Debug.LogWarning("No product is available for fitting. Returning to browse screen.", this);
                fittingTransitionInProgress = false;
                ShowBrowseScreen();
                return;
            }

            sessionState.CurrentProduct = selectedProduct;
            sessionState.LastScreenState = FittingScreenState;
            sessionState.ResetCartResult();

            RefreshFittingUi();
            SetScreenState(false, true, false);
            previewImageController.SetImageFileName(selectedProduct.PreviewImageFileName);
            previewImageController.StartPreview();
            fittingTransitionInProgress = false;
        }

        public void BackToBrowse()
        {
            EnsureFallbackProduct();
            fittingTransitionInProgress = false;
            sessionState.LastScreenState = BrowseScreenState;
            previewImageController.StopPreview();
            SetScreenState(true, false, false);
        }

        public void ShowBrowseScreen()
        {
            EnsureFallbackProduct();
            fittingTransitionInProgress = false;
            sessionState.LastScreenState = BrowseScreenState;
            previewImageController.StopPreview();
            SetScreenState(true, false, false);
        }

        public void ShowCartResultPlaceholder()
        {
            sessionState.LastScreenState = CartResultScreenState;
            previewImageController.StopPreview();
            SetScreenState(false, false, true);
        }

        private void ProcessStartFittingRequest()
        {
            if (productBrowsePanel == null || fittingTransitionInProgress || sessionState.LastScreenState == FittingScreenState)
            {
                return;
            }

            if (!productBrowsePanel.StartFittingRequested)
            {
                return;
            }

            if (!productBrowsePanel.ConsumeStartFittingRequest())
            {
                return;
            }

            OpenFittingFromBrowse();
        }

        private void SetScreenState(bool browseActive, bool fittingActive, bool cartActive)
        {
            if (productBrowseScreen != null)
            {
                productBrowseScreen.SetActive(browseActive);
            }

            if (fittingScreen != null)
            {
                fittingScreen.SetActive(fittingActive);
            }

            if (cartResultScreen != null)
            {
                cartResultScreen.SetActive(cartActive);
            }
        }

        private void EnsureFallbackProduct()
        {
            if (sessionState.CurrentProduct == null)
            {
                sessionState.CurrentProduct = fallbackProduct != null
                    ? fallbackProduct
                    : productBrowsePanel != null ? productBrowsePanel.Product : null;
            }
        }

        private void BuildFittingUiIfNeeded()
        {
            if (fittingUiBuilt || fittingScreen == null)
            {
                return;
            }

            var rootRect = fittingScreen.transform as RectTransform;
            if (rootRect == null)
            {
                return;
            }

            ClearChildren(rootRect);

            var background = CreateUiObject("FittingBackground", rootRect);
            Stretch(background.rectTransform);
            AddImage(background.rectTransform, new Color(0.12f, 0.16f, 0.17f, 1f));

            var topBar = CreateUiObject("TopBar", background.rectTransform);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.offsetMin = new Vector2(24f, -96f);
            topBar.rectTransform.offsetMax = new Vector2(-24f, -24f);
            AddImage(topBar.rectTransform, new Color(0.95f, 0.95f, 0.92f, 0.08f));

            fittingTitleText = CreateText("FittingTitle", topBar.rectTransform, "AR Fitting", 30, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            fittingTitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            fittingTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingTitleText.rectTransform.offsetMin = new Vector2(24f, 16f);
            fittingTitleText.rectTransform.offsetMax = new Vector2(-200f, -16f);

            backButton = CreateButton("BackButton", topBar.rectTransform, "상품탐색으로 돌아가기", new Color(0.23f, 0.54f, 0.47f, 1f), Color.white);
            backButton.GetComponent<RectTransform>().anchorMin = new Vector2(1f, 0.5f);
            backButton.GetComponent<RectTransform>().anchorMax = new Vector2(1f, 0.5f);
            backButton.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            backButton.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 46f);
            backButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-24f, 0f);
            backButton.onClick.AddListener(BackToBrowse);

            var content = CreateUiObject("FittingContent", background.rectTransform);
            content.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            content.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            content.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            content.rectTransform.sizeDelta = new Vector2(540f, 0f);
            content.rectTransform.offsetMin = new Vector2(-270f, 24f);
            content.rectTransform.offsetMax = new Vector2(270f, -120f);

            var previewPanel = CreateUiObject("PreviewPanel", content.rectTransform);
            previewPanel.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            previewPanel.rectTransform.anchorMax = new Vector2(1f, 1f);
            previewPanel.rectTransform.offsetMin = Vector2.zero;
            previewPanel.rectTransform.offsetMax = Vector2.zero;
            AddImage(previewPanel.rectTransform, new Color(0.96f, 0.94f, 0.9f, 0.08f));

            var previewFrame = CreateUiObject("PreviewFrame", previewPanel.rectTransform);
            previewFrame.rectTransform.anchorMin = new Vector2(0.08f, 0.05f);
            previewFrame.rectTransform.anchorMax = new Vector2(0.92f, 0.78f);
            previewFrame.rectTransform.offsetMin = Vector2.zero;
            previewFrame.rectTransform.offsetMax = Vector2.zero;
            AddImage(previewFrame.rectTransform, new Color(0.08f, 0.11f, 0.12f, 1f));
            previewFrameRect = previewFrame.rectTransform;

            previewImage = previewFrame.gameObject.AddComponent<RawImage>();
            previewImage.color = new Color(1f, 1f, 1f, 0f);
            previewImage.raycastTarget = false;

            InitializeGuideOverlay();

            previewGuideText = CreateText(
                "PreviewGuide",
                previewFrame.rectTransform,
                "jpg/png 프리뷰가 준비되면 이 영역에 표시됩니다.\n지금은 정적 이미지로 피팅 흐름을 먼저 검증합니다.",
                22,
                FontStyle.Bold,
                new Color(0.87f, 0.91f, 0.9f, 1f),
                TextAnchor.MiddleCenter);
            StretchWithPadding(previewGuideText.rectTransform, 36f, 36f, 36f, 36f);
            previewGuideText.horizontalOverflow = HorizontalWrapMode.Wrap;
            previewGuideText.verticalOverflow = VerticalWrapMode.Overflow;

            var previewHeader = CreateText("PreviewHeader", previewPanel.rectTransform, "AR 피팅 이미지 프리뷰", 28, FontStyle.Bold, Color.white, TextAnchor.UpperCenter);
            previewHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            previewHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
            previewHeader.rectTransform.pivot = new Vector2(0.5f, 1f);
            previewHeader.rectTransform.offsetMin = new Vector2(24f, -52f);
            previewHeader.rectTransform.offsetMax = new Vector2(-24f, -18f);

            previewStatusText = CreateText(
                "PreviewStatus",
                previewPanel.rectTransform,
                "이미지 프리뷰 시작 대기 중입니다.",
                17,
                FontStyle.Normal,
                new Color(0.87f, 0.91f, 0.9f, 1f),
                TextAnchor.UpperCenter);
            previewStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            previewStatusText.verticalOverflow = VerticalWrapMode.Overflow;
            previewStatusText.rectTransform.anchorMin = new Vector2(0f, 1f);
            previewStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            previewStatusText.rectTransform.pivot = new Vector2(0.5f, 1f);
            previewStatusText.rectTransform.offsetMin = new Vector2(24f, -92f);
            previewStatusText.rectTransform.offsetMax = new Vector2(-24f, -56f);

            retryPreviewButton = CreateButton("RetryPreviewButton", previewPanel.rectTransform, "이미지 다시 시도", new Color(0.23f, 0.54f, 0.47f, 1f), Color.white);
            retryPreviewButton.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.82f);
            retryPreviewButton.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.82f);
            retryPreviewButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            retryPreviewButton.GetComponent<RectTransform>().sizeDelta = new Vector2(172f, 40f);
            retryPreviewButton.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            retryPreviewButton.onClick.AddListener(RetryPreviewPlayback);

            var infoPanel = CreateUiObject("InfoPanel", content.rectTransform);
            infoPanel.rectTransform.anchorMin = new Vector2(0f, 0f);
            infoPanel.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            infoPanel.rectTransform.offsetMin = Vector2.zero;
            infoPanel.rectTransform.offsetMax = Vector2.zero;
            AddImage(infoPanel.rectTransform, new Color(0.95f, 0.93f, 0.89f, 1f));

            fittingProductNameText = CreateText("ProductName", infoPanel.rectTransform, "Product", 28, FontStyle.Bold, new Color(0.13f, 0.23f, 0.21f, 1f), TextAnchor.UpperCenter);
            fittingProductNameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            fittingProductNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingProductNameText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fittingProductNameText.rectTransform.offsetMin = new Vector2(24f, -56f);
            fittingProductNameText.rectTransform.offsetMax = new Vector2(-24f, -18f);

            fittingPriceText = CreateText("Price", infoPanel.rectTransform, "-", 21, FontStyle.Bold, new Color(0.55f, 0.27f, 0.18f, 1f), TextAnchor.UpperCenter);
            fittingPriceText.rectTransform.anchorMin = new Vector2(0f, 1f);
            fittingPriceText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingPriceText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fittingPriceText.rectTransform.offsetMin = new Vector2(24f, -92f);
            fittingPriceText.rectTransform.offsetMax = new Vector2(-24f, -58f);

            var sizesCaption = CreateText("SizesCaption", infoPanel.rectTransform, "지원 사이즈", 15, FontStyle.Normal, new Color(0.37f, 0.41f, 0.4f, 1f), TextAnchor.UpperCenter);
            sizesCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            sizesCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            sizesCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            sizesCaption.rectTransform.offsetMin = new Vector2(24f, -124f);
            sizesCaption.rectTransform.offsetMax = new Vector2(-24f, -100f);

            fittingSizesText = CreateText("Sizes", infoPanel.rectTransform, "S / M / L", 22, FontStyle.Bold, new Color(0.13f, 0.23f, 0.21f, 1f), TextAnchor.UpperCenter);
            fittingSizesText.rectTransform.anchorMin = new Vector2(0f, 1f);
            fittingSizesText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingSizesText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fittingSizesText.rectTransform.offsetMin = new Vector2(24f, -156f);
            fittingSizesText.rectTransform.offsetMax = new Vector2(-24f, -126f);

            fittingHintText = CreateText(
                "Hint",
                infoPanel.rectTransform,
                "다음 단계에서 이 영역에 카메라 프리뷰와 상태 메시지가 붙습니다.",
                17,
                FontStyle.Normal,
                new Color(0.28f, 0.32f, 0.31f, 1f),
                TextAnchor.UpperCenter);
            fittingHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
            fittingHintText.verticalOverflow = VerticalWrapMode.Overflow;
            fittingHintText.rectTransform.anchorMin = new Vector2(0f, 0f);
            fittingHintText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingHintText.rectTransform.offsetMin = new Vector2(30f, 18f);
            fittingHintText.rectTransform.offsetMax = new Vector2(-30f, -168f);

            overlayGateText = CreateText(
                "OverlayGate",
                infoPanel.rectTransform,
                "오버레이 단계 대기 중",
                18,
                FontStyle.Bold,
                new Color(0.55f, 0.27f, 0.18f, 1f),
                TextAnchor.LowerCenter);
            overlayGateText.horizontalOverflow = HorizontalWrapMode.Wrap;
            overlayGateText.verticalOverflow = VerticalWrapMode.Overflow;
            overlayGateText.rectTransform.anchorMin = new Vector2(0f, 0f);
            overlayGateText.rectTransform.anchorMax = new Vector2(1f, 0f);
            overlayGateText.rectTransform.offsetMin = new Vector2(24f, 92f);
            overlayGateText.rectTransform.offsetMax = new Vector2(-24f, 126f);

            fittingUiBuilt = true;
            RefreshFittingUi();
            RefreshPreviewUi();
        }

        private void RefreshFittingUi()
        {
            if (!fittingUiBuilt)
            {
                return;
            }

            var product = sessionState.CurrentProduct != null ? sessionState.CurrentProduct : fallbackProduct;
            if (product == null)
            {
                fittingTitleText.text = "AR Fitting";
                fittingProductNameText.text = "No Product";
                fittingPriceText.text = "-";
                fittingSizesText.text = "No sizes";
                fittingHintText.text = "세션이 비어 있어 상품탐색으로 안전 복귀할 수 있습니다.";
                RefreshPreviewUi();
                return;
            }

            fittingTitleText.text = "AR Fitting";
            fittingProductNameText.text = product.ProductName;
            fittingPriceText.text = product.PriceText;
            fittingSizesText.text = product.SupportedSizes != null && product.SupportedSizes.Length > 0
                ? string.Join(" / ", product.SupportedSizes)
                : "No sizes";
            fittingHintText.text = "지금은 jpg/png 프리뷰로 피팅 화면과 안내 흐름을 먼저 검증합니다.\n이후 같은 자리에 실시간 카메라와 AR 오버레이를 연결할 수 있도록 구조를 분리해 둡니다.";
            RefreshPreviewUi();
        }

        private void EnsurePreviewController()
        {
            previewImageController = GetComponent<PreviewImageController>();
            if (previewImageController == null)
            {
                previewImageController = gameObject.AddComponent<PreviewImageController>();
            }

            previewImageController.StateChanged -= HandlePreviewStateChanged;
            previewImageController.StateChanged += HandlePreviewStateChanged;
        }

        private void HandlePreviewStateChanged(PreviewImageController controller)
        {
            RefreshPreviewUi();
        }

        private void RetryPreviewPlayback()
        {
            if (previewImageController == null)
            {
                return;
            }

            previewImageController.RetryPreview();
        }

        private void RefreshPreviewUi()
        {
            if (!fittingUiBuilt || previewImageController == null)
            {
                return;
            }

            if (previewStatusText != null)
            {
                previewStatusText.text = previewImageController.StatusMessage;
            }

            if (previewImage != null)
            {
                previewImage.texture = previewImageController.CurrentTexture;
                previewImage.color = previewImageController.IsReady ? Color.white : new Color(1f, 1f, 1f, 0f);
                previewImage.rectTransform.localEulerAngles = Vector3.zero;
                previewImage.rectTransform.localScale = Vector3.one;
            }

            if (retryPreviewButton != null)
            {
                var showRetry = previewImageController.CurrentState == PreviewImageState.MissingSource
                    || previewImageController.CurrentState == PreviewImageState.Failed;
                retryPreviewButton.gameObject.SetActive(showRetry);
            }

            if (previewGuideText != null)
            {
                previewGuideText.gameObject.SetActive(!previewImageController.IsReady);
            }

            if (overlayGateText != null)
            {
                overlayGateText.text = previewImageController.IsReady
                    ? "이미지 프리뷰 준비 완료"
                    : "jpg/png 프리뷰 준비 전이라 오버레이 단계는 대기 중입니다.";
                overlayGateText.color = previewImageController.IsReady
                    ? new Color(0.15f, 0.48f, 0.35f, 1f)
                    : new Color(0.55f, 0.27f, 0.18f, 1f);
            }
        }

        private void RefreshPreviewTransform()
        {
            if (previewImage == null)
            {
                return;
            }

            previewImage.rectTransform.localEulerAngles = Vector3.zero;
            previewImage.rectTransform.localScale = Vector3.one;
            manualUpperBodyAnchor?.RefreshLayout();
            upperBodyGuideOverlay?.RefreshLayout();
        }

        private void OnDestroy()
        {
            if (previewImageController != null)
            {
                previewImageController.StateChanged -= HandlePreviewStateChanged;
            }
        }

        private void InitializeGuideOverlay()
        {
            if (previewFrameRect == null)
            {
                return;
            }

            if (manualUpperBodyAnchor == null)
            {
                manualUpperBodyAnchor = GetComponent<ManualUpperBodyAnchor>();
            }

            if (manualUpperBodyAnchor == null)
            {
                manualUpperBodyAnchor = gameObject.AddComponent<ManualUpperBodyAnchor>();
            }

            if (upperBodyGuideOverlay == null)
            {
                upperBodyGuideOverlay = GetComponent<UpperBodyGuideOverlay>();
            }

            if (upperBodyGuideOverlay == null)
            {
                upperBodyGuideOverlay = gameObject.AddComponent<UpperBodyGuideOverlay>();
            }

            upperBodyGuideOverlay.Initialize(manualUpperBodyAnchor, previewFrameRect);
        }

        private static void ClearChildren(RectTransform root)
        {
            for (var i = root.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(root.GetChild(i).gameObject);
            }
        }

        private static (GameObject gameObject, RectTransform rectTransform) CreateUiObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.localScale = Vector3.one;
            return (gameObject, rectTransform);
        }

        private static Image AddImage(RectTransform target, Color color)
        {
            var image = target.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize, FontStyle fontStyle, Color color, TextAnchor alignment)
        {
            var created = CreateUiObject(name, parent);
            var text = created.gameObject.AddComponent<Text>();
            text.font = LoadBuiltinFont();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color background, Color foreground)
        {
            var created = CreateUiObject(name, parent);
            var image = created.gameObject.AddComponent<Image>();
            image.color = background;

            var button = created.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = background * 1.05f;
            colors.pressedColor = background * 0.92f;
            colors.selectedColor = background;
            button.colors = colors;

            var labelText = CreateText("Label", created.rectTransform, label, 17, FontStyle.Bold, foreground, TextAnchor.MiddleCenter);
            Stretch(labelText.rectTransform);
            return button;
        }

        private static void Stretch(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        private static void StretchWithPadding(RectTransform rectTransform, float left, float top, float right, float bottom)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, -top);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        private static Font LoadBuiltinFont()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
