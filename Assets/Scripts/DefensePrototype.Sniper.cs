using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int PrecisionCannon = 0;
        private const int MortarWeapon = 1;
        private const int SniperWeapon = 2;
        private const float SniperChargeTime = 0.62f;
        private const float SniperRange = 12f;
        private const float SniperFullChargeMargin = 0.46f;
        private const float SniperFullChargeBossMultiplier = 1.30f;
        private const float SniperMinHold = 0.16f;
        private const float SniperReloadTime = 1f;
        private bool UsesShortSniperCycle => (IsOpeningWave || IsSecondStage) && selectedWeapon == SniperWeapon;
        private float SniperAimDuration => (UsesShortSniperCycle ? 0.42f : SniperChargeTime) /
            (1f + 0.20f * Mathf.Min(UpgradeRank(Upgrade.SniperFocus, SniperWeapon), 5));
        private float SniperReloadDuration => (UsesShortSniperCycle ? 0.60f : SniperReloadTime) /
            (1f + 0.12f * Mathf.Min(UpgradeRank(Upgrade.SniperReload, SniperWeapon), 5) +
            0.24f * UpgradeRank(Upgrade.Rate, SniperWeapon));
        private const float SniperMaxSpread = 12f;
        private const float SniperFireFrameRate = 24f;
        private const float SniperBoltDelay = 0.27f;
        private const float SniperSupportInterval = 3.8f;
        private static readonly Vector2 SniperDeckOffset = Vector2.down * (0.68f * FormationArtScale);
        private static readonly Vector2 SniperPivotOffset = Vector2.down * (0.55f * FormationArtScale);

        private SpriteRenderer sniperCarriage;
        private SpriteRenderer sniperDeck;
        private SpriteRenderer sniperAimLine;
        private SpriteRenderer sniperChargeBand;
        private SpriteRenderer sniperTwinAimLine;
        private SpriteRenderer sniperAimLeft;
        private SpriteRenderer sniperAimRight;
        private SpriteRenderer sniperTracer;
        private SpriteRenderer sniperTracerBand;
        private SpriteRenderer sniperTwinTracer;
        private SpriteRenderer sniperReticle;
        private Sprite sniperReticleArt;
        private SpriteRenderer sniperOrbView;
        private Sprite[] sniperOrbFrames;
        private Sprite[] sniperFlashFrames;
        private Sprite[] sniperFireFrames;
        private Sprite[] sniperReloadFrames;
        private Sprite sniperIdleArt;
        private AudioClip sniperShotClip;
        private AudioClip sniperChargeClip;
        private AudioClip sniperLoadClip;
        private float sniperHeld;
        private float sniperCooldown;
        private const float SniperTracerDuration = 0.11f;
        private float sniperTracerAge;
        private Vector2 sniperTracerStart;
        private Vector2 sniperTracerEnd;
        private float sniperTracerWidth;
        private bool sniperChargedTracer;
        private Vector2 sniperTwinTracerOffset;
        private float nextSniperSound;
        private float nextSniperImpactSound;
        private float nextSniperChargeSound;
        private float nextSniperLoadSound;
        private bool sniperAiming;
        private bool sniperChargeCue;
        private Vector2 sniperAimPoint;
        private float sniperX;
        private float sniperY;
        private float sniperSupportDelay;
        private float sniperRecoil;
        private Vector2 sniperFacing = Vector2.up;

        private bool MortarAvailable => WeaponAvailableAt(MortarWeapon, Wave);
        private bool SniperAvailable => WeaponAvailableAt(SniperWeapon, Wave);
        private Vector2 SniperOrigin => new Vector2(sniperX, sniperY);
        private Vector2 SniperPivot => SniperOrigin + SniperPivotOffset;
        private Vector2 SniperForwardAim => new Vector2(sniperX, GateY + 0.65f);
        private Vector2 SniperDeploymentOffset => IsDeploying(SniperWeapon)
            ? Vector2.up * weaponDeploymentOffset : Vector2.zero;

        private void PrepareSniper()
        {
            Sprite art = Resources.Load<Sprite>("DefenseArena/TrackedSniperScout") ?? square;
            sniperIdleArt = art;
            Sprite deck = Resources.Load<Sprite>("DefenseArena/TrackedSniperDeck") ?? square;
            sniperDeck = Shape("Sniper hover deck", deck, SniperOrigin + SniperDeckOffset,
                new Vector2(1.04f / deck.bounds.size.x, 0.55f / deck.bounds.size.y) * FormationArtScale, Color.white, 6);
            sniperCarriage = Shape("Sniper scout", art, SniperOrigin,
                Vector2.one * (1.66f * FormationArtScale / art.bounds.size.y), Color.white, 8);
            sniperAimLine = Shape("Sniper aim line", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperChargeBand = Shape("Sniper charged aim band", square, SniperOrigin, Vector2.one, Violet, 9);
            sniperTwinAimLine = Shape("Sniper twin aim line", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperAimLeft = Shape("Sniper spread left", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperAimRight = Shape("Sniper spread right", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperTracer = Shape("Sniper tracer", square, SniperOrigin, Vector2.one, Color.white, 11);
            sniperTracerBand = Shape("Sniper charged tracer band", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperTwinTracer = Shape("Sniper twin tracer", square, SniperOrigin, Vector2.one, Color.white, 11);
            sniperReticleArt = MakeSniperReticle();
            sniperReticle = Shape("Sniper aim marker", sniperReticleArt, SniperOrigin, Vector2.one, Violet, 11);
            sniperOrbFrames = LoadSniperFrames("SniperOrb");
            sniperFlashFrames = LoadSniperFrames("SniperFlash");
            sniperFireFrames = LoadSniperFrames("TrackedSniperFire");
            sniperReloadFrames = LoadSniperFrames("TrackedSniperReload");
            sniperOrbView = Shape("Sniper charged orb", square, SniperOrigin, Vector2.one * 0.39f, Color.white, 10);
            sniperShotClip = Resources.Load<AudioClip>("DefenseArena/TrackedSniperReport") ??
                Resources.Load<AudioClip>("DefenseArena/SniperDischarge") ??
                Resources.Load<AudioClip>("DefenseArena/PrecisionLaunch");
            sniperChargeClip = Resources.Load<AudioClip>("DefenseArena/TrackedSniperAimFoley") ??
                Resources.Load<AudioClip>("DefenseArena/SniperCharge");
            sniperLoadClip = Resources.Load<AudioClip>("DefenseArena/TrackedSniperReloadCue") ??
                Resources.Load<AudioClip>("DefenseArena/TrackedSniperBolt") ??
                Resources.Load<AudioClip>("DefenseArena/SniperLoadClick");
        }

        private static Sprite[] LoadSniperFrames(string folder)
        {
            Sprite[] frames = Resources.LoadAll<Sprite>("DefenseArena/" + folder);
            System.Array.Sort(frames, (left, right) => string.CompareOrdinal(left.name, right.name));
            return frames;
        }

        private void ResetSniper()
        {
            sniperX = 0f;
            sniperSupportDelay = 0.35f;
            sniperRecoil = 0f;
            sniperCooldown = 0f;
            nextSniperSound = 0f;
            nextSniperChargeSound = 0f;
            nextSniperLoadSound = 0f;
            sniperTracerAge = 0f;
            sniperTracer.enabled = false;
            sniperTracerBand.enabled = false;
            sniperChargedTracer = false;
            sniperTwinTracer.enabled = false;
            CancelSniperAim();
        }

        private void RefreshWeaponUnlocks()
        {
            bool cannonVisible = WeaponAvailableAt(PrecisionCannon, Wave) && pendingUnlockedWeapon != PrecisionCannon;
            if (heavyTravelArt != null)
                heavyTravelArt.enabled = cannonVisible;
            if (platformShadow != null)
                platformShadow.gameObject.SetActive(cannonVisible);
            mortarMount.gameObject.SetActive(MortarAvailable && pendingUnlockedWeapon != MortarWeapon);
            UpdateSniperArt();
        }

        private void UpdateSniperArt()
        {
            bool visible = SniperAvailable && pendingUnlockedWeapon != SniperWeapon &&
                !(IsDeploying(SniperWeapon) && IsWeaponReveal);
            sniperCarriage.enabled = visible;
            sniperDeck.enabled = visible;
            int frame = (int)((SniperReloadDuration - sniperCooldown) * SniperFireFrameRate);
            sniperCarriage.sprite = sniperCooldown > 0f && frame < sniperFireFrames.Length
                ? sniperFireFrames[frame] : sniperIdleArt;
            Vector2 hover = Vector2.up * HoverBodyOffset(SniperWeapon);
            sniperDeck.transform.localPosition = SniperOrigin + SniperDeckOffset + SniperDeploymentOffset + hover;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, sniperFacing);
            sniperCarriage.transform.localRotation = rotation;
            sniperCarriage.transform.localPosition = SniperPivot + SniperDeploymentOffset + hover +
                sniperFacing * ((0.63f - sniperRecoil) * FormationArtScale);
            if (sniperCooldown > 0f && frame >= sniperFireFrames.Length)
            {
                float reload = SniperReloadDuration - sniperCooldown;
                if (sniperReloadFrames.Length > 0)
                {
                    float firstReloadFrame = sniperFireFrames.Length / SniperFireFrameRate;
                    float progress = Mathf.InverseLerp(firstReloadFrame, SniperReloadDuration, reload);
                    int reloadFrame = Mathf.Min((int)(progress * sniperReloadFrames.Length), sniperReloadFrames.Length - 1);
                    sniperCarriage.sprite = sniperReloadFrames[reloadFrame];
                    return;
                }
                float pose = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.21f, 0.48f, reload)) *
                    (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.96f, reload)));
                sniperCarriage.transform.localRotation *= Quaternion.Euler(0f, 0f, -11f * pose);
                sniperCarriage.transform.localPosition += Vector3.down * (0.10f * pose);
            }
        }

        private void BeginSniperAim(Vector2 world)
        {
            if (selectedWeapon != SniperWeapon || !SniperAvailable || IsDeploying(SniperWeapon))
                return;
            sniperHeld = 0f;
            sniperChargeCue = false;
            sniperAimPoint = world;
            sniperAiming = sniperCooldown <= 0f;
        }

        private void CancelSniperAim()
        {
            sniperAiming = false;
            sniperAimLine.enabled = false;
            sniperChargeBand.enabled = false;
            sniperTwinAimLine.enabled = false;
            sniperAimLeft.enabled = sniperAimRight.enabled = false;
            sniperReticle.enabled = false;
            sniperOrbView.enabled = false;
            if (sniperCooldown <= 0f || sniperRecoil <= 0f)
                sniperFacing = Vector2.up;
            UpdateSniperArt();
        }

        private void UpdateSniper(float delta)
        {
            float previousCooldown = sniperCooldown;
            sniperCooldown = Mathf.Max(0f, sniperCooldown - delta);
            if (previousCooldown > 0f && sniperCooldown <= 0f && dragPointer != NoPointer && dragSniperAim)
                BeginSniperAim(sniperAimPoint);
            if (previousCooldown > SniperReloadDuration - SniperBoltDelay &&
                sniperCooldown <= SniperReloadDuration - SniperBoltDelay)
                PlayBattleSound(sniperLoadClip, ref nextSniperLoadSound, 0.35f, WeaponSoundVolume(SniperWeapon, 0.34f));
            sniperTracerAge = Mathf.Max(0f, sniperTracerAge - delta);
            sniperTracer.enabled = sniperTracerAge > 0f;
            sniperTracerBand.enabled = sniperTracer.enabled && sniperChargedTracer;
            sniperTwinTracer.enabled = sniperTracer.enabled && sniperTwinTracerOffset != Vector2.zero;
            if (sniperTracer.enabled)
            {
                float remaining = sniperTracerAge / SniperTracerDuration;
                Vector2 tail = Vector2.Lerp(sniperTracerEnd, sniperTracerStart, remaining * remaining);
                Color tracer = Color.Lerp(WeaponAccent[SniperWeapon], Color.white, remaining * 0.65f);
                tracer.a = remaining;
                float width = sniperTracerWidth * Mathf.Lerp(0.35f, 1f, remaining);
                DrawSniperLine(sniperTracer, tail, sniperTracerEnd, width, tracer);
                if (sniperTracerBand.enabled)
                    DrawSniperLine(sniperTracerBand, tail, sniperTracerEnd, SniperFullChargeMargin * 2f,
                        WithOpacity(tracer, remaining * 0.32f));
                if (sniperTwinTracer.enabled)
                    DrawSniperLine(sniperTwinTracer, tail + sniperTwinTracerOffset, sniperTracerEnd + sniperTwinTracerOffset,
                        width * 0.75f, tracer);
            }
            sniperRecoil = Mathf.MoveTowards(sniperRecoil, 0f, 2.6f * delta);
            if (!sniperAiming)
            {
                if (sniperRecoil <= 0f &&
                    SniperReloadDuration - sniperCooldown >= sniperFireFrames.Length / SniperFireFrameRate)
                    sniperFacing = Vector2.up;
                UpdateSniperArt();
                return;
            }

            if (!TrySniperDirection(out Vector2 direction))
            {
                sniperAimLine.enabled = false;
                sniperChargeBand.enabled = false;
                sniperTwinAimLine.enabled = false;
                sniperAimLeft.enabled = sniperAimRight.enabled = false;
                sniperReticle.enabled = false;
                sniperOrbView.enabled = false;
                sniperFacing = Vector2.up;
                UpdateSniperArt();
                return;
            }

            sniperHeld += Mathf.Max(0f, delta - previousCooldown);
            if (!sniperChargeCue)
            {
                sniperChargeCue = true;
                PlayBattleSound(sniperChargeClip, ref nextSniperChargeSound, 0.35f, 0.38f);
            }
            Vector2 end = SniperPivot + direction * SniperRange;
            sniperFacing = direction;
            UpdateSniperArt();
            float charge = Mathf.Clamp01(sniperHeld / SniperAimDuration);
            bool fullyCharged = charge >= 1f;
            Enemy target = FindSniperTarget(SniperPivot, end, fullyCharged ? SniperFullChargeMargin : 0f);
            bool counterAim = false;
            if (fullyCharged)
            {
                foreach (Enemy enemy in enemies)
                {
                    if (!CanWeakenSlam(enemy) || !TrySniperIntersection(enemy, SniperPivot, direction, SniperRange, out _))
                        continue;
                    target = enemy;
                    counterAim = HitsSlamWeakPoint(enemy, SniperPivot, direction);
                    break;
                }
            }
            bool showWeakPoint = target != null && IsGuardedStageBoss(target) && CanWeakenSlam(target);
            Vector2 marker = showWeakPoint ? BossGuardWeakPoint(target) :
                target != null ? SniperTargetCenter(target) : sniperAimPoint;
            UpdateSniperChargeArt(direction, charge);
            Color aim = counterAim ? Amber : WeaponAccent[SniperWeapon];
            aim.a = 0.54f + charge * 0.32f;
            DrawSniperLine(sniperAimLine, SniperMuzzle(direction), end, 0.020f + charge * 0.012f, aim);
            sniperChargeBand.enabled = fullyCharged;
            if (fullyCharged)
                DrawSniperLine(sniperChargeBand, SniperMuzzle(direction), end, SniperFullChargeMargin * 2f,
                    WithOpacity(aim, 0.20f));
            sniperTwinAimLine.enabled = UpgradeRank(Upgrade.Twin, SniperWeapon) > 0;
            if (sniperTwinAimLine.enabled)
            {
                Vector2 offset = SniperTwinOffset(direction);
                DrawSniperLine(sniperTwinAimLine, SniperMuzzle(direction) + offset, end + offset, 0.018f, aim);
            }
            float spread = SniperSpread(charge);
            sniperAimLeft.enabled = sniperAimRight.enabled = spread > 0.01f;
            if (sniperAimLeft.enabled)
            {
                Vector2 muzzle = SniperMuzzle(direction);
                Color edge = Color.Lerp(WeaponAccent[SniperWeapon], Color.white, 0.16f);
                edge.a = 0.70f;
                DrawSniperLine(sniperAimLeft, muzzle, muzzle + (Vector2)(Quaternion.Euler(0f, 0f, spread) * direction) * SniperRange, 0.025f, edge);
                DrawSniperLine(sniperAimRight, muzzle, muzzle + (Vector2)(Quaternion.Euler(0f, 0f, -spread) * direction) * SniperRange, 0.025f, edge);
            }
            sniperReticle.enabled = true;
            sniperReticle.transform.localPosition = marker;
            float readyFlash = fullyCharged ? 1f - Mathf.Clamp01((sniperHeld - SniperAimDuration) / 0.16f) : 0f;
            sniperReticle.transform.localScale = Vector3.one * (Mathf.Lerp(0.44f, 0.34f, charge) + 0.08f * readyFlash);
            Color reticleColor = counterAim || !showWeakPoint && target != null && fullyCharged
                ? Amber : WeaponAccent[SniperWeapon];
            sniperReticle.color = Color.Lerp(reticleColor, Color.white, readyFlash);
        }

        private static float SniperSpread(float charge) => SniperMaxSpread * (1f - charge);

        private static Sprite MakeSniperReticle()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var offset = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f);
                float ring = 2f - Mathf.Abs(offset.magnitude - 14f);
                float nearAxis = Mathf.Min(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
                float alongAxis = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
                float tick = alongAxis >= 11f && alongAxis <= 22f ? 2f - nearAxis : 0f;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(Mathf.Max(ring, tick))));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Vector2 SniperMuzzle(Vector2 direction)
        {
            return SniperPivot + direction * (1.43f * FormationArtScale) + Vector2.up * HoverBodyOffset(SniperWeapon);
        }

        private void UpdateSniperChargeArt(Vector2 direction, float charge)
        {
            sniperOrbView.enabled = charge >= 1f && sniperOrbFrames.Length > 0;
            if (sniperOrbView.enabled)
            {
                sniperOrbView.sprite = LoopFrame(sniperOrbFrames, sniperHeld);
                sniperOrbView.transform.localPosition = SniperMuzzle(direction);
                sniperOrbView.transform.localRotation = sniperCarriage.transform.localRotation;
            }
        }

        private bool TrySniperDirection(out Vector2 direction)
        {
            Vector2 aim = sniperAimPoint - SniperOrigin;
            direction = Vector2.zero;
            if (aim.y < 0.60f || aim.sqrMagnitude < 1.2f)
                return false;
            direction = (sniperAimPoint - SniperPivot).normalized;
            return true;
        }

        private void ReleaseSniperAim()
        {
            if (!sniperAiming)
                return;
            bool firing = sniperHeld >= SniperMinHold && TrySniperDirection(out _);
            CancelSniperAim();
            if (!firing || !TrySniperDirection(out Vector2 direction))
                return;

            float charge = Mathf.Clamp01(sniperHeld / SniperAimDuration);
            float spread = SniperSpread(charge);
            Vector2 shotDirection = spread > 0f ? Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction : direction;
            FireSniper(shotDirection, charge);
        }

        private void AdvanceSniperSupport(float delta)
        {
            if (!SniperAvailable || selectedWeapon == SniperWeapon || IsDeploying(SniperWeapon) || !SupportCanFire(SniperWeapon))
                return;

            sniperSupportDelay = Mathf.Max(0f, sniperSupportDelay - delta);
            if (sniperSupportDelay > 0f || sniperCooldown > 0f)
                return;

            Enemy best = null;
            float bestScore = float.NegativeInfinity;
            foreach (Enemy enemy in enemies)
            {
                Vector2 target = SniperTargetCenter(enemy);
                Vector2 offset = target - SniperPivot;
                if (enemy.Health <= 0f || enemy.Type == EnemyType.BuildCarrier || target.y > PortraitCameraSize - 1f ||
                    offset.y < 0.8f || offset.sqrMagnitude > SniperRange * SniperRange)
                    continue;
                float score = (IsLargeEnemy(enemy.Type) ? 5f : 0f) - offset.magnitude;
                if (score > bestScore)
                {
                    best = enemy;
                    bestScore = score;
                }
            }

            if (best == null)
                return;

            float interval = selectedWeapon == PrecisionCannon ? 5.5f : SniperSupportInterval;
            sniperSupportDelay = interval / (1f + 0.24f * UpgradeRank(Upgrade.Rate, SniperWeapon));
            FireSniper((SniperTargetCenter(best) - SniperPivot).normalized, 1f);
        }

        private void FireSniper(Vector2 direction, float charge)
        {
#if UNITY_EDITOR
            CountTraceShot(SniperWeapon);
            if (selectedWeapon == SniperWeapon)
                campaignAudit?.CountProfilePointerShot(SniperWeapon, direction, charge >= 1f);
#endif
            sniperCooldown = SniperReloadDuration;
            sniperFacing = direction;
            sniperRecoil = 0.38f;
            UpdateSniperArt();
            Vector2 start = SniperPivot;
            Vector2 end = start + direction * SniperRange;
            int twinRank = UpgradeRank(Upgrade.Twin, SniperWeapon);
            Vector2 twinOffset = twinRank > 0 ? SniperTwinOffset(direction) : Vector2.zero;
            float twinDamage = twinRank > 0 ? TwinShotMultiplier(twinRank) : 0f;
            float baseDamage = Mathf.Lerp(65f, 145f, charge) + 8f * UpgradeRank(Upgrade.Power, SniperWeapon) +
                5f * UpgradeRank(Upgrade.Mortar, SniperWeapon);
            int chill = UpgradeRank(Upgrade.Chill, SniperWeapon);
            int stagger = Mathf.Min(UpgradeRank(Upgrade.SniperStagger, SniperWeapon), 5);
            bool manual = selectedWeapon == SniperWeapon;
            bool fullyCharged = manual && charge >= 1f;
            bool quickShot = manual && !fullyCharged;
            Enemy quickTarget = quickShot ? FindSniperTarget(start, end, 0f) : null;
            Enemy quickTwinTarget = quickShot && twinRank > 0
                ? FindSniperTarget(start + twinOffset, end + twinOffset, 0f)
                : null;
            float damageScale = WeaponDamageScale(SniperWeapon);
            int hitCount = 0;
            foreach (Enemy target in enemies)
            {
                bool primary = quickShot ? target == quickTarget :
                    TrySniperIntersection(target, start, direction, SniperRange, out _,
                        fullyCharged ? SniperFullChargeMargin : 0f);
                bool secondary = twinRank > 0 &&
                    (quickShot ? target == quickTwinTarget :
                        TrySniperIntersection(target, start + twinOffset, direction, SniperRange, out _));
                if (!primary && !secondary)
                    continue;

                bool boss = target.Type == EnemyType.Boss || target.Type == EnemyType.Colossus;
                float damage = target.Health;
                if (!fullyCharged || boss || target.Type == EnemyType.BuildCarrier)
                {
                    damage = boss ? baseDamage * 3f *
                        (1f + 0.17f * Mathf.Min(UpgradeRank(Upgrade.SniperHunter, SniperWeapon), 6)) : baseDamage;
                    if (target.Health <= target.MaxHealth * 0.30f)
                        damage *= 1f + 0.25f * Mathf.Min(UpgradeRank(Upgrade.SniperFinish, SniperWeapon), 6);
                    float primaryScale = fullyCharged && boss ? SniperFullChargeBossMultiplier : 1f;
                    if (fullyCharged && target.Type == EnemyType.BuildCarrier)
                        primaryScale = 1.25f;
                    damage *= (primary ? primaryScale : 0f) + (secondary ? twinDamage : 0f);
                }

                if (fullyCharged && primary && CanWeakenSlam(target) &&
                    TrySniperIntersection(target, start, direction, SniperRange, out _) &&
                    HitsSlamWeakPoint(target, start, direction))
                {
                    TryBreakBossGuard(target);
                    target.SlamWeakened = true;
                }
                DamageEnemy(target, damage * damageScale, chill, direction, 1f + stagger * 0.13f);
                target.SlowTime = Mathf.Max(target.SlowTime, stagger * 0.22f);
                if (hitCount++ < 4 || boss)
                {
                    Vector2 impact = SniperTargetCenter(target);
                    PlayBattleEffect(heavyShotEffect, impact, Mathf.Clamp(target.Size * 0.8f, 0.92f, 1.8f), 42f,
                        waitForWaveEnd: true);
                    PlayImpactSparks(impact, direction, 1.35f, WeaponAccent[SniperWeapon], boss ? 6 : 2);
                }
            }
            if (hitCount > 0)
            {
                PlayBattleSound(heavyImpactClip ?? metalImpactClip, ref nextSniperImpactSound, 0.10f, WeaponSoundVolume(SniperWeapon, 0.62f));
                RemoveDefeatedEnemies();
            }
            Vector2 muzzle = SniperMuzzle(direction);
            PlayBattleEffect(sniperFlashFrames, muzzle, 0.95f + charge * 0.32f, 32f);
            if (Vector2.Dot(end - muzzle, direction) > 0f)
            {
                sniperTracerStart = muzzle;
                sniperTracerEnd = end;
                sniperTracerWidth = 0.045f + charge * 0.025f;
                sniperTracerAge = SniperTracerDuration;
                sniperChargedTracer = fullyCharged;
                sniperTwinTracerOffset = twinOffset;
                DrawSniperLine(sniperTracer, muzzle, end, sniperTracerWidth, Color.white);
                sniperTracerBand.enabled = fullyCharged;
                if (fullyCharged)
                    DrawSniperLine(sniperTracerBand, muzzle, end, SniperFullChargeMargin * 2f,
                        WithOpacity(WeaponAccent[SniperWeapon], 0.35f));
                sniperTwinTracer.enabled = twinRank > 0;
                if (sniperTwinTracer.enabled)
                    DrawSniperLine(sniperTwinTracer, muzzle + twinOffset, end + twinOffset,
                        sniperTracerWidth * 0.75f, Color.white);
            }
            if (selectedWeapon == SniperWeapon)
                KickImpactCamera(-direction, hitCount > 0 ? 0.080f : 0.046f, 0.16f);
            PlayBattleSound(sniperShotClip ?? turretShotClip, ref nextSniperSound, 0.3f, WeaponSoundVolume(SniperWeapon, 0.74f));
        }

        private Vector2 SniperTwinOffset(Vector2 direction) =>
            new Vector2(direction.y, -direction.x) * (SniperPivot.x > 0f ? -0.72f : 0.72f);

        private static void DrawSniperLine(SpriteRenderer view, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 offset = end - start;
            view.enabled = true;
            view.color = color;
            view.transform.localPosition = (start + end) * 0.5f;
            view.transform.localScale = new Vector3(width, offset.magnitude, 1f);
            view.transform.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
        }

        private Vector2 SniperTargetCenter(Enemy enemy)
        {
            Vector2 center = EnemyAimPoint(enemy);
            if (enemy.Type == EnemyType.Colossus)
                center.y = Mathf.Min(center.y - enemy.Size * 0.30f, PortraitCameraSize - 0.7f);
            return center;
        }

        private Vector2 BossGuardWeakPoint(Enemy enemy) =>
            SniperTargetCenter(enemy) + new Vector2(enemy.Size * 0.35f, enemy.Size * 0.18f);

        private bool HitsSlamWeakPoint(Enemy enemy, Vector2 start, Vector2 direction)
        {
            if (!IsGuardedStageBoss(enemy))
                return true;

            Vector2 offset = BossGuardWeakPoint(enemy) - start;
            return Mathf.Abs(offset.x * direction.y - offset.y * direction.x) <= 0.18f;
        }

        private Enemy FindSniperTarget(Vector2 start, Vector2 end, float extraWidth)
        {
            Enemy nearest = null;
            float nearestDistance = Vector2.Distance(start, end);
            Vector2 direction = (end - start).normalized;
            foreach (Enemy enemy in enemies)
            {
                if (!TrySniperIntersection(enemy, start, direction, nearestDistance, out float projection, extraWidth))
                    continue;
                nearestDistance = projection;
                nearest = enemy;
            }
            return nearest;
        }

        private bool TrySniperIntersection(Enemy enemy, Vector2 start, Vector2 direction, float range,
            out float projection, float extraWidth = 0f)
        {
            projection = 0f;
            if (enemy.Health <= 0f || (enemy.Type == EnemyType.BuildCarrier && selectedWeapon != SniperWeapon))
                return false;

            Vector2 offset = SniperTargetCenter(enemy) - start;
            projection = Vector2.Dot(offset, direction);
            if (projection <= 0f || projection > range)
                return false;
            float radius = Mathf.Min(enemy.Size * 0.43f + (UsesShortSniperCycle ? 0.34f : 0.12f), 1.65f);
            radius += extraWidth;
            return (offset - direction * projection).sqrMagnitude <= radius * radius;
        }
    }
}
