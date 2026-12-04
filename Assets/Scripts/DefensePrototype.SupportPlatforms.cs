using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float SupportLiftHeight = 0.24f;
        private const float SupportLiftTime = 0.42f;
        private const float SupportArrivalTime = 0.76f;
        private const float SupportArrivalDistance = 1.40f;
        private const float SupportPlatformSpriteHeight = 0.95f;
        private const float SwapLateralTime = 0.40f;
        private const float SwapDepthTime = 0.67f;

        private readonly SpriteRenderer[] supportPlatforms = new SpriteRenderer[2];
        private readonly SpriteRenderer[] supportShadows = new SpriteRenderer[2];
        private readonly SpriteRenderer[] supportSockets = new SpriteRenderer[2];
        private readonly float[] supportLift = new float[2];
        private readonly float[] supportArrival = { -1f, -1f };
        private readonly float[] supportLockFlash = new float[2];
        private Material supportLiftMaterial;
        private MaterialPropertyBlock supportLiftProperties;
        private int swapDock = -1;
        private int pendingUnlockedWeapon = -1;
        private float swapDriveTime = -1f;
        private float swapStartX;

        private bool FormationReady
        {
            get
            {
                if (swapDock >= 0 || deployingWeapon >= 0)
                    return false;

                for (int slot = 0; slot < supportWeapons.Length; slot++)
                    if (WeaponAvailableAt(supportWeapons[slot], Wave) && supportLift[slot] < 1f)
                        return false;

                return true;
            }
        }

        private static float SupportDockX(int slot) => slot == 0 ? -SupportX : SupportX;

        private void PrepareSupportLiftMaterial(Sprite platform)
        {
            Shader shader = Resources.Load<Shader>("DefenseArena/SupportLift");
            if (platform != null && shader != null && shader.isSupported)
            {
                supportLiftMaterial = new Material(shader);
                supportLiftMaterial.SetTexture("_LiftTex", platform.texture);
            }
            supportLiftProperties = new MaterialPropertyBlock();
        }

        private void ResetSupportDocks()
        {
            swapDock = pendingUnlockedWeapon = -1;
            swapDriveTime = -1f;
            for (int slot = 0; slot < supportLift.Length; slot++)
            {
                supportArrival[slot] = -1f;
                supportLift[slot] = supportLockFlash[slot] = 0f;
                UpdateSupportPlatformArt(slot);
            }
        }

        private void BeginSupportArrival(int slot)
        {
            supportArrival[slot] = 0f;
            PlaceWeaponAt(supportWeapons[slot], SupportDockX(slot), SupportY - SupportArrivalDistance);
        }

        private float CannonSupportFireRate => selectedWeapon == SniperWeapon ? 0.60f : 0.80f;

        private float SupportDamageScale(int weapon) => weapon switch
        {
            PrecisionCannon => selectedWeapon == SniperWeapon ? 0.25f : 0.45f,
            MortarWeapon => selectedWeapon == SniperWeapon ? 0.16f : 0.20f,
            _ => selectedWeapon == PrecisionCannon ? 0.25f : 0.40f
        };

        private float WeaponDamageScale(int weapon) => weapon == selectedWeapon ? 1f : SupportDamageScale(weapon);

        private bool SupportCanFire(int weapon)
        {
            if (weapon == selectedWeapon)
                return true;
            int slot = System.Array.IndexOf(supportWeapons, weapon);
            return slot >= 0 && supportLift[slot] >= 1f;
        }

        private float SupportWeaponY(int slot)
        {
            return SupportY + Mathf.SmoothStep(0f, SupportLiftHeight, supportLift[slot]);
        }

        private void UpdateSupportPlatformArt(int slot)
        {
            SpriteRenderer view = supportPlatforms[slot];
            if (view == null)
                return;
            float lift = Mathf.SmoothStep(0f, 1f, supportLift[slot]);
            view.transform.localPosition = new Vector2(SupportDockX(slot), SupportY - 0.38f - SupportLiftHeight * (1f - lift));
            Vector3 scale = view.transform.localScale;
            scale.y = SupportPlatformSpriteHeight / view.sprite.bounds.size.y * Mathf.Lerp(0.24f, 1f, lift);
            view.transform.localScale = scale;
            SetSpriteOpacity(supportShadows[slot], lift * 0.39f);
            if (supportLiftMaterial != null)
            {
                SpriteRenderer socket = supportSockets[slot];
                socket.enabled = lift < 0.42f;
                socket.GetPropertyBlock(supportLiftProperties);
                supportLiftProperties.SetFloat("_Lift", lift);
                socket.SetPropertyBlock(supportLiftProperties);
                view.GetPropertyBlock(supportLiftProperties);
                supportLiftProperties.SetFloat("_Lift", lift);
                supportLiftProperties.SetFloat("_LockFlash", supportLockFlash[slot]);
                view.SetPropertyBlock(supportLiftProperties);
            }
            else
            {
                view.enabled = lift > 0f;
            }
        }

        private void UpdateSupportPlatforms(float delta)
        {
            for (int slot = 0; slot < supportWeapons.Length; slot++)
            {
                if (slot == swapDock)
                    continue;
                int weapon = supportWeapons[slot];
                if (!WeaponAvailableAt(weapon, Wave) || weapon == pendingUnlockedWeapon || IsDeploying(weapon))
                    continue;

                if (supportArrival[slot] >= 0f)
                {
                    if (supportArrival[slot] == 0f)
                        PlayBattleSound(hoverTravelClip, ref nextTravelSound, 0.12f, 0.28f);
                    float elapsed = supportArrival[slot] + delta;
                    supportArrival[slot] = elapsed < SupportArrivalTime ? elapsed : -1f;
                    float travel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (SupportArrivalTime * DockApproachFraction)));
                    PlaceWeaponAt(weapon, SupportDockX(slot), SupportY - SupportArrivalDistance * (1f - travel));
                    continue;
                }

                if (supportLift[slot] < 1f)
                {
                    supportLift[slot] = Mathf.MoveTowards(supportLift[slot], 1f, delta / SupportLiftTime);
                    if (supportLift[slot] >= 1f)
                        supportLockFlash[slot] = 1f;
                    SetWeaponPosition(weapon, SupportDockX(slot));
                    UpdateSupportPlatformArt(slot);
                }
                else if (supportLockFlash[slot] > 0f)
                {
                    supportLockFlash[slot] = Mathf.MoveTowards(supportLockFlash[slot], 0f, delta * 3.2f);
                    UpdateSupportPlatformArt(slot);
                }
            }
        }

        private void PrepareWaveFormation(int unlocked)
        {
            int slot = System.Array.IndexOf(supportWeapons, requestedWeapon);
            if (slot >= 0 && WeaponAvailableAt(requestedWeapon, Wave))
            {
                if (requestedWeapon != unlocked)
                {
                    swapDock = slot;
                    swapStartX = WeaponPosition(selectedWeapon);
                    swapDriveTime = -1f;
                    pendingUnlockedWeapon = unlocked;
                    return;
                }

                ApplyRequestedWeapon();
                BeginSupportArrival(slot);
            }

            if (unlocked >= 0)
                BeginWeaponDeployment(unlocked);
        }

        private bool AdvanceFormationSwap(float delta)
        {
            if (swapDock < 0)
                return false;

            int slot = swapDock;
            float dockX = SupportDockX(slot);
            if (swapDriveTime < 0f)
            {
                supportLift[slot] = Mathf.MoveTowards(supportLift[slot], 0f, delta / SupportLiftTime);
                supportLockFlash[slot] = 0f;
                SetWeaponPosition(supportWeapons[slot], dockX);
                UpdateSupportPlatformArt(slot);
                if (supportLift[slot] > 0f)
                    return true;

                ApplyRequestedWeapon();
                PlaceWeaponAt(selectedWeapon, dockX, SupportY);
                PlaceWeaponAt(supportWeapons[slot], swapStartX, DefaultShotOrigin.y);
                ResetHoverFields();
                swapDriveTime = 0f;
                PlayBattleSound(hoverTravelClip, ref nextTravelSound, 0.10f, 0.32f);
                return true;
            }

            swapDriveTime += delta;
            float lateral = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swapDriveTime / SwapLateralTime));
            float depthAge = swapDriveTime - SwapLateralTime;
            float depth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(depthAge / SwapDepthTime));
            PlaceWeaponAt(selectedWeapon, Mathf.Lerp(dockX, 0f, lateral), Mathf.Lerp(SupportY, DefaultShotOrigin.y, depth));
            PlaceWeaponAt(supportWeapons[slot], Mathf.Lerp(swapStartX, dockX, lateral), Mathf.Lerp(DefaultShotOrigin.y, SupportY, depth));
            UpdateWeaponMarker();
            if (depthAge < SwapDepthTime)
                return true;

            swapDock = -1;
            swapDriveTime = -1f;
            int unlocked = pendingUnlockedWeapon;
            pendingUnlockedWeapon = -1;
            if (unlocked >= 0)
                BeginWeaponDeployment(unlocked);
            RefreshWeaponUnlocks();
            return true;
        }

    }
}
