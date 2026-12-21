using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Phase of the game, advanced by the master client.
    /// </summary>
    public enum EGameState : byte
    {
        None,
        Lobby,
        Starting,
        Question,
        AnswerReveal,
        GameOver,
    }

    /// <summary>
    /// Round data of a single player. Stored on the GameManager and written only by the master client.
    /// </summary>
    public struct PlayerData : INetworkStruct
    {
        public int Score;

        // Points for the current question. They are added to Score only when the answer is revealed,
        // so the scoreboard does not give away the correct answer while the question is still running.
        public int LastPoints;

        public NetworkBool HasAnswered;
        public int AnswerSlot;

        public bool IsLastAnswerCorrect => LastPoints > 0;
    }

    /// <summary>
    /// Runs the quiz - rounds, questions, answers and scoring. Placed in the scene with Is Master Client Object
    /// enabled, so the current master client always has state authority and the game continues when it leaves.
    /// </summary>
    public sealed class GameManager : NetworkBehaviour, IPlayerLeft
    {
        public const int MaxPlayers = 8;
        public const int MaxQuestionsPerRound = 30;

        [Header("Setup")]
        public QuestionSet QuestionSet;
        public Player PlayerPrefab;

        [Header("Rules")]
        [Range(1, MaxQuestionsPerRound)]
        public int QuestionsPerRound = 10;
        [Tooltip("Seconds before the first question of a round is shown.")]
        public float StartDelay = 3f;
        [Tooltip("Seconds players have to answer a question.")]
        public float QuestionDuration = 30f;
        [Tooltip("Seconds the correct answer is shown before the next question, without the time for revealing the players.")]
        public float AnswerRevealDuration = 2.5f;
        [Tooltip("Extra answer reveal time for every player in the round. The question screen reveals the players' results one by one at this interval.")]
        public float AnswerRevealTimePerPlayer = 0.4f;
        [Tooltip("Points for a correct answer.")]
        public int PointsPerAnswer = 100;
        [Tooltip("Extra points for answering correctly right away. The bonus goes down to zero as the time runs out.")]
        public int MaxTimeBonus = 100;

        public Player LocalPlayer { get; private set; }

        public Question CurrentQuestion => QuestionNumber > 0 ? QuestionSet.Questions[_roundQuestions[QuestionNumber - 1]] : null;

        public float RemainingTime => StateTimer.RemainingTime(Runner).GetValueOrDefault();

        /// <summary>
        /// Time since the current state started in seconds. It is the same on all clients, so they can time their visuals by it.
        /// </summary>
        public float ElapsedTime => StateDuration - RemainingTime;

        [Networked]
        public EGameState State { get; set; }
        [Networked]
        public TickTimer StateTimer { get; set; }
        [Networked]
        public float StateDuration { get; set; }
        /// <summary>
        /// Number of the current question in the round, starting at 1. Zero before the first question.
        /// </summary>
        [Networked]
        public int QuestionNumber { get; set; }
        [Networked]
        public int QuestionCount { get; set; }
        /// <summary>
        /// The correct answer is placed into a random slot. Wrong answers fill the remaining slots, so all players see the same order.
        /// </summary>
        [Networked]
        public int CorrectAnswerSlot { get; set; }
        /// <summary>
        /// Score and answer of every player who takes part in the round.
        /// </summary>
        [Networked, Capacity(MaxPlayers)]
        public NetworkDictionary<PlayerRef, PlayerData> Players => default;

        // Indices into QuestionSet.Questions picked for the current round
        [Networked, Capacity(MaxQuestionsPerRound)]
        private NetworkArray<int> _roundQuestions => default;

        private readonly List<int> _questionIndices = new List<int>(64);

        /// <summary>
        /// Starts a new round. Only the master client can start a round, and only from the lobby or after a round ended.
        /// </summary>
        public void StartRound()
        {
            if (HasStateAuthority == false)
                return;

            if (State != EGameState.Lobby && State != EGameState.GameOver)
                return;

            PickRoundQuestions();

            // Everyone currently in the session plays the round and starts with zero points
            Players.Clear();
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                Players.Set(player, default);
            }

            SetState(EGameState.Starting, StartDelay);
        }

        public string GetAnswerText(int answerSlot)
        {
            Question question = CurrentQuestion;
            if (answerSlot == CorrectAnswerSlot)
                return question.CorrectAnswer;

            int wrongAnswerIndex = answerSlot < CorrectAnswerSlot ? answerSlot : answerSlot - 1;
            return question.WrongAnswers[wrongAnswerIndex];
        }

        public Player GetPlayer(PlayerRef playerRef)
        {
            return Runner.TryGetPlayerObject(playerRef, out NetworkObject playerObject) ? playerObject.GetComponent<Player>() : null;
        }

        /// <summary>
        /// Returns the points for a correct answer. The remaining time ratio goes from 1 for an immediate answer to 0 at the last moment.
        /// </summary>
        public int GetCorrectAnswerPoints(float remainingTimeRatio)
        {
            return PointsPerAnswer + Mathf.RoundToInt(MaxTimeBonus * remainingTimeRatio);
        }

        public override void Spawned()
        {
            // Every client spawns its own player object and has state authority over it
            LocalPlayer = Runner.Spawn(PlayerPrefab);
            Runner.SetPlayerObject(Runner.LocalPlayer, LocalPlayer.Object);

            if (HasStateAuthority && State == EGameState.None)
            {
                SetState(EGameState.Lobby, 0f);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // Clear the reference because UI can try to access it after despawn
            LocalPlayer = null;
        }

        // In Shared mode FixedUpdateNetwork is called only on the state authority - the master client
        public override void FixedUpdateNetwork()
        {
            switch (State)
            {
                case EGameState.Starting:
                    if (StateTimer.Expired(Runner))
                    {
                        StartNextQuestion();
                    }

                    break;

                case EGameState.Question:
                    if (StateTimer.Expired(Runner) || HaveAllPlayersAnswered())
                    {
                        RevealAnswer();
                    }

                    break;

                case EGameState.AnswerReveal:
                    if (StateTimer.Expired(Runner) == false)
                        break;

                    if (QuestionNumber < QuestionCount)
                    {
                        StartNextQuestion();
                    }
                    else
                    {
                        SetState(EGameState.GameOver, 0f);
                    }

                    break;
            }
        }

        void IPlayerLeft.PlayerLeft(PlayerRef player)
        {
            if (HasStateAuthority == false)
                return;

            Players.Remove(player);
        }

        /// <summary>
        /// Sends the local player's answer to the master client. Only the first answer to a question counts.
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_SubmitAnswer(int answerSlot, RpcInfo info = default)
        {
            if (State != EGameState.Question)
                return;

            if (answerSlot < 0 || answerSlot >= Question.AnswerCount)
                return;

            // Players who joined during a round do not take part in it
            if (Players.TryGet(info.Source, out PlayerData data) == false)
                return;

            if (data.HasAnswered)
                return;

            data.HasAnswered = true;
            data.AnswerSlot = answerSlot;

            if (answerSlot == CorrectAnswerSlot)
            {
                // An immediate answer earns the full time bonus, an answer at the last moment earns no bonus
                data.LastPoints = GetCorrectAnswerPoints(RemainingTime / StateDuration);
            }

            Players.Set(info.Source, data);
        }

        private void SetState(EGameState state, float duration)
        {
            State = state;
            StateDuration = duration;
            StateTimer = duration > 0f ? TickTimer.CreateFromSeconds(Runner, duration) : TickTimer.None;

            // New players can join only between rounds
            Runner.SessionInfo.IsOpen = state == EGameState.Lobby || state == EGameState.GameOver;
        }

        private void PickRoundQuestions()
        {
            int availableCount = QuestionSet.Questions.Count;

            QuestionCount = Mathf.Min(QuestionsPerRound, availableCount);
            QuestionNumber = 0;

            _questionIndices.Clear();
            for (int i = 0; i < availableCount; i++)
            {
                _questionIndices.Add(i);
            }

            // Partial Fisher-Yates shuffle picks random questions without repetition
            for (int i = 0; i < QuestionCount; i++)
            {
                int randomIndex = Random.Range(i, availableCount);
                (_questionIndices[i], _questionIndices[randomIndex]) = (_questionIndices[randomIndex], _questionIndices[i]);

                _roundQuestions.Set(i, _questionIndices[i]);
            }
        }

        private void StartNextQuestion()
        {
            QuestionNumber++;
            CorrectAnswerSlot = Random.Range(0, Question.AnswerCount);

            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (Players.TryGet(player, out PlayerData data) == false)
                    continue;

                data.HasAnswered = false;
                data.AnswerSlot = 0;
                data.LastPoints = 0;
                Players.Set(player, data);
            }

            SetState(EGameState.Question, QuestionDuration);
        }

        private void RevealAnswer()
        {
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (Players.TryGet(player, out PlayerData data) == false)
                    continue;

                data.Score += data.LastPoints;
                Players.Set(player, data);
            }

            SetState(EGameState.AnswerReveal, AnswerRevealDuration + Players.Count * AnswerRevealTimePerPlayer);
        }

        private bool HaveAllPlayersAnswered()
        {
            // Runs every tick, so it iterates the dictionary, which does not allocate. Players who left while
            // the master client changed can still be in it, they are skipped.
            foreach (KeyValuePair<PlayerRef, PlayerData> pair in Players)
            {
                if (pair.Value.HasAnswered == false && Runner.IsPlayerValid(pair.Key))
                    return false;
            }

            return true;
        }
    }
}
