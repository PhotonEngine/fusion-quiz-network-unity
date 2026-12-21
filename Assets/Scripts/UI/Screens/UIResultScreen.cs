using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Result screen shown after the last question. Reveals the final scoreboard from the last player up to the winner,
    /// then shows the controls for starting another round.
    /// </summary>
    public sealed class UIResultScreen : UIWidget
    {
        [Header("Setup")]
        public UIScoreboardRow LocalPlayerRowPrefab;
        public UIScoreboardRow OtherPlayerRowPrefab;
        [Tooltip("Size of the rows by order in the scoreboard. Rows after the last entry use the last size.")]
        public float[] RowSizes = { 1f, 0.86f, 0.74f, 0.5f };
        public float RowSpacing = 10f;

        [Header("Timing")]
        [Tooltip("Seconds before the last player in the scoreboard is revealed.")]
        public float RevealDelay = 0.8f;
        [Tooltip("Seconds between revealing two players, from the last one up.")]
        public float RowRevealInterval = 0.4f;
        [Tooltip("Pause before the winner is revealed.")]
        public float WinnerRevealDelay = 1.2f;
        [Tooltip("Seconds after the winner reveal before the controls for the next round are shown. The header punch plays in this time.")]
        public float ControlsDelay = 1.5f;
        [Tooltip("Scale of the header when the winner is announced, the time is in seconds.")]
        public AnimationCurve HeaderPunchCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.12f, 1.25f), new Keyframe(0.4f, 1f));

        [Header("References")]
        public TextMeshProUGUI HeaderText;
        [Tooltip("Parent of the rows, with the pivot at the top so the scoreboard scales down towards the header.")]
        public RectTransform RowsRoot;
        [Tooltip("Controls for starting the next round, shown after the reveal.")]
        public GameObject StartPanel;
        public Button LeaveButton;
        [Tooltip("Particles with the sound of the burst. They play when the object is activated.")]
        public GameObject Confetti;

        [Header("Sounds")]
        public AudioSource RowRevealSound;
        [Tooltip("Notes of a rising scale, one for every revealed row. The row revealed last before the winner plays the last note.")]
        public AudioClip[] RowRevealClips;
        [Tooltip("Roll that leads into the winner reveal. It starts Winner Reveal Delay before the reveal, so the clip has to be that long.")]
        public AudioSource WinnerSuspenseSound;
        [Tooltip("Played with the winner reveal for the winner. It starts together with the result music and follows its first bars.")]
        public AudioSource VictorySound;
        [Tooltip("Played with the winner reveal for everyone who did not win. It starts together with the result music and follows its first bars.")]
        public AudioSource DefeatSound;

        private readonly List<Player> _players = new List<Player>(GameManager.MaxPlayers);
        private readonly List<UIScoreboardRow> _rows = new List<UIScoreboardRow>(GameManager.MaxPlayers);

        private int _winnerCount;
        private bool _isLocalPlayerWinner;
        private bool _isRevealFinished;

        public bool IsWinnerRevealed { get; private set; }

        private void Awake()
        {
            LeaveButton.onClick.AddListener(UIMain.MainMenuScreen.LeaveGame);
        }

        private void OnEnable()
        {
            // Coming back from the settings, the results are still shown
            if (_isRevealFinished)
                return;

            CreateRows();
            StartCoroutine(RevealResults());
        }

        private void OnDisable()
        {
            // The reveal plays again after the next round, or when the settings interrupted it
            _isRevealFinished &= GameManager.IsValid && GameManager.State == EGameState.GameOver;
        }

        private void CreateRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                Destroy(_rows[i].gameObject);
            }

            _rows.Clear();

            _players.Clear();
            Runner.GetAllBehaviours(_players);

            // Players who joined after the round started did not play it
            _players.RemoveAll(player => GameManager.Players.ContainsKey(player.Object.StateAuthority) == false);
            _players.Sort(ComparePlayers);

            _winnerCount = 0;
            _isLocalPlayerWinner = false;

            int bestScore = _players.Count > 0 ? GetScore(_players[0]) : 0;
            int position = 1;
            float height = 0f;

            for (int i = 0; i < _players.Count; i++)
            {
                Player player = _players[i];
                int score = GetScore(player);

                // Players with the same score share the position
                if (i > 0 && score < GetScore(_players[i - 1]))
                {
                    position = i + 1;
                }

                // Everyone with the best score wins, but nobody wins with zero points
                bool isWinner = score > 0 && score == bestScore;
                if (isWinner)
                {
                    _winnerCount++;
                    _isLocalPlayerWinner |= player.HasStateAuthority;
                }

                float size = RowSizes[Mathf.Min(i, RowSizes.Length - 1)];

                UIScoreboardRow row = Instantiate(player.HasStateAuthority ? LocalPlayerRowPrefab : OtherPlayerRowPrefab, RowsRoot);
                row.SetResult(player, position, score, isWinner, size);

                // Rows are placed from the top by code because a layout group ignores their different scales
                var rowTransform = (RectTransform)row.transform;
                float rowHeight = rowTransform.rect.height * size;
                rowTransform.anchoredPosition = new Vector2(0f, -height - rowHeight * 0.5f);
                height += rowHeight + RowSpacing;

                _rows.Add(row);
            }

            // The whole scoreboard is scaled down when it is higher than its area, which happens with many players
            RowsRoot.localScale = Vector3.one * Mathf.Min(1f, RowsRoot.rect.height / Mathf.Max(height - RowSpacing, 1f));
        }

        // Played locally on every client, the final scores are the same for everyone
        private IEnumerator RevealResults()
        {
            IsWinnerRevealed = false;
            HeaderText.text = "Final Results";
            HeaderText.transform.localScale = Vector3.one;
            StartPanel.SetActive(false);
            Confetti.SetActive(false);

            yield return new WaitForSeconds(RevealDelay);

            // Players who did not win are revealed one by one from the last up
            for (int i = _rows.Count - 1; i >= _winnerCount; i--)
            {
                _rows[i].Reveal();

                // The scale always ends on its last note, with fewer players it starts higher. One shots let the notes ring over each other.
                int clipIndex = Mathf.Max(RowRevealClips.Length - 1 - (i - _winnerCount), 0);
                RowRevealSound.PlayOneShot(RowRevealClips[clipIndex]);

                yield return new WaitForSeconds(RowRevealInterval);
            }

            if (_winnerCount > 0)
            {
                // The pause before the winners is filled with a roll
                WinnerSuspenseSound.Play();

                yield return new WaitForSeconds(WinnerRevealDelay);

                Confetti.SetActive(true);
            }

            IsWinnerRevealed = true;
            HeaderText.text = _winnerCount == 0 ? "No Winner" : _winnerCount == 1 ? _rows[0].NicknameLabel.text + " Wins!" : "It's a Tie!";

            for (int i = 0; i < _rows.Count; i++)
            {
                if (i < _winnerCount)
                {
                    _rows[i].Reveal();
                }

                _rows[i].PlayResultExpression();
            }

            if (_isLocalPlayerWinner)
            {
                VictorySound.Play();
            }
            else
            {
                DefeatSound.Play();
            }

            for (float time = 0f; time < ControlsDelay; time += Time.deltaTime)
            {
                HeaderText.transform.localScale = Vector3.one * HeaderPunchCurve.Evaluate(time);

                yield return null;
            }

            StartPanel.SetActive(true);
            _isRevealFinished = true;
        }

        private int GetScore(Player player)
        {
            return GameManager.Players.Get(player.Object.StateAuthority).Score;
        }

        // Best score first. Players with the same score keep the order of joining, so all clients show the same order.
        private int ComparePlayers(Player first, Player second)
        {
            int firstScore = GetScore(first);
            int secondScore = GetScore(second);

            if (firstScore != secondScore)
                return secondScore.CompareTo(firstScore);

            return first.Object.StateAuthority.PlayerId.CompareTo(second.Object.StateAuthority.PlayerId);
        }
    }
}
