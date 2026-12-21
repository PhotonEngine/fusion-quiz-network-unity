using System;
using Fusion;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Multiplayer Play Mode command sent by the main Editor after it connects.
    /// Virtual Players that receive it join the same session in the same region.
    /// </summary>
    [Serializable]
    public sealed class MppmJoinCommand : FusionMppmCommand
    {
        public string SessionName;
        public string Region;

        public override void Execute()
        {
            if (Application.isPlaying == false)
                return;

            UnityEngine.Object.FindAnyObjectByType<UIMainMenuScreen>(FindObjectsInactive.Include).JoinSession(SessionName, Region);
        }
    }
}
