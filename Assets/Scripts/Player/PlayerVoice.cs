using System;
using Fusion;
using Photon.Voice;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using Photon.Voice.Unity.UtilityScripts;
using UnityEngine;

namespace QuizNetwork
{
    /// <summary>
    /// Photon Voice integration of a player. Applies the microphone chosen in the settings, lets the local player
    /// mute their microphone or a remote player and tells the UI whether the player is speaking.
    /// </summary>
    public sealed class PlayerVoice : NetworkBehaviour
    {
        public const string MicrophonePrefsKey = "Microphone";
        public const string MicrophoneVolumePrefsKey = "MicrophoneVolume";
        public const float DefaultMicrophoneVolume = 1f;

        [Header("References")]
        public VoiceNetworkObject VoiceNetworkObject;
        public Recorder Recorder;
        [Tooltip("Lowers the recorded audio by the microphone volume from the settings. It runs after the WebRTC audio DSP, which already raises the voice to full level.")]
        public MicAmplifier MicAmplifier;
        [Tooltip("Plays the voice of a remote player.")]
        public AudioSource SpeakerAudio;

        /// <summary>
        /// True when the player muted their own microphone, so nobody hears them.
        /// </summary>
        [Networked]
        public NetworkBool IsMuted { get; set; }

        /// <summary>
        /// True when the local player muted this remote player. It is not synchronized, other players still hear them.
        /// </summary>
        public bool IsSpeakerMuted { get; private set; }

        public bool IsSpeaking => IsSpeakerMuted == false && (VoiceNetworkObject.IsSpeaking || VoiceNetworkObject.IsRecording);

        public void ToggleMute()
        {
            if (HasStateAuthority == false)
                return;

            IsMuted = !IsMuted;
            Recorder.TransmitEnabled = IsMuted == false;
        }

        public void ToggleSpeakerMute()
        {
            if (HasStateAuthority)
                return;

            IsSpeakerMuted = !IsSpeakerMuted;
            // Volume instead of mute, because on WebGL the voice plays through WebAudio and the Speaker copies only the AudioSource volume to it
            SpeakerAudio.volume = IsSpeakerMuted ? 0f : 1f;
        }

        public void ApplyMicrophoneSettings()
        {
            if (HasStateAuthority == false)
                return;

            // An empty name selects the system default microphone, which is also used when the saved one is unplugged
            string microphone = PlayerPrefs.GetString(MicrophonePrefsKey);
            bool isAvailable = string.IsNullOrEmpty(microphone) == false && Array.IndexOf(UnityMicrophone.devices, microphone) >= 0;

            Recorder.MicrophoneDevice = isAvailable ? new DeviceInfo(microphone) : DeviceInfo.Default;

            // The DSP outputs 16-bit samples near full level and the amplifier does not clamp them, so it can only lower the volume
            MicAmplifier.AmplificationFactor = Mathf.Clamp01(PlayerPrefs.GetFloat(MicrophoneVolumePrefsKey, DefaultMicrophoneVolume));
        }

        public override void Spawned()
        {
            ApplyMicrophoneSettings();
        }
    }
}
