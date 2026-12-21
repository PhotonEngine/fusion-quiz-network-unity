using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Pre-computed animator parameter and state hashes used by the UI.
    /// </summary>
    public static class AnimatorId
    {
        public static readonly int AvatarCorrect = Animator.StringToHash("AvatarCorrect");
        public static readonly int AvatarWrong = Animator.StringToHash("AvatarWrong");
        public static readonly int AvatarHappy = Animator.StringToHash("AvatarHappy");
        public static readonly int AvatarVictory = Animator.StringToHash("AvatarVictory");
        public static readonly int AvatarDefeat = Animator.StringToHash("AvatarDefeat");
        public static readonly int AvatarIdleOffset = Animator.StringToHash("AvatarIdleOffset");
        public static readonly int AnswerState = Animator.StringToHash("AnswerState");
        public static readonly int ScorePopupState = Animator.StringToHash("PlayerScorePopup");
    }
}
