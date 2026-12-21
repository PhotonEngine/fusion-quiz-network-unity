using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Lobby screen shown while players gather before the first round. Players choose their avatar here.
    /// The chosen avatar is saved locally and synchronized right away.
    /// </summary>
    public sealed class UILobbyScreen : UIWidget
    {
        [Header("References")]
        public TextMeshProUGUI RoomText;
        public Button LeaveButton;
        [Tooltip("Shape options, each with a UIAvatar that shows its shape in the selected color.")]
        public Button[] ShapeButtons;
        public GameObject[] ShapeHighlights;
        public Button[] ColorButtons;
        public GameObject[] ColorHighlights;

        private void Awake()
        {
            LeaveButton.onClick.AddListener(UIMain.LeavePopup.ShowLeaveRoom);

            for (int i = 0; i < ShapeButtons.Length; i++)
            {
                int shape = i;
                ShapeButtons[i].onClick.AddListener(() => SelectAvatar(shape, PlayerPrefs.GetInt(Player.AvatarColorPrefsKey)));
            }

            for (int i = 0; i < ColorButtons.Length; i++)
            {
                int color = i;
                ColorButtons[i].onClick.AddListener(() => SelectAvatar(PlayerPrefs.GetInt(Player.AvatarShapePrefsKey), color));
            }
        }

        private void OnEnable()
        {
            // Rooms exist only in their region, so players who want to join need both
            RoomText.text = $"room #{Runner.SessionInfo.Name} ({Runner.SessionInfo.Region})";

            RefreshAvatarSelection();
        }

        private void SelectAvatar(int shape, int color)
        {
            PlayerPrefs.SetInt(Player.AvatarShapePrefsKey, shape);
            PlayerPrefs.SetInt(Player.AvatarColorPrefsKey, color);

            GameManager.LocalPlayer.SetAvatar(shape, color);

            RefreshAvatarSelection();
        }

        private void RefreshAvatarSelection()
        {
            int shape = PlayerPrefs.GetInt(Player.AvatarShapePrefsKey);
            int color = PlayerPrefs.GetInt(Player.AvatarColorPrefsKey);

            for (int i = 0; i < ShapeButtons.Length; i++)
            {
                ShapeButtons[i].GetComponent<UIAvatar>().SetAvatar(i, color);
                ShapeHighlights[i].SetActive(i == shape);
            }

            for (int i = 0; i < ColorHighlights.Length; i++)
            {
                ColorHighlights[i].SetActive(i == color);
            }
        }
    }
}
