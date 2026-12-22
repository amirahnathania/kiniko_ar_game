using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kiniko.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject startPanel;
        [SerializeField] private GameObject modePanel;
        [SerializeField] private string bubbleGrabScene = "BubbleGrab";
        [SerializeField] private string moveAndJumpScene = "MoveAndJump";

        public void Setup(GameObject start, GameObject mode)
        {
            startPanel = start;
            modePanel = mode;
        }

        private void Awake() => ShowStart();

        public void ShowStart() => SetPanel(true);
        public void ShowModeSelect() => SetPanel(false);
        public void PlayBubbleGrab() => Load(bubbleGrabScene);
        public void PlayMoveAndJump() => Load(moveAndJumpScene);

        private void SetPanel(bool start)
        {
            startPanel.SetActive(start);
            modePanel.SetActive(!start);
        }

        private void Load(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.LogError($"Scene '{sceneName}' belum ada di Build Settings.");
        }
    }
}