using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private enum UiSound { Click, Back, UpgradeOffer, UpgradeConfirm, Defeat, Victory }

        private AudioSource uiAudio;
        private AudioClip[] uiSoundClips;

        private void PrepareUiAudio()
        {
            uiSoundClips = new[]
            {
                Resources.Load<AudioClip>("DefenseAudio/UiClick"),
                Resources.Load<AudioClip>("DefenseAudio/UiBack"),
                Resources.Load<AudioClip>("DefenseAudio/UiUpgradeOffer"),
                Resources.Load<AudioClip>("DefenseAudio/UiUpgradeConfirm"),
                Resources.Load<AudioClip>("DefenseAudio/UiDefeat"),
                Resources.Load<AudioClip>("DefenseAudio/UiVictory")
            };
            if (System.Array.TrueForAll(uiSoundClips, clip => clip == null))
                return;

            if (arenaCamera.GetComponent<AudioListener>() == null)
                arenaCamera.gameObject.AddComponent<AudioListener>();

            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
        }

        private void PlayUiSound(UiSound sound)
        {
            if (uiAudio == null)
                return;

            AudioClip clip = uiSoundClips[(int)sound];
            if (clip != null)
                uiAudio.PlayOneShot(clip, sound == UiSound.Defeat ? 0.45f : 0.35f);
        }
    }
}
