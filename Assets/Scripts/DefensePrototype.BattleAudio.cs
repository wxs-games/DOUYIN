using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private AudioSource battleAudio;
        private AudioClip turretShotClip;
        private AudioClip metalImpactClip;
        private AudioClip burstImpactClip;
        private AudioClip heavyImpactClip;
        private AudioClip frostImpactClip;
        private AudioClip enemyDestroyedClip;
        private AudioClip gateBrokenClip;
        private float nextShotSound;
        private float nextHitSound;
        private float nextBurstSound;
        private float nextDestructionSound;
        private float nextGateBrokenSound;

        private void PrepareBattleAudio()
        {
            turretShotClip = Resources.Load<AudioClip>("DefenseArena/PrecisionLaunch") ??
                Resources.Load<AudioClip>("DefenseArena/EmplacementShot") ??
                Resources.Load<AudioClip>("DefenseAudio/CelTurretShot") ?? Resources.Load<AudioClip>("DefenseAudio/TurretShot");
            metalImpactClip = Resources.Load<AudioClip>("DefenseAudio/MetalImpact");
            burstImpactClip = Resources.Load<AudioClip>("DefenseAudio/BurstImpact");
            heavyImpactClip = Resources.Load<AudioClip>("DefenseAudio/HeavyImpact");
            frostImpactClip = Resources.Load<AudioClip>("DefenseAudio/FrostImpact");
            enemyDestroyedClip = Resources.Load<AudioClip>("DefenseAudio/EnemyDestroyed");
            gateBrokenClip = Resources.Load<AudioClip>("DefenseArena/BlastWallBreak") ??
                Resources.Load<AudioClip>("DefenseAudio/GateBroken");

            if (turretShotClip == null && metalImpactClip == null && burstImpactClip == null &&
                heavyImpactClip == null && frostImpactClip == null && enemyDestroyedClip == null && gateBrokenClip == null)
                return;

            if (arenaCamera.GetComponent<AudioListener>() == null)
                arenaCamera.gameObject.AddComponent<AudioListener>();

            battleAudio = gameObject.AddComponent<AudioSource>();
            battleAudio.playOnAwake = false;
            battleAudio.spatialBlend = 0f;
        }

        private void ResetBattleAudio()
        {
            if (battleAudio != null)
                battleAudio.Stop();

            nextShotSound = 0f;
            nextShellFlightSound = 0f;
            nextHitSound = 0f;
            nextBurstSound = 0f;
            nextDestructionSound = 0f;
            nextGateBrokenSound = 0f;
        }

        private void PlayBattleSound(AudioClip clip, ref float nextTime, float minimumGap, float volume)
        {
            float now = Time.unscaledTime;
            if (battleAudio == null || clip == null || now < nextTime)
                return;

            nextTime = now + minimumGap;
            battleAudio.PlayOneShot(clip, volume);
        }
    }
}
