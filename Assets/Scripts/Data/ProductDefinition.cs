using System;
using UnityEngine;

namespace FitCheck.Data
{
    [Serializable]
    public sealed class ProductSpecItem
    {
        [SerializeField] private string label = "Chest";
        [SerializeField] private string value = "52 cm";

        public string Label => label;
        public string Value => value;
    }

    [Serializable]
    public sealed class ProductSizeOption
    {
        [SerializeField] private string optionId = "m";
        [SerializeField] private string displayLabel = "M";
        [SerializeField] private string fitNote = "Balanced everyday fit";
        [SerializeField] private ProductSpecItem[] specItems = Array.Empty<ProductSpecItem>();

        public string OptionId => optionId;
        public string DisplayLabel => displayLabel;
        public string FitNote => fitNote;
        public ProductSpecItem[] SpecItems => specItems;
    }

    [CreateAssetMenu(fileName = "SO_ProductDefinition", menuName = "FitCheck/Product Definition")]
    public sealed class ProductDefinition : ScriptableObject
    {
        [SerializeField] private string productId = "product-id";
        [SerializeField] private string productName = "Basic T-Shirt";
        [SerializeField] private string priceText = "$29";
        [SerializeField] private Sprite representativeImage;
        [SerializeField] private string[] supportedSizes = { "S", "M", "L" };
        [SerializeField] private string optionGroupLabel = "Size";
        [SerializeField] private ProductSizeOption[] sizeOptions = Array.Empty<ProductSizeOption>();
        [SerializeField] private string previewImageFileName = "fitting-preview.png";
        [SerializeField] private GameObject overlayPrefab;
        [SerializeField] private Sprite overlaySprite;

        public string ProductId => productId;
        public string ProductName => productName;
        public string PriceText => priceText;
        public Sprite RepresentativeImage => representativeImage;
        public string[] SupportedSizes => GetSupportedOptionLabels();
        public string OptionGroupLabel => optionGroupLabel;
        public ProductSizeOption[] SizeOptions => sizeOptions;
        public string PreviewImageFileName => previewImageFileName;
        public GameObject OverlayPrefab => overlayPrefab;
        public Sprite OverlaySprite => overlaySprite;

        private string[] GetSupportedOptionLabels()
        {
            if (sizeOptions != null && sizeOptions.Length > 0)
            {
                var labels = new string[sizeOptions.Length];
                for (var index = 0; index < sizeOptions.Length; index++)
                {
                    var displayLabel = sizeOptions[index] != null ? sizeOptions[index].DisplayLabel : string.Empty;
                    labels[index] = string.IsNullOrWhiteSpace(displayLabel) ? $"Option {index + 1}" : displayLabel;
                }

                return labels;
            }

            return supportedSizes ?? Array.Empty<string>();
        }
    }
}
