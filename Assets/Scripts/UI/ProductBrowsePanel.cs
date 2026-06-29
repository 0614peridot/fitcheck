using System.Linq;
using FitCheck.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FitCheck.UI
{
    public sealed class ProductBrowsePanel : MonoBehaviour
    {
        [SerializeField] private ProductDefinition productDefinition;
        [SerializeField] private string headerText = "Find Your Fit";
        [SerializeField] private string startFittingButtonText = "AR 피팅 시작";
        [SerializeField] private Color backgroundColor = new Color(0.95f, 0.93f, 0.89f, 1f);
        [SerializeField] private Color surfaceColor = new Color(1f, 0.99f, 0.97f, 1f);
        [SerializeField] private Color accentColor = new Color(0.15f, 0.27f, 0.24f, 1f);
        [SerializeField] private Color mutedColor = new Color(0.33f, 0.39f, 0.37f, 1f);
        [SerializeField] private Color imagePlaceholderColor = new Color(0.79f, 0.82f, 0.81f, 1f);

        private string cachedName = "No Product";
        private string cachedPrice = "-";
        private string cachedSizes = "No sizes";
        private string cachedStatus = "상품 데이터를 연결하면 미리보기가 표시됩니다.";

        private bool uiBuilt;
        private RectTransform runtimeRoot;
        private Text headerLabel;
        private Text statusLabel;
        private Text nameLabel;
        private Text priceLabel;
        private Text sizesLabel;
        private Image productImage;
        private Text placeholderLabel;
        private Button startButton;

        public ProductDefinition Product => productDefinition;
        public bool StartFittingRequested { get; private set; }

        private void Awake()
        {
            EnsureEventSystem();
            EnsureCanvasSupport();
            BuildUiIfNeeded();
            RefreshFromData();
        }

        private void OnEnable()
        {
            BuildUiIfNeeded();
            RefreshFromData();
        }

        private void OnValidate()
        {
            RefreshFromData();
        }

        public void SetProduct(ProductDefinition definition)
        {
            productDefinition = definition;
            RefreshFromData();
        }

        public bool ConsumeStartFittingRequest()
        {
            if (!StartFittingRequested)
            {
                return false;
            }

            StartFittingRequested = false;
            return true;
        }

        private void RefreshFromData()
        {
            if (productDefinition == null)
            {
                cachedName = "No Product";
                cachedPrice = "-";
                cachedSizes = "No sizes";
                cachedStatus = "상품 데이터가 비어 있어 플레이스홀더를 표시합니다.";
            }
            else
            {
                cachedName = string.IsNullOrWhiteSpace(productDefinition.ProductName)
                    ? "Untitled Product"
                    : productDefinition.ProductName;
                cachedPrice = string.IsNullOrWhiteSpace(productDefinition.PriceText)
                    ? "-"
                    : productDefinition.PriceText;

                var supportedSizes = productDefinition.SupportedSizes;
                cachedSizes = supportedSizes != null && supportedSizes.Length > 0
                    ? string.Join(" / ", supportedSizes.Where(size => !string.IsNullOrWhiteSpace(size)))
                    : "No sizes";
                cachedStatus = "상품 정보를 확인하고 스크롤한 뒤 바로 AR 피팅으로 넘어갈 수 있습니다.";
            }

            if (!uiBuilt)
            {
                return;
            }

            if (headerLabel != null)
            {
                headerLabel.text = headerText;
            }

            if (statusLabel != null)
            {
                statusLabel.text = cachedStatus;
            }

            if (nameLabel != null)
            {
                nameLabel.text = cachedName;
            }

            if (priceLabel != null)
            {
                priceLabel.text = cachedPrice;
            }

            if (sizesLabel != null)
            {
                sizesLabel.text = cachedSizes;
            }

            if (startButton != null)
            {
                var buttonText = startButton.GetComponentInChildren<Text>();
                if (buttonText != null)
                {
                    buttonText.text = startFittingButtonText;
                }
            }

            if (productImage != null)
            {
                if (productDefinition != null && productDefinition.RepresentativeImage != null)
                {
                    productImage.sprite = productDefinition.RepresentativeImage;
                    productImage.color = Color.white;
                    productImage.preserveAspect = true;
                }
                else
                {
                    productImage.sprite = null;
                    productImage.color = imagePlaceholderColor;
                }
            }

            if (placeholderLabel != null)
            {
                placeholderLabel.gameObject.SetActive(productDefinition == null || productDefinition.RepresentativeImage == null);
            }
        }

        private void BuildUiIfNeeded()
        {
            if (uiBuilt)
            {
                return;
            }

            var rootRect = transform as RectTransform;
            if (rootRect == null)
            {
                return;
            }

            ClearChildren(rootRect);

            runtimeRoot = CreateUiObject("BrowseRuntimeRoot", rootRect).rectTransform;
            Stretch(runtimeRoot);
            AddImage(runtimeRoot, backgroundColor);

            var header = CreateUiObject("Header", runtimeRoot).rectTransform;
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(24f, -108f);
            header.offsetMax = new Vector2(-24f, -24f);
            AddImage(header, surfaceColor);
            headerLabel = CreateText("HeaderText", header, headerText, 34, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            StretchWithPadding(headerLabel.rectTransform, 24f, 20f, 24f, 54f);
            statusLabel = CreateText("StatusText", header, cachedStatus, 16, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            statusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusLabel.verticalOverflow = VerticalWrapMode.Overflow;
            statusLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            statusLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusLabel.rectTransform.offsetMin = new Vector2(24f, 18f);
            statusLabel.rectTransform.offsetMax = new Vector2(-24f, -58f);

            var footer = CreateUiObject("Footer", runtimeRoot).rectTransform;
            footer.anchorMin = new Vector2(0f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.offsetMin = new Vector2(24f, 24f);
            footer.offsetMax = new Vector2(-24f, 104f);
            AddImage(footer, surfaceColor);
            startButton = CreateButton("StartFittingButton", footer, startFittingButtonText, new Color(0.17f, 0.41f, 0.35f, 1f), Color.white);
            StretchWithPadding(startButton.GetComponent<RectTransform>(), 18f, 16f, 18f, 16f);
            startButton.onClick.AddListener(OnStartFittingClicked);

            var scrollRoot = CreateUiObject("ScrollRoot", runtimeRoot).rectTransform;
            scrollRoot.anchorMin = new Vector2(0f, 0f);
            scrollRoot.anchorMax = new Vector2(1f, 1f);
            scrollRoot.offsetMin = new Vector2(24f, 120f);
            scrollRoot.offsetMax = new Vector2(-24f, -120f);
            AddImage(scrollRoot, new Color(1f, 1f, 1f, 0.08f));

            var scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 36f;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            var viewport = CreateUiObject("Viewport", scrollRoot).rectTransform;
            Stretch(viewport);
            AddImage(viewport, new Color(1f, 1f, 1f, 0.02f));
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var content = CreateUiObject("Content", viewport).rectTransform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 32);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;

            var heroCard = CreateUiObject("HeroCard", content).rectTransform;
            heroCard.sizeDelta = new Vector2(0f, 540f);
            AddImage(heroCard, surfaceColor);
            heroCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 540f;

            var heroPadding = CreateUiObject("HeroPadding", heroCard).rectTransform;
            StretchWithPadding(heroPadding, 24f, 24f, 24f, 24f);

            productImage = AddImage(CreateUiObject("ProductImage", heroPadding).rectTransform, imagePlaceholderColor);
            productImage.rectTransform.anchorMin = new Vector2(0f, 1f);
            productImage.rectTransform.anchorMax = new Vector2(1f, 1f);
            productImage.rectTransform.pivot = new Vector2(0.5f, 1f);
            productImage.rectTransform.offsetMin = new Vector2(0f, -280f);
            productImage.rectTransform.offsetMax = new Vector2(0f, 0f);

            placeholderLabel = CreateText("ImagePlaceholderText", productImage.rectTransform, "Product Image Placeholder", 18, FontStyle.Bold, mutedColor, TextAnchor.MiddleCenter);
            Stretch(placeholderLabel.rectTransform);

            nameLabel = CreateText("ProductNameText", heroPadding, cachedName, 30, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            nameLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            nameLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            nameLabel.rectTransform.offsetMin = new Vector2(0f, -350f);
            nameLabel.rectTransform.offsetMax = new Vector2(0f, -300f);

            priceLabel = CreateText("PriceText", heroPadding, cachedPrice, 22, FontStyle.Bold, new Color(0.56f, 0.27f, 0.18f, 1f), TextAnchor.UpperLeft);
            priceLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            priceLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            priceLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            priceLabel.rectTransform.offsetMin = new Vector2(0f, -392f);
            priceLabel.rectTransform.offsetMax = new Vector2(0f, -354f);

            var sizeCaption = CreateText("SizeCaptionText", heroPadding, "지원 사이즈", 16, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            sizeCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            sizeCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            sizeCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            sizeCaption.rectTransform.offsetMin = new Vector2(0f, -432f);
            sizeCaption.rectTransform.offsetMax = new Vector2(0f, -404f);

            sizesLabel = CreateText("SizesText", heroPadding, cachedSizes, 22, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            sizesLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            sizesLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            sizesLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            sizesLabel.rectTransform.offsetMin = new Vector2(0f, -474f);
            sizesLabel.rectTransform.offsetMax = new Vector2(0f, -438f);

            var detailCard = CreateUiObject("DetailCard", content).rectTransform;
            detailCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 280f;
            AddImage(detailCard, surfaceColor);

            var detailPadding = CreateUiObject("DetailPadding", detailCard).rectTransform;
            StretchWithPadding(detailPadding, 24f, 24f, 24f, 24f);
            var detailTitle = CreateText("DetailTitle", detailPadding, "왜 이 화면이 필요한가", 22, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            detailTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            detailTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            detailTitle.rectTransform.offsetMin = new Vector2(0f, -36f);
            detailTitle.rectTransform.offsetMax = new Vector2(0f, 0f);

            var detailBody = CreateText(
                "DetailBody",
                detailPadding,
                "스크롤 가능한 상품탐색 화면으로 먼저 제품 맥락을 보여주고, 이어서 AR 피팅으로 자연스럽게 연결합니다.\n\n실제 이미지가 없어도 플레이스홀더로 흐름 검증이 가능하고, 이후 여러 상품이 늘어나도 같은 구조를 재사용할 수 있습니다.",
                17,
                FontStyle.Normal,
                mutedColor,
                TextAnchor.UpperLeft);
            detailBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailBody.verticalOverflow = VerticalWrapMode.Overflow;
            detailBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            detailBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailBody.rectTransform.offsetMin = new Vector2(0f, 0f);
            detailBody.rectTransform.offsetMax = new Vector2(0f, -52f);

            uiBuilt = true;
        }

        private void OnStartFittingClicked()
        {
            StartFittingRequested = true;
            Debug.Log("Start fitting requested from ProductBrowsePanel.", this);
        }

        private void EnsureCanvasSupport()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1440f, 900f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        private static void EnsureEventSystem()
        {
            var existingEventSystem = Object.FindObjectOfType<EventSystem>();
            if (existingEventSystem != null)
            {
                EnsureSupportedInputModule(existingEventSystem.gameObject);
                return;
            }

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            EnsureSupportedInputModule(eventSystemObject);
            Object.DontDestroyOnLoad(eventSystemObject);
        }

        private static void EnsureSupportedInputModule(GameObject eventSystemObject)
        {
            if (eventSystemObject.GetComponent<BaseInputModule>() != null)
            {
                return;
            }

            var inputSystemModuleType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemModuleType != null)
            {
                eventSystemObject.AddComponent(inputSystemModuleType);
                return;
            }

            eventSystemObject.AddComponent<StandaloneInputModule>();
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
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color background, Color foreground)
        {
            var created = CreateUiObject(name, parent);
            var buttonImage = created.gameObject.AddComponent<Image>();
            buttonImage.color = background;

            var button = created.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = background * 1.05f;
            colors.pressedColor = background * 0.92f;
            colors.selectedColor = background;
            button.colors = colors;

            var labelText = CreateText("Label", created.rectTransform, label, 20, FontStyle.Bold, foreground, TextAnchor.MiddleCenter);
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
