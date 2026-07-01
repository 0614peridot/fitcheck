using System.Collections.Generic;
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
        [SerializeField] private ProductDefinition[] browseProducts;
        [SerializeField] private string headerText = "Choose Your Product";
        [SerializeField] private string subHeaderText = "Select a product on the left, then start fitting from the detail panel.";
        [SerializeField] private string startFittingButtonText = "Start Fitting";
        [SerializeField] private Color backgroundColor = new Color(0.95f, 0.93f, 0.89f, 1f);
        [SerializeField] private Color surfaceColor = new Color(1f, 0.99f, 0.97f, 1f);
        [SerializeField] private Color accentColor = new Color(0.15f, 0.27f, 0.24f, 1f);
        [SerializeField] private Color mutedColor = new Color(0.33f, 0.39f, 0.37f, 1f);
        [SerializeField] private Color imagePlaceholderColor = new Color(0.79f, 0.82f, 0.81f, 1f);
        [SerializeField] private Color listItemColor = new Color(0.93f, 0.91f, 0.87f, 1f);
        [SerializeField] private Color listItemSelectedColor = new Color(0.17f, 0.41f, 0.35f, 1f);

        private readonly List<ProductDefinition> resolvedProducts = new List<ProductDefinition>();
        private readonly List<ProductListItemView> productListItems = new List<ProductListItemView>();
        private readonly List<Button> sizeOptionButtons = new List<Button>();
        private readonly List<Text> sizeOptionButtonLabels = new List<Text>();
        private readonly List<Text> specLineLabels = new List<Text>();

        private string cachedName = "No Product";
        private string cachedPrice = "-";
        private string cachedSizes = "No sizes";
        private string cachedStatus = "Assign products to browse or connect a product source.";
        private string cachedOptionGroupLabel = "Size";
        private string cachedFitNote = "Select an option to see the spec details.";
        private int selectedSizeOptionIndex;

        private bool uiBuilt;
        private Text headerLabel;
        private Text subHeaderLabel;
        private Text statusLabel;
        private Text nameLabel;
        private Text priceLabel;
        private Text sizesLabel;
        private Text detailTitleLabel;
        private Text leftPanelTitleLabel;
        private Text emptyListLabel;
        private Text optionGroupLabel;
        private Text fitNoteLabel;
        private Image productImage;
        private Text placeholderLabel;
        private Button startButton;
        private RectTransform listContentRoot;
        private RectTransform sizeOptionButtonsRoot;
        private RectTransform specContentRoot;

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
            ResolveProducts();

            if (productDefinition == null && resolvedProducts.Count > 0)
            {
                productDefinition = resolvedProducts[0];
            }
            else if (productDefinition != null && !resolvedProducts.Contains(productDefinition))
            {
                resolvedProducts.Insert(0, productDefinition);
            }

            if (productDefinition == null)
            {
                cachedName = "No Product";
                cachedPrice = "-";
                cachedSizes = "No sizes";
                cachedStatus = "No product is selected yet. Choose an item from the left panel.";
                cachedOptionGroupLabel = "Size";
                cachedFitNote = "Select an option to see the spec details.";
                selectedSizeOptionIndex = 0;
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
                var validSizes = supportedSizes == null
                    ? new string[0]
                    : supportedSizes.Where(size => !string.IsNullOrWhiteSpace(size)).ToArray();

                cachedSizes = validSizes.Length > 0
                    ? string.Join(" / ", validSizes)
                    : "No sizes";
                cachedOptionGroupLabel = string.IsNullOrWhiteSpace(productDefinition.OptionGroupLabel)
                    ? "Size"
                    : productDefinition.OptionGroupLabel;

                var sizeOptions = productDefinition.SizeOptions;
                if (sizeOptions != null && sizeOptions.Length > 0)
                {
                    selectedSizeOptionIndex = Mathf.Clamp(selectedSizeOptionIndex, 0, sizeOptions.Length - 1);
                    cachedFitNote = string.IsNullOrWhiteSpace(sizeOptions[selectedSizeOptionIndex].FitNote)
                        ? "Spec details are ready for this option."
                        : sizeOptions[selectedSizeOptionIndex].FitNote;
                }
                else
                {
                    selectedSizeOptionIndex = 0;
                    cachedFitNote = "Detailed spec data has not been added for this product yet.";
                }

                cachedStatus = $"Ready to preview {cachedName}. Review the details and continue to fitting.";
            }

            if (!uiBuilt)
            {
                return;
            }

            if (headerLabel != null)
            {
                headerLabel.text = headerText;
            }

            if (subHeaderLabel != null)
            {
                subHeaderLabel.text = subHeaderText;
            }

            if (statusLabel != null)
            {
                statusLabel.text = cachedStatus;
            }

            if (nameLabel != null)
            {
                nameLabel.text = cachedName;
            }

            if (detailTitleLabel != null)
            {
                detailTitleLabel.text = productDefinition != null ? "Selected Product" : "Product Detail";
            }

            if (priceLabel != null)
            {
                priceLabel.text = cachedPrice;
            }

            if (sizesLabel != null)
            {
                sizesLabel.text = cachedSizes;
            }

            if (optionGroupLabel != null)
            {
                optionGroupLabel.text = $"{cachedOptionGroupLabel} Options";
            }

            if (fitNoteLabel != null)
            {
                fitNoteLabel.text = cachedFitNote;
            }

            if (leftPanelTitleLabel != null)
            {
                leftPanelTitleLabel.text = $"Products ({resolvedProducts.Count})";
            }

            if (startButton != null)
            {
                startButton.interactable = productDefinition != null;
                var buttonText = startButton.GetComponentInChildren<Text>();
                if (buttonText != null)
                {
                    buttonText.text = startFittingButtonText;
                    buttonText.color = productDefinition != null ? Color.white : new Color(1f, 1f, 1f, 0.65f);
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
                placeholderLabel.text = productDefinition == null ? "Select a Product" : "Image Preview";
                placeholderLabel.gameObject.SetActive(productDefinition == null || productDefinition.RepresentativeImage == null);
            }

            RebuildProductListUi();
            RebuildSizeOptionUi();
            RefreshSpecDetailsUi();
        }

        private void ResolveProducts()
        {
            resolvedProducts.Clear();

            if (browseProducts != null)
            {
                foreach (var browseProduct in browseProducts)
                {
                    AddResolvedProduct(browseProduct);
                }
            }

            AddResolvedProduct(productDefinition);
        }

        private void AddResolvedProduct(ProductDefinition definition)
        {
            if (definition == null || resolvedProducts.Contains(definition))
            {
                return;
            }

            resolvedProducts.Add(definition);
        }

        private void RebuildProductListUi()
        {
            if (listContentRoot == null)
            {
                return;
            }

            ClearChildren(listContentRoot);
            productListItems.Clear();

            if (emptyListLabel != null)
            {
                emptyListLabel.gameObject.SetActive(resolvedProducts.Count == 0);
            }

            foreach (var definition in resolvedProducts)
            {
                var listItem = CreateProductListItem(definition);
                productListItems.Add(listItem);
            }

            RefreshProductListSelectionState();
        }

        private ProductListItemView CreateProductListItem(ProductDefinition definition)
        {
            var created = CreateUiObject(GetSafeProductName(definition), listContentRoot);
            created.gameObject.AddComponent<LayoutElement>().preferredHeight = 112f;

            var itemImage = created.gameObject.AddComponent<Image>();
            itemImage.color = listItemColor;

            var button = created.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = listItemColor;
            colors.highlightedColor = listItemColor * 1.03f;
            colors.pressedColor = listItemColor * 0.96f;
            colors.selectedColor = listItemSelectedColor;
            colors.disabledColor = listItemColor;
            button.colors = colors;
            button.targetGraphic = itemImage;

            var outline = created.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.08f);
            outline.effectDistance = new Vector2(1f, -1f);

            var padding = CreateUiObject("Padding", created.rectTransform).rectTransform;
            StretchWithPadding(padding, 18f, 16f, 18f, 16f);

            var nameText = CreateText("Name", padding, GetSafeProductName(definition), 22, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            nameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            nameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameText.rectTransform.pivot = new Vector2(0.5f, 1f);
            nameText.rectTransform.offsetMin = new Vector2(0f, -34f);
            nameText.rectTransform.offsetMax = new Vector2(0f, 0f);

            var metaText = CreateText("Meta", padding, BuildProductMeta(definition), 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            metaText.horizontalOverflow = HorizontalWrapMode.Wrap;
            metaText.verticalOverflow = VerticalWrapMode.Overflow;
            metaText.rectTransform.anchorMin = new Vector2(0f, 0f);
            metaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            metaText.rectTransform.offsetMin = new Vector2(0f, 0f);
            metaText.rectTransform.offsetMax = new Vector2(0f, -42f);

            button.onClick.AddListener(() => OnProductSelected(definition));

            return new ProductListItemView
            {
                Definition = definition,
                Background = itemImage,
                NameLabel = nameText,
                MetaLabel = metaText
            };
        }

        private void RefreshProductListSelectionState()
        {
            foreach (var listItem in productListItems)
            {
                var isSelected = listItem.Definition == productDefinition;
                if (listItem.Background != null)
                {
                    listItem.Background.color = isSelected ? listItemSelectedColor : listItemColor;
                }

                if (listItem.NameLabel != null)
                {
                    listItem.NameLabel.color = isSelected ? Color.white : accentColor;
                }

                if (listItem.MetaLabel != null)
                {
                    listItem.MetaLabel.color = isSelected ? new Color(0.92f, 0.98f, 0.96f, 1f) : mutedColor;
                }
            }
        }

        private void OnProductSelected(ProductDefinition definition)
        {
            if (definition == null || definition == productDefinition)
            {
                return;
            }

            productDefinition = definition;
            selectedSizeOptionIndex = 0;
            RefreshFromData();
        }

        private void OnSizeOptionSelected(int optionIndex)
        {
            if (productDefinition == null || productDefinition.SizeOptions == null || productDefinition.SizeOptions.Length == 0)
            {
                return;
            }

            selectedSizeOptionIndex = Mathf.Clamp(optionIndex, 0, productDefinition.SizeOptions.Length - 1);
            cachedFitNote = string.IsNullOrWhiteSpace(productDefinition.SizeOptions[selectedSizeOptionIndex].FitNote)
                ? "Spec details are ready for this option."
                : productDefinition.SizeOptions[selectedSizeOptionIndex].FitNote;
            RefreshSpecDetailsUi();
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

            var runtimeRoot = CreateUiObject("BrowseRuntimeRoot", rootRect).rectTransform;
            Stretch(runtimeRoot);
            AddImage(runtimeRoot, backgroundColor);

            var header = CreateUiObject("Header", runtimeRoot).rectTransform;
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(24f, -122f);
            header.offsetMax = new Vector2(-24f, -24f);
            AddImage(header, surfaceColor);

            headerLabel = CreateText("HeaderText", header, headerText, 32, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            headerLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            headerLabel.rectTransform.offsetMin = new Vector2(24f, -50f);
            headerLabel.rectTransform.offsetMax = new Vector2(-24f, -8f);

            subHeaderLabel = CreateText("SubHeaderText", header, subHeaderText, 16, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            subHeaderLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            subHeaderLabel.verticalOverflow = VerticalWrapMode.Overflow;
            subHeaderLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            subHeaderLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            subHeaderLabel.rectTransform.offsetMin = new Vector2(24f, 16f);
            subHeaderLabel.rectTransform.offsetMax = new Vector2(-24f, -56f);

            var contentRoot = CreateUiObject("ContentRoot", runtimeRoot).rectTransform;
            contentRoot.anchorMin = new Vector2(0f, 0f);
            contentRoot.anchorMax = new Vector2(1f, 1f);
            contentRoot.offsetMin = new Vector2(24f, 24f);
            contentRoot.offsetMax = new Vector2(-24f, -138f);

            var leftPanel = CreateUiObject("LeftPanel", contentRoot).rectTransform;
            leftPanel.anchorMin = new Vector2(0f, 0f);
            leftPanel.anchorMax = new Vector2(0.42f, 1f);
            leftPanel.offsetMin = Vector2.zero;
            leftPanel.offsetMax = new Vector2(-12f, 0f);
            AddImage(leftPanel, surfaceColor);

            leftPanelTitleLabel = CreateText("LeftPanelTitle", leftPanel, "Products", 24, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            leftPanelTitleLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            leftPanelTitleLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftPanelTitleLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            leftPanelTitleLabel.rectTransform.offsetMin = new Vector2(20f, -46f);
            leftPanelTitleLabel.rectTransform.offsetMax = new Vector2(-20f, -12f);

            var leftPanelHint = CreateText("LeftPanelHint", leftPanel, "T-shirt, necklace, coat and other items can live here.", 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            leftPanelHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            leftPanelHint.verticalOverflow = VerticalWrapMode.Overflow;
            leftPanelHint.rectTransform.anchorMin = new Vector2(0f, 1f);
            leftPanelHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftPanelHint.rectTransform.pivot = new Vector2(0.5f, 1f);
            leftPanelHint.rectTransform.offsetMin = new Vector2(20f, -74f);
            leftPanelHint.rectTransform.offsetMax = new Vector2(-20f, -44f);

            var listScrollRoot = CreateUiObject("ListScrollRoot", leftPanel).rectTransform;
            listScrollRoot.anchorMin = new Vector2(0f, 0f);
            listScrollRoot.anchorMax = new Vector2(1f, 1f);
            listScrollRoot.offsetMin = new Vector2(18f, 18f);
            listScrollRoot.offsetMax = new Vector2(-18f, -92f);
            AddImage(listScrollRoot, new Color(1f, 1f, 1f, 0.06f));

            var scrollRect = listScrollRoot.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 32f;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            var viewport = CreateUiObject("Viewport", listScrollRoot).rectTransform;
            Stretch(viewport);
            AddImage(viewport, new Color(1f, 1f, 1f, 0.01f));
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            listContentRoot = CreateUiObject("ListContent", viewport).rectTransform;
            listContentRoot.anchorMin = new Vector2(0f, 1f);
            listContentRoot.anchorMax = new Vector2(1f, 1f);
            listContentRoot.pivot = new Vector2(0.5f, 1f);
            listContentRoot.offsetMin = new Vector2(0f, 0f);
            listContentRoot.offsetMax = new Vector2(0f, 0f);

            var listLayout = listContentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.padding = new RectOffset(0, 0, 0, 8);
            listLayout.spacing = 12f;
            listLayout.childAlignment = TextAnchor.UpperCenter;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = false;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;

            var listFitter = listContentRoot.gameObject.AddComponent<ContentSizeFitter>();
            listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = listContentRoot;

            emptyListLabel = CreateText("EmptyList", listScrollRoot, "Add ProductDefinition assets to Browse Products.", 16, FontStyle.Normal, mutedColor, TextAnchor.MiddleCenter);
            StretchWithPadding(emptyListLabel.rectTransform, 24f, 24f, 24f, 24f);

            var rightPanel = CreateUiObject("RightPanel", contentRoot).rectTransform;
            rightPanel.anchorMin = new Vector2(0.42f, 0f);
            rightPanel.anchorMax = new Vector2(1f, 1f);
            rightPanel.offsetMin = new Vector2(12f, 0f);
            rightPanel.offsetMax = Vector2.zero;
            AddImage(rightPanel, surfaceColor);

            detailTitleLabel = CreateText("DetailTitle", rightPanel, "Selected Product", 24, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            detailTitleLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            detailTitleLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            detailTitleLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            detailTitleLabel.rectTransform.offsetMin = new Vector2(24f, -46f);
            detailTitleLabel.rectTransform.offsetMax = new Vector2(-24f, -12f);

            statusLabel = CreateText("StatusText", rightPanel, cachedStatus, 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            statusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusLabel.verticalOverflow = VerticalWrapMode.Overflow;
            statusLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            statusLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            statusLabel.rectTransform.offsetMin = new Vector2(24f, -88f);
            statusLabel.rectTransform.offsetMax = new Vector2(-24f, -48f);

            var imageFrame = CreateUiObject("ImageFrame", rightPanel).rectTransform;
            imageFrame.anchorMin = new Vector2(0f, 1f);
            imageFrame.anchorMax = new Vector2(1f, 1f);
            imageFrame.pivot = new Vector2(0.5f, 1f);
            imageFrame.offsetMin = new Vector2(24f, -380f);
            imageFrame.offsetMax = new Vector2(-24f, -120f);
            AddImage(imageFrame, new Color(0.93f, 0.94f, 0.92f, 1f));

            productImage = AddImage(CreateUiObject("ProductImage", imageFrame).rectTransform, imagePlaceholderColor);
            StretchWithPadding(productImage.rectTransform, 16f, 16f, 16f, 16f);

            placeholderLabel = CreateText("ImagePlaceholderText", productImage.rectTransform, "Image Preview", 18, FontStyle.Bold, mutedColor, TextAnchor.MiddleCenter);
            Stretch(placeholderLabel.rectTransform);

            nameLabel = CreateText("ProductNameText", rightPanel, cachedName, 30, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            nameLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            nameLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            nameLabel.rectTransform.offsetMin = new Vector2(24f, -432f);
            nameLabel.rectTransform.offsetMax = new Vector2(-24f, -392f);

            priceLabel = CreateText("PriceText", rightPanel, cachedPrice, 22, FontStyle.Bold, new Color(0.56f, 0.27f, 0.18f, 1f), TextAnchor.UpperLeft);
            priceLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            priceLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            priceLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            priceLabel.rectTransform.offsetMin = new Vector2(24f, -470f);
            priceLabel.rectTransform.offsetMax = new Vector2(-24f, -438f);

            var sizeCaption = CreateText("SizeCaptionText", rightPanel, "Available Sizes", 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            sizeCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            sizeCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            sizeCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            sizeCaption.rectTransform.offsetMin = new Vector2(24f, -510f);
            sizeCaption.rectTransform.offsetMax = new Vector2(-24f, -488f);

            sizesLabel = CreateText("SizesText", rightPanel, cachedSizes, 22, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            sizesLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            sizesLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            sizesLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            sizesLabel.rectTransform.offsetMin = new Vector2(24f, -544f);
            sizesLabel.rectTransform.offsetMax = new Vector2(-24f, -514f);

            optionGroupLabel = CreateText("OptionGroupLabel", rightPanel, "Size Options", 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            optionGroupLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            optionGroupLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            optionGroupLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            optionGroupLabel.rectTransform.offsetMin = new Vector2(24f, -584f);
            optionGroupLabel.rectTransform.offsetMax = new Vector2(-24f, -560f);

            sizeOptionButtonsRoot = CreateUiObject("SizeOptionButtonsRoot", rightPanel).rectTransform;
            sizeOptionButtonsRoot.anchorMin = new Vector2(0f, 1f);
            sizeOptionButtonsRoot.anchorMax = new Vector2(1f, 1f);
            sizeOptionButtonsRoot.pivot = new Vector2(0.5f, 1f);
            sizeOptionButtonsRoot.offsetMin = new Vector2(24f, -642f);
            sizeOptionButtonsRoot.offsetMax = new Vector2(-24f, -596f);

            fitNoteLabel = CreateText("FitNoteLabel", rightPanel, cachedFitNote, 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            fitNoteLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            fitNoteLabel.verticalOverflow = VerticalWrapMode.Overflow;
            fitNoteLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            fitNoteLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            fitNoteLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
            fitNoteLabel.rectTransform.offsetMin = new Vector2(24f, -692f);
            fitNoteLabel.rectTransform.offsetMax = new Vector2(-24f, -646f);

            var specTitle = CreateText("SpecTitle", rightPanel, "Specs", 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            specTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            specTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            specTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            specTitle.rectTransform.offsetMin = new Vector2(24f, -726f);
            specTitle.rectTransform.offsetMax = new Vector2(-24f, -704f);

            specContentRoot = CreateUiObject("SpecContentRoot", rightPanel).rectTransform;
            specContentRoot.anchorMin = new Vector2(0f, 1f);
            specContentRoot.anchorMax = new Vector2(1f, 1f);
            specContentRoot.pivot = new Vector2(0.5f, 1f);
            specContentRoot.offsetMin = new Vector2(24f, -860f);
            specContentRoot.offsetMax = new Vector2(-24f, -732f);

            startButton = CreateButton("StartFittingButton", rightPanel, startFittingButtonText, new Color(0.17f, 0.41f, 0.35f, 1f), Color.white);
            var startButtonRect = startButton.GetComponent<RectTransform>();
            startButtonRect.anchorMin = new Vector2(0f, 0f);
            startButtonRect.anchorMax = new Vector2(1f, 0f);
            startButtonRect.pivot = new Vector2(0.5f, 0f);
            startButtonRect.offsetMin = new Vector2(24f, 24f);
            startButtonRect.offsetMax = new Vector2(-24f, 88f);
            startButton.onClick.AddListener(OnStartFittingClicked);

            uiBuilt = true;
        }

        private void RebuildSizeOptionUi()
        {
            if (sizeOptionButtonsRoot == null)
            {
                return;
            }

            ClearChildren(sizeOptionButtonsRoot);
            sizeOptionButtons.Clear();
            sizeOptionButtonLabels.Clear();

            var sizeOptions = productDefinition != null ? productDefinition.SizeOptions : null;
            if (sizeOptions == null || sizeOptions.Length == 0)
            {
                return;
            }

            var buttonWidth = (sizeOptionButtonsRoot.rect.width - ((sizeOptions.Length - 1) * 12f)) / Mathf.Max(sizeOptions.Length, 1);
            var width = buttonWidth > 60f ? buttonWidth : 100f;

            for (var index = 0; index < sizeOptions.Length; index++)
            {
                var option = sizeOptions[index];
                var button = CreateButton(
                    $"SizeOption_{index}",
                    sizeOptionButtonsRoot,
                    string.IsNullOrWhiteSpace(option.DisplayLabel) ? $"Option {index + 1}" : option.DisplayLabel,
                    index == selectedSizeOptionIndex ? listItemSelectedColor : listItemColor,
                    index == selectedSizeOptionIndex ? Color.white : accentColor);

                var buttonRect = button.GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(0f, 0.5f);
                buttonRect.anchorMax = new Vector2(0f, 0.5f);
                buttonRect.pivot = new Vector2(0f, 0.5f);
                buttonRect.sizeDelta = new Vector2(width, 42f);
                buttonRect.anchoredPosition = new Vector2(index * (width + 12f), 0f);

                var capturedIndex = index;
                button.onClick.AddListener(() => OnSizeOptionSelected(capturedIndex));

                sizeOptionButtons.Add(button);
                sizeOptionButtonLabels.Add(button.GetComponentInChildren<Text>());
            }

            RefreshSizeOptionSelectionState();
        }

        private void RefreshSizeOptionSelectionState()
        {
            for (var index = 0; index < sizeOptionButtons.Count; index++)
            {
                var isSelected = index == selectedSizeOptionIndex;
                var button = sizeOptionButtons[index];
                var label = index < sizeOptionButtonLabels.Count ? sizeOptionButtonLabels[index] : null;
                var image = button != null ? button.GetComponent<Image>() : null;

                if (image != null)
                {
                    image.color = isSelected ? listItemSelectedColor : listItemColor;
                }

                if (label != null)
                {
                    label.color = isSelected ? Color.white : accentColor;
                }
            }
        }

        private void RefreshSpecDetailsUi()
        {
            RefreshSizeOptionSelectionState();

            if (specContentRoot == null)
            {
                return;
            }

            ClearChildren(specContentRoot);
            specLineLabels.Clear();

            var sizeOptions = productDefinition != null ? productDefinition.SizeOptions : null;
            if (sizeOptions == null || sizeOptions.Length == 0)
            {
                var emptyText = CreateText("SpecEmpty", specContentRoot, "No detailed spec data yet.", 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
                Stretch(emptyText.rectTransform);
                specLineLabels.Add(emptyText);
                return;
            }

            var option = sizeOptions[Mathf.Clamp(selectedSizeOptionIndex, 0, sizeOptions.Length - 1)];
            var specItems = option.SpecItems;
            if (specItems == null || specItems.Length == 0)
            {
                var emptyText = CreateText("SpecEmpty", specContentRoot, "No detailed spec data yet.", 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
                Stretch(emptyText.rectTransform);
                specLineLabels.Add(emptyText);
                return;
            }

            for (var index = 0; index < specItems.Length; index++)
            {
                var specItem = specItems[index];
                var line = CreateText(
                    $"SpecLine_{index}",
                    specContentRoot,
                    $"{specItem.Label}: {specItem.Value}",
                    14,
                    FontStyle.Normal,
                    accentColor,
                    TextAnchor.UpperLeft);
                line.rectTransform.anchorMin = new Vector2(0f, 1f);
                line.rectTransform.anchorMax = new Vector2(1f, 1f);
                line.rectTransform.pivot = new Vector2(0.5f, 1f);
                line.rectTransform.offsetMin = new Vector2(0f, -((index + 1) * 24f));
                line.rectTransform.offsetMax = new Vector2(0f, -(index * 24f));
                specLineLabels.Add(line);
            }
        }

        private void OnStartFittingClicked()
        {
            if (productDefinition == null)
            {
                return;
            }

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

        private static string GetSafeProductName(ProductDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.ProductName))
            {
                return "Untitled Product";
            }

            return definition.ProductName;
        }

        private static string BuildProductMeta(ProductDefinition definition)
        {
            if (definition == null)
            {
                return "No data";
            }

            var price = string.IsNullOrWhiteSpace(definition.PriceText) ? "-" : definition.PriceText;
            var sizes = definition.SupportedSizes == null
                ? new string[0]
                : definition.SupportedSizes.Where(size => !string.IsNullOrWhiteSpace(size)).ToArray();

            var sizeText = sizes.Length > 0 ? string.Join(" / ", sizes) : "No sizes";
            return $"{price}\n{sizeText}";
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
            colors.disabledColor = background * 0.9f;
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

        private sealed class ProductListItemView
        {
            public ProductDefinition Definition;
            public Image Background;
            public Text NameLabel;
            public Text MetaLabel;
        }
    }
}
