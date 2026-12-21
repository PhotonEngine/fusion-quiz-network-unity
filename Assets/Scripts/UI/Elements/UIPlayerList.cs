using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Cards of all players in the session in the order of joining. Used by the lobby and question screens.
    /// The cards fill one row. With more players they are split evenly into two rows, so they fit the frame,
    /// and the content above the cards moves to a smaller place to make room for the upper row.
    /// The order is the same for everyone, so a drawing around a card points at the same player on every client.
    /// </summary>
    public sealed class UIPlayerList : UIWidget
    {
        [Header("Setup")]
        public UIPlayerCard LocalPlayerCardPrefab;
        public UIPlayerCard OtherPlayerCardPrefab;
        public int MaxCardsPerRow = 4;
        [Tooltip("Position of the content above the cards while the cards are in two rows.")]
        public Vector2 CompactContentPosition;
        [Tooltip("Scale of the content above the cards while the cards are in two rows.")]
        public float CompactContentScale = 1f;

        [Header("References")]
        [Tooltip("Its layout group centers the cards.")]
        public RectTransform Row;
        [Tooltip("Row above the main one, it takes the first half of the cards when they do not fit one row.")]
        public RectTransform UpperRow;
        [Tooltip("Content above the cards, with the pivot at the top so it scales down towards the top of the frame.")]
        public RectTransform ContentAbove;

        // Cached so sorting does not allocate a new delegate every frame
        private static readonly Comparison<Player> _comparePlayers = ComparePlayers;

        private readonly List<Player> _players = new List<Player>(GameManager.MaxPlayers);
        private readonly List<UIPlayerCard> _cards = new List<UIPlayerCard>(GameManager.MaxPlayers);

        private Vector2 _contentPosition;

        /// <summary>
        /// Cards in the shown order.
        /// </summary>
        public IReadOnlyList<UIPlayerCard> Cards => _cards;

        private void Awake()
        {
            _contentPosition = ContentAbove.anchoredPosition;
        }

        private void Update()
        {
            _players.Clear();
            Runner.GetAllBehaviours(_players);
            _players.Sort(_comparePlayers);

            if (AreCardsUpToDate())
                return;

            // Players joined or left - rebuild all cards, it happens rarely
            for (int i = 0; i < _cards.Count; i++)
            {
                Destroy(_cards[i].gameObject);
            }

            _cards.Clear();

            int upperRowCount = _players.Count > MaxCardsPerRow ? (_players.Count + 1) / 2 : 0;
            bool isCompact = upperRowCount > 0;

            UpperRow.gameObject.SetActive(isCompact);
            ContentAbove.anchoredPosition = isCompact ? CompactContentPosition : _contentPosition;
            ContentAbove.localScale = isCompact ? new Vector3(CompactContentScale, CompactContentScale, 1f) : Vector3.one;

            for (int i = 0; i < _players.Count; i++)
            {
                Player player = _players[i];

                UIPlayerCard card = Instantiate(player.HasStateAuthority ? LocalPlayerCardPrefab : OtherPlayerCardPrefab, i < upperRowCount ? UpperRow : Row);
                card.SetPlayer(player, GameManager);

                _cards.Add(card);
            }
        }

        private bool AreCardsUpToDate()
        {
            if (_cards.Count != _players.Count)
                return false;

            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].Player != _players[i])
                    return false;
            }

            return true;
        }

        private static int ComparePlayers(Player first, Player second)
        {
            return first.Object.StateAuthority.PlayerId.CompareTo(second.Object.StateAuthority.PlayerId);
        }
    }
}
