#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private CampaignAudit campaignAudit;

        private int skillComparisonSeedOffset;

        private string StartSkillComparison(int weapon, int lastStage, string outputPath)
        {
            PointerTimingProfile pointer = weapon == PrecisionCannon ? null :
                PointerTimingProfile.Load(BattleTracePathForWeapon(weapon), weapon);
            CannonTimingProfile cannon = weapon == PrecisionCannon ?
                CannonTimingProfile.Load(BattleTracePathForWeapon(weapon)) : null;
            return StartAudit(lastStage, outputPath, true, pointer, cannon, true);
        }

        private string StartCampaignAudit(int lastStage, string outputPath, bool tactical)
        {
            return StartAudit(lastStage, outputPath, tactical, null);
        }

        private string StartAudit(int lastStage, string outputPath, bool tactical, PointerTimingProfile timing,
            CannonTimingProfile cannonTiming = null, bool compareSkill = false)
        {
            if (!Application.isPlaying || state != RunState.Ready || campaignAudit != null ||
                battleCapture != null || battleCaptureArmed || battleReplay != null)
                throw new InvalidOperationException("请在备战界面结束当前录制或测试后再开始。");

            campaignAudit = new CampaignAudit(this, Mathf.Clamp(lastStage, 1, Stages.Length), outputPath, tactical, timing, cannonTiming, compareSkill);
            campaignAudit.Start();
            return outputPath;
        }

        private sealed partial class CampaignAudit
        {
            private float Step => timing == null && cannonTiming == null ? 0.08f : 1f / 60f;
            private const float ReactionInterval = 0.24f;
            private const int AuditPointer = 217;
            private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
            private readonly DefensePrototype game;
            private readonly int lastStage;
            private readonly string outputPath;
            private bool tactical;
            private readonly bool compareSkill;
            private readonly System.Collections.Generic.List<Vector2> forecastPositions = new();
            private readonly System.Collections.Generic.List<float> forecastWeights = new();
            private readonly Progress originalProgress;
            private readonly int originalStage;
            private readonly int originalChapter;
            private readonly int originalOpening;
            private readonly int originalRequested;
            private readonly Random.State originalRandom;
            private readonly bool originalPause;
            private readonly bool originalAudioPause;
            private Progress campaignProgress = new Progress
            {
                stageBuilds = new int[Stages.Length],
                stageBuildWeapons = new int[Stages.Length]
            };
            private Progress bestProgress;
            private float bestIntegrity;
            private bool campaignHasGap;
            private int stage;
            private int weapon;
            private int ticks;
            private int presses;
            private int attacks;
            private int initialBuilds;
            private int gunRank;
            private string newBuild;
            private float reactionClock;
            private bool hasTarget;
            private Vector2 target;
            private Enemy focusedBoss;
            private int carrierWindowShots;
            private int carrierMortarHits;
            private float carrierHealthRemaining;

            public CampaignAudit(DefensePrototype game, int lastStage, string outputPath, bool tactical,
                PointerTimingProfile timing, CannonTimingProfile cannonTiming, bool compareSkill)
            {
                this.game = game;
                this.lastStage = lastStage;
                this.outputPath = outputPath;
                this.compareSkill = compareSkill;
                this.tactical = compareSkill ? false : tactical;
                this.timing = timing;
                this.cannonTiming = cannonTiming;
                if (timing != null)
                    weapon = timing.Weapon;
                else if (cannonTiming != null)
                    weapon = PrecisionCannon;
                originalProgress = game.progress;
                originalStage = game.stageIndex;
                originalChapter = game.chapterIndex;
                originalOpening = game.openingWeapon;
                originalRequested = game.requestedWeapon;
                originalRandom = Random.state;
                originalPause = EditorApplication.isPaused;
                originalAudioPause = AudioListener.pause;
            }

            public void Start()
            {
                File.WriteAllText(outputPath, "stage\tweapon\tresult\twave\twaves\twall_hp\tcombat_seconds\t" +
                    "presses\tshots\tinitial_builds\tgun_rank\tsecured_build\tfixture" + ProfileHeader + CannonProfileHeader +
                    (compareSkill ? "\toperation\tcarrier_window_shots\tcarrier_mortar_hits\tcarrier_hp_remaining" : "") + "\n");
                game.enabled = false;
                AudioListener.pause = true;
                EditorApplication.isPaused = true;
                PrepareRoute();
                EditorApplication.update += Tick;
            }

            private void PrepareRoute()
            {
                Random.InitState(1729 + stage * 17 + (compareSkill ? game.skillComparisonSeedOffset : 0));
                game.progress = JsonUtility.FromJson<Progress>(JsonUtility.ToJson(campaignProgress));
                game.stageIndex = stage;
                game.chapterIndex = stage / ChapterSize;
                game.state = RunState.Ready;
                game.SelectControlWeapon(weapon);
                if (stage > 0)
                {
                    game.BuyWorkshopUpgrade(true);
                    game.BuyWorkshopUpgrade(false);
                }
                game.ResetRun();
                game.FitCamera();
                initialBuilds = game.BuildRankCount;
                gunRank = game.progress.gunRank;
                ticks = presses = attacks = 0;
                reactionClock = 0f;
                hasTarget = false;
                focusedBoss = null;
                newBuild = "";
                carrierWindowShots = carrierMortarHits = 0;
                carrierHealthRemaining = -1f;
                ResetProfileRoute();
                ResetCannonProfile();
            }

            private void Tick()
            {
                double deadline = EditorApplication.timeSinceStartup + 0.085;
                try
                {
                    while (EditorApplication.timeSinceStartup < deadline)
                    {
                        if (game.state is RunState.Won or RunState.Lost || ticks * Step >= game.RunDuration + 180f)
                        {
                            string result = game.state == RunState.Won ? "pass" :
                                game.state == RunState.Lost ? "fail" : "timeout";
                            CompleteRoute(result);
                            if (stage >= lastStage)
                            {
                                Finish();
                                return;
                            }
                            PrepareRoute();
                        }
                        AdvanceFrame();
                        ticks++;
                    }
                }
                catch (Exception error)
                {
                    File.AppendAllText(outputPath, "# error: " + error + Environment.NewLine);
                    Finish();
                    Debug.LogException(error);
                }
            }

            private void AdvanceFrame()
            {
                switch (game.state)
                {
                    case RunState.Fighting:
                        if (game.FormationReady)
                            PlayGesture();
                        game.AdvanceRun(Step);
                        if (timing != null || cannonTiming != null)
                            game.UpdateHoverFields(Step);
                        if (weapon == PrecisionCannon && cannonTiming == null && game.cannonShotAge == 0f)
                            attacks++;
                        break;
                    case RunState.BetweenWaves:
                        ResetProfileGesture();
                        game.dragPointer = NoPointer;
                        game.CancelSniperAim();
                        game.AdvanceWaveTransition(Step);
                        break;
                    case RunState.ChoosingSupport:
                        game.SelectFirstSupportWeapon(weapon == PrecisionCannon || (timing != null && weapon == SniperWeapon)
                            ? MortarWeapon : PrecisionCannon);
                        break;
                    case RunState.ChoosingWaveControl:
                        game.SelectWaveControlWeapon(weapon);
                        break;
                    case RunState.Choosing:
                        ChooseBuild();
                        break;
                    case RunState.Breaching:
                        game.AdvanceGateBreach(Step);
                        break;
                }
            }

            private void ChooseBuild()
            {
                int count = Mathf.Min(game.choices.Length, game.eligibleUpgrades.Count);
                int bestScore = int.MinValue;
                int selectedCard = -1;
                int recipient = -1;
                for (int i = 0; i < count; i++)
                {
                    Upgrade card = game.choices[i];
                    if (card == Upgrade.RepairGate)
                    {
                        if (game.integrity < game.MaxIntegrity * 0.30f)
                        {
                            game.PickUpgrade(i);
                            return;
                        }
                        continue;
                    }

                    for (int arm = 0; arm <= SniperWeapon; arm++)
                    {
                        if (!game.CanAssignUpgrade(card, arm))
                            continue;
                        int score = (arm == weapon ? 4 : 0) + (card is Upgrade.Power or Upgrade.Rate or Upgrade.Twin ? 3 : 0);
                        if (score <= bestScore)
                            continue;
                        bestScore = score;
                        selectedCard = i;
                        recipient = arm;
                    }
                }
                if (selectedCard < 0)
                {
                    if (count > 0)
                        game.PickUpgrade(0);
                    else
                        game.FinishBuildChoice();
                    return;
                }
                newBuild = game.choices[selectedCard] + ":" + ControlWeaponName(recipient);
                game.PickUpgrade(selectedCard);
                game.AssignUpgrade(recipient);
            }

            private void PlayGesture()
            {
                reactionClock -= Step;
                if (reactionClock <= 0f)
                {
                    SelectTarget();
                    reactionClock += cannonTiming != null ? CannonTimingProfile.SampleInterval : tactical ? 0.16f : ReactionInterval;
                }

                float before = game.WeaponPosition(weapon);
                if (weapon == PrecisionCannon)
                {
                    float speed = cannonTiming == null ? 3.9f : AdvanceCannonTiming();
                    if (speed > 0f)
                        DragCannon(before, speed);
                    if (cannonTiming != null)
                        cannonTravel += Mathf.Abs(game.WeaponPosition(weapon) - before);
                }
                else if (timing != null)
                    PlayProfilePointer();
                else if (weapon == MortarWeapon)
                    AimMortar();
                else
                    AimSniper();
                game.AdvanceWeaponGesture(before, Step);
            }

            private void DragCannon(float before, float speed)
            {
                if (!hasTarget)
                    return;

                if (game.dragPointer == NoPointer)
                {
                    Vector2 body = game.heavyTravelArt != null ? game.heavyTravelArt.bounds.center : game.cannonMount.position;
                    Press(game.arenaCamera.WorldToScreenPoint(body + (Vector2)game.impactCameraOffset));
                }
                if (game.dragPointer != AuditPointer)
                    return;

                Rect viewport = PortraitViewport(Screen.width, Screen.height);
                float span = 2f * game.arenaCamera.orthographicSize * LayoutWidth / LayoutHeight;
                float next = Mathf.MoveTowards(before, Mathf.Clamp(target.x, -WeaponLimit, WeaponLimit), speed * Step);
                game.MoveWeaponDrag(new Vector2(game.dragScreenX + (next - game.dragWeaponX) * viewport.width / span, 0f));
            }

            private void AimMortar()
            {
                if (!hasTarget)
                {
                    if (game.dragPointer == AuditPointer)
                        game.EndWeaponDrag(ArenaScreen(Vector2.zero), true);
                    return;
                }
                Vector2 screen = ArenaScreen(target);
                if (game.dragPointer == NoPointer && game.mortarDelay <= MortarChargeTime)
                    Press(screen);
                if (game.dragPointer != AuditPointer || game.mortarAimHeld < MortarChargeTime || game.mortarDelay > 0f)
                    return;

                if (focusedBoss != null && game.IsGuardedStageBoss(focusedBoss) &&
                    focusedBoss.Position.y <= game.EnemyStopY(focusedBoss) + 0.01f && game.integrity > 20f &&
                    (focusedBoss.SlamAge < 0.14f || focusedBoss.SlamAge > 0.36f))
                    return;

                game.EndWeaponDrag(screen, false);
                if (game.mortarDelay > 0f)
                    attacks++;
            }

            private void AimSniper()
            {
                if (!hasTarget)
                    return;
                if (game.dragPointer == NoPointer && game.sniperCooldown <= 0f)
                {
                    Vector2 deck = game.sniperDeck.bounds.center;
                    Press(game.arenaCamera.WorldToScreenPoint(deck + (Vector2)game.impactCameraOffset));
                }
                if (game.dragPointer != AuditPointer)
                    return;
                Vector2 screen = ArenaScreen(target);
                game.MoveWeaponDrag(screen);
                if (game.sniperHeld < game.SniperAimDuration)
                    return;
                if (focusedBoss != null && game.IsGuardedStageBoss(focusedBoss) &&
                    focusedBoss.Position.y <= game.EnemyStopY(focusedBoss) + 0.01f && game.integrity > 20f &&
                    !game.CanWeakenSlam(focusedBoss))
                    return;

                game.EndWeaponDrag(screen, false);
                if (game.sniperCooldown > 0f)
                    attacks++;
            }

            private void Press(Vector2 point)
            {
                game.BeginWeaponDrag(AuditPointer, point);
                if (game.dragPointer == AuditPointer)
                    presses++;
            }

            private Vector2 ArenaScreen(Vector2 point) =>
                game.arenaCamera.WorldToScreenPoint(game.transform.TransformPoint(point) + (Vector3)game.impactCameraOffset);

            private void SelectTarget()
            {
                hasTarget = false;
                focusedBoss = null;
                if (tactical)
                    PrepareForecast();
                float best = float.NegativeInfinity;
                int strafeCandidates = 0;
                foreach (Enemy enemy in game.enemies)
                {
                    if (enemy.Health <= 0f)
                        continue;
                    bool boss = enemy.Type is EnemyType.Boss or EnemyType.Colossus;
                    Vector2 point = weapon == MortarWeapon ? game.MortarAimPoint(enemy) :
                        weapon == SniperWeapon ? game.SniperTargetCenter(enemy) : GroundWeaponAimPoint(enemy);
                    if (point.y > PortraitCameraSize - 0.4f)
                        continue;
                    if (weapon == MortarWeapon)
                    {
                        float horizon = timing != null ? ProfileMortarFlightTime : ManualMortarFlightTime;
                        float lead = tactical ? Mathf.Max(0f, enemy.Position.y - NextEnemyY(enemy, game.EnemyStopY(enemy), horizon)) : 0f;
                        point.y = Mathf.Max(game.EnemyGateLine + 0.02f, point.y - lead);
                        if (timing != null && !game.CanAimManualMortar(point))
                            continue;
                    }
                    else if (weapon == SniperWeapon)
                    {
                        if (boss && game.IsGuardedStageBoss(enemy) && enemy.Position.y <= game.EnemyStopY(enemy) + 0.01f)
                            point = game.BossGuardWeakPoint(enemy);
                        if (point.y < game.SniperOrigin.y + 1.15f)
                            point.y = game.SniperOrigin.y + 1.15f;
                    }

                    bool threatensGate = timing != null && enemy.Position.y < game.EnemyGateLine + 4f;
                    float carrierPriority = compareSkill && weapon == MortarWeapon && stage < 2
                        ? tactical ? 28f : -8f : 4.5f;
                    float score = (boss ? (threatensGate ? 30f : 10f) :
                        enemy.Type == EnemyType.BuildCarrier ? carrierPriority : 0f) -
                        Mathf.Max(0f, point.y - game.EnemyGateLine) * 0.42f;
                    if (tactical)
                        score += TacticalCoverage(point);
                    else if (weapon == MortarWeapon && !compareSkill)
                    {
                        float radius = game.MortarRankRadius;
                        for (int i = 0; i < game.enemies.Count; i += 3)
                        {
                            Enemy nearby = game.enemies[i];
                            if ((game.MortarAimPoint(nearby) - point).sqrMagnitude <= radius * radius)
                                score += 1.1f;
                        }
                    }
                    if (weapon == PrecisionCannon && ++strafeCandidates > 60 && !boss)
                        continue;
                    if (score <= best)
                        continue;
                    best = score;
                    hasTarget = true;
                    target = point;
                    focusedBoss = boss ? enemy : null;
                }
            }

            private void PrepareForecast()
            {
                forecastPositions.Clear();
                forecastWeights.Clear();
                float horizon = weapon == MortarWeapon ? (timing != null ? ProfileMortarFlightTime : ManualMortarFlightTime) :
                    weapon == SniperWeapon ? 0.10f : 0.22f;
                foreach (Enemy enemy in game.enemies)
                {
                    Vector2 point = weapon == SniperWeapon ? game.SniperTargetCenter(enemy) :
                        weapon == MortarWeapon ? game.MortarAimPoint(enemy) : GroundWeaponAimPoint(enemy);
                    if (enemy.Health <= 0f || point.y > PortraitCameraSize - 0.4f)
                        continue;

                    point.y -= Mathf.Max(0f, enemy.Position.y -
                        NextEnemyY(enemy, game.EnemyStopY(enemy), horizon));
                    forecastPositions.Add(point);
                    forecastWeights.Add(point.y < game.EnemyGateLine + 1.6f ? 2.3f : 1f);
                }
            }

            private float TacticalCoverage(Vector2 point)
            {
                float score = 0f;
                if (weapon == PrecisionCannon)
                {
                    point.x = Mathf.Clamp(point.x, -WeaponLimit, WeaponLimit);
                    for (int i = 0; i < forecastPositions.Count; i++)
                        if (Mathf.Abs(point.x - forecastPositions[i].x) < 0.41f)
                            score += forecastWeights[i];
                    return score - Mathf.Abs(point.x - game.WeaponPosition(weapon)) * 0.9f;
                }
                if (weapon == MortarWeapon)
                {
                    float radiusSquared = game.MortarRankRadius * game.MortarRankRadius;
                    for (int i = 0; i < forecastPositions.Count; i++)
                    {
                        float distance = (point - forecastPositions[i]).sqrMagnitude;
                        if (distance <= radiusSquared)
                            score += forecastWeights[i] * (distance < radiusSquared * 0.25f ? 1.35f : 1f);
                    }
                    return score;
                }

                Vector2 pivot = game.SniperPivot;
                Vector2 direction = (point - pivot).normalized;
                for (int i = 0; i < forecastPositions.Count; i++)
                {
                    Vector2 offset = forecastPositions[i] - pivot;
                    float along = Vector2.Dot(offset, direction);
                    if (along > 0f && along < SniperRange &&
                        Mathf.Abs(offset.x * direction.y - offset.y * direction.x) <= 0.64f)
                        score += forecastWeights[i];
                }
                return score;
            }

            private void CompleteRoute(string result)
            {
                if (result == "pass" && (!compareSkill || tactical) && (bestProgress == null || game.integrity > bestIntegrity))
                {
                    bestIntegrity = game.integrity;
                    bestProgress = game.progress;
                }
                File.AppendAllText(outputPath, string.Join("\t", (stage + 1).ToString(Invariant), ControlWeaponName(weapon),
                    result, game.Wave.ToString(Invariant), game.CurrentStage.Waves.ToString(Invariant),
                    game.integrity.ToString("0.0", Invariant), game.elapsed.ToString("0.0", Invariant),
                    presses.ToString(Invariant), attacks.ToString(Invariant), initialBuilds.ToString(Invariant),
                    gunRank.ToString(Invariant), result == "pass" ? newBuild : "",
                    campaignHasGap ? "checkpoint_gap" : "earned") + ProfileReportColumns() + CannonReportColumns() +
                    (compareSkill ? "\t" + string.Join("\t", tactical ? "skilled" : "ordinary",
                        carrierWindowShots.ToString(Invariant), carrierMortarHits.ToString(Invariant),
                        carrierHealthRemaining < 0f ? "" : carrierHealthRemaining.ToString("0.0", Invariant)) : "") + Environment.NewLine);
                if (compareSkill && !tactical)
                {
                    tactical = true;
                    return;
                }
                if (compareSkill)
                    tactical = false;
                if (timing == null && cannonTiming == null)
                {
                    weapon++;
                    if (weapon <= SniperWeapon)
                        return;
                    weapon = 0;
                }
                stage++;
                if (bestProgress != null)
                    campaignProgress = bestProgress;
                else
                    campaignHasGap = true;
                bestProgress = null;
                bestIntegrity = 0f;
            }

            public void RecordCarrierMortarHit(float remainingHealth)
            {
                if (!compareSkill)
                    return;
                carrierMortarHits++;
                carrierHealthRemaining = remainingHealth;
            }

            private void Finish()
            {
                EditorApplication.update -= Tick;
                game.progress = originalProgress;
                game.stageIndex = originalStage;
                game.chapterIndex = originalChapter;
                game.openingWeapon = originalOpening;
                game.requestedWeapon = originalRequested;
                game.state = RunState.Ready;
                game.ResetRun();
                game.state = RunState.Ready;
                Random.state = originalRandom;
                AudioListener.pause = originalAudioPause;
                game.enabled = true;
                EditorApplication.isPaused = originalPause;
                game.campaignAudit = null;
                Debug.Log($"战役测试已结束。{outputPath}", game);
            }
        }
    }
}
#endif
