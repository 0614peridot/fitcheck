using System;
using System.Collections;
using UnityEngine;

namespace FitCheck.CameraSystem
{
    public enum CameraPreviewState
    {
        Idle,
        RequestingPermission,
        NoDevice,
        PermissionDenied,
        Initializing,
        Ready,
        InitializationFailed
    }

    public sealed class CameraPreviewController : MonoBehaviour
    {
        [SerializeField] private string preferredDeviceName = string.Empty;
        [SerializeField] private int requestedWidth = 1280;
        [SerializeField] private int requestedHeight = 720;
        [SerializeField] private int requestedFps = 30;
        [SerializeField] private float initializationTimeoutSeconds = 6f;

        private Coroutine previewRoutine;
        private WebCamTexture currentTexture;
        private string activeDeviceName = string.Empty;

        public event Action<CameraPreviewController> StateChanged;

        public CameraPreviewState CurrentState { get; private set; } = CameraPreviewState.Idle;
        public string StatusMessage { get; private set; } = "카메라 시작 대기 중입니다.";
        public WebCamTexture CurrentTexture => currentTexture;
        public bool IsReady => CurrentState == CameraPreviewState.Ready && currentTexture != null;

        public void StartPreview()
        {
            if (previewRoutine != null)
            {
                StopCoroutine(previewRoutine);
                previewRoutine = null;
            }

            previewRoutine = StartCoroutine(StartPreviewRoutine());
        }

        public void RetryPreview()
        {
            StartPreview();
        }

        public void StopPreview()
        {
            if (previewRoutine != null)
            {
                StopCoroutine(previewRoutine);
                previewRoutine = null;
            }

            ReleaseCurrentTexture();
            UpdateState(CameraPreviewState.Idle, "카메라 시작 대기 중입니다.");
        }

        private IEnumerator StartPreviewRoutine()
        {
            ReleaseCurrentTexture();

            var devices = WebCamTexture.devices;
            if (devices == null || devices.Length == 0)
            {
                UpdateState(CameraPreviewState.NoDevice, "사용 가능한 카메라를 찾지 못했습니다. 카메라 연결 상태를 확인한 뒤 다시 시도해 주세요.");
                previewRoutine = null;
                yield break;
            }

            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                UpdateState(CameraPreviewState.RequestingPermission, "카메라 권한을 요청하고 있습니다.");
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            }

            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
            {
                UpdateState(CameraPreviewState.PermissionDenied, "카메라 권한이 거부되어 프리뷰를 시작할 수 없습니다. 시스템 설정에서 권한을 허용한 뒤 다시 시도해 주세요.");
                previewRoutine = null;
                yield break;
            }

            activeDeviceName = ResolveDeviceName(devices);
            currentTexture = new WebCamTexture(activeDeviceName, requestedWidth, requestedHeight, requestedFps);
            currentTexture.Play();

            UpdateState(CameraPreviewState.Initializing, "카메라를 초기화하는 중입니다.");

            var elapsed = 0f;
            while (elapsed < initializationTimeoutSeconds)
            {
                if (currentTexture != null && currentTexture.width > 16 && currentTexture.height > 16)
                {
                    UpdateState(CameraPreviewState.Ready, "카메라가 준비되었습니다. 오버레이 단계를 연결할 수 있습니다.");
                    previewRoutine = null;
                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            ReleaseCurrentTexture();
            UpdateState(CameraPreviewState.InitializationFailed, "카메라 초기화에 실패했습니다. 다른 앱이 카메라를 사용 중이 아닌지 확인하고 다시 시도해 주세요.");
            previewRoutine = null;
        }

        private string ResolveDeviceName(WebCamDevice[] devices)
        {
            if (!string.IsNullOrWhiteSpace(preferredDeviceName))
            {
                for (var i = 0; i < devices.Length; i++)
                {
                    if (string.Equals(devices[i].name, preferredDeviceName, StringComparison.Ordinal))
                    {
                        return devices[i].name;
                    }
                }
            }

            return devices[0].name;
        }

        private void ReleaseCurrentTexture()
        {
            if (currentTexture == null)
            {
                return;
            }

            if (currentTexture.isPlaying)
            {
                currentTexture.Stop();
            }

            Destroy(currentTexture);
            currentTexture = null;
            activeDeviceName = string.Empty;
        }

        private void UpdateState(CameraPreviewState state, string message)
        {
            CurrentState = state;
            StatusMessage = message;
            StateChanged?.Invoke(this);
        }

        private void OnDisable()
        {
            StopPreview();
        }

        private void OnDestroy()
        {
            StopPreview();
        }
    }
}
