using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Drawings of all players, shown over the room screens. The local player draws by dragging
    /// from any place that is not a button. The lines are synchronized through Player and fade out after a while,
    /// so there is nothing to clear and nothing to restore for players who join later.
    /// The ink covers the whole canvas and has its pivot in the center, which is also where the frame of the screens is placed from.
    /// Positions in its local space are relative to that center, so a line drawn around something is around it for everyone.
    /// Wider or taller screens only show more space around the frame, lines drawn far from it may be off the screen of other players.
    /// </summary>
    public sealed class UIInk : MaskableGraphic
    {
        // Capacity for the points of one player that have not faded out yet
        private const int MaxShownPoints = 512;

        [Header("Setup")]
        public float LineWidth = 6f;
        [Tooltip("Width of the transparent edge on each side of a line, it makes the line smooth.")]
        public float LineSoftEdge = 1.5f;
        [Tooltip("A new point is added to the drawn line after the pointer moves this far.")]
        public float MinPointDistance = 4f;
        [Tooltip("Seconds until a drawn point disappears.")]
        public float InkLifetime = 4f;
        [Tooltip("Seconds a point takes to fade out at the end of its lifetime.")]
        public float InkFadeDuration = 1f;

        [Header("References")]
        [Tooltip("Avatar prefab, lines get the avatar color of their player from it.")]
        public UIAvatar AvatarPrefab;

        private readonly List<Player> _players = new List<Player>(GameManager.MaxPlayers);
        private readonly List<PlayerInk> _inks = new List<PlayerInk>(GameManager.MaxPlayers);
        private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>(16);

        private UIMain _uiMain;
        private PointerEventData _pointerEventData;
        private bool _isLineOpen;
        private Vector2 _lastPoint;
        private bool _hasShownPoints;

        private struct ShownPoint
        {
            public Vector2 Position;
            public bool IsLineStart;
            public float Time;
        }

        // What is shown for one player
        private sealed class PlayerInk
        {
            public Player Player;
            // Number of the player's points that were already taken over
            public int ReadCount;
            public readonly List<ShownPoint> Points = new List<ShownPoint>(MaxShownPoints);
        }

        public bool IsDrawing { get; private set; }

        /// <summary>
        /// Returns whether the local player can draw at the given screen position, unless there is a button.
        /// </summary>
        public bool IsDrawingArea(Vector2 screenPosition)
        {
            if (isActiveAndEnabled == false || _uiMain.LeavePopup.gameObject.activeSelf)
                return false;

            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPosition, canvas.worldCamera);
        }

        /// <summary>
        /// Returns whether a press at the given screen position would click a button. The ink itself is not a raycast target,
        /// so it never blocks the UI under it.
        /// </summary>
        public bool IsOverButton(Vector2 screenPosition)
        {
            _pointerEventData ??= new PointerEventData(EventSystem.current);
            _pointerEventData.position = screenPosition;
            EventSystem.current.RaycastAll(_pointerEventData, _raycastResults);

            if (_raycastResults.Count == 0)
                return false;

            // Only the topmost element receives the click
            var selectable = _raycastResults[0].gameObject.GetComponentInParent<Selectable>();
            return selectable != null && selectable.IsInteractable();
        }

        protected override void Awake()
        {
            base.Awake();

            // Graphics run in Edit Mode too
            if (Application.isPlaying == false)
                return;

            _uiMain = GetComponentInParent<UIMain>(true);
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (Application.isPlaying == false)
                return;

            // Lines drawn while the ink is hidden are skipped, players are added again with their current point count
            _inks.Clear();
            IsDrawing = false;
            _isLineOpen = false;
        }

        private void Update()
        {
            if (Application.isPlaying == false)
                return;

            RefreshPlayers();
            UpdateLocalPlayer();

            bool hasShownPoints = false;

            for (int i = 0; i < _inks.Count; i++)
            {
                ReadNewPoints(_inks[i]);
                RemoveOldPoints(_inks[i]);

                hasShownPoints |= _inks[i].Points.Count > 0;
            }

            // The mesh changes every frame while anything is shown, because the points fade out
            if (hasShownPoints || _hasShownPoints)
            {
                SetVerticesDirty();
            }

            _hasShownPoints = hasShownPoints;
        }

        private void RefreshPlayers()
        {
            _players.Clear();
            _uiMain.GameManager.Runner.GetAllBehaviours(_players);

            for (int i = _inks.Count - 1; i >= 0; i--)
            {
                if (_players.Contains(_inks[i].Player) == false)
                {
                    _inks.RemoveAt(i);
                }
            }

            for (int i = 0; i < _players.Count; i++)
            {
                Player player = _players[i];
                if (FindInk(player) != null)
                    continue;

                // Players join rarely, so the allocation is fine. Lines they drew before are skipped.
                _inks.Add(new PlayerInk { Player = player, ReadCount = player.InkPointCount });
            }
        }

        private PlayerInk FindInk(Player player)
        {
            for (int i = 0; i < _inks.Count; i++)
            {
                if (_inks[i].Player == player)
                    return _inks[i];
            }

            return null;
        }

        private void UpdateLocalPlayer()
        {
            // The current pointer is the mouse, pen or touchscreen used last, so touches draw as well
            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                IsDrawing = false;
                _isLineOpen = false;
                return;
            }

            Vector2 screenPosition = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                IsDrawing = IsDrawingArea(screenPosition) && IsOverButton(screenPosition) == false;
            }
            else if (pointer.press.isPressed == false)
            {
                IsDrawing = false;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, canvas.worldCamera, out Vector2 position);

            if (IsDrawing == false || rectTransform.rect.Contains(position) == false)
            {
                // A pointer dragged out of the window and back starts a new line
                _isLineOpen = false;
                return;
            }

            if (_isLineOpen && (position - _lastPoint).sqrMagnitude < MinPointDistance * MinPointDistance)
                return;

            _uiMain.GameManager.LocalPlayer.AddInkPoint(position, _isLineOpen == false);

            _isLineOpen = true;
            _lastPoint = position;
        }

        private void ReadNewPoints(PlayerInk ink)
        {
            int pointCount = ink.Player.InkPointCount;

            // Points that were replaced in the networked buffer before they arrived are lost, the line continues after the gap
            int firstNumber = Mathf.Max(ink.ReadCount, pointCount - Player.InkPointCapacity);

            for (int number = firstNumber; number < pointCount; number++)
            {
                InkPoint point = ink.Player.GetInkPoint(number);

                // Points get the time of arrival, so the lines fade out the same way without synchronized time
                ink.Points.Add(new ShownPoint
                {
                    Position = point.Position,
                    IsLineStart = point.IsLineStart || number > ink.ReadCount && number == firstNumber,
                    Time = Time.time,
                });
            }

            ink.ReadCount = pointCount;
        }

        private void RemoveOldPoints(PlayerInk ink)
        {
            int oldCount = 0;
            while (oldCount < ink.Points.Count && Time.time - ink.Points[oldCount].Time > InkLifetime)
            {
                oldCount++;
            }

            ink.Points.RemoveRange(0, oldCount);
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();

            for (int i = 0; i < _inks.Count; i++)
            {
                AddLines(vertexHelper, _inks[i]);
            }
        }

        // Every point adds a cross-section of the line, cross-sections of connected points are joined by triangles
        private void AddLines(VertexHelper vertexHelper, PlayerInk ink)
        {
            List<ShownPoint> points = ink.Points;
            Color playerColor = AvatarPrefab.Colors[ink.Player.AvatarColor];

            for (int i = 0; i < points.Count; i++)
            {
                ShownPoint point = points[i];
                bool hasPrevious = i > 0 && point.IsLineStart == false;
                bool hasNext = i < points.Count - 1 && points[i + 1].IsLineStart == false;

                Color color = playerColor;
                color.a *= Mathf.Clamp01((InkLifetime - (Time.time - point.Time)) / InkFadeDuration);

                if (hasPrevious == false && hasNext == false)
                {
                    // A single point is shown as a dot
                    var offset = new Vector2(LineWidth * 0.5f, 0f);
                    AddCrossSection(vertexHelper, point.Position - offset, Vector2.up, color, false);
                    AddCrossSection(vertexHelper, point.Position + offset, Vector2.up, color, true);
                    continue;
                }

                // The cross-section in a corner follows the average direction of both lines
                Vector2 previousDirection = hasPrevious ? (point.Position - points[i - 1].Position).normalized : Vector2.zero;
                Vector2 nextDirection = hasNext ? (points[i + 1].Position - point.Position).normalized : Vector2.zero;
                Vector2 direction = previousDirection + nextDirection;

                // A line that turns straight back has no average direction
                if (direction.sqrMagnitude < 0.01f)
                {
                    direction = previousDirection;
                }

                direction.Normalize();

                // It is longer in a corner to keep the width of the lines, up to a limit that stops sharp corners from growing spikes
                var normal = new Vector2(-direction.y, direction.x);
                float cornerScale = 1f / Mathf.Max(Mathf.Abs(Vector2.Dot(direction, hasPrevious ? previousDirection : nextDirection)), 0.5f);

                AddCrossSection(vertexHelper, point.Position, normal * cornerScale, color, hasPrevious);
            }
        }

        // Four vertices across the line - the two outer ones are transparent, which gives the line soft edges
        private void AddCrossSection(VertexHelper vertexHelper, Vector2 position, Vector2 normal, Color color, bool isConnected)
        {
            Color32 innerColor = color;
            Color32 outerColor = new Color(color.r, color.g, color.b, 0f);
            float innerOffset = LineWidth * 0.5f;
            float outerOffset = innerOffset + LineSoftEdge;

            int index = vertexHelper.currentVertCount;

            vertexHelper.AddVert(position - normal * outerOffset, outerColor, Vector4.zero);
            vertexHelper.AddVert(position - normal * innerOffset, innerColor, Vector4.zero);
            vertexHelper.AddVert(position + normal * innerOffset, innerColor, Vector4.zero);
            vertexHelper.AddVert(position + normal * outerOffset, outerColor, Vector4.zero);

            if (isConnected == false)
                return;

            for (int i = 0; i < 3; i++)
            {
                vertexHelper.AddTriangle(index - 4 + i, index + i, index + i + 1);
                vertexHelper.AddTriangle(index - 4 + i, index + i + 1, index - 3 + i);
            }
        }
    }
}
