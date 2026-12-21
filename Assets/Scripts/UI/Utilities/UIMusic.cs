using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Plays the background music for the game state: menu music in the main menu and lobby, game music during
    /// a round and result music after it. The result music starts with the winner reveal, so the sounds of the
    /// result screen play in time with it. The question and answer music are two versions of the same loop.
    /// They play together in sync, and the music blends between them when the answer is revealed.
    /// </summary>
    public sealed class UIMusic : MonoBehaviour
    {
        [Header("References")]
        public GameManager GameManager;
        public UIResultScreen ResultScreen;
        public AudioSource MenuMusic;
        public AudioSource QuestionMusic;
        public AudioSource AnswerMusic;
        public AudioSource ResultMusic;

        [Header("Timing")]
        [Tooltip("Seconds to fade between the menu, game and result music.")]
        public float FadeDuration = 1f;
        [Tooltip("Seconds to blend between the question and answer music.")]
        public float BlendDuration = 0.3f;

        // Gives the audio thread time to schedule both loops before they start
        private const double StartDelay = 0.1;

        private float _gameVolume;
        // 0 plays only the question music, 1 only the answer music
        private float _answerBlend;
        private bool _isResultMusicOn;

        private void Awake()
        {
            // Music fades in when the scene starts
            MenuMusic.volume = 0f;
            ResultMusic.volume = 0f;
        }

        private void Update()
        {
            EGameState state = GameManager.IsValid ? GameManager.State : EGameState.None;
            bool isGame = state == EGameState.Starting || state == EGameState.Question || state == EGameState.AnswerReveal;
            float fadeStep = Time.unscaledDeltaTime / FadeDuration;

            // Once started the result music stays on, even if the reveal is shown again later
            if (state != EGameState.GameOver)
            {
                _isResultMusicOn = false;
            }
            else if (ResultScreen.IsWinnerRevealed)
            {
                _isResultMusicOn = true;
            }

            Fade(MenuMusic, state == EGameState.None || state == EGameState.Lobby, fadeStep);
            Fade(ResultMusic, _isResultMusicOn, fadeStep);

            _gameVolume = Mathf.MoveTowards(_gameVolume, isGame ? 1f : 0f, fadeStep);

            // Outside the round the blend stays, so the music fades out as it was
            if (isGame)
            {
                _answerBlend = Mathf.MoveTowards(_answerBlend, state == EGameState.AnswerReveal ? 1f : 0f, Time.unscaledDeltaTime / BlendDuration);
            }

            if (isGame && QuestionMusic.isPlaying == false)
            {
                // Both loops have the same length, so started at the same time they stay in sync
                double startTime = AudioSettings.dspTime + StartDelay;
                QuestionMusic.PlayScheduled(startTime);
                AnswerMusic.PlayScheduled(startTime);
                _answerBlend = 0f;
            }
            else if (isGame == false && _gameVolume <= 0f && QuestionMusic.isPlaying)
            {
                QuestionMusic.Stop();
                AnswerMusic.Stop();
            }

            // A linear blend keeps the parts both versions share (bass, pizzicato) at the same level
            QuestionMusic.volume = _gameVolume * (1f - _answerBlend);
            AnswerMusic.volume = _gameVolume * _answerBlend;
        }

        private static void Fade(AudioSource music, bool isOn, float step)
        {
            music.volume = Mathf.MoveTowards(music.volume, isOn ? 1f : 0f, step);

            if (isOn && music.isPlaying == false)
            {
                music.Play();
            }
            else if (isOn == false && music.volume <= 0f && music.isPlaying)
            {
                // Stopped so it starts from the beginning the next time
                music.Stop();
            }
        }
    }
}
