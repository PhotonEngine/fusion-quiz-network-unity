using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Button the master client starts a round with. The other players see who they are waiting for.
    /// </summary>
    public sealed class UIStartRound : UIWidget
    {
        [Header("Setup")]
        [Tooltip("Shown to the master client.")]
        public string MasterClientStatus;
        [Tooltip("Shown to the other players, {0} is the nickname of the master client.")]
        public string WaitingStatus = "Waiting for {0} to start the game";

        [Header("References")]
        public Button StartButton;
        public TextMeshProUGUI StatusText;

        private PlayerRef _shownMasterRef;

        private void Awake()
        {
            StartButton.onClick.AddListener(GameManager.StartRound);
        }

        private void OnEnable()
        {
            _shownMasterRef = PlayerRef.None;

            StartButton.gameObject.SetActive(false);
            StatusText.text = string.Empty;
        }

        private void Update()
        {
            // The master client can leave and another player takes over
            PlayerRef masterRef = GameManager.Object.StateAuthority;
            if (masterRef == _shownMasterRef)
                return;

            // The player object of the new master client can spawn a moment later
            Player masterPlayer = GameManager.GetPlayer(masterRef);
            if (masterPlayer == null)
                return;

            _shownMasterRef = masterRef;

            StartButton.gameObject.SetActive(masterPlayer.HasStateAuthority);
            StatusText.text = masterPlayer.HasStateAuthority ? MasterClientStatus : string.Format(WaitingStatus, masterPlayer.Nickname.Value);
        }
    }
}
