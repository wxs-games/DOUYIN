using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int NoPointer = -2;
        private const int MousePointer = -1;
        private const float WeaponLimit = 2.22f;
        private const float HeavyCannonArtScale = 0.85f * FormationArtScale;
        private const float SupportY = -5.24f;
        private const float SupportX = 1.44f;
        private const float MortarRadius = 1.72f;
        private const float ManualMortarRadiusScale = 0.85f;
        private const float ManualMortarIntervalMultiplier = 2.50f;
        private const float ManualMortarDamageScale = 0.85f;
        private const float QuickMortarDamageScale = 0.24f;
        private const float QuickMortarFastEnemyDamageScale = 0.75f;
        private const float QuickMortarIntervalScale = 0.75f;
        private const int MortarClusterTargetCount = 8;
        private const int MortarClusterMinimumGrowth = 3;
        private const float MortarClusterCooldownRefund = 0.30f;
        private const float MortarFlightTime = 0.95f;
        private const float ManualMortarFlightTime = 0.56f;
        private const float QuickMortarFlightTime = 0.38f;
        private const float CannonTechniqueTravel = 0.40f;
        private const float CannonSteadyStart = 0.25f;
        private const float CannonSteadyEnd = 0.85f;
        private const float MortarChargeTime = 0.35f;
        private const float MortarInputBuffer = 0.18f;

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
        private bool dragMortarAim;
        private float mortarAimHeld;
        private float cannonSteadyTime;
        private float cannonTechniqueTravel;
        private bool CannonPrecisionReady => selectedWeapon == PrecisionCannon &&
            cannonTechniqueTravel >= CannonTechniqueTravel &&
            cannonSteadyTime >= CannonSteadyStart && cannonSteadyTime <= CannonSteadyEnd;
        private Vector2 sniperPointerStart;
        private float dragWeaponX;
        private float mortarDelay;
        private float mortarReloadDuration;
        private bool mortarShotPending;
        private Vector2 pendingMortarLanding;
        private float nextMortarSound;
        private Sprite[] mortarMuzzleSmoke;
        private AudioClip mortarLaunchClip;
        private AudioClip mortarArcHitClip;
        private AudioClip hoverTravelClip;
        [SerializeField] private SpriteRenderer mortarCarriageArt;
        private Sprite[] mortarAimFrames;
        private int mortarAimFrameIndex = 7;
        [SerializeField] private SpriteRenderer heavyTravelArt;
        [SerializeField] private GameObject editorSupportPreview;
        private float mortarRecoil;
        private float mortarRecoilTime;
        private const float MortarRecoilDuration = 0.28f;
        private float nextTravelSound;
        private float nextMortarReloadCue;
        private const float WeaponDeploymentTime = 0.84f;
        private const float WeaponRevealTime = 1.9f;
        private int deployingWeapon = -1;
        private float weaponDeploymentAge;
        private float weaponRevealAge;
        private float weaponDeploymentOffset;
        private float nextDeploymentSound;
        private AudioClip[] arrivalLockClips;
        private AudioClip[] weaponRevealClips;
        private float nextRevealSound;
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

            if (editorSupportPreview != null)
                editorSupportPreview.SetActive(false);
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
                    new Vector2(1.9375f / mortarArt.bounds.size.x, 1.875f / mortarArt.bounds.size.y) * FormationArtScale,
                    Color.white, 6);
                mortarCarriageArt.transform.SetParent(mortarMount, false);
            }
            PrepareHeavyTravelArt();
            mortarMuzzleSmoke = Resources.LoadAll<Sprite>("DefenseArena/MortarMuzzleSmoke");
            System.Array.Sort(mortarMuzzleSmoke, (left, right) => string.CompareOrdinal(left.name, right.name));
            mortarLaunchClip = Resources.Load<AudioClip>("DefenseArena/MortarLaunch");
            mortarArcHitClip = Resources.Load<AudioClip>("DefenseArena/MortarArcHit");
            hoverTravelClip = Resources.Load<AudioClip>("DefenseArena/MagneticHoverTravel");
            weaponSelection = Shape("Selected weapon marker", square, Vector2.zero,
                new Vector2(0.40f, 0.045f), Mint, 9);
            PrepareSniper();
            PrepareArrivalMedia();
            PrepareHoverFields();
            PrepareVehiclePaint();
            PrepareCannonAimFrames();
            mortarAimFrames = Resources.LoadAll<Sprite>("DefenseArena/MortarAim");
            System.Array.Sort(mortarAimFrames, (left, right) => string.CompareOrdinal(left.name, right.name));
            if (mortarAimFrames.Length > 0)
            {
                mortarCarriageArt.sprite = mortarAimFrames[mortarAimFrames.Length / 2];
                Shader mortarFeedback = Resources.Load<Shader>("DefenseArena/MortarFeedback");
                mortarCarriageArt.sharedMaterial = new Material(mortarFeedback != null
                    ? mortarFeedback : Shader.Find("Sprites/Default"));
                mortarCarriageArt.SetPropertyBlock(null);
                mortarCarriageArt.transform.localScale = new Vector3(
                    1.9375f / mortarCarriageArt.sprite.bounds.size.x,
                    1.875f / mortarCarriageArt.sprite.bounds.size.y, 1f) * FormationArtScale;
            }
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
                    supportSockets[slot] = socket;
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
            arrivalLockClips = new AudioClip[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = "DefenseArena/" + names[i];
                arrivalLockClips[i] = Resources.Load<AudioClip>(path + "Lock");
            }
            weaponRevealClips = new[]
            {
                Resources.Load<AudioClip>("DefenseArena/HeavyRedRevealCue"),
                Resources.Load<AudioClip>("DefenseArena/MortarRevealCue"),
                Resources.Load<AudioClip>("DefenseArena/SniperRevealCue")
            };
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
            mortarReloadDuration = 0f;
            dragMortarAim = false;
            mortarShotPending = false;
            nextMortarSound = 0f;
            nextTravelSound = 0f;
            mortarRecoil = 0f;
            mortarRecoilTime = 0f;
            mortarCarriageArt.transform.localPosition = Vector3.zero;
            mortarMount.localRotation = Quaternion.identity;
            if (mortarAimFrames != null && mortarAimFrames.Length > 0)
            {
                mortarAimFrameIndex = mortarAimFrames.Length / 2;
                mortarCarriageArt.sprite = mortarAimFrames[mortarAimFrames.Length / 2];
            }
            barrel.transform.localRotation = Quaternion.identity;
            ResetSniper();
            if (!WeaponAvailableAt(requestedWeapon, Wave))
                requestedWeapon = PrecisionCannon;
            ApplyRequestedWeapon(true);
            for (int slot = 0; slot < supportWeapons.Length; slot++)
            {
                if (WeaponAvailableAt(supportWeapons[slot], Wave))
                    BeginSupportArrival(slot);
            }
            RefreshWeaponUnlocks();
            ResetHoverFields();
        }

        private int WeaponUnlockWave(int weapon)
        {
            if (weapon == openingWeapon)
                return 1;
            return weapon == firstSupportWeapon ? 2 : 4;
        }

        private bool WeaponAvailableAt(int weapon, int atWave)
        {
            return stageIndex > 0 || atWave >= WeaponUnlockWave(weapon);
        }

        private int OpeningSupportOption(int index) => index >= openingWeapon ? index + 1 : index;

        private bool CanQueueControlWeapon(int weapon) => Wave < CurrentStage.Waves &&
            (WeaponAvailableAt(weapon, Wave) || (firstSupportWeapon >= 0 && WeaponAvailableAt(weapon, Wave + 1)));

        private void SelectControlWeapon(int weapon)
        {
            if (weapon < PrecisionCannon || weapon > SniperWeapon)
                return;
            if (state == RunState.Ready)
            {
                requestedWeapon = weapon;
                if (stageIndex == 0)
                    openingWeapon = weapon;
                return;
            }

            if (state == RunState.Paused && CanQueueControlWeapon(weapon))
                queuedControlWeapon = weapon == requestedWeapon ? -1 : weapon;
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
            if (selectedWeapon == PrecisionCannon)
            {
                cannonFacing = Vector2.up;
                UpdateTurretAnimation(0f);
            }
            CancelSniperAim();
            dragPointer = NoPointer;
            dragSniperAim = false;
            cannonSteadyTime = cannonTechniqueTravel = 0f;
            SetWeaponPosition(selectedWeapon, 0f);
            SetWeaponPosition(supportWeapons[0], -SupportX);
            SetWeaponPosition(supportWeapons[1], SupportX);
            UpdateWeaponMarker();
            ResetHoverFields();
        }

        private void SetWeaponPosition(int weapon, float x)
        {
            bool controlled = weapon == selectedWeapon;
            int slot = weapon == supportWeapons[0] ? 0 : 1;
            x = controlled ? (weapon == PrecisionCannon ? Mathf.Clamp(x, -WeaponLimit, WeaponLimit) : 0f) : SupportDockX(slot);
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
            weaponSelection.transform.localPosition = origin + Vector2.down * (HoverGroundDepth(selectedWeapon) + 0.09f);
            weaponSelection.color = WeaponAccent[selectedWeapon];
        }

        private void UpdateWeaponInput(float delta)
        {
            if (!FormationReady || rewardAd != RewardAd.None || DouyinAdFailed)
                return;

            float before = WeaponPosition(selectedWeapon);
            float horizontal = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f) -
                (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1f : 0f);
