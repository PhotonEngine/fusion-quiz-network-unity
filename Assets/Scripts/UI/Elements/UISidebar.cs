using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Sidebar with tabs shown on every screen. Tabs switch between the game and the settings.
    /// </summary>
    public sealed class UISidebar : UIWidget
    {
        [Header("References")]
        public Button GameButton;
        public Button SettingsButton;

        private void Awake()
        {
            GameButton.onClick.AddListener(() => UIMain.ShowSettings = false);
            SettingsButton.onClick.AddListener(() => UIMain.ShowSettings = true);
        }
    }
}
