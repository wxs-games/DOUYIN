using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int PrecisionCannon = 0;
        private const int MortarWeapon = 1;
        private const int SniperWeapon = 2;
        private const float SniperChargeTime = 0.70f;
        private const float SniperMinHold = 0.16f;
        private const float SniperReloadTime = 1f;
        private const float SniperMaxSpread = 12f;
        private const float SniperFireFrameRate = 24f;
        private const float SniperBoltDelay = 0.27f;
        private const float SniperSupportInterval = 3.8f;
        private static readonly Vector2 SniperDeckOffset = Vector2.down * (0.68f * FormationArtScale);
        private static readonly Vector2 SniperPivotOffset = Vector2.down * (0.55f * FormationArtScale);

        private SpriteRenderer sniperCarriage;
        private SpriteRenderer sniperDeck;
        private SpriteRenderer sniperAimLine;
        private SpriteRenderer sniperAimLeft;
        private SpriteRenderer sniperAimRight;
        private SpriteRenderer sniperTracer;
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
        private float sniperTracerAge;
        private float nextSniperSound;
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
            sniperDeck = Shape("Sniper tracked deck", deck, SniperOrigin + SniperDeckOffset,
                new Vector2(1.04f / deck.bounds.size.x, 0.55f / deck.bounds.size.y) * FormationArtScale, Color.white, 6);
            sniperCarriage = Shape("Sniper scout", art, SniperOrigin,
                Vector2.one * (1.66f * FormationArtScale / art.bounds.size.y), Color.white, 8);
            sniperAimLine = Shape("Sniper aim line", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperAimLeft = Shape("Sniper spread left", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperAimRight = Shape("Sniper spread right", square, SniperOrigin, Vector2.one, Violet, 10);
            sniperTracer = Shape("Sniper tracer", square, SniperOrigin, Vector2.one, Color.white, 11);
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
            CancelSniperAim();
        }

        private void RefreshWeaponUnlocks()
        {
            mortarMount.gameObject.SetActive(MortarAvailable && pendingUnlockedWeapon != MortarWeapon);
            UpdateSniperArt();
        }

        private void UpdateSniperArt()
        {
            bool visible = SniperAvailable && pendingUnlockedWeapon != SniperWeapon &&
                !(IsDeploying(SniperWeapon) && IsWeaponReveal);
            sniperCarriage.enabled = visible;
            sniperDeck.enabled = visible;
            int frame = (int)((SniperReloadTime - sniperCooldown) * SniperFireFrameRate);
            sniperCarriage.sprite = sniperCooldown > 0f && frame < sniperFireFrames.Length
                ? sniperFireFrames[frame] : sniperIdleArt;
            sniperDeck.transform.localPosition = SniperOrigin + SniperDeckOffset + SniperDeploymentOffset;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, sniperFacing);
            sniperCarriage.transform.localRotation = rotation;
            sniperCarriage.transform.localPosition = SniperPivot + SniperDeploymentOffset +
                sniperFacing * ((0.63f - sniperRecoil) * FormationArtScale);
            if (sniperCooldown > 0f && frame >= sniperFireFrames.Length)
            {
                float reload = SniperReloadTime - sniperCooldown;
                if (sniperReloadFrames.Length > 0)
                {
                    float firstReloadFrame = sniperFireFrames.Length / SniperFireFrameRate;
                    float progress = Mathf.InverseLerp(firstReloadFrame, SniperReloadTime, reload);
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
            if (selectedWeapon != SniperWeapon || !SniperAvailable || IsDeploying(SniperWeapon) || sniperCooldown > 0f)
                return;
            sniperAiming = true;
            sniperHeld = 0f;
            sniperChargeCue = false;
            sniperAimPoint = world;
        }

        private void CancelSniperAim()
        {
            sniperAiming = false;
            sniperAimLine.enabled = false;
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
            if (previousCooldown > SniperReloadTime - SniperBoltDelay &&
                sniperCooldown <= SniperReloadTime - SniperBoltDelay)
                PlayBattleSound(sniperLoadClip, ref nextSniperLoadSound, 0.35f, 0.34f);
            sniperTracerAge = Mathf.Max(0f, sniperTracerAge - delta);
            sniperTracer.enabled = sniperTracerAge > 0f;
            sniperTracer.color = new Color(0.83f, 0.72f, 1f, Mathf.Clamp01(sniperTracerAge / 0.15f));
            sniperRecoil = Mathf.MoveTowards(sniperRecoil, 0f, 1.1f * delta);
            if (!sniperAiming)
            {
                if (sniperRecoil <= 0f &&
                    SniperReloadTime - sniperCooldown >= sniperFireFrames.Length / SniperFireFrameRate)
                    sniperFacing = Vector2.up;
                UpdateSniperArt();
                return;
            }

            if (!TrySniperDirection(out Vector2 direction))
            {
                sniperAimLine.enabled = false;
                sniperAimLeft.enabled = sniperAimRight.enabled = false;
                sniperReticle.enabled = false;
                sniperOrbView.enabled = false;
                sniperFacing = Vector2.up;
                UpdateSniperArt();
                return;
            }

            sniperHeld += delta;
            if (!sniperChargeCue)
            {
                sniperChargeCue = true;
                PlayBattleSound(sniperChargeClip, ref nextSniperChargeSound, 0.35f, 0.38f);
            }
            Vector2 end = SniperPivot + direction * 12f;
            sniperFacing = direction;
            UpdateSniperArt();
            Enemy target = FindSniperTarget(SniperPivot, end);
            Vector2 marker = target != null ? SniperTargetCenter(target) : sniperAimPoint;
            float charge = Mathf.Clamp01(sniperHeld / SniperChargeTime);
            UpdateSniperChargeArt(direction, charge);
            DrawSniperLine(sniperAimLine, SniperMuzzle(direction), end, 0.020f + charge * 0.012f,
                new Color(0.78f, 0.59f, 1f, 0.54f + charge * 0.32f));
            float spread = SniperSpread(charge);
            sniperAimLeft.enabled = sniperAimRight.enabled = spread > 0.01f;
            if (sniperAimLeft.enabled)
            {
                Vector2 muzzle = SniperMuzzle(direction);
                Color edge = new Color(0.82f, 0.66f, 1f, 0.70f);
                DrawSniperLine(sniperAimLeft, muzzle, muzzle + (Vector2)(Quaternion.Euler(0f, 0f, spread) * direction) * 12f, 0.025f, edge);
                DrawSniperLine(sniperAimRight, muzzle, muzzle + (Vector2)(Quaternion.Euler(0f, 0f, -spread) * direction) * 12f, 0.025f, edge);
            }
            sniperReticle.enabled = true;
            sniperReticle.transform.localPosition = marker;
            sniperReticle.transform.localScale = Vector3.one * Mathf.Lerp(0.44f, 0.34f, charge);
            sniperReticle.color = target != null && spread <= 0.01f ? Amber : Violet;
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
            return SniperPivot + direction * (1.43f * FormationArtScale);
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

            float charge = Mathf.Clamp01(sniperHeld / SniperChargeTime);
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
                if (enemy.Health <= 0f || target.y > PortraitCameraSize - 1f || offset.y < 0.8f || offset.sqrMagnitude > 144f)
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

            sniperSupportDelay = SniperSupportInterval;
            FireSniper((SniperTargetCenter(best) - SniperPivot).normalized, 0.40f);
        }

        private void FireSniper(Vector2 direction, float charge)
        {
            sniperCooldown = SniperReloadTime;
            sniperFacing = direction;
            sniperRecoil = 0.15f;
            UpdateSniperArt();
            Vector2 end = SniperPivot + direction * 12f;
            Enemy target = FindSniperTarget(SniperPivot, end);
            if (target != null)
            {
                end = SniperTargetCenter(target);
                float damage = Mathf.Lerp(65f, 145f, charge) + 8f * upgradeRanks[(int)Upgrade.Power];
                float armorMultiplier = target.Type == EnemyType.Boss || target.Type == EnemyType.Colossus ? 3f :
                    IsLargeEnemy(target.Type) ? 1.9f : 1f;
                Hit(target, IsFastEnemy(target.Type) ? target.Health : damage * armorMultiplier);
                RemoveDefeatedEnemies();
            }
            Vector2 muzzle = SniperMuzzle(direction);
            PlayBattleEffect(sniperFlashFrames, muzzle, 0.95f + charge * 0.32f, 32f);
            if (Vector2.Dot(end - muzzle, direction) > 0f)
            {
                DrawSniperLine(sniperTracer, muzzle, end, 0.040f + charge * 0.025f, Color.white);
                sniperTracerAge = 0.15f;
            }
            PlayBattleSound(sniperShotClip ?? turretShotClip, ref nextSniperSound, 0.3f, 0.74f);
        }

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
            Vector2 center = enemy.Position;
            if (enemy.Type == EnemyType.Colossus)
                center.y = Mathf.Min(center.y - enemy.Size * 0.30f, PortraitCameraSize - 0.7f);
            return center;
        }

        private Enemy FindSniperTarget(Vector2 start, Vector2 end)
        {
            Enemy nearest = null;
            float nearestDistance = Vector2.Distance(start, end);
            Vector2 direction = (end - start).normalized;
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Health <= 0f)
                    continue;
                Vector2 offset = SniperTargetCenter(enemy) - start;
                float projection = Vector2.Dot(offset, direction);
                if (projection <= 0f || projection > nearestDistance)
                    continue;
                float radius = Mathf.Min(enemy.Size * 0.43f + 0.12f, 1.65f);
                if ((offset - direction * projection).sqrMagnitude > radius * radius)
                    continue;
                nearestDistance = projection;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
