using UnityEngine;

namespace FitCheck.Data
{
    [CreateAssetMenu(fileName = "SO_ProductDefinition", menuName = "FitCheck/Product Definition")]
    public sealed class ProductDefinition : ScriptableObject
    {
        [SerializeField] private string productId = "product-id";
        [SerializeField] private string productName = "Basic T-Shirt";
        [SerializeField] private string priceText = "$29";
        [SerializeField] private Sprite representativeImage;
        [SerializeField] private string[] supportedSizes = { "S", "M", "L" };
        [SerializeField] private GameObject overlayPrefab;
        [SerializeField] private Sprite overlaySprite;

        public string ProductId => productId;
        public string ProductName => productName;
        public string PriceText => priceText;
        public Sprite RepresentativeImage => representativeImage;
        public string[] SupportedSizes => supportedSizes;
        public GameObject OverlayPrefab => overlayPrefab;
        public Sprite OverlaySprite => overlaySprite;
    }
}
