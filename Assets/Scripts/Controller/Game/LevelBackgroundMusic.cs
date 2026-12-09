using QFramework;
using UnityEngine;

namespace SixSquare
{
    [DisallowMultipleComponent]
    public sealed class LevelBackgroundMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip[] tracks;
        [SerializeField, Range(0f, 1f)] private float volume = 0.7f;

        private int nextTrackIndex;
        private bool advancePending;
        private bool startedPlayback;

        private void OnEnable()
        {
            nextTrackIndex = 0;
            PlayNextTrack();
        }

        private void Update()
        {
            if (!advancePending) return;
            advancePending = false;
            PlayNextTrack();
        }

        private void PlayNextTrack()
        {
            if (tracks == null || tracks.Length == 0) return;

            for (int i = 0; i < tracks.Length; i++)
            {
                var clip = tracks[nextTrackIndex];
                nextTrackIndex = (nextTrackIndex + 1) % tracks.Length;
                if (!clip) continue;

                AudioKit.PlayMusic(clip, loop: false, onEndCallback: QueueNextTrack, volume: volume);
                startedPlayback = true;
                return;
            }
        }

        private void QueueNextTrack()
        {
            // AudioKit stops the completed track after invoking this callback.
            if (isActiveAndEnabled) advancePending = true;
        }

        private void OnDisable()
        {
            advancePending = false;
            if (!startedPlayback) return;
            startedPlayback = false;
            AudioKit.StopMusic();
        }
    }
}
