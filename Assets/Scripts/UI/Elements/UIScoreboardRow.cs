using TMPro;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Single row of the final scoreboard in the result screen. The row stays hidden until it is revealed,
    /// then it pops in and its score counts up. Winner rows keep pulsing. The row also shows whether its player is speaking.
    /// </summary>
    public sealed class UIScoreboardRow : MonoBehaviour
    {
        [Header("Setup")]
        [Tooltip("Scale of the row during the reveal, the time is normalized to Reveal Duration.")]
        public AnimationCurve RevealCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.6f, 1.15f), new Keyframe(1f, 1f));
        public float RevealDuration = 0.35f;
        [Tooltip("Seconds the score counts up from zero after the reveal starts.")]
        public float ScoreCountDuration = 0.6f;
        [Tooltip("Relative scale change of the pulsing winner row.")]
        public float WinnerPulseAmount = 0.02f;
        public float WinnerPulsePeriod = 1.2f;

        [Header("References")]
        public TextMeshProUGUI PositionLabel;
        public TextMeshProUGUI NicknameLabel;
        public TextMeshProUGUI ScoreLabel;
        public UIAvatar Avatar;
        public GameObject WinnerHighlight;
        public GameObject SpeakingHighlight;

        private Player _player;
        private bool _isWinner;
        private float _size;
        private int _score;
        private int _shownScore = -1;
        private float _revealTime = float.PositiveInfinity;
        private bool _isSpeakingShown;

        /// <summary>
        /// Fills the row and hides it until Reveal is called. Size scales the whole row, so better players can have larger rows.
        /// The result is a snapshot that stays when the player leaves.
        /// </summary>
        public void SetResult(Player player, int position, int score, bool isWinner, float size)
        {
            _player = player;
            _score = score;
            _isWinner = isWinner;
            _size = size;

            PositionLabel.text = position switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => position + "th" };
            NicknameLabel.text = player.Nickname.Value;
            Avatar.SetAvatar(player.AvatarShape, player.AvatarColor);
            WinnerHighlight.SetActive(isWinner);

            transform.localScale = Vector3.zero;
        }

        public void Reveal()
        {
            _revealTime = Time.time;
        }

        public void PlayResultExpression()
        {
            Avatar.PlayExpression(_isWinner ? AnimatorId.AvatarVictory : AnimatorId.AvatarDefeat);
        }

        private void Update()
        {
            float elapsed = Time.time - _revealTime;
            if (elapsed < 0f)
                return;

            float scale = _size * RevealCurve.Evaluate(elapsed / RevealDuration);
            if (_isWinner && elapsed > RevealDuration)
            {
                scale *= 1f + Mathf.Sin((elapsed - RevealDuration) * 2f * Mathf.PI / WinnerPulsePeriod) * WinnerPulseAmount;
            }

            transform.localScale = new Vector3(scale, scale, 1f);

            int score = Mathf.RoundToInt(_score * Mathf.Clamp01(elapsed / ScoreCountDuration));
            if (score != _shownScore)
            {
                _shownScore = score;
                ScoreLabel.SetText("{0}", score);
            }

            UpdateSpeaking();
        }

        private void UpdateSpeaking()
        {
            // The row stays in the scoreboard after its player leaves
            bool isSpeaking = _player != null && _player.IsValid && _player.Voice.IsSpeaking;
            if (isSpeaking == _isSpeakingShown)
                return;

            _isSpeakingShown = isSpeaking;
            SpeakingHighlight.SetActive(isSpeaking);
            Avatar.SetSpeaking(isSpeaking);
        }
    }
}
