using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int NoPointer = -2;
        private const int MousePointer = -1;
        private const float WeaponLimit = 1.98f;
        private const float HeavyCannonArtScale = 0.85f * FormationArtScale;
        private const float SupportY = -5.24f;
        private const float SupportX = 1.44f;
        private const float MortarRadius = 1.45f;
        private const float MortarFlightTime = 0.95f;

        private Transform cannonMount;
        [SerializeField] private Transform mortarMount;
        private SpriteRenderer weaponSelection;
        private Vector3 cannonRest;
        private Vector3 platformRest;
        private Transform platformShadow;
        private Vector3 shadowRest;
        private int selectedWeapon;
        private int requestedWeapon;
        private readonly int[] supportWeapons = { MortarWeapon, SniperWeapon };
        private int dragPointer = NoPointer;
        private float dragScreenX;
        private bool dragSniperAim;
        private Vector2 sniperPointerStart;
        private float dragWeaponX;
        private float mortarDelay;
        private float nextMortarSound;
        private Sprite[] mortarMuzzleSmoke;
        private AudioClip mortarLaunchClip;
        private AudioClip carriageRollClip;
        [SerializeField] private SpriteRenderer mortarCarriageArt;
        [SerializeField] private SpriteRenderer heavyTravelArt;
        [SerializeField] private GameObject editorTrackPreview;
        private float mortarRecoil;
        private float travelDustCooldown;
        private float nextTravelSound;
        private const float WeaponDeploymentTime = 0.84f;
        private const float WeaponRevealTime = 1.9f;
        private int deployingWeapon = -1;
        private float weaponDeploymentAge;
        private float weaponRevealAge;
        private float weaponDeploymentOffset;
        private float nextDeploymentSound;
        private Sprite[][] arrivalFrames;
        private AudioClip[] arrivalRollClips;
        private AudioClip[] arrivalLockClips;
        private Texture2D[][] weaponRevealFrames;
        private AudioClip[] weaponRevealClips;
        private float nextRevealSound;
        private SpriteRenderer arrivalView;
        private bool IsWeaponReveal => deployingWeapon >= 0 && weaponRevealAge < WeaponRevealTime;

        private void PrepareWeaponPositions()
        {
            cannonMount = turretBaseView != null ? turretBaseView.transform.parent : barrel.transform;
            cannonRest = cannonMount.localPosition;
            if (gunEmplacement != null)
                platformRest = gunEmplacement.transform.localPosition;
            platformShadow = transform.Find("Gun emplacement contact shadow");
            if (platformShadow != null)
                shadowRest = platformShadow.localPosition;

            if (editorTrackPreview != null)
                editorTrackPreview.SetActive(false);
            if (mortarMount == null)
            {
                mortarMount = new GameObject("Mortar carriage").transform;
                mortarMount.SetParent(transform, false);
            }
            if (mortarCarriageArt == null)
            {
                Sprite mortarArt = Resources.Load<Sprite>("DefenseArena/MortarTravelHull") ??
                    Resources.Load<Sprite>("DefenseArena/MobileMortar");
                if (mortarArt == null)
                    mortarArt = gunEmplacement != null ? gunEmplacement.sprite : circle;
                mortarCarriageArt = Shape("Mobile mortar", mortarArt, Vector2.zero,
                    new Vector2(1.55f / mortarArt.bounds.size.x, 1.50f / mortarArt.bounds.size.y) * FormationArtScale,
                    Color.white, 6);
                mortarCarriageArt.transform.SetParent(mortarMount, false);
            }
            PrepareHeavyTravelArt();
            mortarMuzzleSmoke = Resources.LoadAll<Sprite>("DefenseArena/MortarMuzzleSmoke");
            System.Array.Sort(mortarMuzzleSmoke, (left, right) => string.CompareOrdinal(left.name, right.name));
            mortarLaunchClip = Resources.Load<AudioClip>("DefenseArena/MortarLaunch");
            carriageRollClip = Resources.Load<AudioClip>("DefenseArena/CarriageRoll");
            weaponSelection = Shape("Selected weapon marker", square, Vector2.zero,
                new Vector2(0.40f, 0.045f), Mint, 9);
            PrepareSniper();
            PrepareArrivalMedia();
            PrepareSideTracks();
            PrepareVehiclePaint();
            PrepareFormationMarkers();
        }

        private void PrepareFormationMarkers()
        {
            Color rail = new Color32(91, 151, 193, 100);
            Sprite platform = Resources.Load<Sprite>("DefenseArena/GunEmplacement");
            PrepareSupportLiftMaterial(platform);
            float trackY = DefaultShotOrigin.y - 0.56f;
            Shape("Player rail", square, new Vector2(0f, trackY), new Vector2(4.65f, 0.05f), rail, 3);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Player rail stop", square, new Vector2(side * 2.32f, trackY), new Vector2(0.10f, 0.14f), rail, 3);
                if (platform == null)
                    continue;

                Vector2 center = new Vector2(side * SupportX, SupportY - 0.38f);
                int slot = side < 0 ? 0 : 1;
                supportShadows[slot] = Shape("Fixed support shadow", circle, center + Vector2.down * 0.18f,
                    new Vector2(1.68f, 0.65f), new Color32(14, 24, 45, 0), 1);
                if (supportLiftMaterial != null)
                {
                    SpriteRenderer socket = Shape("Fixed support floor socket", square, center + Vector2.down * SupportLiftHeight,
                        new Vector2(1.58f, 0.45f), Color.white, 2);
                    socket.sharedMaterial = supportLiftMaterial;
                    socket.GetPropertyBlock(supportLiftProperties);
                    supportLiftProperties.SetFloat("_GroundSocket", 1f);
                    socket.SetPropertyBlock(supportLiftProperties);
                }
                supportPlatforms[slot] = Shape("Fixed support base", platform, center,
                    new Vector2(1.64f / platform.bounds.size.x, SupportPlatformSpriteHeight / platform.bounds.size.y),
                    Color.white, 3);
                if (supportLiftMaterial != null)
                    supportPlatforms[slot].sharedMaterial = supportLiftMaterial;
            }
        }

        private void PrepareHeavyTravelArt()
        {
            if (heavyTravelArt == null)
            {
                Sprite art = Resources.Load<Sprite>("DefenseArena/HeavyTravelHull");
                if (art == null)
                    return;
                heavyTravelArt = Shape("Heavy cannon travel hull", art, Vector2.zero,
                    new Vector2(2.05f / art.bounds.size.x, 1.86f / art.bounds.size.y) * HeavyCannonArtScale,
                    Color.white, 6);
                heavyTravelArt.transform.SetParent(cannonMount, false);
                heavyTravelArt.transform.localPosition = Vector3.up * (0.20f * HeavyCannonArtScale);
            }
            if (gunEmplacement != null)
                gunEmplacement.forceRenderingOff = true;
            if (turretBaseView != null)
                turretBaseView.forceRenderingOff = true;
            if (cannonView != null)
                cannonView.forceRenderingOff = true;
        }

        private void PrepareArrivalMedia()
        {
            string[] names = { "HeavyArrival", "MortarArrival", "SniperArrival" };
            arrivalFrames = new Sprite[names.Length][];
            arrivalRollClips = new AudioClip[names.Length];
            arrivalLockClips = new AudioClip[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = "DefenseArena/" + names[i];
                arrivalFrames[i] = i == SniperWeapon ? System.Array.Empty<Sprite>() : Resources.LoadAll<Sprite>(path);
                System.Array.Sort(arrivalFrames[i], (left, right) => string.CompareOrdinal(left.name, right.name));
                arrivalRollClips[i] = Resources.Load<AudioClip>(path + "Roll");
                arrivalLockClips[i] = Resources.Load<AudioClip>(path + "Lock");
            }
            arrivalView = Shape("Weapon arrival animation", square, Vector2.zero, Vector2.one, Color.white, 9);
            arrivalView.enabled = false;
            weaponRevealFrames = new[]
            {
                LoadRevealFrames("HeavyRedReveal"), LoadRevealFrames("MortarReveal"),
                System.Array.Empty<Texture2D>()
            };
            weaponRevealClips = new[]
            {
                Resources.Load<AudioClip>("DefenseArena/HeavyRedRevealCue"),
                Resources.Load<AudioClip>("DefenseArena/MortarRevealCue"),
                Resources.Load<AudioClip>("DefenseArena/SniperRevealCue")
            };
        }

        private static Texture2D[] LoadRevealFrames(string name)
        {
            Texture2D[] frames = Resources.LoadAll<Texture2D>("DefenseArena/" + name);
            System.Array.Sort(frames, (left, right) => string.CompareOrdinal(left.name, right.name));
            return frames;
        }

        private void ResetWeaponPositions()
        {
            ClearWeaponDeployment();
            ResetSupportDocks();
            selectedWeapon = PrecisionCannon;
            supportWeapons[0] = MortarWeapon;
            supportWeapons[1] = SniperWeapon;
            dragPointer = NoPointer;
            mortarDelay = 0.25f;
            nextMortarSound = 0f;
            nextTravelSound = 0f;
            travelDustCooldown = 0f;
            mortarRecoil = 0f;
            mortarCarriageArt.transform.localPosition = Vector3.zero;
            barrel.transform.localRotation = Quaternion.identity;
            ResetSniper();
            ApplyRequestedWeapon(true);
            for (int slot = 0; slot < supportWeapons.Length; slot++)
            {
                if (WeaponAvailableAt(supportWeapons[slot], Wave))
                    BeginSupportArrival(slot);
            }
            RefreshWeaponUnlocks();
            ResetSideTracks();
        }

        private bool WeaponAvailableAt(int weapon, int atWave)
        {
            return weapon == PrecisionCannon || stageIndex > 0 ||
                (weapon == MortarWeapon ? atWave >= 2 : atWave >= 4);
        }

        private void ApplyRequestedWeapon(bool center = false)
        {
            int weapon = WeaponAvailableAt(requestedWeapon, Wave) ? requestedWeapon : PrecisionCannon;
            if (!center && weapon == selectedWeapon)
                return;
            if (weapon != selectedWeapon)
            {
                int slot = System.Array.IndexOf(supportWeapons, weapon);
                supportWeapons[slot] = selectedWeapon;
                selectedWeapon = weapon;
            }
            CancelSniperAim();
            dragPointer = NoPointer;
            dragSniperAim = false;
            SetWeaponPosition(selectedWeapon, 0f);
            SetWeaponPosition(supportWeapons[0], -SupportX);
            SetWeaponPosition(supportWeapons[1], SupportX);
            UpdateWeaponMarker();
            ResetSideTracks();
        }

        private void SetWeaponPosition(int weapon, float x)
        {
            bool controlled = weapon == selectedWeapon;
            int slot = weapon == supportWeapons[0] ? 0 : 1;
            x = controlled ? Mathf.Clamp(x, -WeaponLimit, WeaponLimit) : SupportDockX(slot);
            float y = controlled ? DefaultShotOrigin.y : SupportWeaponY(slot);
            PlaceWeaponAt(weapon, x, y);
        }

        private void PlaceWeaponAt(int weapon, float x, float y)
        {
            float deployment = IsDeploying(weapon) ? weaponDeploymentOffset : 0f;
            if (weapon == SniperWeapon)
            {
                sniperX = x;
                sniperY = y;
                UpdateSniperArt();
                return;
            }
            if (weapon == MortarWeapon)
            {
                mortarMount.localPosition = new Vector3(x, y + deployment, 0f);
                return;
            }

            Vector3 offset = new Vector3(x - cannonRest.x, y + deployment - cannonRest.y, 0f);
            cannonMount.localPosition = cannonRest + offset;
            if (gunEmplacement != null)
                gunEmplacement.transform.localPosition = platformRest + offset;
            if (platformShadow != null)
                platformShadow.localPosition = shadowRest + offset;
        }

        private float WeaponPosition(int weapon)
        {
            return weapon == SniperWeapon ? SniperOrigin.x : weapon == 0 ? ShotOrigin.x : mortarMount.localPosition.x;
        }

        private void UpdateWeaponMarker()
        {
            Vector2 origin = selectedWeapon == SniperWeapon ? SniperOrigin :
                selectedWeapon == 0 ? ShotOrigin : (Vector2)mortarMount.localPosition;
            weaponSelection.transform.localPosition = origin + Vector2.down * (0.65f * FormationArtScale);
            weaponSelection.color = selectedWeapon == SniperWeapon ? Violet : selectedWeapon == 0 ? Mint : Amber;
        }

        private void UpdateWeaponInput(float delta)
        {
            if (swapDock >= 0 || IsWeaponReveal || rewardAd != RewardAd.None || DouyinAdFailed)
                return;

            float before = WeaponPosition(selectedWeapon);
            float horizontal = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f) -
                (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f);
            if (horizontal != 0f && !IsDeploying(selectedWeapon))
                SetWeaponPosition(selectedWeapon, WeaponPosition(selectedWeapon) + horizontal * 5.2f * delta);

            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && dragPointer == NoPointer)
                        BeginWeaponDrag(touch.fingerId, touch.position);
                    else if (dragPointer == touch.fingerId)
                    {
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                            EndWeaponDrag(touch.position, touch.phase == TouchPhase.Canceled);
                        else
                            MoveWeaponDrag(touch.position);
                    }
                }
            }
            else if (Input.GetMouseButtonDown(0))
                BeginWeaponDrag(MousePointer, Input.mousePosition);
            else if (dragPointer == MousePointer)
            {
                if (Input.GetMouseButton(0))
                    MoveWeaponDrag(Input.mousePosition);
                else
                    EndWeaponDrag(Input.mousePosition, !Input.GetMouseButtonUp(0));
            }
            else
                dragPointer = NoPointer;

            UpdateCarriageTravel(before, delta);
            UpdateWeaponMarker();
        }

        private void UpdateCarriageTravel(float before, float delta)
        {
            travelDustCooldown = Mathf.Max(0f, travelDustCooldown - delta);
            float travel = WeaponPosition(selectedWeapon) - before;
            if (Mathf.Abs(travel) < 0.003f)
                return;

            PlayBattleSound(carriageRollClip, ref nextTravelSound, 0.65f, 0.20f);
            if (travelDustCooldown > 0f)
                return;

            Vector2 origin = selectedWeapon == SniperWeapon ? SniperOrigin + SniperDeckOffset :
                selectedWeapon == PrecisionCannon ? ShotOrigin : (Vector2)mortarMount.localPosition;
            float direction = Mathf.Sign(travel);
            Vector2 edge = origin + new Vector2(-direction * 0.60f, -0.42f) * FormationArtScale;
            PlayBattleEffect(mortarMuzzleSmoke, edge, 0.36f, 33f, new Vector2(-direction * 0.34f, -0.08f));
            travelDustCooldown = 0.17f;
        }

        private void BeginWeaponDrag(int pointer, Vector2 position)
        {
            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            float scale = viewport.width / LayoutWidth;
            float guiY = Screen.height - position.y;
            float safeTop = Mathf.Max(0f, Screen.height - Screen.safeArea.yMax - viewport.yMin);
            float safeBottom = Mathf.Max(0f, Screen.safeArea.yMin - (Screen.height - viewport.yMax));
            if (!viewport.Contains(new Vector2(position.x, guiY)) ||
                guiY < viewport.yMin + safeTop + BattleHudBottom * scale || guiY > viewport.yMax - safeBottom)
                return;
            Vector2 world = ScreenPointOnArena(position);
            int weapon = PickWeapon(world);
            if (weapon != selectedWeapon)
                return;

            dragPointer = pointer;
            dragScreenX = position.x;
            dragWeaponX = WeaponPosition(selectedWeapon);
            dragSniperAim = weapon == SniperWeapon && !IsSniperDeckPoint(world);
            if (dragSniperAim)
            {
                sniperPointerStart = transform.InverseTransformPoint(world);
                BeginSniperAim(SniperForwardAim);
            }
        }

        private Vector2 ScreenPointOnArena(Vector2 position)
        {
            float depth = Vector3.Dot(transform.position - arenaCamera.transform.position, arenaCamera.transform.forward);
            return arenaCamera.ScreenToWorldPoint(new Vector3(position.x, position.y, depth));
        }

        private void EndWeaponDrag(Vector2 position, bool canceled)
        {
            if (dragSniperAim && sniperAiming)
            {
                UpdateSniperPointerAim(position);
                if (canceled)
                    CancelSniperAim();
                else
                    ReleaseSniperAim();
            }
            dragPointer = NoPointer;
        }

        private int PickWeapon(Vector2 position)
        {
            bool cannon = !IsDeploying(PrecisionCannon) && (ContainsWeaponPoint(gunEmplacement, position) ||
                ContainsWeaponPoint(turretBaseView, position) || ContainsWeaponPoint(cannonView, position) ||
                ContainsWeaponPoint(heavyTravelArt, position));
            bool mortar = MortarAvailable && !IsDeploying(MortarWeapon) && ContainsWeaponPoint(mortarCarriageArt, position);
            Vector2 cannonCenter = heavyTravelArt != null ? heavyTravelArt.bounds.center :
                gunEmplacement != null ? gunEmplacement.bounds.center : cannonMount.position;
            if (SniperAvailable && !IsDeploying(SniperWeapon) && (IsSniperDeckPoint(position) ||
                (ContainsWeaponPoint(sniperCarriage, position) &&
                (!cannon || ((Vector2)sniperCarriage.bounds.center - position).sqrMagnitude <
                    (cannonCenter - position).sqrMagnitude) &&
                (!mortar || ((Vector2)sniperCarriage.bounds.center - position).sqrMagnitude <
                    ((Vector2)mortarCarriageArt.bounds.center - position).sqrMagnitude))))
                return SniperWeapon;
            if (cannon && mortar)
            {
                Vector2 mortarCenter = mortarCarriageArt.bounds.center;
                return (position - cannonCenter).sqrMagnitude <= (position - mortarCenter).sqrMagnitude ? 0 : 1;
            }
            return mortar ? 1 : cannon ? 0 : -1;
        }

        private static bool ContainsWeaponPoint(SpriteRenderer view, Vector2 position)
        {
            if (view == null || !view.enabled || view.forceRenderingOff)
                return false;
            Bounds bounds = view.bounds;
            const float touchPadding = 0.13f;
            return position.x >= bounds.min.x - touchPadding && position.x <= bounds.max.x + touchPadding &&
                position.y >= bounds.min.y - touchPadding && position.y <= bounds.max.y + touchPadding;
        }

        private bool IsSniperDeckPoint(Vector2 position)
        {
            return ContainsWeaponPoint(sniperDeck, position) && position.y <= sniperDeck.bounds.center.y + 0.14f;
        }

        private void MoveWeaponDrag(Vector2 position)
        {
            if (dragSniperAim)
            {
                UpdateSniperPointerAim(position);
                return;
            }
            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            if (viewport.width <= 0f)
                return;
            float span = 2f * arenaCamera.orthographicSize * LayoutWidth / LayoutHeight;
            SetWeaponPosition(selectedWeapon, dragWeaponX + (position.x - dragScreenX) * span / viewport.width);
        }

        private void UpdateSniperPointerAim(Vector2 position)
        {
            Vector2 aim = transform.InverseTransformPoint(ScreenPointOnArena(position));
            sniperAimPoint = (aim - sniperPointerStart).sqrMagnitude <= 0.04f ? SniperForwardAim : aim;
        }

        private static bool IsLargeEnemy(EnemyType type)
        {
            return type == EnemyType.Colossus || type == EnemyType.Boss ||
                type == EnemyType.Heavy || type == EnemyType.BoneOgre;
        }

        private void AdvanceMortar(float delta)
        {
            if (!MortarAvailable || IsDeploying(MortarWeapon) || !SupportCanFire(MortarWeapon))
                return;
            mortarRecoil = Mathf.Max(0f, mortarRecoil - delta * 0.75f);
            mortarCarriageArt.transform.localPosition = Vector3.down * (mortarRecoil * FormationArtScale);
            mortarDelay -= delta;
            if (mortarDelay > 0f || enemies.Count == 0)
                return;

            Vector2 origin = mortarMount.localPosition;
            Enemy best = null;
            bool bestIsFast = false;
            float bestValue = 0f;
            foreach (Enemy enemy in enemies)
            {
                float lateral = Mathf.Abs(enemy.Position.x - origin.x);
                if (enemy.Health <= 0f || lateral > 1.36f ||
                    enemy.Position.y > PortraitCameraSize + 0.2f)
                    continue;
                bool fast = IsFastEnemy(enemy.Type);
                if (bestIsFast && !fast)
                    continue;
                float value = IsLargeEnemy(enemy.Type) ? 0.75f : 2f;
                foreach (Enemy neighbor in enemies)
                {
                    if (neighbor != enemy && neighbor.Health > 0f && !IsLargeEnemy(neighbor.Type) &&
                        (neighbor.Position - enemy.Position).sqrMagnitude <= MortarRadius * MortarRadius)
                        value += 1f;
                }
                value -= lateral * 0.20f + (enemy.Position.y - GateY) * 0.16f;
                if (best != null && fast == bestIsFast && value <= bestValue)
                    continue;
                best = enemy;
                bestIsFast = fast;
                bestValue = value;
            }
            if (best == null)
                return;

            float floor = GateY + 0.18f + best.Size * 0.5f;
            float slowTime = Mathf.Clamp(best.SlowTime, 0f, MortarFlightTime);
            Vector2 landing = new Vector2(best.Position.x,
                Mathf.Max(floor, best.Position.y - best.Speed * (MortarFlightTime - slowTime * 0.52f)));
            Vector2 muzzle = origin + Vector2.up * (0.46f * FormationArtScale);
            Sprite[] smoke = mortarMuzzleSmoke.Length > 0 ? mortarMuzzleSmoke : emplacementSmoke;
            PlayBattleEffect(smoke, muzzle + Vector2.up * 0.29f, 0.93f, 22f, Vector2.up * 0.45f);
            mortarRecoil = 0.13f;
            LaunchMortarShell(muzzle, landing, 18f + progress.gunRank * 1.5f +
                5f * upgradeRanks[(int)Upgrade.Mortar]);
            mortarDelay = 1.30f / (1f + 0.12f * upgradeRanks[(int)Upgrade.Rate]);
        }

        private void ResolveMortarImpact(Vector2 location, float damage)
        {
            int blastRank = upgradeRanks[(int)Upgrade.Blast];
            int chillRank = upgradeRanks[(int)Upgrade.Chill];
            float radius = MortarRankRadius;
            bool hasBurstArt = burstShell != null && burstShell.Impact.Length > 0;
            PlayBattleEffect(hasBurstArt ? burstShell.Impact : areaBurstEffect, location, radius * 2f,
                hasBurstArt ? 40f : 32f);
            PlayBattleSound(burstShell?.Hit ?? burstImpactClip, ref nextBurstSound, 0.36f, 0.40f);
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Health <= 0f || (enemy.Position - location).sqrMagnitude > radius * radius)
                    continue;
                float armorMultiplier = enemy.Type == EnemyType.Boss || enemy.Type == EnemyType.Colossus ? 0.28f :
                    IsLargeEnemy(enemy.Type) ? 0.75f : 1f;
                float hitDamage = IsFastEnemy(enemy.Type) ? FastEnemyDamage(enemy, 3) :
                    (damage + blastRank * 2f) * armorMultiplier;
                DamageEnemy(enemy, hitDamage, chillRank);
            }
        }

        private float MortarRankRadius => MortarRadius + 0.12f * Mathf.Min(upgradeRanks[(int)Upgrade.Blast], 8);

        private bool IsDeploying(int weapon) => deployingWeapon == weapon;

        private void BeginWeaponDeployment(int weapon)
        {
            ClearWeaponDeployment();
            deployingWeapon = weapon;
            PaintVehicleSprite(arrivalView, weapon);
            weaponDeploymentAge = 0f;
            weaponRevealAge = 0f;
            ApplyWeaponDeploymentOffset(-1.45f);
        }

        private bool StepWeaponReveal(float delta)
        {
            if (!IsWeaponReveal)
                return false;

            float previous = weaponRevealAge;
            weaponRevealAge = Mathf.Min(WeaponRevealTime, weaponRevealAge + delta);
            AudioClip clip = weaponRevealClips[deployingWeapon];
            if (clip != null)
            {
                float cueAt = deployingWeapon == MortarWeapon ? 0.83f : 0.07f;
                if (previous < cueAt && weaponRevealAge >= cueAt)
                    PlayBattleSound(clip, ref nextRevealSound, 0f, 0.54f);
            }
            else if (previous <= 0f)
            {
                PlayUiSound(UiSound.UpgradeOffer);
            }
            if (deployingWeapon == SniperWeapon)
                UpdateSniperArt();
            return true;
        }

        private void UpdateWeaponDeployment(float delta)
        {
            if (deployingWeapon < 0 || IsWeaponReveal)
                return;
            if (weaponDeploymentAge <= 0f)
                PlayBattleSound(arrivalRollClips[deployingWeapon] ?? carriageRollClip,
                    ref nextDeploymentSound, 0.30f, 0.36f);
            weaponDeploymentAge += delta;
            float amount = Mathf.Clamp01(weaponDeploymentAge / WeaponDeploymentTime);
            float remaining = 1f - amount;
            ApplyWeaponDeploymentOffset(-1.45f * remaining * remaining * remaining);
            UpdateArrivalArt(amount);
            if (amount < 1f)
                return;

            int arrived = deployingWeapon;
            deployingWeapon = -1;
            Vector2 origin = arrived == PrecisionCannon ? ShotOrigin :
                arrived == MortarWeapon ? (Vector2)mortarMount.localPosition : SniperOrigin;
            PlayBattleEffect(mortarMuzzleSmoke, origin + new Vector2(-0.48f, -0.38f), 0.42f, 24f);
            PlayBattleEffect(mortarMuzzleSmoke, origin + new Vector2(0.48f, -0.38f), 0.42f, 24f);
            PlayBattleSound(arrivalLockClips[arrived] ?? casingTick, ref nextDeploymentSound, 0.12f, 0.36f);
        }

        private void ClearWeaponDeployment()
        {
            if (deployingWeapon >= 0)
            {
                ApplyWeaponDeploymentOffset(0f);
                SetArrivalOpacity(deployingWeapon, 1f);
            }
            if (arrivalView != null)
                arrivalView.enabled = false;
            deployingWeapon = -1;
            nextDeploymentSound = 0f;
            nextRevealSound = 0f;
            weaponRevealAge = 0f;
        }

        private void UpdateArrivalArt(float progress)
        {
            Sprite[] frames = arrivalFrames[deployingWeapon];
            if (frames.Length == 0)
                return;

            float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.80f) / 0.20f));
            SetArrivalOpacity(deployingWeapon, fadeOut);
            arrivalView.enabled = fadeOut < 1f;
            if (!arrivalView.enabled)
                return;

            Sprite frame = frames[Mathf.Min((int)(progress * frames.Length), frames.Length - 1)];
            arrivalView.sprite = frame;
            Vector2 size;
            Vector2 origin;
            switch (deployingWeapon)
            {
                case PrecisionCannon:
                    size = new Vector2(2.35f, 2.05f) * HeavyCannonArtScale;
                    origin = ShotOrigin + Vector2.up * (0.06f * HeavyCannonArtScale);
                    break;
                case MortarWeapon:
                    size = new Vector2(1.55f, 1.50f) * FormationArtScale;
                    origin = mortarMount.localPosition;
                    break;
                default:
                    return;
            }
            arrivalView.transform.localPosition = origin;
            arrivalView.transform.localScale = new Vector3(size.x / frame.bounds.size.x, size.y / frame.bounds.size.y, 1f);
            arrivalView.color = new Color(1f, 1f, 1f, 1f - fadeOut);
        }

        private void SetArrivalOpacity(int weapon, float alpha)
        {
            if (weapon == PrecisionCannon)
            {
                SetSpriteOpacity(gunEmplacement, alpha);
                SetSpriteOpacity(turretBaseView, alpha);
                SetSpriteOpacity(cannonView, alpha);
                SetSpriteOpacity(heavyTravelArt, alpha);
            }
            else if (weapon == MortarWeapon)
            {
                SetSpriteOpacity(mortarCarriageArt, alpha);
            }
        }

        private static void SetSpriteOpacity(SpriteRenderer view, float alpha)
        {
            if (view == null)
                return;
            Color color = view.color;
            color.a = alpha;
            view.color = color;
        }

        private void ApplyWeaponDeploymentOffset(float offset)
        {
            Vector3 movement = Vector3.up * (offset - weaponDeploymentOffset);
            switch (deployingWeapon)
            {
                case PrecisionCannon:
                    cannonMount.localPosition += movement;
                    if (gunEmplacement != null)
                        gunEmplacement.transform.localPosition += movement;
                    if (platformShadow != null)
                        platformShadow.localPosition += movement;
                    break;
                case MortarWeapon:
                    mortarMount.localPosition += movement;
                    break;
            }
            weaponDeploymentOffset = offset;
            if (IsDeploying(SniperWeapon))
                UpdateSniperArt();
        }
    }
}
