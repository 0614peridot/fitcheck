using FitCheck.Core;
using FitCheck.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FitCheck.UI
{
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

        private readonly FitSessionState sessionState = new FitSessionState();

        private bool fittingUiBuilt;
        private Text fittingTitleText;
        private Text fittingProductNameText;
        private Text fittingPriceText;
        private Text fittingSizesText;
        private Text fittingHintText;
        private Button backButton;

        private void Awake()
        {
            BuildFittingUiIfNeeded();
            EnsureFallbackProduct();
            ShowBrowseScreen();
        }

        private void Update()
        {
            if (productBrowsePanel != null && productBrowsePanel.ConsumeStartFittingRequest())
            {
                OpenFittingFromBrowse();
            }
        }

        public void OpenFittingFromBrowse()
        {
            var selectedProduct = productBrowsePanel != null ? productBrowsePanel.Product : null;
            if (selectedProduct == null)
            {
                selectedProduct = fallbackProduct;
            }

            if (selectedProduct == null)
            {
                Debug.LogWarning("No product is available for fitting. Returning to browse screen.", this);
                ShowBrowseScreen();
                return;
            }

            sessionState.CurrentProduct = selectedProduct;
            sessionState.LastScreenState = FittingScreenState;
            sessionState.ResetCartResult();

            RefreshFittingUi();
            SetScreenState(false, true, false);
        }

        public void BackToBrowse()
        {
            EnsureFallbackProduct();
            sessionState.LastScreenState = BrowseScreenState;
            SetScreenState(true, false, false);
        }

        public void ShowBrowseScreen()
        {
            EnsureFallbackProduct();
            sessionState.LastScreenState = BrowseScreenState;
            SetScreenState(true, false, false);
        }

        public void ShowCartResultPlaceholder()
        {
            sessionState.LastScreenState = CartResultScreenState;
            SetScreenState(false, false, true);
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
            content.rectTransform.anchorMin = new Vector2(0f, 0f);
            content.rectTransform.anchorMax = new Vector2(1f, 1f);
            content.rectTransform.offsetMin = new Vector2(24f, 24f);
            content.rectTransform.offsetMax = new Vector2(-24f, -120f);

            var leftPanel = CreateUiObject("PreviewPanel", content.rectTransform);
            leftPanel.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftPanel.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            leftPanel.rectTransform.offsetMin = Vector2.zero;
            leftPanel.rectTransform.offsetMax = new Vector2(-12f, 0f);
            AddImage(leftPanel.rectTransform, new Color(0.96f, 0.94f, 0.9f, 0.08f));

            var previewTitle = CreateText("PreviewTitle", leftPanel.rectTransform, "Camera Preview Area", 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(previewTitle.rectTransform);

            var rightPanel = CreateUiObject("InfoPanel", content.rectTransform);
            rightPanel.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            rightPanel.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightPanel.rectTransform.offsetMin = new Vector2(12f, 0f);
            rightPanel.rectTransform.offsetMax = Vector2.zero;
            AddImage(rightPanel.rectTransform, new Color(0.95f, 0.93f, 0.89f, 1f));

            fittingProductNameText = CreateText("ProductName", rightPanel.rectTransform, "Product", 28, FontStyle.Bold, new Color(0.13f, 0.23f, 0.21f, 1f), TextAnchor.UpperLeft);
            fittingProductNameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            fittingProductNameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingProductNameText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fittingProductNameText.rectTransform.offsetMin = new Vector2(24f, -72f);
            fittingProductNameText.rectTransform.offsetMax = new Vector2(-24f, -24f);

            fittingPriceText = CreateText("Price", rightPanel.rectTransform, "-", 21, FontStyle.Bold, new Color(0.55f, 0.27f, 0.18f, 1f), TextAnchor.UpperLeft);
            fittingPriceText.rectTransform.anchorMin = new Vector2(0f, 1f);
            fittingPriceText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingPriceText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fittingPriceText.rectTransform.offsetMin = new Vector2(24f, -118f);
            fittingPriceText.rectTransform.offsetMax = new Vector2(-24f, -80f);

            var sizesCaption = CreateText("SizesCaption", rightPanel.rectTransform, "지원 사이즈", 15, FontStyle.Normal, new Color(0.37f, 0.41f, 0.4f, 1f), TextAnchor.UpperLeft);
            sizesCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            sizesCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            sizesCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            sizesCaption.rectTransform.offsetMin = new Vector2(24f, -158f);
            sizesCaption.rectTransform.offsetMax = new Vector2(-24f, -128f);

            fittingSizesText = CreateText("Sizes", rightPanel.rectTransform, "S / M / L", 22, FontStyle.Bold, new Color(0.13f, 0.23f, 0.21f, 1f), TextAnchor.UpperLeft);
            fittingSizesText.rectTransform.anchorMin = new Vector2(0f, 1f);
            fittingSizesText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingSizesText.rectTransform.pivot = new Vector2(0.5f, 1f);
            fittingSizesText.rectTransform.offsetMin = new Vector2(24f, -204f);
            fittingSizesText.rectTransform.offsetMax = new Vector2(-24f, -166f);

            fittingHintText = CreateText(
                "Hint",
                rightPanel.rectTransform,
                "다음 단계에서 이 영역에 카메라 프리뷰와 상태 메시지가 붙습니다.",
                17,
                FontStyle.Normal,
                new Color(0.28f, 0.32f, 0.31f, 1f),
                TextAnchor.UpperLeft);
            fittingHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
            fittingHintText.verticalOverflow = VerticalWrapMode.Overflow;
            fittingHintText.rectTransform.anchorMin = new Vector2(0f, 0f);
            fittingHintText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fittingHintText.rectTransform.offsetMin = new Vector2(24f, 24f);
            fittingHintText.rectTransform.offsetMax = new Vector2(-24f, -238f);

            fittingUiBuilt = true;
            RefreshFittingUi();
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
                return;
            }

            fittingTitleText.text = "AR Fitting";
            fittingProductNameText.text = product.ProductName;
            fittingPriceText.text = product.PriceText;
            fittingSizesText.text = product.SupportedSizes != null && product.SupportedSizes.Length > 0
                ? string.Join(" / ", product.SupportedSizes)
                : "No sizes";
            fittingHintText.text = "현재는 상품 데이터 전달과 화면 전환만 확인하는 단계입니다.\n다음 단계에서 카메라 프리뷰와 상태 메시지가 이 화면 위에 붙습니다.";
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

        private static Font LoadBuiltinFont()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
