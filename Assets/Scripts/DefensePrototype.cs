using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype : MonoBehaviour
    {
        private const float WaveDuration = 60f;
        private const float OriginalGateY = -3.65f;
        private const float FormationArtScale = 0.61f;
        private const float DefaultGateY = -2.90f;
        private static readonly Vector2 DefaultShotOrigin = new Vector2(0f, -3.77f);
        private static readonly Color Ink = new Color32(16, 23, 31, 255);
        private static readonly Color Steel = new Color32(41, 56, 67, 255);
        private static readonly Color Mint = new Color32(128, 232, 199, 255);
        private static readonly Color Amber = new Color32(255, 192, 117, 255);
        private static readonly Color Coral = new Color32(255, 121, 113, 255);
        private static readonly Color Violet = new Color32(186, 162, 248, 255);

        private enum RunState { Ready, Fighting, Choosing, Paused, Breaching, Won, Lost }
        private enum EnemyType { Grunt, Runner, Heavy, Boss, Critter, Colossus, EmberRunner, BoneOgre }
        private enum Upgrade { Power, Rate, Twin, Blast, Chill, Mortar }

        private sealed class Enemy
        {
            public SpriteRenderer Body;
            public SpriteRenderer GroundShadow;
            public SpriteRenderer HealthBar;
            public EnemyType Type;
            public float Health;
            public float MaxHealth;
            public float Speed;
            public float ContactDamage;
            public float SlowTime;
            public float FlashTime;
            public float ArtAge;
            public float HissAge;
            public float SlamAge;
            public float SlamCooldown;
            public float EmberBurstAge;
            public float ImpactAge;
            public float Size;
            public Color Color;
            public Vector2 Position;
        }

        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly Stack<Enemy> enemyPool = new Stack<Enemy>();
        private readonly int[] upgradeRanks = new int[6];
        private readonly Upgrade[] choices = new Upgrade[3];
        private readonly List<Upgrade> eligibleUpgrades = new List<Upgrade>(6);
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private Sprite square;
        [SerializeField] private Sprite circle;
        [SerializeField] private SpriteRenderer barrel;
        [SerializeField] private Transform gate;
        [SerializeField] private Transform spawnBand;
        private bool ownsSprites;

        [Header("Enemy Art")]
        [SerializeField] private Sprite scoutArt;
        [SerializeField] private Sprite runnerArt;
        [SerializeField] private Sprite heavyArt;
        [SerializeField] private Sprite bossArt;
        private RunState state;
        private float integrity;
        private float elapsed;
        private float spawnDelay;
        private float shotDelay;
        private int kills;
        private int wave;
        private int pendingStageBuild;
        private bool stageBuildApplied;
        private bool bossSpawned;
        private int lastScreenWidth;
        private int lastScreenHeight;

        private Vector2 ShotOrigin => transform.InverseTransformPoint(barrel.transform.position);
        private float GateY => transform.InverseTransformPoint(gate.position).y;
        private int Wave => wave;
        private float WaveTimeLeft => Mathf.Max(0f, Wave * WaveDuration - elapsed);

        private void Awake()
        {
            if (Application.isMobilePlatform)
                Screen.orientation = ScreenOrientation.Portrait;

            LoadProgress();
            CreateArena();
            PrepareChapterGrounds();
            PrepareDefenseDepth();
            PrepareWeaponPositions();
            PrepareOrganicCombat();
            PrepareBattleAudio();
            PrepareUiAudio();
            PrepareMusic();
            PrepareBattleAnimation();
            PrepareProjectiles();
            PrepareGateAnimation();
            ResetRun();
            state = RunState.Ready;
        }

        private void Update()
        {
            if (lastScreenWidth != Screen.width || lastScreenHeight != Screen.height)
                FitCamera();

            AdvanceAd(Time.unscaledDeltaTime);
            UpdateMusic();
            UpdateRunwayLights();
            if (state == RunState.Fighting)
            {
                UpdateWeaponInput(Time.deltaTime);
                AdvanceRun(Time.deltaTime);
                UpdateSideTracks();
            }
            else
            {
                dragPointer = NoPointer;
                CancelSniperAim();
                if (state == RunState.Breaching)
                    AdvanceGateBreach(Time.deltaTime);
            }
            UpdateHudMotion(Time.unscaledDeltaTime);
        }

        private void ResetRun()
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
                ReleaseEnemy(i);
            ClearProjectiles();

            LoadStageBuild();
            state = RunState.Fighting;
            wave = 1;
            waveSwarmIndex = 0;
            kills = 0;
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
            ResetWeaponPositions();
            ResetBattleAnimation();
            ClearBattleEffects();
            ResetBattleAudio();
            ResetGateAnimation();
            SelectChapterGround();
            if (stageIndex == 0)
            {
                BeginWeaponDeployment(PrecisionCannon);
                spawnDelay = 0.85f;
            }
        }

        private void AdvanceRun(float delta)
        {
            if (AdvanceFormationSwap(delta) || StepWeaponReveal(delta))
                return;

            elapsed = Mathf.Min(Wave * WaveDuration, elapsed + delta);
            UpdateBattleEffects(delta);
            UpdateTurretAnimation(delta);
            AdvanceGateHit(delta);
            UpdateSniper(delta);
            UpdateWeaponDeployment(delta);
            UpdateSupportPlatforms(delta);

            if (!bossSpawned && elapsed >= RunDuration - 24f)
            {
                Spawn(stageIndex % 2 == 0 ? EnemyType.Colossus : EnemyType.Boss);
                bossSpawned = true;
            }

            if (WaveTimeLeft > 0f)
            {
                spawnDelay -= delta;
                if (spawnDelay <= 0f)
                {
                    SpawnSwarm();
                    float interval = Mathf.Lerp(6.1f, 4.7f, elapsed / RunDuration) / Mathf.Sqrt(CurrentStage.Difficulty);
                    spawnDelay += stageIndex == 0 && Wave > 1 ? interval * 1.5f : interval;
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
            if (!IsDeploying(PrecisionCannon) && SupportCanFire(PrecisionCannon) && shotDelay <= 0f &&
                FindStraightCollision(ShotOrigin, new Vector2(ShotOrigin.x, PortraitCameraSize)) != null)
            {
                Fire();
                shotDelay = (MortarAvailable ? 0.46f : 0.28f) / (1f + upgradeRanks[(int)Upgrade.Rate] * 0.24f);
            }

            AdvanceMortar(delta);
            AdvanceSniperSupport(delta);

            if (WaveTimeLeft > 0f || enemies.Count > 0 || destructionTimeLeft > 0f)
                return;

            if (wave >= CurrentStage.Waves)
            {
                EndRun(true);
                return;
            }

            ClearProjectiles();
            if (!stageBuildApplied && wave == 1)
                OfferStageBuild();
            else
                state = RunState.Paused;
        }

        private void ContinueNextWave()
        {
            if (state != RunState.Paused || wave >= CurrentStage.Waves)
                return;

            wave++;
            waveSwarmIndex = 0;
            int unlocked = stageIndex == 0 && (wave == 2 || wave == 4)
                ? wave == 2 ? MortarWeapon : SniperWeapon : -1;
            spawnDelay = unlocked >= 0 ? 0.85f : 0.35f;
            PrepareWaveFormation(unlocked);
            RefreshWeaponUnlocks();
            state = RunState.Fighting;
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
            if (enemyPool.Count == 0)
            {
                SpriteRenderer body = Shape("Enemy", square, Vector2.zero, Vector2.one, Color.white, 4);
                SpriteRenderer bar = Shape("Health", square, Vector2.zero, Vector2.one, Mint, 5);
                bar.transform.SetParent(body.transform, false);
                SpriteRenderer shadow = Shape("Enemy contact shadow", circle, Vector2.zero, Vector2.one,
                    new Color(0.02f, 0.04f, 0.13f, 0.50f), 1);
                shadow.transform.SetParent(body.transform, false);
                enemyPool.Push(new Enemy { Body = body, HealthBar = bar, GroundShadow = shadow });
            }

            Enemy enemy = enemyPool.Pop();
            float difficulty = CurrentStage.Difficulty * (1f + 0.11f * (Wave - 1));
            switch (type)
            {
                case EnemyType.Runner:
                    SetupEnemy(enemy, 20f * difficulty, 2.4f, 3.5f, 0.49f, Amber, circle);
                    break;
                case EnemyType.Heavy:
                    SetupEnemy(enemy, 68f * difficulty, 0.93f, 7f, 0.86f, Coral, square);
                    break;
                case EnemyType.Boss:
                    float bossSpeed = CurrentStage.Pattern == EnemyPattern.Runners ? 0.78f : 0.52f;
                    float bossHealth = CurrentStage.Pattern == EnemyPattern.Armor ? 660f : 540f;
                    SetupEnemy(enemy, bossHealth * difficulty, bossSpeed, 21f, 1.81f, Violet, circle);
                    break;
                case EnemyType.Critter:
                    SetupEnemy(enemy, 9f * difficulty, Random.Range(1.35f, 1.65f), 1.10f, 0.40f, Mint, circle);
                    break;
                case EnemyType.Colossus:
                    SetupEnemy(enemy, 760f * difficulty, 0.92f, 21f, 12.72f, Violet, circle);
                    enemy.Body.transform.localScale = new Vector3(8.80f, enemy.Size, 1f);
                    break;
                case EnemyType.EmberRunner:
                    SetupEnemy(enemy, 17f * difficulty, 2.10f, 2.4f, 0.96f, Amber, circle);
                    break;
                case EnemyType.BoneOgre:
                    SetupEnemy(enemy, 48f * difficulty, 0.98f, 5f, 1.85f, Mint, circle);
                    break;
                default:
                    SetupEnemy(enemy, 28f * difficulty, 1.45f, 4.5f, 0.63f, new Color32(174, 196, 204, 255), square);
                    break;
            }

            enemy.Type = type;
            bool upright = type == EnemyType.EmberRunner || type == EnemyType.BoneOgre;
            enemy.GroundShadow.transform.localPosition = Vector3.down * (upright ? 0.43f : 0.23f);
            enemy.GroundShadow.transform.localScale = upright ? new Vector3(0.60f, 0.22f, 1f) :
                new Vector3(0.85f, 0.43f, 1f);
            if (type == EnemyType.Colossus)
            {
                enemy.GroundShadow.transform.localPosition = Vector3.down * 0.42f;
                enemy.GroundShadow.transform.localScale = new Vector3(0.62f, 0.11f, 1f);
            }
            if (!ApplyOrganicArt(enemy))
                ApplyEnemyArt(enemy);
            Vector2 start = transform.InverseTransformPoint(spawnBand.position);
            float halfWidth = spawnBand.localScale.x * 0.5f;
            if (formationOffset.HasValue)
                start += formationOffset.Value;
            else if (type != EnemyType.Boss && type != EnemyType.Colossus)
                start.x += Random.Range(-halfWidth, halfWidth);
            else if (type == EnemyType.Colossus)
                start.y = Mathf.Max(start.y, 13.4f);
            // Preserve approach time after moving the wall forward to make room for the weapon rows.
            float originalApproach = start.y - (OriginalGateY + 0.18f + enemy.Size * 0.5f);
            if (originalApproach > 0f)
                enemy.Speed *= Mathf.Clamp01((originalApproach - (GateY - OriginalGateY)) / originalApproach);
            enemy.Position = start;
            UpdateEnemyAnimation(enemy, 0f);
            enemy.Body.transform.localPosition = enemy.Position;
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
            enemy.ArtAge = 0f;
            enemy.HissAge = -1f;
            enemy.SlamAge = -1f;
            enemy.SlamCooldown = 0f;
            enemy.EmberBurstAge = -1f;
            enemy.ImpactAge = float.PositiveInfinity;
            enemy.Size = size;
            enemy.Color = color;
            enemy.Body.color = color;
            enemy.Body.sprite = sprite;
            enemy.Body.transform.localScale = new Vector3(size, size, 1f);
        }

        private void ApplyEnemyArt(Enemy enemy)
        {
            Sprite sprite;
            switch (enemy.Type)
            {
                case EnemyType.Runner: sprite = runnerArt; break;
                case EnemyType.Heavy: sprite = heavyArt; break;
                case EnemyType.Boss: sprite = bossArt; break;
                default: sprite = scoutArt; break;
            }

            enemy.Body.gameObject.name = enemy.Type.ToString();
            enemy.Body.flipY = sprite != null && enemy.Type == EnemyType.Runner;
            if (sprite == null)
                return;

            enemy.Body.sprite = sprite;
            enemy.Color = Color.white;
            enemy.Body.color = enemy.Color;
        }

        private void MoveEnemies(float delta)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemies[i];
                float stopY = GateY + 0.18f + enemy.Size * 0.5f;
                float speed = enemy.SlowTime > 0f ? enemy.Speed * 0.48f : enemy.Speed;
                enemy.Position.y = Mathf.MoveTowards(enemy.Position.y, stopY, speed * delta);
                if (enemy.Position.y <= stopY)
                {
                    if (enemy.Type == EnemyType.EmberRunner)
                    {
                        if (AdvanceEmberBurst(enemy, delta))
                        {
                            ReleaseEnemy(i);
                            continue;
                        }
                    }
                    else if ((enemy.Type != EnemyType.Colossus || colossusSlam.Length == 0) &&
                        (enemy.Type != EnemyType.BoneOgre || ogreWallSlam.Length == 0))
                    {
                        integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * delta);
                        NotifyGateContact(enemy.Position.x);
                    }
                }

                enemy.Body.transform.localPosition = enemy.Position;
                enemy.Body.color = enemy.FlashTime > 0f ? new Color32(255, 224, 189, 255) :
                    enemy.SlowTime > 0f ? new Color32(151, 238, 245, 255) : enemy.Color;
                UpdateEnemyAnimation(enemy, delta);
                enemy.FlashTime -= delta;
                enemy.SlowTime -= delta;
            }
        }

        private void Fire()
        {
            cannonShotAge = 0f;
            UpdateTurretAnimation(0f);
            PlayEmplacementEffects(Vector2.up);
            PlayBattleSound(turretShotClip, ref nextShotSound, 0.18f, 0.32f);
            float damage = 23f + 2f * progress.gunRank + 7f * upgradeRanks[(int)Upgrade.Power];
            int twinRank = upgradeRanks[(int)Upgrade.Twin];
            LaunchStraightShell(damage, twinRank > 0 ? -0.10f : 0f, true);
            if (twinRank > 0)
                LaunchStraightShell(damage * (0.52f + 0.15f * (twinRank - 1)), 0.10f, false);
        }

        private void RemoveDefeatedEnemies()
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (enemies[i].Health > 0f)
                    continue;

                PlayDestruction(enemies[i]);
                PlayBattleSound(enemyDestroyedClip, ref nextDestructionSound, 0.42f, 0.30f);
                kills++;
                ReleaseEnemy(i);
            }
        }

        private void Hit(Enemy target, float damage)
        {
            Vector2 impact = target.Position;
            if (target.Type == EnemyType.Colossus)
                impact.y = Mathf.Min(target.Position.y - target.Size * 0.31f, PortraitCameraSize - 0.9f);
            int chillRank = upgradeRanks[(int)Upgrade.Chill];
            DamageEnemy(target, damage, chillRank);
            bool heavyShot = upgradeRanks[(int)Upgrade.Power] > 0;
            bool standard = UsesStandardShell;
            ShellArt upgraded = UpgradedShell;
            AudioClip impactClip = chillRank > 0 ? frostImpactClip ?? metalImpactClip :
                heavyShot ? heavyImpactClip ?? metalImpactClip : metalImpactClip;
            impactClip = (standard ? standardShellHit : upgraded?.Hit) ?? impactClip;
            PlayBattleSound(impactClip, ref nextHitSound, 0.17f, 0.21f);
            Sprite[] directEffect = chillRank > 0 ? frostEffect : heavyShot ? heavyShotEffect : normalHitEffect;
            Sprite[] extracted = standard ? standardShellSparks : upgraded?.Impact;
            if (extracted != null && extracted.Length > 0)
                directEffect = extracted;
            float impactSize = Mathf.Clamp(target.Size * 0.76f, standard ? 0.66f : 1.05f, 1.65f);
            PlayBattleEffect(directEffect, impact, impactSize, standard ? 36f : chillRank > 0 ? 30f : 48f);
        }

        private void DamageEnemy(Enemy enemy, float damage, int chillRank)
        {
            enemy.Health = Mathf.Max(0f, enemy.Health - damage);
            enemy.FlashTime = 0.075f;
            MarkImpact(enemy);
            if (chillRank > 0)
                enemy.SlowTime = 0.55f + 0.35f * chillRank;
            UpdateEnemyHealthBar(enemy);
        }

        private static bool IsFastEnemy(EnemyType type)
        {
            return type == EnemyType.Runner || type == EnemyType.EmberRunner;
        }

        private static float FastEnemyDamage(Enemy enemy, int sixths)
        {
            float damage = enemy.MaxHealth * sixths / 6f;
            return enemy.Health <= damage + enemy.MaxHealth * 0.00001f ? enemy.Health : damage;
        }

        private static void UpdateEnemyHealthBar(Enemy enemy)
        {
            enemy.HealthBar.enabled = enemy.Type == EnemyType.Boss || enemy.Type == EnemyType.Colossus ||
                enemy.Health < enemy.MaxHealth;
            float width = Mathf.Clamp01(enemy.Health / enemy.MaxHealth);
            if (enemy.Type == EnemyType.Colossus)
            {
                enemy.HealthBar.transform.localScale = new Vector3(width * 0.50f, 0.045f / enemy.Size, 1f);
                enemy.HealthBar.transform.localPosition = new Vector3((width - 1f) * 0.25f, -0.48f, 0f);
                return;
            }
            enemy.HealthBar.transform.localScale = new Vector3(width, 0.038f / enemy.Size, 1f);
            enemy.HealthBar.transform.localPosition = new Vector3((width - 1f) * 0.5f, 0.68f, 0f);
        }

        private void ReleaseEnemy(int index)
        {
            Enemy enemy = enemies[index];
            enemies.RemoveAt(index);
            enemy.Body.gameObject.SetActive(false);
            enemyPool.Push(enemy);
        }

        private void OfferStageBuild()
        {
            eligibleUpgrades.Clear();
            for (int i = 0; i < upgradeRanks.Length; i++)
                eligibleUpgrades.Add((Upgrade)i);

            // A retry offers the same cards for the same stage.
            var selection = new System.Random(1949 + stageIndex * 997);
            for (int i = 0; i < choices.Length; i++)
            {
                int index = selection.Next(i, eligibleUpgrades.Count);
                choices[i] = eligibleUpgrades[index];
                eligibleUpgrades[index] = eligibleUpgrades[i];
            }
            state = RunState.Choosing;
            PlayUiSound(UiSound.UpgradeOffer);
        }

        private void PickUpgrade(int index)
        {
            if (state != RunState.Choosing || stageBuildApplied || index < 0 || index >= choices.Length)
                return;

            Upgrade chosen = choices[index];
            upgradeRanks[(int)chosen]++;
            pendingStageBuild = (int)chosen + 1;
            stageBuildApplied = true;
            PlayUiSound(UiSound.UpgradeConfirm);
            state = RunState.Paused;
        }
    }
}
