using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Root of the game UI. Shows the screen that matches the connection and game state, or the settings
    /// when the player opens them, and gives all widgets the references to scene objects.
    /// </summary>
    // Runs before the widgets so their references are set when they wake up
    [DefaultExecutionOrder(-100)]
    public sealed class UIMain : MonoBehaviour
    {
        [Header("References")]
        public GameManager GameManager;
        public UIMainMenuScreen MainMenuScreen;
        public UILobbyScreen LobbyScreen;
        public UIQuestionScreen QuestionScreen;
        public UIResultScreen ResultScreen;
        public UISettingsScreen SettingsScreen;
        public UILeavePopup LeavePopup;
        public UIInk Ink;

        [Header("Setup")]
        [Tooltip("Reference resolution of the canvas on phones and tablets. The frame of the screens has the same size everywhere, a lower resolution than on desktop leaves less empty space around it.")]
        public Vector2 MobileResolution = new Vector2(1366f, 768f);

        public bool ShowSettings { get; set; }

        private void Awake()
        {
            // The game is UI only, there is no need to render more frames
            Application.targetFrameRate = 60;

            if (Application.isMobilePlatform)
            {
                GetComponent<CanvasScaler>().referenceResolution = MobileResolution;
            }

            // Include inactive screens, they wake up later when first shown
            foreach (UIWidget widget in GetComponentsInChildren<UIWidget>(true))
            {
                widget.Initialize(this, GameManager);
            }

            // Screens left active in the scene are hidden before they wake up, so they can rely on a running session
            ShowActiveScreen();
        }

        private void Start()
        {
            // Audio mixer ignores changes made in Awake
            SettingsScreen.ApplySavedVolumes();
        }

        private void Update()
        {
            ShowActiveScreen();
        }

        private void ShowActiveScreen()
        {
            EGameState state = GameManager.IsValid ? GameManager.State : EGameState.None;
            bool isInRoom = GameManager.IsValid && ShowSettings == false;
            bool isRoundRunning = state == EGameState.Starting || state == EGameState.Question || state == EGameState.AnswerReveal;

            SettingsScreen.gameObject.SetActive(ShowSettings);
            MainMenuScreen.gameObject.SetActive(GameManager.IsValid == false && ShowSettings == false);
            LobbyScreen.gameObject.SetActive(isInRoom && isRoundRunning == false && state != EGameState.GameOver);
            QuestionScreen.gameObject.SetActive(isInRoom && isRoundRunning);
            ResultScreen.gameObject.SetActive(isInRoom && state == EGameState.GameOver);

            // Players draw only over the screens everyone in the room sees
            Ink.gameObject.SetActive(isInRoom);
        }
    }
}
