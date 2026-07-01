using System;
using System.Collections.Generic;
using System.IO;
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
        [SerializeField] private string assetPreviewFolder = "Assets/Images/Clothes";
        [SerializeField] private string legacyPreviewFolder = "Images/Clothes";

        private readonly List<ProductDefinition> resolvedProducts = new List<ProductDefinition>();
        private readonly List<ProductListItemView> productListItems = new List<ProductListItemView>();
        private readonly List<Button> sizeOptionButtons = new List<Button>();
        private readonly List<Text> sizeOptionButtonLabels = new List<Text>();
        private readonly Dictionary<string, Sprite> runtimePreviewSprites = new Dictionary<string, Sprite>();

        private string cachedName = "No Product";
        private string cachedPrice = "-";
        private string cachedSizes = "No sizes";
        private string cachedOptionGroupLabel = "Size";
        private string cachedFitNote = "Select an option to see the spec details.";
        private int selectedSizeOptionIndex;

        private bool uiBuilt;
        private Text headerLabel;
        private Text subHeaderLabel;
        private Text nameLabel;
        private Text priceLabel;
        private Text sizesLabel;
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

        private void OnDestroy()
        {
            foreach (var sprite in runtimePreviewSprites.Values)
            {
                if (sprite == null)
                {
                    continue;
                }

                var texture = sprite.texture;
                Destroy(sprite);
                if (texture != null)
                {
                    Destroy(texture);
                }
            }

            runtimePreviewSprites.Clear();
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
                    ? Array.Empty<string>()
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

            RefreshProductImage();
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

        private void RefreshProductImage()
        {
            if (productImage == null)
            {
                return;
            }

            var sprite = ResolveRepresentativeSprite(productDefinition);
            productImage.sprite = sprite;
            productImage.preserveAspect = true;
            productImage.color = sprite != null ? Color.white : imagePlaceholderColor;

            if (placeholderLabel != null)
            {
                placeholderLabel.text = productDefinition == null ? "Select a Product" : "Preview unavailable";
                placeholderLabel.gameObject.SetActive(sprite == null);
            }
        }

        private Sprite ResolveRepresentativeSprite(ProductDefinition definition)
        {
            if (definition == null)
            {
                return null;
            }

            if (definition.RepresentativeImage != null)
            {
                return definition.RepresentativeImage;
            }

            var fileName = definition.PreviewImageFileName;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            if (runtimePreviewSprites.TryGetValue(fileName, out var cachedSprite))
            {
                return cachedSprite;
            }

            if (!TryResolvePreviewImagePath(fileName, out var fullPath))
            {
                return null;
            }

            try
            {
                var imageBytes = File.ReadAllBytes(fullPath);
                if (imageBytes == null || imageBytes.Length == 0)
                {
                    return null;
                }

                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.name = $"BrowsePreview_{Path.GetFileNameWithoutExtension(fullPath)}";
                if (!texture.LoadImage(imageBytes, false))
                {
                    Destroy(texture);
                    return null;
                }

                var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = texture.name;
                runtimePreviewSprites[fileName] = sprite;
                return sprite;
            }
            catch
            {
                return null;
            }
        }

        private bool TryResolvePreviewImagePath(string imageFileName, out string resolvedPath)
        {
            foreach (var candidatePath in EnumeratePreviewImageCandidatePaths(imageFileName))
            {
                if (string.IsNullOrWhiteSpace(candidatePath))
                {
                    continue;
                }

                if (File.Exists(candidatePath))
                {
                    resolvedPath = candidatePath;
                    return true;
                }
            }

            resolvedPath = string.Empty;
            return false;
        }

        private IEnumerable<string> EnumeratePreviewImageCandidatePaths(string imageFileName)
        {
            var projectRoot = ResolveProjectRootPath();
            var normalizedFileName = imageFileName.Trim();

            yield return Path.IsPathRooted(normalizedFileName) ? normalizedFileName : null;
            yield return Path.Combine(Application.streamingAssetsPath, normalizedFileName);
            yield return CombineProjectRelative(projectRoot, normalizedFileName);
            yield return CombineProjectRelative(projectRoot, assetPreviewFolder, normalizedFileName);
            yield return CombineProjectRelative(projectRoot, legacyPreviewFolder, normalizedFileName);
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
            AddLayoutElement(created.gameObject, 112f);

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
            var listScrollBackground = AddImage(listScrollRoot, new Color(1f, 1f, 1f, 0.06f));
            listScrollBackground.raycastTarget = true;

            var listScrollRect = listScrollRoot.gameObject.AddComponent<ScrollRect>();
            listScrollRect.horizontal = false;
            listScrollRect.vertical = true;
            listScrollRect.scrollSensitivity = 32f;
            listScrollRect.movementType = ScrollRect.MovementType.Clamped;

            var listViewport = CreateUiObject("Viewport", listScrollRoot).rectTransform;
            Stretch(listViewport);
            var listViewportImage = AddImage(listViewport, new Color(1f, 1f, 1f, 0.01f));
            listViewportImage.raycastTarget = true;
            listViewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            listContentRoot = CreateUiObject("ListContent", listViewport).rectTransform;
            listContentRoot.anchorMin = new Vector2(0f, 1f);
            listContentRoot.anchorMax = new Vector2(1f, 1f);
            listContentRoot.pivot = new Vector2(0.5f, 1f);
            listContentRoot.offsetMin = Vector2.zero;
            listContentRoot.offsetMax = Vector2.zero;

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

            listScrollRect.viewport = listViewport;
            listScrollRect.content = listContentRoot;

            emptyListLabel = CreateText("EmptyList", listScrollRoot, "Add ProductDefinition assets to Browse Products.", 16, FontStyle.Normal, mutedColor, TextAnchor.MiddleCenter);
            StretchWithPadding(emptyListLabel.rectTransform, 24f, 24f, 24f, 24f);

            var rightPanel = CreateUiObject("RightPanel", contentRoot).rectTransform;
            rightPanel.anchorMin = new Vector2(0.42f, 0f);
            rightPanel.anchorMax = new Vector2(1f, 1f);
            rightPanel.offsetMin = new Vector2(12f, 0f);
            rightPanel.offsetMax = Vector2.zero;
            AddImage(rightPanel, surfaceColor);

            var rightFooter = CreateUiObject("RightFooter", rightPanel).rectTransform;
            rightFooter.anchorMin = new Vector2(0f, 0f);
            rightFooter.anchorMax = new Vector2(1f, 0f);
            rightFooter.pivot = new Vector2(0.5f, 0f);
            rightFooter.sizeDelta = new Vector2(0f, 92f);
            rightFooter.anchoredPosition = Vector2.zero;
            AddImage(rightFooter, new Color(1f, 1f, 1f, 0.35f));

            startButton = CreateButton("StartFittingButton", rightFooter, startFittingButtonText, new Color(0.17f, 0.41f, 0.35f, 1f), Color.white);
            var startButtonRect = startButton.GetComponent<RectTransform>();
            startButtonRect.anchorMin = new Vector2(0f, 0f);
            startButtonRect.anchorMax = new Vector2(1f, 1f);
            startButtonRect.offsetMin = new Vector2(24f, 18f);
            startButtonRect.offsetMax = new Vector2(-24f, -18f);
            startButton.onClick.AddListener(OnStartFittingClicked);

            var detailScrollRoot = CreateUiObject("DetailScrollRoot", rightPanel).rectTransform;
            detailScrollRoot.anchorMin = new Vector2(0f, 0f);
            detailScrollRoot.anchorMax = new Vector2(1f, 1f);
            detailScrollRoot.offsetMin = new Vector2(18f, 102f);
            detailScrollRoot.offsetMax = new Vector2(-18f, -18f);
            var detailScrollBackground = AddImage(detailScrollRoot, new Color(1f, 1f, 1f, 0.12f));
            detailScrollBackground.raycastTarget = true;

            var detailScrollRect = detailScrollRoot.gameObject.AddComponent<ScrollRect>();
            detailScrollRect.horizontal = false;
            detailScrollRect.vertical = true;
            detailScrollRect.scrollSensitivity = 28f;
            detailScrollRect.movementType = ScrollRect.MovementType.Clamped;

            var detailViewport = CreateUiObject("DetailViewport", detailScrollRoot).rectTransform;
            Stretch(detailViewport);
            var detailViewportImage = AddImage(detailViewport, new Color(1f, 1f, 1f, 0.01f));
            detailViewportImage.raycastTarget = true;
            detailViewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var detailContentRoot = CreateUiObject("DetailContent", detailViewport).rectTransform;
            detailContentRoot.anchorMin = new Vector2(0f, 1f);
            detailContentRoot.anchorMax = new Vector2(1f, 1f);
            detailContentRoot.pivot = new Vector2(0.5f, 1f);
            detailContentRoot.offsetMin = Vector2.zero;
            detailContentRoot.offsetMax = Vector2.zero;

            var detailLayout = detailContentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            detailLayout.padding = new RectOffset(18, 18, 18, 18);
            detailLayout.spacing = 14f;
            detailLayout.childAlignment = TextAnchor.UpperCenter;
            detailLayout.childControlWidth = true;
            detailLayout.childControlHeight = false;
            detailLayout.childForceExpandWidth = true;
            detailLayout.childForceExpandHeight = false;

            var detailFitter = detailContentRoot.gameObject.AddComponent<ContentSizeFitter>();
            detailFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            detailFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            detailScrollRect.viewport = detailViewport;
            detailScrollRect.content = detailContentRoot;

            var imageFrame = CreateUiObject("ImageFrame", detailContentRoot).rectTransform;
            AddLayoutElement(imageFrame.gameObject, 320f);
            AddImage(imageFrame, new Color(0.93f, 0.94f, 0.92f, 1f));

            productImage = AddImage(CreateUiObject("ProductImage", imageFrame).rectTransform, imagePlaceholderColor);
            StretchWithPadding(productImage.rectTransform, 16f, 16f, 16f, 16f);
            productImage.preserveAspect = true;

            placeholderLabel = CreateText("ImagePlaceholderText", productImage.rectTransform, "Preview unavailable", 18, FontStyle.Bold, mutedColor, TextAnchor.MiddleCenter);
            Stretch(placeholderLabel.rectTransform);

            nameLabel = CreateText("ProductNameText", detailContentRoot, cachedName, 30, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            AddLayoutElement(nameLabel.gameObject, 40f);

            priceLabel = CreateText("PriceText", detailContentRoot, cachedPrice, 22, FontStyle.Bold, new Color(0.56f, 0.27f, 0.18f, 1f), TextAnchor.UpperLeft);
            AddLayoutElement(priceLabel.gameObject, 30f);

            var sizeCaption = CreateText("SizeCaptionText", detailContentRoot, "Available Sizes", 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            AddLayoutElement(sizeCaption.gameObject, 22f);

            sizesLabel = CreateText("SizesText", detailContentRoot, cachedSizes, 22, FontStyle.Bold, accentColor, TextAnchor.UpperLeft);
            AddLayoutElement(sizesLabel.gameObject, 30f);

            optionGroupLabel = CreateText("OptionGroupLabel", detailContentRoot, "Size Options", 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            AddLayoutElement(optionGroupLabel.gameObject, 22f);

            sizeOptionButtonsRoot = CreateUiObject("SizeOptionButtonsRoot", detailContentRoot).rectTransform;
            AddLayoutElement(sizeOptionButtonsRoot.gameObject, 50f);
            var optionLayout = sizeOptionButtonsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            optionLayout.spacing = 12f;
            optionLayout.childAlignment = TextAnchor.MiddleLeft;
            optionLayout.childControlWidth = true;
            optionLayout.childControlHeight = true;
            optionLayout.childForceExpandWidth = true;
            optionLayout.childForceExpandHeight = false;

            fitNoteLabel = CreateText("FitNoteLabel", detailContentRoot, cachedFitNote, 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            fitNoteLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            fitNoteLabel.verticalOverflow = VerticalWrapMode.Overflow;
            AddLayoutElement(fitNoteLabel.gameObject, 56f);

            var specTitle = CreateText("SpecTitle", detailContentRoot, "Specs", 15, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
            AddLayoutElement(specTitle.gameObject, 22f);

            specContentRoot = CreateUiObject("SpecContentRoot", detailContentRoot).rectTransform;
            var specLayout = specContentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            specLayout.spacing = 8f;
            specLayout.childAlignment = TextAnchor.UpperLeft;
            specLayout.childControlWidth = true;
            specLayout.childControlHeight = false;
            specLayout.childForceExpandWidth = true;
            specLayout.childForceExpandHeight = false;

            var specFitter = specContentRoot.gameObject.AddComponent<ContentSizeFitter>();
            specFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            specFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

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

            for (var index = 0; index < sizeOptions.Length; index++)
            {
                var option = sizeOptions[index];
                var button = CreateButton(
                    $"SizeOption_{index}",
                    sizeOptionButtonsRoot,
                    string.IsNullOrWhiteSpace(option.DisplayLabel) ? $"Option {index + 1}" : option.DisplayLabel,
                    index == selectedSizeOptionIndex ? listItemSelectedColor : listItemColor,
                    index == selectedSizeOptionIndex ? Color.white : accentColor);

                AddLayoutElement(button.gameObject, 42f, 96f, 1f);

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

            var sizeOptions = productDefinition != null ? productDefinition.SizeOptions : null;
            if (sizeOptions == null || sizeOptions.Length == 0)
            {
                var emptyText = CreateText("SpecEmpty", specContentRoot, "No detailed spec data yet.", 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
                AddLayoutElement(emptyText.gameObject, 22f);
                return;
            }

            var option = sizeOptions[Mathf.Clamp(selectedSizeOptionIndex, 0, sizeOptions.Length - 1)];
            var specItems = option.SpecItems;
            if (specItems == null || specItems.Length == 0)
            {
                var emptyText = CreateText("SpecEmpty", specContentRoot, "No detailed spec data yet.", 14, FontStyle.Normal, mutedColor, TextAnchor.UpperLeft);
                AddLayoutElement(emptyText.gameObject, 22f);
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
                AddLayoutElement(line.gameObject, 22f);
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

            var inputSystemModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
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
                ? Array.Empty<string>()
                : definition.SupportedSizes.Where(size => !string.IsNullOrWhiteSpace(size)).ToArray();

            var sizeText = sizes.Length > 0 ? string.Join(" / ", sizes) : "No sizes";
            return $"{price}\n{sizeText}";
        }

        private static string ResolveProjectRootPath()
        {
            try
            {
                var dataDirectory = Directory.GetParent(Application.dataPath);
                return dataDirectory?.FullName ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string CombineProjectRelative(string rootPath, params string[] segments)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                return null;
            }

            var combinedPath = rootPath;
            for (var index = 0; index < segments.Length; index++)
            {
                if (string.IsNullOrWhiteSpace(segments[index]))
                {
                    continue;
                }

                combinedPath = Path.Combine(combinedPath, segments[index].Trim());
            }

            return combinedPath;
        }

        private static void AddLayoutElement(GameObject target, float preferredHeight, float minWidth = -1f, float flexibleWidth = 0f)
        {
            var layoutElement = target.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = target.AddComponent<LayoutElement>();
            }

            layoutElement.preferredHeight = preferredHeight;
            if (minWidth >= 0f)
            {
                layoutElement.minWidth = minWidth;
            }

            layoutElement.flexibleWidth = flexibleWidth;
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
