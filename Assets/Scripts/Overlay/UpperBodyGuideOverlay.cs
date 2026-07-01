using FitCheck.Tracking;
using UnityEngine;
using UnityEngine.UI;

namespace FitCheck.Overlay
{
    [ExecuteAlways]
    public sealed class UpperBodyGuideOverlay : MonoBehaviour
    {
        [SerializeField] private ManualUpperBodyAnchor anchorSource;
        [SerializeField] private Color frameColor = new Color(0.98f, 0.84f, 0.56f, 0.9f);
        [SerializeField] private Color accentColor = new Color(0.45f, 0.93f, 0.81f, 0.95f);
        [SerializeField] private Color hintTextColor = new Color(0.96f, 0.98f, 0.98f, 0.92f);
        [SerializeField] private float lineThickness = 4f;
        [SerializeField] private string hintText = "Align chest center and shoulders within the guide.";

        private RectTransform previewFrame;
        private RectTransform guideRoot;
        private RectTransform chestFrame;
        private RectTransform shoulderLine;
        private RectTransform crosshairHorizontal;
        private RectTransform crosshairVertical;
        private Text hintLabel;

        public void Initialize(ManualUpperBodyAnchor source, RectTransform targetPreviewFrame)
        {
            anchorSource = source;
            previewFrame = targetPreviewFrame;

            if (anchorSource != null)
            {
                anchorSource.AttachToPreview(targetPreviewFrame);
            }

            EnsureRuntimeObjects();
            RefreshLayout();
        }

        public void RefreshLayout()
        {
            if (anchorSource == null || previewFrame == null)
            {
                return;
            }

            anchorSource.AttachToPreview(previewFrame);
            EnsureRuntimeObjects();

            var anchorPosition = GetAnchoredPosition(anchorSource.AnchorTransform);
            var leftShoulderPosition = GetAnchoredPosition(anchorSource.LeftShoulderTransform);
            var rightShoulderPosition = GetAnchoredPosition(anchorSource.RightShoulderTransform);
            var shoulderCenter = (leftShoulderPosition + rightShoulderPosition) * 0.5f;
            var shoulderWidth = Mathf.Max(Vector2.Distance(leftShoulderPosition, rightShoulderPosition), 1f);
            var frameSize = anchorSource.UpperBodySizePixels;

            Stretch(guideRoot);
            PositionLine(chestFrame, anchorPosition, frameSize, frameColor, false);
            PositionLine(shoulderLine, shoulderCenter, new Vector2(shoulderWidth, lineThickness), accentColor, false);
            PositionLine(crosshairHorizontal, anchorPosition, new Vector2(Mathf.Min(frameSize.x * 0.45f, 96f), lineThickness), accentColor, false);
            PositionLine(crosshairVertical, anchorPosition, new Vector2(lineThickness, Mathf.Min(frameSize.y * 0.2f, 56f)), accentColor, false);

            if (hintLabel != null)
            {
                hintLabel.text = hintText;
                hintLabel.color = hintTextColor;
                hintLabel.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                hintLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                hintLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
                hintLabel.rectTransform.sizeDelta = new Vector2(Mathf.Max(frameSize.x + 80f, 220f), 42f);
                hintLabel.rectTransform.anchoredPosition = anchorPosition - new Vector2(0f, (frameSize.y * 0.5f) + 56f);
            }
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
            lineThickness = Mathf.Clamp(lineThickness, 1f, 16f);
            RefreshLayout();
        }

        private void EnsureRuntimeObjects()
        {
            if (previewFrame == null)
            {
                return;
            }

            if (guideRoot == null)
            {
                guideRoot = GetOrCreateRect("UpperBodyGuideOverlay", previewFrame);
                guideRoot.SetAsLastSibling();
            }

            if (chestFrame == null)
            {
                chestFrame = CreateFrameRect("ChestFrame", guideRoot, frameColor);
            }

            if (shoulderLine == null)
            {
                shoulderLine = CreateFilledRect("ShoulderLine", guideRoot, accentColor);
            }

            if (crosshairHorizontal == null)
            {
                crosshairHorizontal = CreateFilledRect("CrosshairHorizontal", guideRoot, accentColor);
            }

            if (crosshairVertical == null)
            {
                crosshairVertical = CreateFilledRect("CrosshairVertical", guideRoot, accentColor);
            }

            if (hintLabel == null)
            {
                var hintRect = GetOrCreateRect("GuideHint", guideRoot);
                hintLabel = hintRect.GetComponent<Text>();
                if (hintLabel == null)
                {
                    hintLabel = hintRect.gameObject.AddComponent<Text>();
                }

                hintLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (hintLabel.font == null)
                {
                    hintLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }

                hintLabel.alignment = TextAnchor.MiddleCenter;
                hintLabel.fontSize = 16;
                hintLabel.raycastTarget = false;
                hintLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                hintLabel.verticalOverflow = VerticalWrapMode.Overflow;
            }
        }

        private static RectTransform CreateFrameRect(string objectName, Transform parent, Color color)
        {
            var frameRect = GetOrCreateRect(objectName, parent);
            var outline = frameRect.GetComponent<Outline>();
            if (outline == null)
            {
                outline = frameRect.gameObject.AddComponent<Outline>();
            }

            var image = frameRect.GetComponent<Image>();
            if (image == null)
            {
                image = frameRect.gameObject.AddComponent<Image>();
            }

            image.color = new Color(color.r, color.g, color.b, 0.08f);
            image.raycastTarget = false;
            outline.effectColor = color;
            outline.effectDistance = new Vector2(2f, 2f);
            return frameRect;
        }

        private static RectTransform CreateFilledRect(string objectName, Transform parent, Color color)
        {
            var rectTransform = GetOrCreateRect(objectName, parent);
            var image = rectTransform.GetComponent<Image>();
            if (image == null)
            {
                image = rectTransform.gameObject.AddComponent<Image>();
            }

            image.color = color;
            image.raycastTarget = false;
            return rectTransform;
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
        }

        private static void PositionLine(RectTransform rectTransform, Vector2 position, Vector2 size, Color color, bool rotate)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.zero;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
            rectTransform.localScale = Vector3.one;
            rectTransform.localRotation = rotate ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;

            var image = rectTransform.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        private static Vector2 GetAnchoredPosition(Transform target)
        {
            if (target is RectTransform rectTransform)
            {
                return rectTransform.anchoredPosition;
            }

            return Vector2.zero;
        }
    }
}
