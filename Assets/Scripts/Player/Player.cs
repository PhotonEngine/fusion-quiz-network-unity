using Fusion;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// A point of a line drawn by a player. The position is in the local space of the ink (UIInk), relative to the center of the screen,
    /// where the frame of the screens is placed from, so it points at the same UI on every device.
    /// </summary>
    public struct InkPoint : INetworkStruct
    {
        public Vector2 Position;

        // The first point of a line is not connected to the previous point
        public NetworkBool IsLineStart;
    }

    /// <summary>
    /// A player in the session. Every client spawns its own Player and has state authority over it, so it holds only
    /// data the player decides about (nickname, avatar, drawing). Game data such as score is kept by the GameManager.
    /// </summary>
    public sealed class Player : NetworkBehaviour
    {
        public const string NicknamePrefsKey = "Nickname";
        public const string AvatarShapePrefsKey = "AvatarShape";
        public const string AvatarColorPrefsKey = "AvatarColor";

        /// <summary>
        /// Number of the last drawn points kept in the networked state. It has to cover the points drawn between two state updates.
        /// </summary>
        public const int InkPointCapacity = 64;

        [Header("References")]
        public PlayerVoice Voice;

        [Networked]
        public NetworkString<_16> Nickname { get; set; }
        [Networked]
        public int AvatarShape { get; set; }
        [Networked]
        public int AvatarColor { get; set; }

        /// <summary>
        /// Number of all points the player has drawn. Only the last ones are kept, older points live on in the UI until they fade out.
        /// </summary>
        [Networked]
        public int InkPointCount { get; set; }

        [Networked, Capacity(InkPointCapacity)]
        private NetworkArray<InkPoint> _inkPoints => default;

        public void SetAvatar(int shape, int color)
        {
            if (HasStateAuthority == false)
                return;

            AvatarShape = shape;
            AvatarColor = color;
        }

        /// <summary>
        /// Adds a point to the drawing of the local player. The points are stored in a ring buffer, the new point replaces the oldest one.
        /// </summary>
        public void AddInkPoint(Vector2 position, bool isLineStart)
        {
            if (HasStateAuthority == false)
                return;

            _inkPoints.Set(InkPointCount % InkPointCapacity, new InkPoint { Position = position, IsLineStart = isLineStart });
            InkPointCount++;
        }

        /// <summary>
        /// Returns the drawn point with the given number. Valid for the last InkPointCapacity points before InkPointCount.
        /// </summary>
        public InkPoint GetInkPoint(int number)
        {
            return _inkPoints[number % InkPointCapacity];
        }

        public override void Spawned()
        {
            if (HasStateAuthority == false)
                return;

            // Nickname and avatar are chosen in the menu before connecting
            string nickname = PlayerPrefs.GetString(NicknamePrefsKey);
            if (string.IsNullOrWhiteSpace(nickname))
            {
                nickname = "Player " + Object.StateAuthority.PlayerId;
            }

            Nickname = nickname;
            AvatarShape = PlayerPrefs.GetInt(AvatarShapePrefsKey);
            AvatarColor = PlayerPrefs.GetInt(AvatarColorPrefsKey);
        }
    }
}
