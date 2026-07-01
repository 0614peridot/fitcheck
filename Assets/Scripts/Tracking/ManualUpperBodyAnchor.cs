using UnityEngine;

namespace FitCheck.Tracking
{
    [ExecuteAlways]
    public sealed class ManualUpperBodyAnchor : MonoBehaviour
    {
        [SerializeField] private Vector2 guideCenterViewport = new Vector2(0.5f, 0.5f);
        [SerializeField] private Vector2 upperBodySizeViewport = new Vector2(0.46f, 0.58f);
        [SerializeField] private float shoulderWidthViewport = 0.34f;
        [SerializeField] private float shoulderHeightOffsetRatio = 0.18f;
        [SerializeField] private Vector2 upperBodyCenterOffsetViewport = new Vector2(0f, -0.02f);
        [SerializeField] private bool mirrorHorizontally = true;

        private RectTransform previewFrame;
        private RectTransform anchorSpace;
        private RectTransform anchorTransformRect;
        private RectTransform chestBoundsRect;
        private RectTransform leftShoulderRect;
        private RectTransform rightShoulderRect;

        public Transform AnchorTransform => anchorTransformRect;
        public Transform LeftShoulderTransform => leftShoulderRect;
        public Transform RightShoulderTransform => rightShoulderRect;
        public RectTransform PreviewFrame => previewFrame;
        public bool IsAttached => previewFrame != null && anchorSpace != null && anchorTransformRect != null;
        public Vector2 AnchorViewportPosition { get; private set; } = new Vector2(0.5f, 0.5f);
        public Vector2 UpperBodySizePixels { get; private set; } = new Vector2(240f, 320f);
        public float ShoulderWidthPixels { get; private set; } = 180f;
        public Vector2 LeftShoulderViewportPosition { get; private set; } = new Vector2(0.4f, 0.6f);
        public Vector2 RightShoulderViewportPosition { get; private set; } = new Vector2(0.6f, 0.6f);

        public void AttachToPreview(RectTransform targetPreviewFrame)
        {
            if (targetPreviewFrame == null)
            {
                return;
            }

            previewFrame = targetPreviewFrame;
            EnsureRuntimeObjects();
            RefreshLayout();
        }

        public void RefreshLayout()
        {
            if (previewFrame == null)
            {
                return;
            }

            EnsureRuntimeObjects();

            var previewSize = previewFrame.rect.size;
            if (previewSize.x <= 0f || previewSize.y <= 0f)
            {
                return;
            }

            AnchorViewportPosition = CalculateAnchorViewportPosition();
            UpperBodySizePixels = new Vector2(
                Mathf.Max(upperBodySizeViewport.x, 0.1f) * previewSize.x,
                Mathf.Max(upperBodySizeViewport.y, 0.1f) * previewSize.y);
            ShoulderWidthPixels = Mathf.Clamp(shoulderWidthViewport, 0.1f, 0.95f) * previewSize.x;

            var shoulderYOffsetPixels = shoulderHeightOffsetRatio * UpperBodySizePixels.y;
            var anchorPixels = ViewportToPixel(AnchorViewportPosition, previewSize);
            var leftShoulderPixels = anchorPixels + new Vector2(-ShoulderWidthPixels * 0.5f, shoulderYOffsetPixels);
            var rightShoulderPixels = anchorPixels + new Vector2(ShoulderWidthPixels * 0.5f, shoulderYOffsetPixels);

            LeftShoulderViewportPosition = PixelToViewport(leftShoulderPixels, previewSize);
            RightShoulderViewportPosition = PixelToViewport(rightShoulderPixels, previewSize);

            Stretch(anchorSpace);
            PositionElement(anchorTransformRect, anchorPixels, Vector2.zero);
            PositionElement(chestBoundsRect, anchorPixels, UpperBodySizePixels);
            PositionElement(leftShoulderRect, leftShoulderPixels, Vector2.zero);
            PositionElement(rightShoulderRect, rightShoulderPixels, Vector2.zero);
        }

        private void LateUpdate()
        {
            if (previewFrame != null)
            {
                RefreshLayout();
            }
        }

        private void OnValidate()
        {
            guideCenterViewport = ClampViewport(guideCenterViewport);
            upperBodySizeViewport = new Vector2(
                Mathf.Clamp(upperBodySizeViewport.x, 0.1f, 0.95f),
                Mathf.Clamp(upperBodySizeViewport.y, 0.1f, 0.95f));
            shoulderWidthViewport = Mathf.Clamp(shoulderWidthViewport, 0.1f, 0.95f);
            shoulderHeightOffsetRatio = Mathf.Clamp(shoulderHeightOffsetRatio, -0.5f, 0.5f);
            upperBodyCenterOffsetViewport = new Vector2(
                Mathf.Clamp(upperBodyCenterOffsetViewport.x, -0.5f, 0.5f),
                Mathf.Clamp(upperBodyCenterOffsetViewport.y, -0.5f, 0.5f));

            RefreshLayout();
        }

        private Vector2 CalculateAnchorViewportPosition()
        {
            var center = guideCenterViewport;
            if (mirrorHorizontally)
            {
                center.x = 1f - center.x;
            }

            center += upperBodyCenterOffsetViewport;
            return ClampViewport(center);
        }

        private void EnsureRuntimeObjects()
        {
            if (previewFrame == null)
            {
                return;
            }

            if (anchorSpace == null)
            {
                anchorSpace = GetOrCreateRect("ManualAnchorSpace", previewFrame);
                anchorSpace.SetAsLastSibling();
            }

            if (anchorTransformRect == null)
            {
                anchorTransformRect = GetOrCreateRect("ManualChestAnchor", anchorSpace);
            }

            if (chestBoundsRect == null)
            {
                chestBoundsRect = GetOrCreateRect("ManualUpperBodyBounds", anchorSpace);
            }

            if (leftShoulderRect == null)
            {
                leftShoulderRect = GetOrCreateRect("ManualLeftShoulder", anchorSpace);
            }

            if (rightShoulderRect == null)
            {
                rightShoulderRect = GetOrCreateRect("ManualRightShoulder", anchorSpace);
            }
        }

        private static RectTransform GetOrCreateRect(string objectName, Transform parent)
        {
            var child = parent.Find(objectName) as RectTransform;
            if (child != null)
            {
                return child;
            }

            var instance = new GameObject(objectName, typeof(RectTransform));
            var rectTransform = instance.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.localScale = Vector3.one;
            return rectTransform;
        }

        private static void Stretch(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;
        }

        private static void PositionElement(RectTransform rectTransform, Vector2 position, Vector2 size)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.zero;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
            rectTransform.localScale = Vector3.one;
        }

        private static Vector2 ViewportToPixel(Vector2 viewportPosition, Vector2 previewSize)
        {
            return new Vector2(viewportPosition.x * previewSize.x, viewportPosition.y * previewSize.y);
        }

        private static Vector2 PixelToViewport(Vector2 pixelPosition, Vector2 previewSize)
        {
            if (previewSize.x <= 0f || previewSize.y <= 0f)
            {
                return Vector2.zero;
            }

            return ClampViewport(new Vector2(pixelPosition.x / previewSize.x, pixelPosition.y / previewSize.y));
        }

        private static Vector2 ClampViewport(Vector2 viewportPosition)
        {
            return new Vector2(
                Mathf.Clamp01(viewportPosition.x),
                Mathf.Clamp01(viewportPosition.y));
        }
    }
}
