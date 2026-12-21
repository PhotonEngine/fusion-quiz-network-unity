using System;
using System.Collections.Generic;
using Photon.Voice.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace QuizNetwork
{
    /// <summary>
    /// Settings screen. Sets the music, sound effects and voice chat volumes and the microphone used for voice chat.
    /// Settings are saved in PlayerPrefs, so they are kept for the next start of the game.
    /// </summary>
    public sealed class UISettingsScreen : UIWidget
    {
        /// <summary>
        /// Volume slider bound to an exposed parameter of the audio mixer.
        /// </summary>
        [Serializable]
        public struct VolumeSetting
        {
            [Tooltip("Exposed parameter of the audio mixer, also used as the PlayerPrefs key.")]
            public string MixerParameter;
            [Tooltip("Its range is the volume in decibels, the lowest value mutes the sound.")]
            public Slider Slider;
            public float DefaultDecibels;
        }

        // The lowest volume of an audio mixer group
        private const float SilenceDecibels = -80f;

        [Header("Setup")]
        public AudioMixer AudioMixer;
        [Tooltip("Option of the microphone dropdown that selects the system default microphone.")]
        public string DefaultMicrophoneOption = "Default";
        [Tooltip("Music starts well under the voices so it does not cover them.")]
        public VolumeSetting[] Volumes;

        [Header("References")]
        public TMP_Dropdown MicrophoneDropdown;
        public Slider MicrophoneVolumeSlider;
        public Button ResetButton;

        // Microphone names in the order of the dropdown options, the empty name is the default microphone
        private readonly List<string> _microphones = new List<string>(8);

        /// <summary>
        /// Applies the saved volumes to the audio mixer. Called by UIMain at start, because this screen stays
        /// inactive until the player opens it.
        /// </summary>
        public void ApplySavedVolumes()
        {
            foreach (VolumeSetting volume in Volumes)
            {
                volume.Slider.onValueChanged.AddListener(decibels => SetVolume(volume, decibels));

                volume.Slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(volume.MixerParameter, volume.DefaultDecibels));
                SetVolume(volume, volume.Slider.value);
            }
        }

        private void Awake()
        {
            MicrophoneVolumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(PlayerVoice.MicrophoneVolumePrefsKey, PlayerVoice.DefaultMicrophoneVolume));

            MicrophoneDropdown.onValueChanged.AddListener(OnMicrophoneSelected);
            MicrophoneVolumeSlider.onValueChanged.AddListener(OnMicrophoneVolumeChanged);
            ResetButton.onClick.AddListener(ResetToDefaults);
        }

        private void OnEnable()
        {
            // Microphones can be plugged in or out while the game runs
            RefreshMicrophones();
        }

        private void RefreshMicrophones()
        {
            _microphones.Clear();
            _microphones.Add(string.Empty);
            _microphones.AddRange(UnityMicrophone.devices);

            var options = new List<string>(_microphones);
            options[0] = DefaultMicrophoneOption;

            MicrophoneDropdown.ClearOptions();
            MicrophoneDropdown.AddOptions(options);

            // A saved microphone that is not plugged in shows as the default one, which the recorder uses instead
            int selected = _microphones.IndexOf(PlayerPrefs.GetString(PlayerVoice.MicrophonePrefsKey));
            MicrophoneDropdown.SetValueWithoutNotify(Mathf.Max(selected, 0));
        }

        private void SetVolume(VolumeSetting volume, float decibels)
        {
            PlayerPrefs.SetFloat(volume.MixerParameter, decibels);
            AudioMixer.SetFloat(volume.MixerParameter, decibels > volume.Slider.minValue ? decibels : SilenceDecibels);
        }

        private void OnMicrophoneSelected(int index)
        {
            PlayerPrefs.SetString(PlayerVoice.MicrophonePrefsKey, _microphones[index]);
            ApplyMicrophoneSettings();
        }

        private void OnMicrophoneVolumeChanged(float volume)
        {
            PlayerPrefs.SetFloat(PlayerVoice.MicrophoneVolumePrefsKey, volume);
            ApplyMicrophoneSettings();
        }

        private void ResetToDefaults()
        {
            // Changing a slider value saves and applies it through its listener
            foreach (VolumeSetting volume in Volumes)
            {
                volume.Slider.value = volume.DefaultDecibels;
            }

            MicrophoneVolumeSlider.value = PlayerVoice.DefaultMicrophoneVolume;

            // The dropdown already shows the default option when the saved microphone is unplugged, so it would not notify
            MicrophoneDropdown.SetValueWithoutNotify(0);
            OnMicrophoneSelected(0);
        }

        private void ApplyMicrophoneSettings()
        {
            // Without a session there is no recorder yet, the player applies the settings when it spawns
            if (GameManager.LocalPlayer == null)
                return;

            GameManager.LocalPlayer.Voice.ApplyMicrophoneSettings();
        }
    }
}
