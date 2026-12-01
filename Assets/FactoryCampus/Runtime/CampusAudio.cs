using System.Collections.Generic;
using UnityEngine;

namespace FactorySafety.Campus
{
    internal sealed class CampusAudio : MonoBehaviour
    {
        static CampusAudio current;
        AudioSource feedback;
        readonly Dictionary<string, AudioClip> clips = new();

        public static void Install(Camera camera)
        {
            if (current != null) return;
            current = camera.gameObject.AddComponent<CampusAudio>();
            current.feedback = camera.gameObject.AddComponent<AudioSource>();
            current.feedback.playOnAwake = false;
            current.feedback.spatialBlend = 0;
            if (camera.GetComponent<AudioListener>() == null && FindAnyObjectByType<AudioListener>() == null)
                camera.gameObject.AddComponent<AudioListener>();
        }

        static AudioClip Clip(string cue)
        {
            if (current == null) return null;
            if (!current.clips.TryGetValue(cue, out var clip))
            {
                clip = Resources.Load<AudioClip>("CampusAudio/" + cue);
                current.clips.Add(cue, clip);
            }
            return clip;
        }

        public static void Play(string cue, float volume = .5f)
        {
            var clip = Clip(cue);
            if (clip != null) current.feedback.PlayOneShot(clip, volume);
        }

        public static void At(AudioSource source, string cue, float volume = .6f)
        {
            var clip = Clip(cue);
            if (clip != null && source != null) source.PlayOneShot(clip, volume);
        }

        public static AudioSource Spatial(GameObject owner, float range)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1;
            source.maxDistance = range;
            return source;
        }
    }
}
