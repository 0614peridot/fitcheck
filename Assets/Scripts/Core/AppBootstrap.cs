using UnityEngine;
using UnityEngine.SceneManagement;

namespace FitCheck.Core
{
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField] private string mainSceneName = "FitCheck_Main";

        private void Start()
        {
            if (string.IsNullOrWhiteSpace(mainSceneName))
            {
                Debug.LogError("Main scene name is not configured.", this);
                return;
            }

            SceneManager.LoadScene(mainSceneName);
        }
    }
}
