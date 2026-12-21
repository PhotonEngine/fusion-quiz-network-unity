using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Question screen shown during a round. Counts down to the first question, then shows the current question,
    /// answers, timer and player cards, and sends answers to the GameManager. When the answer is revealed,
    /// the answer buttons show the correct answer first, then the player cards reveal their results one by one.
    /// </summary>
    public sealed class UIQuestionScreen : UIWidget
    {
        [Header("References")]
        [Tooltip("Frame with the question text and counter, hidden during the countdown before the first question.")]
        public GameObject QuestionFrame;
        public TextMeshProUGUI QuestionText;
        public TextMeshProUGUI QuestionCounterText;
        public GameObject AnswersRoot;
        public UIAnswerButton[] AnswerButtons;
        [Tooltip("Shows the time left to answer.")]
        public Slider TimerSlider;
        [Tooltip("Points for a correct answer next to the top, middle and bottom of the timer. They show that a faster answer earns more.")]
        public TextMeshProUGUI TimerTopPointsText;
        public TextMeshProUGUI TimerMiddlePointsText;
        public TextMeshProUGUI TimerBottomPointsText;
        [Tooltip("Shown instead of the question before the first question of a round.")]
        public GameObject CountdownRoot;
        public TextMeshProUGUI CountdownText;
        public TextMeshProUGUI RoomText;
        public Button LeaveButton;
        public UIPlayerList PlayerList;

        [Header("Timing")]
        [Tooltip("Seconds between revealing the correct answer and revealing the first player's result. Players are then revealed at the GameManager's Answer Reveal Time Per Player interval.")]
        public float PlayerRevealDelay = 1f;
        [Tooltip("Scale of the countdown number after it changes, the time is in seconds.")]
        public AnimationCurve CountdownPunchCurve = new AnimationCurve(new Keyframe(0f, 1.5f), new Keyframe(0.3f, 1f));

        [Header("Sounds")]
        [Tooltip("Played with every number of the countdown.")]
        public AudioSource CountdownSound;
        [Tooltip("Played when a question appears, the first one after the countdown included.")]
        public AudioSource QuestionAppearSound;
        public AudioSource AnswerSelectedSound;
        public AudioSource InvalidActionSound;
        public AudioSource CorrectAnswerSound;
        public AudioSource WrongAnswerSound;
        public AudioSource PlayerCorrectSound;
        [Tooltip("Pitch of the player correct sound rises by this value with every correct player in the reveal.")]
        public float PlayerCorrectPitchStep = 0.08f;
        public AudioSource PlayerWrongSound;

        private EGameState _shownState;
        private int _shownQuestionNumber;
        private int _selectedAnswerSlot = -1;
        private int _revealedCorrectCount;
        private int _shownCountdown;
        private float _countdownTime;

        private void Awake()
        {
            LeaveButton.onClick.AddListener(UIMain.LeavePopup.ShowLeaveRoom);

            for (int i = 0; i < AnswerButtons.Length; i++)
            {
                int answerSlot = i;
                AnswerButtons[i].Button.onClick.AddListener(() => OnAnswerClicked(answerSlot));
            }

            // The points depend only on the rules, which do not change during the game
            TimerTopPointsText.SetText("+{0}", GameManager.GetCorrectAnswerPoints(1f));
            TimerMiddlePointsText.SetText("+{0}", GameManager.GetCorrectAnswerPoints(0.5f));
            TimerBottomPointsText.SetText("+{0}", GameManager.GetCorrectAnswerPoints(0f));
        }

        private void OnEnable()
        {
            // Rooms exist only in their region, so players who want to join need both
            RoomText.text = $"room #{Runner.SessionInfo.Name} ({Runner.SessionInfo.Region})";

            // The state could change while the settings were shown
            _shownState = EGameState.None;
        }

        private void Update()
        {
            EGameState state = GameManager.State;
            int questionNumber = GameManager.QuestionNumber;

            if (state != _shownState || questionNumber != _shownQuestionNumber)
            {
                if (questionNumber != _shownQuestionNumber)
                {
                    _selectedAnswerSlot = -1;
                }

                // Sounds are played only for changes the player watched
                if (state == EGameState.Question && (_shownState == EGameState.Starting || _shownState == EGameState.AnswerReveal))
                {
                    QuestionAppearSound.Play();
                }
                else if (state == EGameState.AnswerReveal && _shownState == EGameState.Question)
                {
                    PlayAnswerResultSound();
                }

                _shownState = state;
                _shownQuestionNumber = questionNumber;
                _shownCountdown = 0;
                _revealedCorrectCount = 0;

                RefreshQuestion();
                RefreshAnswerButtons();
            }

            TimerSlider.value = GameManager.RemainingTime;

            if (state == EGameState.Starting)
            {
                UpdateCountdown();
            }
            else if (state == EGameState.AnswerReveal)
            {
                RevealPlayerAnswers();
            }
        }

        private void OnAnswerClicked(int answerSlot)
        {
            bool canAnswer = GameManager.State == EGameState.Question
                && _selectedAnswerSlot < 0
                && GameManager.Players.ContainsKey(Runner.LocalPlayer);

            if (canAnswer == false)
            {
                InvalidActionSound.Play();
                return;
            }

            // The answer is shown as selected immediately, the master client confirms it a moment later
            _selectedAnswerSlot = answerSlot;
            GameManager.RPC_SubmitAnswer(answerSlot);

            AnswerSelectedSound.Play();
            RefreshAnswerButtons();
        }

        private void RefreshQuestion()
        {
            bool isQuestionShown = _shownState == EGameState.Question || _shownState == EGameState.AnswerReveal;

            QuestionFrame.SetActive(isQuestionShown);
            AnswersRoot.SetActive(isQuestionShown);
            CountdownRoot.SetActive(isQuestionShown == false);
            // The countdown has its own number and the time of the answer reveal would only distract from the results
            TimerSlider.gameObject.SetActive(_shownState == EGameState.Question);
            TimerSlider.maxValue = GameManager.StateDuration;

            if (isQuestionShown == false)
                return;

            QuestionText.text = GameManager.CurrentQuestion.Text;
            QuestionCounterText.text = _shownQuestionNumber + "/" + GameManager.QuestionCount;

            for (int i = 0; i < AnswerButtons.Length; i++)
            {
                AnswerButtons[i].Label.text = GameManager.GetAnswerText(i);
            }
        }

        private void RefreshAnswerButtons()
        {
            for (int i = 0; i < AnswerButtons.Length; i++)
            {
                var buttonState = EAnswerButtonState.None;

                if (_shownState == EGameState.AnswerReveal && i == GameManager.CorrectAnswerSlot)
                {
                    buttonState = EAnswerButtonState.Correct;
                }
                else if (i == _selectedAnswerSlot)
                {
                    buttonState = _shownState == EGameState.AnswerReveal ? EAnswerButtonState.Wrong : EAnswerButtonState.Selected;
                }
                else if (_shownState == EGameState.AnswerReveal || _selectedAnswerSlot >= 0)
                {
                    buttonState = EAnswerButtonState.Dimmed;
                }

                AnswerButtons[i].SetState(buttonState);
            }
        }

        private void UpdateCountdown()
        {
            // The timer can expire a moment before the new state arrives, the countdown never shows zero
            int countdown = Mathf.Max(Mathf.CeilToInt(GameManager.RemainingTime), 1);
            if (countdown != _shownCountdown)
            {
                _shownCountdown = countdown;
                _countdownTime = Time.time;

                CountdownText.SetText("{0}", countdown);
                CountdownSound.Play();
            }

            float scale = CountdownPunchCurve.Evaluate(Time.time - _countdownTime);
            CountdownText.transform.localScale = new Vector3(scale, scale, 1f);
        }

        // The time of the state is the same for everyone, so all players see the cards revealed at the same moment
        private void RevealPlayerAnswers()
        {
            IReadOnlyList<UIPlayerCard> cards = PlayerList.Cards;

            for (int i = 0; i < cards.Count; i++)
            {
                UIPlayerCard card = cards[i];
                if (card.IsAnswerRevealed)
                    continue;

                if (GameManager.ElapsedTime < PlayerRevealDelay + i * GameManager.AnswerRevealTimePerPlayer)
                    break;

                // Players who joined after the round started do not take part in it
                if (GameManager.Players.TryGet(card.Player.Object.StateAuthority, out PlayerData data) == false)
                    continue;

                card.RevealAnswer(data);

                if (data.IsLastAnswerCorrect)
                {
                    // Every next correct player sounds a bit higher
                    PlayerCorrectSound.pitch = 1f + _revealedCorrectCount * PlayerCorrectPitchStep;
                    PlayerCorrectSound.Play();

                    _revealedCorrectCount++;
                }
                else
                {
                    PlayerWrongSound.Play();
                }
            }
        }

        private void PlayAnswerResultSound()
        {
            if (GameManager.Players.TryGet(Runner.LocalPlayer, out PlayerData data) == false)
                return;

            if (data.IsLastAnswerCorrect)
            {
                CorrectAnswerSound.Play();
            }
            else
            {
                WrongAnswerSound.Play();
            }
        }
    }
}
