using UnityEngine;

namespace SixSquare
{
    /// <summary>
    /// Plays the level music playlist on a local AudioSource.
    /// Avoids QFramework AudioKit, whose music volume is still null if playback starts
    /// before AudioKit's architecture init (including editor domain reloads).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelBackgroundMusic : MonoBehaviour
    {
        [SerializeField] AudioClip[] tracks;
        [SerializeField, Range(0f, 1f)] float volume = 0.7f;

        AudioSource source;
        int nextTrackIndex;
        bool playing;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            nextTrackIndex = 0;
            PlayNextTrack();
        }

        void Update()
        {
            if (!playing || !source || source.isPlaying) return;
            PlayNextTrack();
        }

        void OnDisable()
        {
            playing = false;
            if (source) source.Stop();
        }

        void PlayNextTrack()
        {
            if (!Application.isPlaying || tracks == null || tracks.Length == 0)
            {
                playing = false;
                return;
            }

            if (!source)
            {
                source = GetComponent<AudioSource>();
                if (!source) source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
            }

            for (int i = 0; i < tracks.Length; i++)
            {
                var clip = tracks[nextTrackIndex];
                nextTrackIndex = (nextTrackIndex + 1) % tracks.Length;
                if (!clip) continue;
                source.clip = clip;
                source.volume = volume;
                source.Play();
                playing = true;
                return;
            }

            playing = false;
        }
    }
}
