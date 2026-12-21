using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Popup that asks the player to confirm leaving the room or quitting the game. It is opened by the leave buttons
    /// on the screens and covers the whole screen, so nothing under it can be clicked while it is shown.
    /// </summary>
    public sealed class UILeavePopup : UIWidget
    {
        [Header("References")]
        public TextMeshProUGUI Text;
        public Button LeaveButton;
        public TextMeshProUGUI LeaveButtonText;
        public Button StayButton;

        private bool _quitsGame;

        public void ShowLeaveRoom()
        {
            Show(false, "Do you want to leave the room?", "Leave");
        }

        public void ShowQuitGame()
        {
            Show(true, "Do you want to quit the game?", "Quit");
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Awake()
        {
            LeaveButton.onClick.AddListener(Leave);
            StayButton.onClick.AddListener(Hide);
        }

        private void Show(bool quitsGame, string text, string leaveButtonText)
        {
            _quitsGame = quitsGame;

            Text.text = text;
            LeaveButtonText.text = leaveButtonText;

            gameObject.SetActive(true);
        }

        private void Leave()
        {
            // Hidden first, so the buttons cannot be clicked again while the runner shuts down
            Hide();

            if (_quitsGame == false)
            {
                UIMain.MainMenuScreen.LeaveGame();
                return;
            }

#if UNITY_EDITOR
            // Application.Quit is ignored in the Editor
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
