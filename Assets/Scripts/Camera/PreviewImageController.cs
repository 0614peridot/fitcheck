using System;
using System.IO;
using UnityEngine;

namespace FitCheck.CameraSystem
{
    public enum PreviewImageState
    {
        Idle,
        MissingSource,
        Loading,
        Ready,
        Failed
    }

    public sealed class PreviewImageController : MonoBehaviour
    {
        [SerializeField] private string defaultImageFileName = "shirt-1.png";
        [SerializeField] private string assetsImageFolderName = "Assets/Images/Clothes";
        [SerializeField] private string developmentFallbackFolderName = "fitcheck_test_image";
        [SerializeField] private string developmentFallbackFileName = "front-1.jpg";

        private Texture2D currentTexture;
        private string currentImageFileName;

        public event Action<PreviewImageController> StateChanged;

        public PreviewImageState CurrentState { get; private set; } = PreviewImageState.Idle;
        public string StatusMessage { get; private set; } = "Image preview is idle.";
        public Texture CurrentTexture => currentTexture;
        public bool IsReady => CurrentState == PreviewImageState.Ready && currentTexture != null;

        public void SetImageFileName(string imageFileName)
        {
            currentImageFileName = string.IsNullOrWhiteSpace(imageFileName)
                ? defaultImageFileName
                : imageFileName.Trim();
        }

        public void StartPreview()
        {
            StopPreview();

            var resolvedFileName = string.IsNullOrWhiteSpace(currentImageFileName)
                ? defaultImageFileName
                : currentImageFileName;

            if (string.IsNullOrWhiteSpace(resolvedFileName))
            {
                UpdateState(PreviewImageState.MissingSource, "No preview image file name is configured.");
                return;
            }

            if (!TryResolveImagePath(resolvedFileName, out var fullPath))
            {
                UpdateState(
                    PreviewImageState.MissingSource,
                    $"Could not find `{resolvedFileName}` in StreamingAssets or the development fallback image folder.");
                return;
            }

            UpdateState(PreviewImageState.Loading, $"Loading preview image from `{fullPath}`.");

            try
            {
                var imageBytes = File.ReadAllBytes(fullPath);
                if (imageBytes == null || imageBytes.Length == 0)
                {
                    UpdateState(PreviewImageState.Failed, "The preview image file is empty.");
                    return;
                }

                currentTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                currentTexture.name = $"Preview_{Path.GetFileNameWithoutExtension(fullPath)}";
                if (!currentTexture.LoadImage(imageBytes, false))
                {
                    Destroy(currentTexture);
                    currentTexture = null;
                    UpdateState(PreviewImageState.Failed, "Failed to decode the preview image as jpg/png.");
                    return;
                }

                UpdateState(
                    PreviewImageState.Ready,
                    $"AR input image ready. Using `{Path.GetFileName(fullPath)}`.");
            }
            catch (Exception exception)
            {
                if (currentTexture != null)
                {
                    Destroy(currentTexture);
                    currentTexture = null;
                }

                UpdateState(PreviewImageState.Failed, $"Failed to load preview image. {exception.Message}");
            }
        }

        public void RetryPreview()
        {
            StartPreview();
        }

        public void StopPreview()
        {
            if (currentTexture != null)
            {
                Destroy(currentTexture);
                currentTexture = null;
            }

            UpdateState(PreviewImageState.Idle, "Image preview is idle.");
        }

        private bool TryResolveImagePath(string imageFileName, out string resolvedPath)
        {
            foreach (var candidatePath in EnumerateCandidatePaths(imageFileName))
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

        private string[] EnumerateCandidatePaths(string imageFileName)
        {
            var projectRoot = ResolveProjectRootPath();
            var normalizedFileName = imageFileName.Trim();
            var fallbackFileName = string.IsNullOrWhiteSpace(developmentFallbackFileName)
                ? defaultImageFileName
                : developmentFallbackFileName.Trim();

            return new[]
            {
                Path.IsPathRooted(normalizedFileName) ? normalizedFileName : null,
                Path.Combine(Application.streamingAssetsPath, normalizedFileName),
                CombineProjectRelative(projectRoot, normalizedFileName),
                CombineProjectRelative(projectRoot, assetsImageFolderName, normalizedFileName),
                CombineProjectRelative(projectRoot, developmentFallbackFolderName, normalizedFileName),
                Path.Combine(Application.streamingAssetsPath, fallbackFileName),
                CombineProjectRelative(projectRoot, fallbackFileName),
                CombineProjectRelative(projectRoot, assetsImageFolderName, fallbackFileName),
                CombineProjectRelative(projectRoot, developmentFallbackFolderName, fallbackFileName)
            };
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
            for (var i = 0; i < segments.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(segments[i]))
                {
                    continue;
                }

                combinedPath = Path.Combine(combinedPath, segments[i].Trim());
            }

            return combinedPath;
        }

        private void UpdateState(PreviewImageState state, string message)
        {
            CurrentState = state;
            StatusMessage = message;
            StateChanged?.Invoke(this);
        }

        private void OnDestroy()
        {
            if (currentTexture != null)
            {
                Destroy(currentTexture);
                currentTexture = null;
            }
        }
    }
}