#if UNITY_EDITOR
            if (captureFrame != null)
            {
                captureFrame.inputReady = true;
                captureFrame.horizontal = horizontal;
            }
#endif
            ApplyHorizontalWeaponInput(horizontal, delta);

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
            {
                dragPointer = NoPointer;
#if UNITY_EDITOR
                if (captureFrame != null)
                    captureFrame.clearPointer = true;
#endif
            }

            AdvanceWeaponGesture(before, delta);
        }

        private void ApplyHorizontalWeaponInput(float horizontal, float delta)
        {
            if (horizontal != 0f && selectedWeapon == PrecisionCannon && !IsDeploying(selectedWeapon))
                SetWeaponPosition(selectedWeapon, WeaponPosition(selectedWeapon) + horizontal * 5.2f * delta);
        }

        private void AdvanceWeaponGesture(float before, float delta)
        {
            if (dragPointer != NoPointer && selectedWeapon == MortarWeapon && dragMortarAim &&
                mortarDelay <= 0f && !mortarShotPending)
            {
                if (mortarAimHeld == 0f && mortarChargeAudio != null && !mortarChargeAudio.isPlaying)
                    StartMortarChargeSound();
                float previousCharge = mortarAimHeld;
                mortarAimHeld += delta;
                if (previousCharge < MortarChargeTime && mortarAimHeld >= MortarChargeTime &&
                    mortarChargeAudio != null && mortarChargeReadyClip != null)
                {
                    mortarChargeAudio.Stop();
                    mortarChargeAudio.loop = false;
                    mortarChargeAudio.PlayOneShot(mortarChargeReadyClip);
                }
            }
            if (selectedWeapon == PrecisionCannon)
                UpdateCannonSteadiness(Mathf.Abs(WeaponPosition(selectedWeapon) - before), delta);
            UpdateCarriageTravel(before);
            UpdateWeaponMarker();
        }

        private void UpdateCarriageTravel(float before)
        {
            float travel = WeaponPosition(selectedWeapon) - before;
            if (Mathf.Abs(travel) < 0.003f)
                return;

            PlayBattleSound(hoverTravelClip, ref nextTravelSound, 0.45f, 0.22f);
        }

        private void BeginWeaponDrag(int pointer, Vector2 position)
        {
#if UNITY_EDITOR
            CapturePointer(TracePointerAction.Begin, pointer, position);
#endif
            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            float scale = viewport.width / LayoutWidth;
            var guiPoint = new Vector2(position.x, Screen.height - position.y);
            if (scale <= 0f || !viewport.Contains(guiPoint))
                return;
            GetPortraitSafeInsets(viewport, scale, out float safeTop, out float safeBottom);
            Vector2 layoutPoint = (guiPoint - viewport.position) / scale;
            if (layoutPoint.y < safeTop || layoutPoint.y >= LayoutHeight - safeBottom || BattleHudRect(safeBottom).Contains(layoutPoint))
                return;
            Vector2 world = ScreenPointOnArena(position);
            if (selectedWeapon == MortarWeapon && CanAimManualMortar(transform.InverseTransformPoint(world)))
            {
                dragPointer = pointer;
                dragMortarAim = true;
                mortarAimHeld = 0f;
                if (mortarDelay <= 0f)
                    StartMortarChargeSound();
                else
                    PlayBattleSound(casingTick, ref nextMortarReloadCue, 0.15f, 0.85f);
                AimMortarBody(transform.InverseTransformPoint(world));
                return;
            }

            int weapon = PickWeapon(world);
            if (weapon != selectedWeapon || weapon == MortarWeapon)
                return;

            dragPointer = pointer;
            dragMortarAim = false;
            dragScreenX = position.x;
            dragWeaponX = WeaponPosition(selectedWeapon);
            dragSniperAim = weapon == SniperWeapon;
            if (dragSniperAim)
            {
                sniperPointerStart = transform.InverseTransformPoint(world);
                BeginSniperAim(SniperForwardAim);
            }
        }

        private Vector2 ScreenPointOnArena(Vector2 position)
        {
            float depth = Vector3.Dot(transform.position - arenaCamera.transform.position, arenaCamera.transform.forward);
            return arenaCamera.ScreenToWorldPoint(new Vector3(position.x, position.y, depth)) - impactCameraOffset;
        }

        private void EndWeaponDrag(Vector2 position, bool canceled)
        {
            if (dragMortarAim && mortarAimHeld < MortarChargeTime && mortarChargeAudio != null)
            {
                mortarChargeAudio.Stop();
                mortarChargeAudio.loop = false;
            }
#if UNITY_EDITOR
            CapturePointer(canceled ? TracePointerAction.Cancel : TracePointerAction.End, dragPointer, position);
#endif
            if (selectedWeapon == MortarWeapon && dragMortarAim)
            {
                Vector2 landing = transform.InverseTransformPoint(ScreenPointOnArena(position));
                if (!canceled && CanAimManualMortar(landing))
                {
                    bool charged = mortarAimHeld >= MortarChargeTime;
                    if (mortarDelay <= 0f)
                        FireMortarAt(landing, charged);
                    else if (mortarDelay <= MortarInputBuffer)
                    {
                        pendingMortarLanding = landing;
                        mortarShotPending = true;
                    }
                }
            }
            else if (selectedWeapon == SniperWeapon && dragSniperAim && sniperAiming)
            {
                UpdateSniperPointerAim(position);
                if (canceled)
                    CancelSniperAim();
                else
                    ReleaseSniperAim();
            }
            dragPointer = NoPointer;
            dragMortarAim = false;
            dragSniperAim = false;
        }

        private void UpdateCannonSteadiness(float travel, float delta)
        {
            if (travel > 0.012f)
            {
                cannonSteadyTime = 0f;
                cannonTechniqueTravel = Mathf.Min(CannonTechniqueTravel, cannonTechniqueTravel + travel);
                return;
            }

            cannonSteadyTime += delta;
            if (cannonSteadyTime > CannonSteadyEnd)
                cannonTechniqueTravel = 0f;
        }

        private int PickWeapon(Vector2 position)
        {
            bool cannon = WeaponAvailableAt(PrecisionCannon, Wave) && !IsDeploying(PrecisionCannon) &&
                (ContainsWeaponPoint(gunEmplacement, position) ||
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
#if UNITY_EDITOR
            CapturePointer(TracePointerAction.Move, dragPointer, position);
#endif
            if (selectedWeapon == MortarWeapon && dragMortarAim)
            {
                Vector2 landing = transform.InverseTransformPoint(ScreenPointOnArena(position));
                if (CanAimManualMortar(landing))
                    AimMortarBody(landing);
                return;
            }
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
            mortarRecoilTime = Mathf.Max(0f, mortarRecoilTime - delta);
            float recovery = mortarRecoilTime / MortarRecoilDuration;
            mortarRecoil = 0.36f * recovery * recovery * Mathf.Cos((1f - recovery) * 5.8f);
            mortarDelay = Mathf.Max(0f, mortarDelay - delta);
            if (selectedWeapon == MortarWeapon)
            {
                if (mortarShotPending && mortarDelay <= 0f)
                {
                    mortarShotPending = false;
                    if (CanAimManualMortar(pendingMortarLanding))
                        FireMortarAt(pendingMortarLanding);
                }
                return;
            }
            if (mortarDelay > 0f || enemies.Count == 0)
                return;

            Vector2 origin = mortarMount.localPosition;
            float radius = MortarRankRadius;
            Enemy best = null;
            int bestPriority = -1;
            float bestValue = 0f;
            foreach (Enemy enemy in enemies)
            {
                float lateral = Mathf.Abs(enemy.Position.x - origin.x);
                Vector2 aim = OpeningWeaponRoles ? GroundWeaponAimPoint(enemy) : EnemyAimPoint(enemy);
                if (enemy.Health <= 0f || aim.y > PortraitCameraSize + 0.2f)
                    continue;
                if (enemy.Type == EnemyType.BuildCarrier)
                    continue;
                int priority = IsFastEnemy(enemy.Type) ? 1 : 0;
                if (priority < bestPriority)
                    continue;
                float value = IsLargeEnemy(enemy.Type) ? 0.75f : 2f;
                foreach (Enemy neighbor in enemies)
                {
                    if (neighbor != enemy && neighbor.Health > 0f && !IsLargeEnemy(neighbor.Type) &&
                        (neighbor.Position - enemy.Position).sqrMagnitude <= radius * radius)
                        value += 1f;
                }
                value -= lateral * 0.08f + (enemy.Position.y - GateY) * 0.16f;
                if (priority == bestPriority && value <= bestValue)
                    continue;
                best = enemy;
                bestPriority = priority;
                bestValue = value;
            }
            if (best == null)
                return;

            Vector2 bestAim = OpeningWeaponRoles ? GroundWeaponAimPoint(best) : EnemyAimPoint(best);
            float aimOffset = bestAim.y - EnemyAimPoint(best).y;
            float floor = GateY + 0.18f + best.Size * 0.5f + aimOffset;
            float slowTime = Mathf.Clamp(best.SlowTime, 0f, MortarFlightTime);
            Vector2 landing = new Vector2(best.Position.x,
                Mathf.Max(floor, best.Position.y + aimOffset -
                    best.Speed * (MortarFlightTime - slowTime * 0.52f)));
            if (best.Type == EnemyType.Moonwing)
                landing.y += MoonwingLift(best, landing.y);
            FireMortarAt(landing);
        }

        private bool CanAimManualMortar(Vector2 landing)
        {
            return state == RunState.Fighting && selectedWeapon == MortarWeapon && MortarAvailable && FormationReady &&
                (WaveTimeLeft > 0f || enemies.Count > 0) &&
                landing.y >= EnemyGateLine && landing.y <= PortraitCameraSize &&
                Mathf.Abs(landing.x) <= spawnBand.localScale.x * 0.5f;
        }

        private bool IsOpeningMortarWave =>
            IsOpeningWave && selectedWeapon == MortarWeapon;

        private void AimMortarBody(Vector2 landing)
        {
            Vector2 direction = landing - (Vector2)mortarMount.localPosition;
            if (mortarAimFrames == null || mortarAimFrames.Length == 0)
            {
                mortarMount.localRotation = CannonShotRotation(direction);
                return;
            }

            float angle = Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
            int index = Mathf.RoundToInt(Mathf.InverseLerp(-35f, 35f, angle) * (mortarAimFrames.Length - 1));
            mortarAimFrameIndex = index;
            mortarMount.localRotation = Quaternion.identity;
            mortarCarriageArt.sprite = mortarAimFrames[index];
        }

        private void FireMortarAt(Vector2 landing, bool charged = false)
        {
            mortarShotPending = false;
            mortarAimHeld = 0f;
#if UNITY_EDITOR
            CountTraceShot(MortarWeapon);
            if (selectedWeapon == MortarWeapon)
                campaignAudit?.CountProfilePointerShot(MortarWeapon, landing, charged);
#endif
            Vector2 origin = mortarMount.localPosition;
            AimMortarBody(landing);
            float radius = MortarRankRadius;
            Bounds body = mortarCarriageArt.sprite.bounds;
            float muzzleX = body.center.x;
            float muzzleY = body.max.y;
            if (mortarAimFrames != null && mortarAimFrames.Length == 15)
            {
                float[] xs = { .683f, .660f, .631f, .608f, .574f, .547f, .528f, .500f, .471f, .451f, .424f, .390f, .368f, .339f, .316f };
                float[] ys = { .879f, .886f, .895f, .902f, .908f, .911f, .912f, .918f, .912f, .911f, .908f, .902f, .895f, .886f, .879f };
                muzzleX = Mathf.Lerp(body.min.x, body.max.x, xs[mortarAimFrameIndex]);
                muzzleY = Mathf.Lerp(body.min.y, body.max.y, ys[mortarAimFrameIndex]);
            }
            Vector2 muzzle = transform.InverseTransformPoint(mortarCarriageArt.transform.TransformPoint(
                new Vector3(muzzleX, muzzleY, 0f)));
            Sprite[] smoke = mortarMuzzleSmoke.Length > 0 ? mortarMuzzleSmoke : emplacementSmoke;
            PlayImpactAccent(impactDisc, muzzle, new Vector2(0.39f, 0.26f), Vector2.zero,
                0f, 0.08f, new Color32(255, 224, 169, 255), 1.9f);
            PlayImpactAccent(impactRing, muzzle, new Vector2(0.65f, 0.27f), Vector2.zero,
                0f, 0.18f, new Color32(255, 203, 126, 195), 2.5f);
            Vector2 aim = (landing - origin).normalized;
            PlayBattleEffect(smoke, muzzle + aim * 0.29f, 0.93f, 22f, aim * 0.45f);
            mortarRecoilTime = MortarRecoilDuration;
            mortarRecoil = 0.36f;
            KickImpactCamera(Vector2.down, selectedWeapon == MortarWeapon ? 0.115f : 0.035f, 0.21f);
            bool manual = selectedWeapon == MortarWeapon;
            float damage = 28f + progress.gunRank * 1.5f + 5f * UpgradeRank(Upgrade.Mortar, MortarWeapon) +
                7f * UpgradeRank(Upgrade.Power, MortarWeapon);
            if (IsOpeningMortarWave)
                damage += 14f;
            else if (stageIndex == 0 && manual)
                damage += 8f;
            else if (IsSecondStage && manual)
                damage += 10f;
            LaunchMortarShell(muzzle, landing, damage, rewardsClusterHit: manual, precision: manual && charged,
                quick: manual && !charged);
            int twinRank = UpgradeRank(Upgrade.Twin, MortarWeapon);
            if (twinRank > 0)
            {
                Vector2 inward = landing.x > 0f ? Vector2.left : Vector2.right;
                LaunchMortarShell(muzzle + inward * 0.15f, landing + inward * radius * 0.70f,
                    damage * TwinShotMultiplier(twinRank), rewardsClusterHit: false, precision: false, quick: manual && !charged);
            }
            float baseDelay = manual
                ? (stageIndex == 0 ? (IsOpeningWave ? 1.05f : 1.25f) :
                    (IsSecondStage ? 0.68f : 0.90f) * ManualMortarIntervalMultiplier) *
                    (charged ? 1f : QuickMortarIntervalScale)
                : 0.90f / (selectedWeapon == SniperWeapon ? 0.42f : 0.50f);
            mortarDelay = baseDelay / (1f + 0.12f * UpgradeRank(Upgrade.Rate, MortarWeapon) +
                0.19f * Mathf.Min(UpgradeRank(Upgrade.MortarCycle, MortarWeapon), 6));
            mortarReloadDuration = mortarDelay;
            StartMortarReloadSound();
        }

        private Vector2 MortarAimPoint(Enemy enemy) =>
            OpeningWeaponRoles ? GroundWeaponAimPoint(enemy) : EnemyAimPoint(enemy);

        private static bool IsMortarClusterTarget(Enemy enemy) =>
            enemy.Type != EnemyType.BuildCarrier && !IsLargeEnemy(enemy.Type);

        private int CountMortarCluster(Vector2 location)
        {
            float coreRadius = MortarRankRadius * 0.5f;
            int count = 0;
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Health > 0f && IsMortarClusterTarget(enemy) &&
                    (MortarAimPoint(enemy) - location).sqrMagnitude <= coreRadius * coreRadius)
                    count++;
            }
            return count;
        }

        private void ResolveMortarImpact(Vector2 location, float damage, float damageScale, int clusterCountAtLaunch,
            bool precision, bool quick)
        {
            int blastRank = UpgradeRank(Upgrade.Blast, MortarWeapon);
            int chillRank = UpgradeRank(Upgrade.Chill, MortarWeapon) + Mathf.Min(UpgradeRank(Upgrade.MortarChill, MortarWeapon), 5);
            float radius = MortarRankRadius;
            bool manual = selectedWeapon == MortarWeapon;
            float impactDamageScale = damageScale * (manual ? ManualMortarDamageScale : 1f);
            bool strongBossHit = OpeningWeaponRoles || (IsSecondStage && manual);
            float blastDamage = damage + blastRank * 2f;
            bool hasBurstArt = burstShell != null && burstShell.Impact.Length > 0;
            int clusterHits = 0;
            mortarHitTargets.Clear();
            PlayBattleSound(mortarArcHitClip ?? burstShell?.Hit ?? burstImpactClip, ref nextBurstSound, 0.18f,
                WeaponSoundVolume(MortarWeapon, 0.66f));
            KickImpactCamera(Vector2.up, manual ? 0.068f : 0.043f, 0.17f);
            foreach (Enemy enemy in enemies)
            {
                Vector2 offset = MortarAimPoint(enemy) - location;
                float distanceSquared = offset.sqrMagnitude;
                if (enemy.Health <= 0f || distanceSquared > radius * radius)
                    continue;
                if (enemy.Type == EnemyType.BuildCarrier && !manual)
                    continue;
                // A player-aimed blast can break the carrier anywhere inside the visible blast radius.
                bool boss = enemy.Type is EnemyType.Boss or EnemyType.Colossus;
                float damageMultiplier = boss
                    ? strongBossHit ? 0.52f : 0.28f :
                    enemy.Type == EnemyType.BuildCarrier ? 2.3f : IsLargeEnemy(enemy.Type) ? 0.75f : 1f;
                bool atBlastCenter = distanceSquared <= radius * radius * 0.25f;
                if (clusterCountAtLaunch >= 0 && atBlastCenter && IsMortarClusterTarget(enemy))
                    clusterHits++;
                int impactRank = atBlastCenter
                    ? UpgradeRank(Upgrade.MortarCenter, MortarWeapon) : UpgradeRank(Upgrade.MortarRim, MortarWeapon);
                bool fastEnemy = IsFastEnemy(enemy.Type);
                float hitDamage = fastEnemy ? FastEnemyDamage(enemy, atBlastCenter ? 3 : 2) :
                    blastDamage * damageMultiplier * (1f + 0.24f * Mathf.Min(impactRank, 6));
                if (quick)
                    hitDamage *= fastEnemy ? QuickMortarFastEnemyDamageScale : QuickMortarDamageScale;
                float guardBreakDamage = 0f;
                if (manual && precision && atBlastCenter)
                {
                    if (TryBreakBossGuard(enemy))
                        guardBreakDamage = enemy.MaxHealth * BossGuardBreakDamageFraction;
                    else if (boss && !IsGuardedStageBoss(enemy))
                        guardBreakDamage = enemy.MaxHealth * (stageIndex == 2 && enemy.Type == EnemyType.Boss ? 0.16f : 0.10f);
                    hitDamage *= boss ? (strongBossHit ? 1.65f : 2.8f) : 1.20f;
                }
                if (stageIndex == 0 && manual && precision && fastEnemy)
                    hitDamage *= 1.20f;
                mortarHitTargets.Add(new Vector4(offset.x / radius, offset.y / radius, 0f, 0f));
                DamageEnemy(enemy, hitDamage * impactDamageScale + guardBreakDamage, chillRank, offset, 0.76f);
#if UNITY_EDITOR
                if (manual && enemy.Type == EnemyType.BuildCarrier)
                    campaignAudit?.RecordCarrierMortarHit(enemy.Health);
#endif
            }
            if (manual && clusterCountAtLaunch >= 0 && clusterHits >= MortarClusterTargetCount &&
                clusterHits - clusterCountAtLaunch >= MortarClusterMinimumGrowth && mortarDelay > 0f)
            {
                mortarDelay = Mathf.Max(0f, mortarDelay - MortarClusterCooldownRefund);
                ShowBattleTechnique("预判命中 · 装填缩短");
            }
            if (!PlayMortarArcImpact(location, radius))
                PlayBattleEffect(hasBurstArt ? burstShell.Impact : areaBurstEffect, location, radius * 2f,
                    hasBurstArt ? 40f : 32f, waitForWaveEnd: true);
        }

        private float MortarRankRadius => (MortarRadius + (IsOpeningMortarWave ? 0.46f :
            selectedWeapon == MortarWeapon ? (IsSecondStage ? 0.38f : 0.18f) : 0f) +
            0.12f * Mathf.Min(UpgradeRank(Upgrade.Blast, MortarWeapon), 8)) *
            (selectedWeapon == MortarWeapon ? ManualMortarRadiusScale : 0.90f);

        private bool IsDeploying(int weapon) => deployingWeapon == weapon;

        private void BeginWeaponDeployment(int weapon)
        {
            ClearWeaponDeployment();
            deployingWeapon = weapon;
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
                PlayBattleSound(hoverTravelClip,
                    ref nextDeploymentSound, 0.30f, 0.36f);
            weaponDeploymentAge += delta;
            float amount = Mathf.Clamp01(weaponDeploymentAge / WeaponDeploymentTime);
            float travel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(amount / DockApproachFraction));
            ApplyWeaponDeploymentOffset(-1.45f * (1f - travel));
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
                ApplyWeaponDeploymentOffset(0f);
            deployingWeapon = -1;
            nextDeploymentSound = 0f;
            nextRevealSound = 0f;
            weaponRevealAge = 0f;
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
