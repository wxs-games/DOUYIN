using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private AudioSource musicSource;
        private AudioClip preparationLoop;
        private AudioClip battleLoop;
        private bool musicPaused;

        private void PrepareMusic()
        {
            preparationLoop = Resources.Load<AudioClip>("DefenseAudio/PreparationLoop");
            battleLoop = Resources.Load<AudioClip>("DefenseAudio/BattleLoop");
            if (preparationLoop == null && battleLoop == null)
                return;

            if (arenaCamera.GetComponent<AudioListener>() == null)
                arenaCamera.gameObject.AddComponent<AudioListener>();

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
        }

        private void UpdateMusic()
        {
            if (musicSource == null)
                return;

            AudioClip desired = state == RunState.Ready ? preparationLoop :
                state == RunState.Won || state == RunState.Lost ? null : battleLoop;
            bool pause = rewardAd != RewardAd.None || state == RunState.Paused;
            if (musicSource.clip != desired)
            {
                musicSource.Stop();
                musicSource.clip = desired;
                musicSource.volume = desired == preparationLoop ? 0.30f : 0.24f;
                musicPaused = false;
                if (desired != null && !pause)
                    musicSource.Play();
                return;
            }

            if (desired == null)
                return;

            if (pause)
            {
                if (musicSource.isPlaying)
                {
                    musicSource.Pause();
                    musicPaused = true;
                }

                return;
            }

            if (musicPaused)
            {
                musicSource.UnPause();
                musicPaused = false;
            }
            else if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }
    }
}
