using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Player card in the lobby and question screens. Shows nickname, avatar, score, answer result and whether the player is speaking.
    /// Its voice button mutes the microphone on the card of the local player and the player's voice on the other cards.
    /// </summary>
    public sealed class UIPlayerCard : MonoBehaviour
    {
        [Header("References")]
        public UIAvatar Avatar;
        public TextMeshProUGUI NicknameLabel;
        public TextMeshProUGUI ScoreLabel;
        public Animator ScoreAnimator;
        public GameObject SpeakingHighlight;
        public Button VoiceButton;
        public Image VoiceIcon;
        [Tooltip("Pop-up with the answer result, shown when the correct answer is revealed.")]
        public GameObject AnswerResult;
        public GameObject WrongAnswerIcon;
        public TextMeshProUGUI PointsLabel;

        [Header("Setup")]
        [Tooltip("Scale of the card when its answer result is revealed, the time is in seconds.")]
        public AnimationCurve RevealPunchCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.1f, 1.12f), new Keyframe(0.35f, 1f));

        [Header("Voice")]
        [Tooltip("Shown on the card of the local player.")]
        public Sprite MicrophoneIcon;
        [Tooltip("Shown when the player muted their own microphone.")]
        public Sprite MicrophoneMutedIcon;
        [Tooltip("Shown on the cards of the other players.")]
        public Sprite SpeakerIcon;
        [Tooltip("Shown when the local player muted this player.")]
        public Sprite SpeakerMutedIcon;
        public Color VoiceIconColor = Color.white;
        public Color VoiceIconSpeakingColor = Color.white;

        public Player Player { get; private set; }

        public bool IsAnswerRevealed => AnswerResult.activeSelf;

        private GameManager _gameManager;
        private int _shownShape = -1;
        private int _shownColor = -1;
        private int _shownScore = -1;
        private float _answerRevealTime;
        private bool _isSpeakingShown;

        public void SetPlayer(Player player, GameManager gameManager)
        {
            Player = player;
            _gameManager = gameManager;

            // The nickname is set when the player spawns and never changes
            NicknameLabel.text = player.Nickname.Value;
        }

        /// <summary>
        /// Shows whether the player answered the revealed question correctly and adds the points to the shown score.
        /// The question screen reveals the cards one by one during the answer reveal.
        /// </summary>
        public void RevealAnswer(PlayerData data)
        {
            _answerRevealTime = Time.time;

            AnswerResult.SetActive(true);
            WrongAnswerIcon.SetActive(data.IsLastAnswerCorrect == false);
            PointsLabel.gameObject.SetActive(data.IsLastAnswerCorrect);
            PointsLabel.SetText("+{0}", data.LastPoints);

            Avatar.PlayExpression(data.IsLastAnswerCorrect ? AnimatorId.AvatarCorrect : AnimatorId.AvatarWrong);
        }

        private void Awake()
        {
            VoiceButton.onClick.AddListener(OnVoiceButtonClicked);
        }

        private void Update()
        {
            // The card is removed by the player list a moment after its player leaves
            if (Player == null || Player.IsValid == false)
                return;

            UpdateAvatar();
            UpdateScore();
            UpdateSpeaking();
            UpdateVoiceIcon();
        }

        private void UpdateAvatar()
        {
            if (Player.AvatarShape == _shownShape && Player.AvatarColor == _shownColor)
                return;

            _shownShape = Player.AvatarShape;
            _shownColor = Player.AvatarColor;
            Avatar.SetAvatar(_shownShape, _shownColor);
        }

        private void UpdateScore()
        {
            _gameManager.Players.TryGet(Player.Object.StateAuthority, out PlayerData data);
            bool isAnswerReveal = _gameManager.State == EGameState.AnswerReveal;

            if (IsAnswerRevealed && isAnswerReveal == false)
            {
                AnswerResult.SetActive(false);
            }

            // Points of the revealed answer are already in the score, but they are shown only with the player's result
            int score = isAnswerReveal && IsAnswerRevealed == false ? data.Score - data.LastPoints : data.Score;
            if (score != _shownScore)
            {
                if (_shownScore >= 0 && score > _shownScore)
                {
                    ScoreAnimator.Play(AnimatorId.ScorePopupState, 0, 0f);
                }

                _shownScore = score;
                ScoreLabel.SetText("{0}", score);
            }

            float scale = IsAnswerRevealed ? RevealPunchCurve.Evaluate(Time.time - _answerRevealTime) : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void UpdateSpeaking()
        {
            bool isSpeaking = Player.Voice.IsSpeaking;
            if (isSpeaking == _isSpeakingShown)
                return;

            _isSpeakingShown = isSpeaking;
            SpeakingHighlight.SetActive(isSpeaking);
            VoiceIcon.color = isSpeaking ? VoiceIconSpeakingColor : VoiceIconColor;
            Avatar.SetSpeaking(isSpeaking);
        }

        private void UpdateVoiceIcon()
        {
            PlayerVoice voice = Player.Voice;
            Sprite icon;

            // A muted microphone is shown on every client, a muted speaker only to the player who muted it
            if (voice.IsMuted)
            {
                icon = MicrophoneMutedIcon;
            }
            else if (Player.HasStateAuthority)
            {
                icon = MicrophoneIcon;
            }
            else
            {
                icon = voice.IsSpeakerMuted ? SpeakerMutedIcon : SpeakerIcon;
            }

            VoiceIcon.sprite = icon;
        }

        private void OnVoiceButtonClicked()
        {
            if (Player.HasStateAuthority)
            {
                Player.Voice.ToggleMute();
            }
            else
            {
                Player.Voice.ToggleSpeakerMute();
            }
        }
    }
}
