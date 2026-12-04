using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype : MonoBehaviour
    {
        private const float WaveDuration = 60f;
        private const float WaveTransitionDuration = 1.6f;
        private const float OriginalGateY = -3.65f;
        private const float FormationArtScale = 0.61f;
        private const float EnemyScaleMultiplier = 0.5f;
        private const float DefaultGateY = -2.90f;
        private static readonly Vector2 DefaultShotOrigin = new Vector2(0f, -3.77f);
        // Shared tones from SpicyGame's CC0 VIBE-20 palette.
        private static readonly Color Ink = new Color32(28, 22, 45, 255);
        private static readonly Color Steel = new Color32(62, 74, 109, 255);
        private static readonly Color Mint = new Color32(95, 232, 186, 255);
        private static readonly Color Amber = new Color32(255, 208, 156, 255);
        private static readonly Color Coral = new Color32(255, 115, 115, 255);
        private static readonly Color Violet = new Color32(195, 163, 228, 255);

        private enum RunState { Ready, Fighting, Choosing, BetweenWaves, Breaching, Won, Lost, ChoosingSupport, Paused, ChoosingWaveControl }
        private enum EnemyType { Grunt, Runner, Heavy, Boss, Critter, Colossus, EmberRunner, BoneOgre, BuildCarrier, Moonwing, Stonekin }
        private enum Upgrade
        {
            Power, Rate, Twin, Blast, Chill, Mortar,
            MuzzleVelocity, Shockwave, BlastPressure, ArmorBreaker,
            MortarCycle, MortarCenter, MortarChill, MortarRim,
            SniperFocus, SniperHunter, SniperFinish, SniperReload, SniperStagger,
            RepairGate
        }
        private enum UpgradeKind { Stat, Mechanic, Repair }
        private enum BuildDrop { Waiting, InSwarm, Recovered, Missed }

        private sealed class Enemy
        {
            public SpriteRenderer Body;
            public SpriteRenderer GroundShadow;
            public SpriteRenderer HealthBar;
            public SpriteRenderer ChargePack;
            public SpriteRenderer HealthTrack;
            public EnemyType Type;
            public HordeVariant Variant;
            public Sprite[] HordeFrames;
            public MeshRenderer HordeRenderer;
            public float StrideAngle;
            public float StrideWeight;
            public float MotionAction;
            public float ContactAge;
            public float DeathAge;
            public float DeathDuration;
            public float TraitTimer;
            public float Health;
            public float MaxHealth;
            public float Speed;
            public float ContactDamage;
            public float SlowTime;
            public float FlashTime;
            public float PoseHold;
            public float HitReactionTime;
            public Vector2 HitDisplacement;
            public float ArtAge;
            public float HissAge;
            public float SlamAge;
            public float SlamCooldown;
            public float SlamPoseHold;
            public bool SlamWeakened;
            public float GuardOpenTime;
            public bool ColossusHasAttacked;
            public float PreviousStrideY;
            public SpriteRenderer ColossusFrontContact;
            public SpriteRenderer ColossusRearContact;
            public float EmberBurstAge;
            public bool CarriesGateCharge;
            public float Size;
            public float SpawnLaneX;
            public Vector2 CrowdHalfSize;
            public Vector2 CrowdBodyHalfSize;
            public Vector2 CrowdPush;
            public float CrowdFootOffset;
            public float CrowdMobility;
            public float CrowdLift;
            public int CrowdIndex;
            public Color Color;
            public Vector2 Position;

            public Vector2 CrowdFoot => new Vector2(Position.x, Position.y + CrowdFootOffset);
        }

        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly Stack<Enemy> enemyPool = new Stack<Enemy>();
        private const float CrowdGap = 0.016f;
        private const float CrowdCellSize = 0.72f;
        private readonly Dictionary<Vector2Int, List<Enemy>> crowdCells = new Dictionary<Vector2Int, List<Enemy>>();
        private readonly Stack<List<Enemy>> crowdCellPool = new Stack<List<Enemy>>();
        private readonly List<Enemy> crowdBlockers = new List<Enemy>(3);
        private readonly int[] upgradeRanks = new int[(int)Upgrade.SniperStagger + 1];
        private readonly int[,] assignedUpgradeRanks = new int[SniperWeapon + 1, (int)Upgrade.SniperStagger + 1];
        private readonly Upgrade[] choices = new Upgrade[3];
        private int selectedUpgradeCard = -1;
        private readonly List<Upgrade> eligibleUpgrades = new List<Upgrade>();
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private Sprite square;
        [SerializeField] private Sprite circle;
        [SerializeField] private SpriteRenderer barrel;
        [SerializeField] private Transform gate;
        [SerializeField] private Transform spawnBand;
        private bool ownsSprites;
        private Material enemySpriteMaterial;

        private RunState state;
        private RunState resumeBattleState;
        private float integrity;
        private float elapsed;
        private float spawnDelay;
        private float waveTransitionRemaining;
        private float shotDelay;
        private int kills;
        private int wave;
        private int pendingStageBuild;
        private int pendingBuildWeapon;
        private bool stageBuildApplied;
        private bool offerBuildAfterDeployment;
        private bool offerControlAfterDeployment;
        private int openingWeapon = PrecisionCannon;
        private int firstSupportWeapon = -1;
        private int queuedControlWeapon = -1;
        private BuildDrop buildDrop;
        private Enemy activeBuildCarrier;
        private bool bossSpawned;
        private int lastScreenWidth;
        private int lastScreenHeight;

        private Vector2 ShotOrigin => transform.InverseTransformPoint(barrel.transform.position);
        private float GateY => transform.InverseTransformPoint(gate.position).y;
        private int Wave => wave;
        private bool IsOpeningWave => stageIndex == 0 && Wave == 1;
        private bool IsSecondStage => stageIndex == 1;
        private float WaveTimeLeft => Mathf.Max(0f, Wave * WaveDuration - elapsed);

        private void Awake()
        {
            if (Application.isMobilePlatform)
                Screen.orientation = ScreenOrientation.Portrait;

            LoadProgress();
            CreateArena();
            PrepareBattlePalette();
            PrepareChapterGrounds();
            PrepareDefenseDepth();
            PrepareWeaponPositions();
            PrepareOrganicCombat();
            PrepareBattleAudio();
            PrepareUiAudio();
            PrepareMusic();
            PrepareBattleAnimation();
            PrepareImpactFeedback();
            PrepareProjectiles();
            PrepareGateAnimation();
            ResetRun();
            state = RunState.Ready;
        }

        private void Update()
        {
            if (lastScreenWidth != Screen.width || lastScreenHeight != Screen.height)
                FitCamera();

#if UNITY_EDITOR
            if (battleReplay != null)
            {
                AdvanceBattleReplay();
                return;
            }
#endif
            AdvanceAd(Time.unscaledDeltaTime);
            UpdateMusic();
            UpdateRunwayLights();
            if (state == RunState.Fighting)
            {
#if UNITY_EDITOR
                BeginTraceFrame(Time.deltaTime);
#endif
                UpdateWeaponInput(Time.deltaTime);
                AdvanceRun(Time.deltaTime);
                UpdateHoverFields(Time.deltaTime);
#if UNITY_EDITOR
                EndTraceFrame();
#endif
            }
            else
            {
#if UNITY_EDITOR
                if (battleCapture != null)
                    SaveBattleCapture();
#endif
                dragPointer = NoPointer;
                CancelSniperAim();
                if (state == RunState.Breaching)
                    AdvanceGateBreach(Time.deltaTime);
                else if (state == RunState.BetweenWaves)
                    AdvanceWaveTransition(Time.deltaTime);
            }
            UpdateHudMotion(Time.unscaledDeltaTime);
        }

        private void ResetRun()
        {
            SettleFailedRun();
            usedWaveRetry = choosingRetryWeapon = failureRewardSettled = false;
            battleTechniqueUntil = 0f;
            for (int i = enemies.Count - 1; i >= 0; i--)
                ReleaseEnemy(i);
            ClearProjectiles();
            ClearEnemyDeaths();

            LoadStageBuild();
            buildDrop = BuildDrop.Waiting;
            offerBuildAfterDeployment = false;
            offerControlAfterDeployment = false;
            firstSupportWeapon = -1;
            queuedControlWeapon = -1;
            state = RunState.Fighting;
            wave = 1;
            waveSwarmIndex = 0;
            waveTransitionRemaining = 0f;
            kills = 0;
            CaptureWaveStart();
            runReward = 0;
            bonusClaimed = false;
            rewardAd = RewardAd.None;
            workshopSupplyRequest = null;
            integrity = MaxIntegrity;
            ResetHudMotion();
            elapsed = 0f;
            spawnDelay = 0.25f;
            ResetOrganicEnemyCues();
            shotDelay = 0f;
            bossSpawned = false;
            if (stageIndex == 0)
                requestedWeapon = openingWeapon;
            ResetWeaponPositions();
            ResetBattleAnimation();
            ClearBattleEffects();
            ResetImpactCamera();
            ResetBattleAudio();
            ResetGateAnimation();
            SelectChapterGround();
            if (stageIndex == 0)
                BeginWeaponDeployment(openingWeapon);
        }

        private void AdvanceRun(float delta)
        {
            if (AdvanceFormationSwap(delta) || StepWeaponReveal(delta))
                return;

            bool formationReady = FormationReady;
            if (formationReady && offerControlAfterDeployment)
            {
                offerControlAfterDeployment = false;
                state = RunState.ChoosingWaveControl;
                PlayUiSound(UiSound.UpgradeOffer);
                return;
            }
            if (formationReady && offerBuildAfterDeployment)
            {
                OfferStageBuild();
                return;
            }
            if (formationReady)
                elapsed = Mathf.Min(Wave * WaveDuration, elapsed + delta);
            UpdateBattleEffects(delta);
            UpdateTurretAnimation(delta);
            AdvanceGateHit(delta);
            UpdateSniper(delta);
            UpdateWeaponDeployment(delta);
            UpdateSupportPlatforms(delta);
            if (!formationReady)
                return;

            // Advance the spawn schedule and wave clock together so a fast clear
            // brings the next pack forward without adding extra packs to the wave.
            if (IsSecondStage && Wave < CurrentStage.Waves && waveSwarmIndex > 0 && enemies.Count == 0 &&
                destructionTimeLeft <= 0f && !HasPendingWaveImpact())
            {
                float idleTime = Mathf.Min(spawnDelay, WaveTimeLeft);
                float skipped = Mathf.Max(0f, idleTime - 1.2f);
                elapsed += skipped;
                spawnDelay -= skipped;
            }

            float bossDelay = FormationForWave(CurrentStage.Waves) switch
            {
                WaveFormation.BossPursuit => 28f,
                WaveFormation.BossSiege => 33f,
                _ => stageIndex == 0 ? 14f : IsSecondStage ? 30f : 36f
            };
            if (!bossSpawned && Wave == CurrentStage.Waves && elapsed >= RunDuration - WaveDuration + bossDelay)
            {
                SpawnStageBoss();
                bossSpawned = true;
                if (stageIndex is 1 or 2)
                    spawnDelay = Mathf.Max(spawnDelay, 5.5f);
            }

            if (WaveTimeLeft > 0f)
            {
                spawnDelay -= delta;
                if (spawnDelay <= 0f)
                {
                    SpawnSwarm();
                    spawnDelay += stageIndex == 0 ? OpeningSwarmInterval() : CampaignSwarmInterval(FormationForWave(Wave));
                }
            }

            MoveEnemies(delta);
            UpdateProjectiles(delta);
            if (integrity <= 0f)
            {
                StartGateBreach();
                return;
            }

            shotDelay = Mathf.Max(0f, shotDelay - delta);
            if (WeaponAvailableAt(PrecisionCannon, Wave) && !IsDeploying(PrecisionCannon) &&
                SupportCanFire(PrecisionCannon) && shotDelay <= 0f &&
                TryAimStraightCannon(out Vector2 direction))
            {
                bool precision = CannonPrecisionReady;
                Fire(direction, precision);
                if (precision)
                    cannonTechniqueTravel = 0f;
                float baseInterval = MortarAvailable || SniperAvailable ? 0.46f : 0.28f;
                bool manual = selectedWeapon == PrecisionCannon;
                if (manual && IsSecondStage)
                    baseInterval = 0.36f;
                float roleRate = manual ? 1f : CannonSupportFireRate;
                shotDelay = baseInterval / (roleRate * (1f + UpgradeRank(Upgrade.Rate, PrecisionCannon) * 0.24f));
            }

            AdvanceMortar(delta);
            AdvanceSniperSupport(delta);

            if (WaveTimeLeft > 0f || enemies.Count > 0 || destructionTimeLeft > 0f || HasPendingWaveImpact())
                return;

            if (wave >= CurrentStage.Waves)
            {
                EndRun(true);
                return;
            }

            ClearProjectiles();
            bool supportChoiceNext = stageIndex == 0 && Wave == 1;
            if (BuildRewardPending && !supportChoiceNext)
                OfferStageBuild();
            else
                BeginWaveTransition();
        }

        private void BeginWaveTransition()
        {
            waveTransitionRemaining = WaveTransitionDuration;
            state = RunState.BetweenWaves;
        }

        private void AdvanceWaveTransition(float delta)
        {
            waveTransitionRemaining = Mathf.Max(0f, waveTransitionRemaining - delta);
            if (waveTransitionRemaining > 0f)
                return;

            if (stageIndex == 0 && Wave == 1 && firstSupportWeapon < 0)
            {
                state = RunState.ChoosingSupport;
                PlayUiSound(UiSound.UpgradeOffer);
                return;
            }

            StartNextWave();
        }

        private void SelectFirstSupportWeapon(int weapon)
        {
            if (state != RunState.ChoosingSupport || weapon == openingWeapon ||
                weapon < PrecisionCannon || weapon > SniperWeapon)
                return;

            firstSupportWeapon = weapon;
            PlayUiSound(UiSound.UpgradeConfirm);
            StartNextWave();
        }

        private void StartNextWave()
        {
            mortarShotPending = false;
            bool hasQueuedControl = queuedControlWeapon >= 0;
            if (hasQueuedControl)
            {
                requestedWeapon = queuedControlWeapon;
                queuedControlWeapon = -1;
            }
            wave++;
            waveSwarmIndex = 0;
            cannonSteadyTime = cannonTechniqueTravel = 0f;
            if (stageIndex == 0 && Wave < CurrentStage.Waves && buildDrop == BuildDrop.Missed)
                buildDrop = BuildDrop.Waiting;
            CaptureWaveStart();
            int unlocked = -1;
            if (stageIndex == 0)
            {
                for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
                    if (Wave == WeaponUnlockWave(weapon))
                        unlocked = weapon;
            }
            offerControlAfterDeployment = unlocked >= 0 && !hasQueuedControl;
            offerBuildAfterDeployment = stageIndex == 0 && Wave == 2 && unlocked >= 0 && BuildRewardPending;
            spawnDelay = stageIndex == 0 && wave == CurrentStage.Waves ? 5f : 0.35f;
            PrepareWaveFormation(unlocked);
            RefreshWeaponUnlocks();
            state = RunState.Fighting;
        }

        private void SelectWaveControlWeapon(int weapon)
        {
            if (state != RunState.ChoosingWaveControl || weapon < PrecisionCannon || weapon > SniperWeapon ||
                !WeaponAvailableAt(weapon, Wave))
                return;

            requestedWeapon = weapon;
            choosingRetryWeapon = false;
            if (weapon != selectedWeapon)
                PrepareWaveFormation(-1);
            state = RunState.Fighting;
            PlayUiSound(UiSound.UpgradeConfirm);
        }

        private void PauseBattle()
        {
            if (state != RunState.Fighting && state != RunState.BetweenWaves)
                return;

            resumeBattleState = state;
            state = RunState.Paused;
            mortarShotPending = false;
            dragPointer = NoPointer;
            CancelSniperAim();
            if (battleAudio != null)
                battleAudio.Pause();
        }

        private void ResumeBattle()
        {
            if (state != RunState.Paused)
                return;

            state = resumeBattleState;
            if (battleAudio != null)
                battleAudio.UnPause();
        }

        private EnemyType ChooseEnemyType()
        {
            int heavyRate = CurrentStage.HeavyRate;
            int runnerRate = CurrentStage.RunnerRate;
            if (CurrentStage.Pattern == EnemyPattern.Surges)
            {
                bool armorSurge = Mathf.FloorToInt(elapsed / 8f) % 2 == 1;
                heavyRate = armorSurge ? heavyRate + 12 : heavyRate / 2;
                runnerRate = armorSurge ? runnerRate / 2 : runnerRate + 16;
            }

            int firstHeavyWave = CurrentStage.Pattern == EnemyPattern.Armor ? 2 : 3;
            int firstRunnerWave = CurrentStage.Pattern == EnemyPattern.Runners ? 1 : 2;
            int roll = Random.Range(0, 100);
            int heavyThreshold = Wave >= firstHeavyWave ? heavyRate : 0;
            if (roll < heavyThreshold)
                return EnemyType.Heavy;
            if (Wave >= firstRunnerWave && roll < heavyThreshold + runnerRate)
                return EnemyType.Runner;
            return EnemyType.Grunt;
        }

        private void Spawn(EnemyType type)
        {
            SpawnEnemy(type, null);
        }

        private void SpawnEnemy(EnemyType type, Vector2? formationOffset)
        {
            SpawnEnemyWithVariant(type, formationOffset, null);
        }

        private void SpawnEnemyWithVariant(EnemyType type, Vector2? formationOffset, HordeVariant variant)
        {
            if (enemyPool.Count == 0)
            {
                SpriteRenderer body = Shape("Enemy", square, Vector2.zero, Vector2.one, Color.white, 4);
                enemySpriteMaterial = body.sharedMaterial;
                SpriteRenderer bar = Shape("Health", square, Vector2.zero, Vector2.one, Mint, 5);
                bar.transform.SetParent(body.transform, false);
                SpriteRenderer shadow = Shape("Enemy contact shadow", circle, Vector2.zero, Vector2.one,
                    new Color(0.02f, 0.04f, 0.13f, 0.50f), 1);
                shadow.transform.SetParent(body.transform, false);
                enemyPool.Push(new Enemy { Body = body, HealthBar = bar, GroundShadow = shadow });
            }

            Enemy enemy = enemyPool.Pop();
            if (enemy.ColossusFrontContact != null)
            {
                enemy.ColossusFrontContact.enabled = false;
                enemy.ColossusRearContact.enabled = false;
                Color shadow = enemy.GroundShadow.color;
                shadow.a = 0.50f;
                enemy.GroundShadow.color = shadow;
            }
            float difficulty = CurrentStage.Difficulty * (1f + 0.11f * (Wave - 1));
            switch (type)
            {
                case EnemyType.Runner:
                    SetupEnemy(enemy, 20f * difficulty, 2.4f, 3.5f, 0.49f * 3f, Amber, circle);
                    break;
                case EnemyType.Moonwing:
                    SetupEnemy(enemy, 20f * difficulty, 1.95f, 2.0f, 0.69f, Mint, circle);
                    break;
                case EnemyType.Stonekin:
                    SetupEnemy(enemy, 22f * difficulty, 1.42f, 2.10f, 0.88f, Violet, circle);
                    break;
                case EnemyType.Heavy:
                    SetupEnemy(enemy, 68f * difficulty, 0.93f, 7f, 0.86f, Coral, square);
                    break;
                case EnemyType.Boss:
                    float bossSpeed = CurrentStage.Pattern == EnemyPattern.Runners ? 0.78f : 0.52f;
                    float bossHealth = IsSecondStage ? 440f : CurrentStage.Pattern == EnemyPattern.Armor ? 660f : 540f;
                    SetupEnemy(enemy, bossHealth * difficulty, bossSpeed, IsSecondStage ? 15f : 21f, 3.35f, Violet, circle);
                    break;
                case EnemyType.Critter:
                    SetupEnemy(enemy, 9f * difficulty, Random.Range(1.35f, 1.65f), 1.10f, 1.20f, Mint, circle);
                    break;
                case EnemyType.BuildCarrier:
                    SetupEnemy(enemy, (IsSecondStage ? 102f : 156f) * difficulty, 1.33f, 0f, BuildCarrierSize, Amber, circle);
                    break;
                case EnemyType.Colossus:
                    bool openingColossus = stageIndex == 0;
                    SetupEnemy(enemy, (openingColossus ? 480f : 760f) * difficulty,
                        openingColossus ? 0.76f : 0.92f, openingColossus ? 11f : 21f, 12.72f, Violet, circle);
                    enemy.Body.transform.localScale = new Vector3(8.80f * EnemyScaleMultiplier, enemy.Size, 1f);
                    break;
                case EnemyType.EmberRunner:
                    SetupEnemy(enemy, 17f * difficulty, 2.10f, 2.4f, 1.92f, Amber, circle);
                    break;
                case EnemyType.BoneOgre:
                    SetupEnemy(enemy, 48f * difficulty, 0.98f, 5f, 1.85f, Mint, circle);
                    break;
                default:
                    SetupEnemy(enemy, 28f * difficulty, 1.45f, 4.5f, 1.89f, new Color32(174, 196, 204, 255), square);
                    break;
            }

            ApplyCampaignEnemyPressure(enemy, type);
            enemy.Type = type;
            enemy.Variant = variant;
            string hordeKey = variant != null ? variant.ArtKey : type == EnemyType.Boss ? "GateWarden" : null;
            enemy.HordeFrames = hordeKey != null ? LoadHordeFrames(hordeKey) : null;
            enemy.StrideAngle = 0f;
            enemy.StrideWeight = 1f;
            enemy.MotionAction = 0f;
            enemy.TraitTimer = variant?.Trait == HordeTrait.Spitter ? SpitterWindup : 0f;
            if (variant != null)
            {
                enemy.MaxHealth *= variant.Health;
                enemy.Health = enemy.MaxHealth;
                enemy.Speed *= variant.Speed;
                enemy.Size *= variant.Size;
                enemy.Body.transform.localScale *= variant.Size;
            }
            enemy.HealthBar.sortingOrder = type == EnemyType.BuildCarrier ? 8 : 5;
            if (enemy.Body.sharedMaterial != enemySpriteMaterial)
                enemy.Body.SetPropertyBlock(null);
            enemy.Body.sharedMaterial = enemy.HordeFrames != null ? enemySpriteMaterial :
                EnemyStrideMaterial(type) ?? enemyPalettes[(int)type] ?? enemySpriteMaterial;
            bool upright = type == EnemyType.EmberRunner || type == EnemyType.BoneOgre ||
                type == EnemyType.Boss || type == EnemyType.Stonekin;
            enemy.GroundShadow.transform.localPosition = Vector3.down * (upright ? 0.43f : 0.23f);
            enemy.GroundShadow.enabled = true;
            enemy.GroundShadow.transform.localScale = upright ? new Vector3(0.60f, 0.22f, 1f) :
                new Vector3(0.85f, 0.43f, 1f);
            if (type == EnemyType.Moonwing)
                enemy.GroundShadow.transform.localScale = new Vector3(0.82f, 0.27f, 1f);
            if (type == EnemyType.Colossus)
            {
                enemy.GroundShadow.transform.localPosition = Vector3.down * 0.42f;
                enemy.GroundShadow.transform.localScale = new Vector3(0.62f, 0.11f, 1f);
            }
            if (enemy.HordeFrames == null)
                ApplyOrganicArt(enemy);
            else
            {
                enemy.Body.gameObject.name = variant != null ? variant.Name : "门冠守卫";
                enemy.Body.flipX = enemy.Body.flipY = false;
                enemy.Body.sprite = enemy.HordeFrames[0];
                enemy.Body.color = enemy.Color = Color.white;
            }
            BindHordeRenderer(enemy, hordeKey);
            ConfigureCrowdFootprint(enemy, upright);
            Vector2 start = transform.InverseTransformPoint(spawnBand.position);
            float halfWidth = spawnBand.localScale.x * 0.5f;
            if (formationOffset.HasValue)
                start += formationOffset.Value;
            else if (type != EnemyType.Boss && type != EnemyType.Colossus)
                start.x += Random.Range(-halfWidth, halfWidth);
            else if (type == EnemyType.Colossus)
                start.y = Mathf.Max(start.y, PortraitCameraSize + enemy.Size * 0.5f + 0.22f);
            // Preserve approach time after moving the wall forward to make room for the weapon rows.
            float originalApproach = start.y - (OriginalGateY + 0.18f + enemy.Size * 0.5f);
            if (originalApproach > 0f)
                enemy.Speed *= Mathf.Clamp01((originalApproach - (GateY - OriginalGateY)) / originalApproach);
            enemy.Position = start;
            enemy.StrideAngle = Mathf.Repeat(3.1f * start.x + 2.2f * start.y, Mathf.PI * 2f);
            enemy.SpawnLaneX = start.x;
            if (type == EnemyType.BuildCarrier)
                activeBuildCarrier = enemy;
            else
                RouteAroundBuildCarrier(enemy, activeBuildCarrier?.Position.y ?? 0f, float.MaxValue);
            PrepareGateCharge(enemy);
            UpdateEnemyAnimation(enemy, 0f);
            enemy.CrowdLift = enemy.Type == EnemyType.Moonwing ? MoonwingLift(enemy, enemy.Position.y) : 0f;
            UpdateEnemyRenderPosition(enemy);
            PrepareEnemyHealthTrack(enemy);
            enemy.Body.gameObject.SetActive(true);
            UpdateEnemyHealthBar(enemy);
            enemies.Add(enemy);
        }

        private static void SetupEnemy(Enemy enemy, float health, float speed, float damage, float size,
            Color color, Sprite sprite)
        {
            enemy.Health = health;
            enemy.MaxHealth = health;
            enemy.Speed = speed;
            enemy.ContactDamage = damage;
            enemy.SlowTime = 0f;
            enemy.FlashTime = 0f;
            enemy.PoseHold = 0f;
            enemy.DeathAge = 0f;
            enemy.DeathDuration = 0f;
            enemy.HitReactionTime = 0f;
            enemy.HitDisplacement = Vector2.zero;
            enemy.ArtAge = 0f;
            enemy.ContactAge = 0f;
            enemy.HissAge = -1f;
            enemy.SlamAge = -1f;
            enemy.SlamCooldown = 0f;
            enemy.ColossusHasAttacked = false;
            enemy.SlamPoseHold = 0f;
            enemy.SlamWeakened = false;
            enemy.GuardOpenTime = 0f;
            enemy.EmberBurstAge = -1f;
            enemy.Size = size * EnemyScaleMultiplier;
            enemy.Color = color;
            enemy.Body.color = color;
            enemy.Body.sprite = sprite;
            enemy.Body.transform.localScale = new Vector3(enemy.Size, enemy.Size, 1f);
        }

        private void MoveEnemies(float delta)
        {
            Enemy carrier = activeBuildCarrier;
            if (carrier != null)
                carrier.Position.y = NextEnemyY(carrier, EnemyStopY(carrier), delta);

            foreach (Enemy enemy in enemies)
            {
                enemy.GuardOpenTime = Mathf.Max(0f, enemy.GuardOpenTime - delta);
                if (UsesColossusVideo(enemy) || UsesMossMotionVideo(enemy) ||
                    UsesEmberFoxMotionVideo(enemy) || UsesStonekinMotionVideo(enemy) || UsesGateWardenMotion(enemy))
                    enemy.PreviousStrideY = enemy.Position.y;
                if (enemy != carrier)
                    enemy.Position.y = NextEnemyY(enemy, EnemyStopY(enemy), delta);
                RouteAroundBuildCarrier(enemy, carrier?.Position.y ?? 0f, 4.6f * delta);
                enemy.CrowdLift = enemy.Type == EnemyType.Moonwing ? MoonwingLift(enemy, enemy.Position.y) : 0f;
            }
            ResolveCrowdMovement(delta);

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                float stopY = EnemyStopY(enemy);
                if (enemy.Position.y <= stopY)
                {
                    if (enemy.Type == EnemyType.BuildCarrier)
                    {
                        buildDrop = BuildDrop.Missed;
                        ReleaseEnemy(i);
                        continue;
                    }
                    if (enemy.Variant?.Trait == HordeTrait.Spitter)
                    {
                        StrikeGateFromRange(enemy, delta);
                    }
                    else if (enemy.CarriesGateCharge)
                    {
                        DetonateGateCharge(enemy);
                    }
                    else if (enemy.Type == EnemyType.EmberRunner)
                    {
                        if (AdvanceEmberBurst(enemy, delta))
                        {
                            BeginEnemyDeath(i, burst: true);
                            continue;
                        }
                    }
                    else if (!UsesAnimatedWallSlam(enemy) && !UsesStonekinWallStrike(enemy))
                    {
                        integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * delta);
                        if (enemy.HordeRenderer == null || !enemy.HordeRenderer.enabled)
                            NotifyGateContact(enemy.Position.x);
                    }
                }

                if (enemy.Variant?.Trait == HordeTrait.Regrowth && enemy.Health > 0f && enemy.Health < enemy.MaxHealth)
                {
                    enemy.TraitTimer -= delta;
                    if (enemy.TraitTimer <= 0f)
                    {
                        enemy.Health = Mathf.Min(enemy.MaxHealth, enemy.Health + enemy.MaxHealth * 0.035f * delta);
                        UpdateEnemyHealthBar(enemy);
                    }
                }
                if (IsGuardedStageBoss(enemy))
                    UpdateEnemyHealthBar(enemy);
                enemy.FlashTime = Mathf.Max(0f, enemy.FlashTime - delta);
                enemy.HitReactionTime = Mathf.Max(0f, enemy.HitReactionTime - delta);
                UpdateEnemyHitColor(enemy);
                UpdateEnemyAnimation(enemy, delta);
                enemy.CrowdLift = enemy.Type == EnemyType.Moonwing ? MoonwingLift(enemy, enemy.Position.y) : 0f;
                UpdateEnemyRenderPosition(enemy);
                UpdateGateChargeArt(enemy);
                enemy.SlowTime -= delta;
            }
        }

        private float EnemyGateLine => GateY + 0.18f;

        private float EnemyStopY(Enemy enemy) => EnemyGateLine + enemy.Size * 0.5f +
            (enemy.Variant?.Trait == HordeTrait.Spitter ? 1.10f : 0f);

        private static float NextEnemyY(Enemy enemy, float stopY, float delta)
        {
            float speed = enemy.SlowTime > 0f ? enemy.Speed * 0.48f : enemy.Speed;
            if (enemy.Variant?.Trait == HordeTrait.Rush && enemy.Health < enemy.MaxHealth * 0.55f)
                speed *= 1.40f;
            return Mathf.MoveTowards(enemy.Position.y, stopY, speed * delta);
        }

        private static void ConfigureCrowdFootprint(Enemy enemy, bool upright)
        {
            Vector3 scale = enemy.Body.transform.localScale;
            Vector2 footprint = upright ? new Vector2(0.32f, 0.23f) : new Vector2(0.35f, 0.33f);
            if (enemy.Type == EnemyType.Moonwing)
                footprint = new Vector2(0.60f, 0.28f);

            enemy.CrowdHalfSize = new Vector2(scale.x * footprint.x, scale.y * footprint.y);
            float footOffset = enemy.Type == EnemyType.Moonwing ? -0.16f : enemy.GroundShadow.transform.localPosition.y;
            enemy.CrowdFootOffset = scale.y * footOffset;
            enemy.CrowdMobility = Mathf.Clamp(0.45f / enemy.Size, 0.24f, 1f);

            // Keep the body of an elite clear while letting sprites overlap around its silhouette.
            switch (enemy.Type)
            {
                case EnemyType.BuildCarrier:
                case EnemyType.Colossus:
                    enemy.CrowdBodyHalfSize = new Vector2(scale.x * 0.38f, scale.y * 0.41f);
                    break;
                case EnemyType.Boss:
                    enemy.CrowdBodyHalfSize = new Vector2(scale.x * 0.30f, scale.y * 0.36f);
                    break;
                default:
                    enemy.CrowdBodyHalfSize = Vector2.zero;
                    break;
            }
        }

        private void ResolveCrowdMovement(float delta)
        {
            if (enemies.Count < 2)
                return;

            crowdBlockers.Clear();
            Vector2 largestFootprint = Vector2.zero;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                enemy.CrowdIndex = i;
                if (enemy.CrowdBodyHalfSize.x > 0f)
                    crowdBlockers.Add(enemy);
                else
                    largestFootprint = Vector2.Max(largestFootprint, enemy.CrowdHalfSize);
            }

            float laneEdge = spawnBand.localScale.x * 0.5f;
            float gateLine = EnemyGateLine;
            float maximumPush = Mathf.Min(0.19f, 5f * delta);
            // Simultaneous corrections let either neighbor give way instead of queuing by depth.
            for (int pass = 0; pass < 3; pass++)
            {
                BuildCrowdCells();
                foreach (Enemy enemy in enemies)
                {
                    if (enemy.CrowdBodyHalfSize.x == 0f)
                        PushNearbyEnemies(enemy, largestFootprint, gateLine, laneEdge, maximumPush, resolveCore: false);

                    foreach (Enemy blocker in crowdBlockers)
                    {
                        if (blocker.CrowdBodyHalfSize.x > enemy.CrowdBodyHalfSize.x)
                            enemy.CrowdPush += LargeEnemySeparation(enemy, blocker, laneEdge, gateLine);
                    }
                }

                foreach (Enemy enemy in enemies)
                {
                    Vector2 position = enemy.Position + Vector2.ClampMagnitude(enemy.CrowdPush, maximumPush);
                    enemy.Position = ConstrainCrowdPosition(enemy, position, gateLine, laneEdge);
                }
            }

            // Resolve the innermost contacts directly so opposing pushes cannot cancel and stack two feet.
            float blockerPush = Mathf.Min(0.31f, 10f * delta);
            for (int pass = 0; pass < 3; pass++)
            {
                ResolveEliteCrowdContacts(laneEdge, gateLine, blockerPush, 0.90f);

                // Let creatures pushed away from an elite make room for each other in the same pass.
                BuildCrowdCells();
                foreach (Enemy enemy in enemies)
                {
                    if (enemy.CrowdBodyHalfSize.x == 0f)
                        PushNearbyEnemies(enemy, largestFootprint, gateLine, laneEdge, maximumPush, resolveCore: true);
                }
            }
            ResolveEliteCrowdContacts(laneEdge, gateLine, blockerPush, 0.83f);
            ClearCrowdCells();
            crowdBlockers.Clear();
        }

        private void ResolveEliteCrowdContacts(float laneEdge, float gateLine, float pushLimit, float clearance)
        {
            foreach (Enemy blocker in crowdBlockers)
            {
                foreach (Enemy enemy in enemies)
                {
                    if (blocker.CrowdBodyHalfSize.x <= enemy.CrowdBodyHalfSize.x)
                        continue;

                    Vector2 displacement = LargeEnemySeparation(enemy, blocker, laneEdge, gateLine, clearance);
                    if (displacement != Vector2.zero)
                        enemy.Position = ConstrainCrowdPosition(enemy,
                            enemy.Position + Vector2.ClampMagnitude(displacement, pushLimit), gateLine, laneEdge);
                }
            }
        }

        private static Vector2 ConstrainCrowdPosition(Enemy enemy, Vector2 position, float gateLine, float laneEdge)
        {
            float edge = Mathf.Max(0f, laneEdge - enemy.CrowdHalfSize.x);
            float floor = gateLine + enemy.Size * 0.5f;
            return new Vector2(Mathf.Clamp(position.x, -edge, edge), Mathf.Max(floor, position.y));
        }

        private void ClearCrowdCells()
        {
            foreach (List<Enemy> cell in crowdCells.Values)
            {
                cell.Clear();
                crowdCellPool.Push(cell);
            }
            crowdCells.Clear();
        }

        private static Vector2Int CrowdCell(Vector2 point)
        {
            return new Vector2Int(Mathf.FloorToInt(point.x / CrowdCellSize), Mathf.FloorToInt(point.y / CrowdCellSize));
        }

        private void BuildCrowdCells()
        {
            ClearCrowdCells();
            foreach (Enemy enemy in enemies)
            {
                enemy.CrowdPush = Vector2.zero;
                if (enemy.CrowdBodyHalfSize.x > 0f)
                    continue;

                Vector2Int key = CrowdCell(enemy.CrowdFoot);
                if (!crowdCells.TryGetValue(key, out List<Enemy> cell))
                {
                    cell = crowdCellPool.Count > 0 ? crowdCellPool.Pop() : new List<Enemy>();
                    crowdCells.Add(key, cell);
                }
                cell.Add(enemy);
            }
        }

        private void PushNearbyEnemies(Enemy enemy, Vector2 largestFootprint, float gateLine, float laneEdge,
            float maximumPush, bool resolveCore)
        {
            Vector2 foot = enemy.CrowdFoot;
            float footprintScale = resolveCore ? 0.72f : 1f;
            Vector2 reach = (enemy.CrowdHalfSize + largestFootprint + Vector2.one * CrowdGap) * footprintScale;
            if (resolveCore)
                reach += Vector2.one * maximumPush;
            Vector2Int minCell = CrowdCell(foot - reach);
            Vector2Int maxCell = CrowdCell(foot + reach);
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                for (int x = minCell.x; x <= maxCell.x; x++)
                {
                    if (!crowdCells.TryGetValue(new Vector2Int(x, y), out List<Enemy> neighbors))
                        continue;

                    foreach (Enemy other in neighbors)
                    {
                        if (other.CrowdIndex <= enemy.CrowdIndex)
                            continue;

                        Vector2 difference = foot - other.CrowdFoot;
                        float width = (enemy.CrowdHalfSize.x + other.CrowdHalfSize.x + CrowdGap) * footprintScale;
                        float depth = (enemy.CrowdHalfSize.y + other.CrowdHalfSize.y + CrowdGap) * footprintScale;
                        if (Mathf.Abs(difference.x) >= width || Mathf.Abs(difference.y) >= depth)
                            continue;

                        float side = ((enemy.CrowdIndex + other.CrowdIndex) & 1) == 0 ? 1f : -1f;
                        Vector2 displacement = CrowdSeparation(difference, new Vector2(width, depth), side);
                        if (displacement == Vector2.zero)
                            continue;

                        float enemyEdge = Mathf.Max(0f, laneEdge - enemy.CrowdHalfSize.x);
                        float otherEdge = Mathf.Max(0f, laneEdge - other.CrowdHalfSize.x);
                        if (resolveCore && Mathf.Abs(difference.x) < width * 0.70f &&
                            Mathf.Abs(foot.x) > enemyEdge - 0.24f &&
                            Mathf.Abs(other.Position.x) > otherEdge - 0.24f)
                        {
                            // Give tightly packed neighbors a way inward when both are pinned to the same edge.
                            float vertical = difference.y / depth;
                            float horizontal = width * Mathf.Sqrt(1f - vertical * vertical);
                            float direction = Mathf.Abs(difference.x) > 0.001f ? Mathf.Sign(difference.x) : side;
                            displacement = Vector2.right * (direction * horizontal - difference.x);
                        }

                        float share = enemy.CrowdMobility / (enemy.CrowdMobility + other.CrowdMobility);
                        Vector2 enemyPush = displacement * share;
                        Vector2 otherPush = -displacement * (1f - share);
                        float enemyX = foot.x + enemyPush.x;
                        float otherX = other.Position.x + otherPush.x;
                        float blockedX = Mathf.Clamp(enemyX, -enemyEdge, enemyEdge) - enemyX +
                            Mathf.Clamp(otherX, -otherEdge, otherEdge) - otherX;
                        enemyPush.x += blockedX;
                        otherPush.x += blockedX;
                        // Transfer any motion the gate blocks to the neighbor behind.
                        float blockedEnemy = gateLine + enemy.Size * 0.5f - (enemy.Position.y + enemyPush.y);
                        float blockedOther = gateLine + other.Size * 0.5f - (other.Position.y + otherPush.y);
                        float blocked = Mathf.Max(0f, Mathf.Max(blockedEnemy, blockedOther));
                        enemyPush.y += blocked;
                        otherPush.y += blocked;
                        if (resolveCore)
                        {
                            enemy.Position = ConstrainCrowdPosition(enemy,
                                enemy.Position + Vector2.ClampMagnitude(enemyPush, maximumPush), gateLine, laneEdge);
                            other.Position = ConstrainCrowdPosition(other,
                                other.Position + Vector2.ClampMagnitude(otherPush, maximumPush), gateLine, laneEdge);
                            foot = enemy.CrowdFoot;
                        }
                        else
                        {
                            enemy.CrowdPush += enemyPush;
                            other.CrowdPush += otherPush;
                        }
                    }
                }
            }
        }

        private Vector2 LargeEnemySeparation(Enemy enemy, Enemy blocker, float laneEdge, float gateLine,
            float clearance = 1f)
        {
            Vector2 difference = enemy.Position - blocker.Position + Vector2.up * (enemy.CrowdLift - blocker.CrowdLift);
            Vector2 span = (blocker.CrowdBodyHalfSize + enemy.CrowdHalfSize + Vector2.one * CrowdGap) * clearance;
            float inward = blocker.Position.x < 0f ? 1f : -1f;
            Vector2 displacement = CrowdSeparation(difference, span, inward);
            if (displacement == Vector2.zero)
                return Vector2.zero;

            float edge = Mathf.Max(0f, laneEdge - enemy.CrowdHalfSize.x);
            float floor = gateLine + enemy.Size * 0.5f;
            if (enemy.Position.y + displacement.y < floor)
            {
                // At the gate, slide along the floor instead of repeatedly pushing into it.
                float gateOffset = floor - enemy.Position.y;
                float vertical = (difference.y + gateOffset) / span.y;
                float reach = span.x * Mathf.Sqrt(Mathf.Max(0f, 1f - vertical * vertical));
                float lateral = Mathf.Sign(difference.x) * reach;
                float sideExit = blocker.Position.x + lateral;
                if (Mathf.Abs(sideExit) > edge)
                    sideExit = blocker.Position.x - lateral;
                if (Mathf.Abs(sideExit) <= edge)
                    return new Vector2(sideExit - enemy.Position.x, gateOffset);
            }

            float exitX = Mathf.Clamp(enemy.Position.x + displacement.x, -edge, edge);
            if (Mathf.Abs(exitX - enemy.Position.x - displacement.x) > 0.001f)
            {
                // If the side wall closes the opening, move along the large enemy's flank.
                float across = (exitX - blocker.Position.x) / span.x;
                float depth = span.y * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
                float exitY = difference.y < 0f && enemy.Position.y - depth - difference.y >= floor
                    ? -depth : depth;
                displacement = new Vector2(exitX - enemy.Position.x, exitY - difference.y);
            }
            return displacement;
        }

        private static Vector2 CrowdSeparation(Vector2 difference, Vector2 span, float side)
        {
            float distanceSquared = (difference / span).sqrMagnitude;
            if (distanceSquared >= 1f)
                return Vector2.zero;
            if (distanceSquared <= 0.000001f)
                return Vector2.right * (span.x * side);
            return difference * (1f / Mathf.Sqrt(distanceSquared) - 1f);
        }

        private void Fire(Vector2 direction, bool precision = false)
        {
#if UNITY_EDITOR
            CountTraceShot(PrecisionCannon);
            if (selectedWeapon == PrecisionCannon)
                campaignAudit?.CountProfileCannonShot(precision);
#endif
            cannonFacing = direction;
            cannonShotAge = 0f;
            UpdateTurretAnimation(0f);
            PlayEmplacementEffects(direction);
            PlayBattleSound(turretShotClip, ref nextShotSound, 0.10f, WeaponSoundVolume(PrecisionCannon, 0.46f));
            float ammoPackBonus = 5f * UpgradeRank(Upgrade.Mortar, PrecisionCannon);
            float damage = 23f + 2f * progress.gunRank + 7f * UpgradeRank(Upgrade.Power, PrecisionCannon) + ammoPackBonus;
            if (IsOpeningWave)
                damage += 6f;
            else if (IsSecondStage && selectedWeapon == PrecisionCannon)
                damage += 12f;
            int twinRank = UpgradeRank(Upgrade.Twin, PrecisionCannon);
            LaunchStraightShell(damage, twinRank > 0 ? -0.10f : 0f, true, direction, ammoPackBonus, precision);
            if (twinRank > 0)
            {
                float multiplier = TwinShotMultiplier(twinRank);
                LaunchStraightShell(damage * multiplier, 0.10f, false, direction, ammoPackBonus * multiplier);
            }
        }

        private void RemoveDefeatedEnemies()
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                if (enemy.Health > 0f)
                    continue;

                if (enemy.Type == EnemyType.BuildCarrier)
                {
                    buildDrop = BuildDrop.Recovered;
                    PlayUiSound(UiSound.UpgradeConfirm);
                }
                PlayBattleSound(enemyDestroyedClip, ref nextDestructionSound, 0.23f, 0.35f);
                kills++;
                BeginEnemyDeath(i);
            }
        }

        private void Hit(Enemy target, float damage, Vector2 direction)
        {
            Vector2 impact = EnemyAimPoint(target);
            if (target.Type == EnemyType.Colossus)
                impact.y = Mathf.Min(target.Position.y - target.Size * 0.31f, PortraitCameraSize - 0.9f);
            int chillRank = UpgradeRank(Upgrade.Chill, PrecisionCannon);
            bool heavyShot = UpgradeRank(Upgrade.Power, PrecisionCannon) > 0;
            if (target.Variant?.Trait == HordeTrait.Armored)
                damage *= Mathf.Min(1.45f, 0.58f + 0.22f * UpgradeRank(Upgrade.ArmorBreaker, PrecisionCannon));
            DamageEnemy(target, damage, chillRank, direction, heavyShot ? 0.75f : 0.55f);
            bool standard = UsesStandardShell;
            ShellArt upgraded = UpgradedShell;
            AudioClip impactClip = chillRank > 0 ? frostImpactClip ?? metalImpactClip :
                heavyShot ? heavyImpactClip ?? metalImpactClip : metalImpactClip;
            impactClip = (standard ? standardShellHit : upgraded?.Hit) ?? impactClip;
            PlayBattleSound(impactClip, ref nextHitSound, 0.075f,
                WeaponSoundVolume(PrecisionCannon, heavyShot ? 0.61f : 0.49f));
            Sprite[] directEffect = chillRank > 0 ? frostEffect : heavyShot ? heavyShotEffect : normalHitEffect;
            Sprite[] extracted = standard ? standardShellSparks : upgraded?.Impact;
            if (extracted != null && extracted.Length > 0)
                directEffect = extracted;
            float impactSize = Mathf.Clamp(target.Size * 0.76f, standard ? 0.66f : 1.05f, 1.65f);
            PlayBattleEffect(directEffect, impact, impactSize, standard ? 36f : chillRank > 0 ? 30f : 48f,
                waitForWaveEnd: true);
            Color impactTint = chillRank > 0 ? Mint : WeaponAccent[PrecisionCannon];
            PlayImpactAccent(impactSpark, impact, new Vector2(0.24f, 0.048f) * impactSize, Vector2.up * 0.65f,
                90f, 0.09f, impactTint, 0.45f);
            PlayImpactAccent(impactSpark, impact, new Vector2(0.15f, 0.028f) * impactSize, new Vector2(-1.5f, 1.7f),
                132f, 0.13f, impactTint, 0.20f);
            PlayImpactAccent(impactSpark, impact, new Vector2(0.12f, 0.027f) * impactSize, new Vector2(1.8f, 1.2f),
                34f, 0.11f, impactTint, 0.18f);
        }

        private void DamageEnemy(Enemy enemy, float damage, int chillRank, Vector2 direction, float strength)
        {
            if (IsGuardedStageBoss(enemy) && enemy.GuardOpenTime <= 0f)
                damage *= enemy.Position.y > EnemyStopY(enemy) + 0.01f ? 0.46f : 0.38f;
            if (enemy.Variant?.Trait == HordeTrait.Regrowth)
                enemy.TraitTimer = 2.4f;
            enemy.Health = Mathf.Max(0f, enemy.Health - damage);
            if (chillRank > 0)
            {
                if (enemy.Health > 0f && enemy.SlowTime <= 0f)
                {
                    Vector2 point = EnemyAimPoint(enemy) - Vector2.up * enemy.CrowdBodyHalfSize.y * 0.5f;
                    PlayImpactAccent(impactRing, point, Vector2.one * Mathf.Clamp(enemy.Size, 0.46f, 1.6f),
                        Vector2.zero, 0f, 0.28f, new Color32(127, 237, 255, 220), 1.65f);
                }
                enemy.SlowTime = Mathf.Max(enemy.SlowTime, 1.0f + 0.35f * chillRank);
            }
            ReactToEnemyHit(enemy, direction, strength);
            UpdateEnemyHealthBar(enemy);
        }

        private static bool IsFastEnemy(EnemyType type)
        {
            return type == EnemyType.Runner || type == EnemyType.EmberRunner || type == EnemyType.Moonwing;
        }

        private static float FastEnemyDamage(Enemy enemy, int sixths)
        {
            // Keep the hit budget intact until the caller applies its weapon and support multipliers.
            return enemy.MaxHealth * (sixths / 6f + 0.00001f);
        }

        private void UpdateEnemyHealthBar(Enemy enemy)
        {
            enemy.HealthBar.color = enemy.Type == EnemyType.BuildCarrier ? Amber : enemy.Variant?.Accent ?? Mint;
            if (IsGuardedStageBoss(enemy))
                enemy.HealthBar.color = CanWeakenSlam(enemy) ? Amber : enemy.GuardOpenTime > 0f ? Mint : Vibe20.Cyan;
            enemy.HealthBar.enabled = enemy.Type == EnemyType.Boss || enemy.Type == EnemyType.Colossus || enemy.Type == EnemyType.BuildCarrier ||
                enemy.Variant != null || enemy.Health < enemy.MaxHealth;
            float width = Mathf.Clamp01(enemy.Health / enemy.MaxHealth);
            if (enemy.Type == EnemyType.BuildCarrier)
            {
                float fillWidth = (BuildHealthBarWidth - 0.10f) / BuildCarrierSize;
                enemy.HealthBar.transform.localScale = new Vector3(width * fillWidth, 0.083f / BuildCarrierSize, 1f);
                enemy.HealthBar.transform.localPosition = new Vector3((width - 1f) * fillWidth * 0.5f, BuildHealthBarY, 0f);
                return;
            }
            if (enemy.Type is EnemyType.Boss or EnemyType.Colossus)
            {
                Vector3 trackSize = enemy.HealthTrack.transform.localScale;
                float fillWidth = trackSize.x * 0.96f;
                enemy.HealthBar.transform.localScale = new Vector3(fillWidth * width, trackSize.y * 0.68f, 1f);
                enemy.HealthBar.transform.localPosition = enemy.HealthTrack.transform.localPosition +
                    Vector3.right * ((width - 1f) * fillWidth * 0.5f);
                return;
            }
            enemy.HealthBar.transform.localScale = new Vector3(width, 0.038f / enemy.Size, 1f);
            enemy.HealthBar.transform.localPosition = new Vector3((width - 1f) * 0.5f, 0.68f, 0f);
        }

        private void ReleaseEnemy(int index)
        {
            Enemy enemy = enemies[index];
            if (enemy == activeBuildCarrier)
                activeBuildCarrier = null;
            enemies.RemoveAt(index);
            PoolEnemy(enemy);
        }

        private void PoolEnemy(Enemy enemy)
        {
            enemy.Body.gameObject.SetActive(false);
            enemyPool.Push(enemy);
        }

        private bool BuildRewardPending => !stageBuildApplied && buildDrop == BuildDrop.Recovered;

        private void OfferStageBuild()
        {
            eligibleUpgrades.Clear();
            for (int i = 0; i < upgradeRanks.Length; i++)
            {
                Upgrade upgrade = (Upgrade)i;
                if (stageIndex + 1 >= UpgradeUnlockStage(upgrade) && HasUpgradeRecipient(upgrade))
                    eligibleUpgrades.Add(upgrade);
            }

            if (stageIndex > 0 && integrity < MaxIntegrity)
                eligibleUpgrades.Add(Upgrade.RepairGate);

            int count = 0;
            DrawBuildCard(ref count, UpgradeKind.Stat);
            DrawBuildCard(ref count, UpgradeKind.Mechanic);
            while (count < Mathf.Min(choices.Length, eligibleUpgrades.Count))
                DrawBuildCard(ref count);
            for (int i = count - 1; i > 0; i--)
            {
                int index = Random.Range(0, i + 1);
                (choices[i], choices[index]) = (choices[index], choices[i]);
            }
            selectedUpgradeCard = -1;
            if (eligibleUpgrades.Count == 0)
            {
                FinishBuildChoice();
                return;
            }
            state = RunState.Choosing;
            PlayUiSound(UiSound.UpgradeOffer);
        }

        private void DrawBuildCard(ref int count, UpgradeKind? kind = null)
        {
            if (count >= eligibleUpgrades.Count || count >= choices.Length)
                return;

            int index = -1;
            if (kind.HasValue)
            {
                int matches = 0;
                for (int i = count; i < eligibleUpgrades.Count; i++)
                    if (GetUpgradeKind(eligibleUpgrades[i]) == kind.Value && Random.Range(0, ++matches) == 0)
                        index = i;
                if (index < 0)
                    return;
            }
            else
                index = Random.Range(count, eligibleUpgrades.Count);

            choices[count] = eligibleUpgrades[index];
            (eligibleUpgrades[count], eligibleUpgrades[index]) = (eligibleUpgrades[index], eligibleUpgrades[count]);
            count++;
        }

        private static UpgradeKind GetUpgradeKind(Upgrade upgrade) => upgrade switch
        {
            Upgrade.Twin or Upgrade.Chill or Upgrade.MortarChill or Upgrade.SniperStagger => UpgradeKind.Mechanic,
            Upgrade.RepairGate => UpgradeKind.Repair,
            _ => UpgradeKind.Stat
        };

        private void PickUpgrade(int index)
        {
            if (state != RunState.Choosing || stageBuildApplied || buildDrop != BuildDrop.Recovered ||
                index < 0 || index >= Mathf.Min(choices.Length, eligibleUpgrades.Count))
                return;

            if (choices[index] == Upgrade.RepairGate)
            {
                RepairGateToFull();
                stageBuildApplied = true;
                FinishBuildChoice();
                return;
            }

            selectedUpgradeCard = index;
        }

        private void AssignUpgrade(int weapon)
        {
            if (state != RunState.Choosing || stageBuildApplied || buildDrop != BuildDrop.Recovered ||
                selectedUpgradeCard < 0 || selectedUpgradeCard >= Mathf.Min(choices.Length, eligibleUpgrades.Count))
                return;

            Upgrade chosen = choices[selectedUpgradeCard];
            if (!CanAssignUpgrade(chosen, weapon))
                return;

            assignedUpgradeRanks[weapon, (int)chosen]++;
            pendingStageBuild = (int)chosen + 1;
            pendingBuildWeapon = weapon + 1;
            stageBuildApplied = true;
            PlayUiSound(UiSound.UpgradeConfirm);
            FinishBuildChoice();
        }

        private void FinishBuildChoice()
        {
            if (offerBuildAfterDeployment)
            {
                offerBuildAfterDeployment = false;
                state = RunState.Fighting;
            }
            else
                BeginWaveTransition();
        }
    }
}
