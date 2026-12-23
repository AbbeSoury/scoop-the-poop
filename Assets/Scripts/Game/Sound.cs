using System;
using ScoopThePoop.Core;
using UnityEngine;

namespace ScoopThePoop
{
    /// <summary>Joue les sons calculés au lancement.</summary>
    sealed class Sound : MonoBehaviour
    {
        AudioSource fx, music;
        AudioClip[] clips;
        float[] last;

        public bool MusicOn { get => music.volume > 0; set { music.volume = value ? .45f : 0; PlayerPrefs.SetInt("scoop.music", value ? 1 : 0); } }

        void Awake()
        {
            fx = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            fx.playOnAwake = music.playOnAwake = false;
            var all = (Sfx[])Enum.GetValues(typeof(Sfx));
            clips = new AudioClip[all.Length];
            last = new float[all.Length];
            foreach (var s in all) clips[(int)s] = Clip(s.ToString(), SoundBank.Make(s));
            music.clip = Clip("Musique", SoundBank.Music());
            music.loop = true;
            music.volume = PlayerPrefs.GetInt("scoop.music", 1) == 1 ? .45f : 0;
            music.Play();
        }

        static AudioClip Clip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, SoundBank.Rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>gap : temps minimal entre deux lectures du même son.</summary>
        public void Play(Sfx s, float gap = 0, float volume = .8f)
        {
            float now = Time.unscaledTime;
            if (gap > 0 && now - last[(int)s] < gap) return;
            last[(int)s] = now;
            fx.pitch = 1;
            fx.PlayOneShot(clips[(int)s], volume);
        }
    }
}
