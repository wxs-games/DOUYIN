using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private AudioSource battleAudio;
        private AudioSource mortarChargeAudio;
        private AudioClip mortarChargeClip;
        private AudioClip mortarChargeReadyClip;
        private AudioSource mortarReloadAudio;
        private AudioClip mortarReloadClip;

        private void StartMortarReloadSound()
        {
            if (mortarReloadAudio == null || mortarReloadClip == null)
                return;
            mortarReloadAudio.Stop();
            mortarReloadAudio.clip = mortarReloadClip;
            mortarReloadAudio.pitch = Mathf.Clamp(mortarReloadClip.length / Mathf.Max(0.05f, mortarDelay), 0.1f, 3f);
            mortarReloadAudio.volume = WeaponSoundVolume(MortarWeapon, 0.72f);
            mortarReloadAudio.Play();
        }

        private void UpdateMortarReloadSound()
        {
            if (mortarReloadAudio == null || mortarReloadAudio.clip == null)
                return;
            if (state != RunState.Fighting)
            {
                mortarReloadAudio.Pause();
                return;
            }
            if (mortarDelay <= 0f)
            {
                mortarReloadAudio.Stop();
                return;
            }
            mortarReloadAudio.UnPause();
            mortarReloadAudio.volume = WeaponSoundVolume(MortarWeapon, 0.72f);
            float remaining = mortarReloadAudio.clip.length - mortarReloadAudio.time;
            mortarReloadAudio.pitch = Mathf.Clamp(remaining / Mathf.Max(0.05f, mortarDelay), 0.1f, 3f);
        }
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

        private float WeaponSoundVolume(int weapon, float volume) =>
            selectedWeapon == weapon ? Mathf.Min(1f, volume * 1.3f) : volume * 0.22f;

        private void StartMortarChargeSound()
        {
            if (mortarChargeAudio == null || mortarChargeClip == null)
                return;
            mortarChargeAudio.Stop();
            mortarChargeAudio.clip = mortarChargeClip;
            mortarChargeAudio.loop = true;
            mortarChargeAudio.Play();
        }

        private void PrepareBattleAudio()
        {
            mortarReloadClip = Resources.Load<AudioClip>("DefenseArena/MortarReload");
            mortarReloadAudio = gameObject.AddComponent<AudioSource>();
            mortarReloadAudio.playOnAwake = false;
            mortarReloadAudio.spatialBlend = 0f;
            mortarReloadAudio.priority = 48;
            mortarChargeClip = Resources.Load<AudioClip>("DefenseArena/MortarCharge");
            mortarChargeReadyClip = Resources.Load<AudioClip>("DefenseArena/MortarChargeReady");
            mortarChargeAudio = gameObject.AddComponent<AudioSource>();
            mortarChargeAudio.playOnAwake = false;
            mortarChargeAudio.spatialBlend = 0f;
            mortarChargeAudio.volume = 1f;
            mortarChargeAudio.priority = 32;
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
            if (mortarReloadAudio != null)
                mortarReloadAudio.Stop();
            if (mortarChargeAudio != null)
            {
                mortarChargeAudio.Stop();
                mortarChargeAudio.loop = false;
            }
            if (battleAudio != null)
                battleAudio.Stop();

            nextShotSound = 0f;
            nextShellFlightSound = 0f;
            nextHitSound = 0f;
            nextSniperImpactSound = 0f;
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
