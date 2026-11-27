using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const string ProgressKey = "Douyin.GateDefense.Progress.v1";
        private const int MaxWorkshopRank = 5;

        private sealed class Stage
        {
            public readonly string Name;
            public readonly string Brief;
            public readonly int Waves;
            public readonly float Difficulty;
            public readonly int VictoryReward;
            public readonly int RunnerRate;
            public readonly int HeavyRate;
            public readonly EnemyPattern Pattern;

            public Stage(string name, string brief, int waves, float difficulty, int victoryReward, int runnerRate, int heavyRate, EnemyPattern pattern)
            {
                Name = name;
                Brief = brief;
                Waves = waves;
                Difficulty = difficulty;
                VictoryReward = victoryReward;
                RunnerRate = runnerRate;
                HeavyRate = heavyRate;
                Pattern = pattern;
            }
        }

        [Serializable]
        private sealed class Progress
        {
            public int salvage;
            public int clearedStages;
            public int gunRank;
            public int gateRank;
            public string lastSupplyDay;
            public int[] stageBuilds;
        }

        private enum EnemyPattern { Normal, Runners, Armor, Surges }

        private const int ChapterSize = 5;

        // Pattern: normal, runners, armor, or alternating surges.
        private static readonly Stage[] Stages =
        {
            new Stage("旧城入口", "普通敌群", 4, 1.00f, 16, 26, 22, EnemyPattern.Normal),
            new Stage("外环哨站", "重甲敌群", 6, 1.24f, 24, 26, 22, EnemyPattern.Normal),
            new Stage("旧城入口", "快速敌群", 4, 1.00f, 17, 55, 13, EnemyPattern.Runners),
            new Stage("旧城入口", "重甲敌群", 4, 1.01f, 18, 16, 45, EnemyPattern.Armor),
            new Stage("旧城入口", "交替来袭", 5, 1.02f, 20, 34, 27, EnemyPattern.Surges),

            new Stage("外环哨站", "快速敌群", 4, 1.03f, 18, 62, 12, EnemyPattern.Runners),
            new Stage("外环哨站", "普通敌群", 5, 1.04f, 19, 30, 25, EnemyPattern.Normal),
            new Stage("外环哨站", "重甲敌群", 4, 1.05f, 20, 12, 52, EnemyPattern.Armor),
            new Stage("外环哨站", "交替来袭", 5, 1.06f, 21, 35, 30, EnemyPattern.Surges),
            new Stage("外环哨站", "快速敌群", 6, 1.07f, 24, 58, 18, EnemyPattern.Runners),

            new Stage("临时防线", "交替来袭", 4, 1.08f, 20, 41, 22, EnemyPattern.Surges),
            new Stage("临时防线", "重甲敌群", 5, 1.09f, 21, 18, 49, EnemyPattern.Armor),
            new Stage("临时防线", "快速敌群", 5, 1.10f, 22, 65, 14, EnemyPattern.Runners),
            new Stage("临时防线", "普通敌群", 5, 1.11f, 23, 32, 30, EnemyPattern.Normal),
            new Stage("临时防线", "交替来袭", 6, 1.12f, 26, 40, 35, EnemyPattern.Surges),

            new Stage("外环防线", "重甲敌群", 4, 1.13f, 22, 12, 57, EnemyPattern.Armor),
            new Stage("外环防线", "快速敌群", 5, 1.14f, 23, 67, 13, EnemyPattern.Runners),
            new Stage("外环防线", "交替来袭", 5, 1.15f, 24, 45, 27, EnemyPattern.Surges),
            new Stage("外环防线", "重甲敌群", 5, 1.16f, 25, 17, 55, EnemyPattern.Armor),
            new Stage("外环防线", "普通敌群", 6, 1.17f, 28, 35, 38, EnemyPattern.Normal),

            new Stage("前线哨站", "快速敌群", 5, 1.18f, 24, 70, 13, EnemyPattern.Runners),
            new Stage("前线哨站", "交替来袭", 5, 1.19f, 25, 44, 32, EnemyPattern.Surges),
            new Stage("前线哨站", "重甲敌群", 5, 1.20f, 26, 18, 59, EnemyPattern.Armor),
            new Stage("前线哨站", "普通敌群", 6, 1.21f, 28, 34, 43, EnemyPattern.Normal),
            new Stage("前线哨站", "交替来袭", 6, 1.22f, 30, 45, 37, EnemyPattern.Surges),

            new Stage("边界防线", "快速敌群", 5, 1.23f, 26, 72, 15, EnemyPattern.Runners),
            new Stage("边界防线", "重甲敌群", 5, 1.24f, 28, 15, 63, EnemyPattern.Armor),
            new Stage("边界防线", "普通敌群", 6, 1.25f, 30, 40, 39, EnemyPattern.Normal),
            new Stage("边界防线", "交替来袭", 6, 1.27f, 32, 47, 39, EnemyPattern.Surges),
            new Stage("边界防线", "重甲敌群", 6, 1.30f, 36, 18, 67, EnemyPattern.Armor)
        };

        private Progress progress;
        private int stageIndex;
        private int chapterIndex;
        private int runReward;
        private bool bonusClaimed;
        private RewardAd rewardAd;
        private float adElapsed;
        private bool confirmAdExit;
        private const float AdLoadDuration = 0.65f;
        private const float AdVideoDuration = 6f;
        private bool AdFinished => adElapsed >= AdLoadDuration + AdVideoDuration;
        private enum RewardAd { None, Supplies, DoubleVictory }
        private const int SupplyReward = 8;
        private bool? workshopSupplyRequest;
        private static string SupplyDay => DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        private bool SuppliesAvailable => progress.lastSupplyDay != SupplyDay;
        private Stage CurrentStage => Stages[stageIndex];
        private int UnlockedStage => Mathf.Min(progress.clearedStages, Stages.Length - 1);
        private float RunDuration => CurrentStage.Waves * WaveDuration;
        private float MaxIntegrity => 100f + 12f * progress.gateRank;

        private void LoadProgress()
        {
            string saved = PlayerPrefs.GetString(ProgressKey, "");
            if (!string.IsNullOrEmpty(saved))
            {
                try
                {
                    progress = JsonUtility.FromJson<Progress>(saved);
                }
                catch (ArgumentException)
                {
                    progress = null;
                }
            }

            if (progress == null)
                progress = new Progress();

            progress.salvage = Mathf.Max(0, progress.salvage);
            progress.clearedStages = Mathf.Clamp(progress.clearedStages, 0, Stages.Length);
            progress.gunRank = Mathf.Clamp(progress.gunRank, 0, MaxWorkshopRank);
            progress.gateRank = Mathf.Clamp(progress.gateRank, 0, MaxWorkshopRank);
            if (progress.stageBuilds == null)
                progress.stageBuilds = new int[Stages.Length];
            else if (progress.stageBuilds.Length != Stages.Length)
                Array.Resize(ref progress.stageBuilds, Stages.Length);
            for (int i = 0; i < progress.stageBuilds.Length; i++)
            {
                int choice = progress.stageBuilds[i];
                if (choice < 1 || choice > upgradeRanks.Length)
                    progress.stageBuilds[i] = 0;
            }
            stageIndex = UnlockedStage;
            chapterIndex = stageIndex / ChapterSize;
        }

        private void LoadStageBuild()
        {
            Array.Clear(upgradeRanks, 0, upgradeRanks.Length);
            pendingStageBuild = 0;
            stageBuildApplied = progress.stageBuilds[stageIndex] != 0;
            for (int i = 0; i <= stageIndex; i++)
            {
                int choice = progress.stageBuilds[i];
                if (choice > 0)
                    upgradeRanks[choice - 1]++;
            }
        }

        private int BuildRankCount
        {
            get
            {
                int count = 0;
                foreach (int rank in upgradeRanks)
                    count += rank;
                return count;
            }
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private static int WorkshopCost(int rank) => 8 + rank * 6;

        private void BuyWorkshopUpgrade(bool gun)
        {
            if (state != RunState.Ready)
                return;

            int rank = gun ? progress.gunRank : progress.gateRank;
            int cost = WorkshopCost(rank);
            if (rank >= MaxWorkshopRank)
                return;
            if (progress.salvage < cost)
            {
                workshopSupplyRequest = gun;
                return;
            }

            workshopSupplyRequest = null;
            progress.salvage -= cost;
            if (gun)
                progress.gunRank++;
            else
                progress.gateRank++;

            integrity = MaxIntegrity;
            SaveProgress();
        }

        private void EndRun(bool won)
        {
            ClearProjectiles();
            state = won ? RunState.Won : RunState.Lost;
            PlayUiSound(won ? UiSound.Victory : UiSound.Defeat);
            runReward = won ? CurrentStage.VictoryReward : Mathf.Min(6, kills / 12);
            progress.salvage += runReward;
            if (won)
            {
                progress.clearedStages = Mathf.Max(progress.clearedStages, stageIndex + 1);
                if (pendingStageBuild > 0 && progress.stageBuilds[stageIndex] == 0)
                    progress.stageBuilds[stageIndex] = pendingStageBuild;
            }

            SaveProgress();
        }

        private void OpenAd(RewardAd placement)
        {
            if (rewardAd != RewardAd.None)
                return;

            bool allowed = placement == RewardAd.Supplies && state == RunState.Ready && SuppliesAvailable
                || placement == RewardAd.DoubleVictory && state == RunState.Won && !bonusClaimed;
            if (!allowed)
                return;

            rewardAd = placement;
            adElapsed = 0f;
            if (UseLiveAds)
                StartDouyinAd();
            confirmAdExit = false;
        }

        private void AdvanceAd(float delta)
        {
            if (UseLiveAds)
            {
                AdvanceDouyinAd(delta);
                return;
            }

            if (rewardAd != RewardAd.None && !confirmAdExit)
                adElapsed = Mathf.Min(adElapsed + delta, AdLoadDuration + AdVideoDuration);
        }

        private void RequestAdClose()
        {
            if (rewardAd == RewardAd.None)
                return;

            if (AdFinished)
                CompleteAd();
            else
                confirmAdExit = true;
        }

        private void CancelAd()
        {
            rewardAd = RewardAd.None;
            confirmAdExit = false;
        }

        private void CompleteAd()
        {
            if (!UseLiveAds && AdFinished)
                GrantAdReward();
        }

        private void GrantAdReward()
        {
            RewardAd placement = rewardAd;
            rewardAd = RewardAd.None;
            if (placement == RewardAd.Supplies && state == RunState.Ready && SuppliesAvailable)
            {
                progress.lastSupplyDay = SupplyDay;
                progress.salvage += SupplyReward;
                workshopSupplyRequest = null;
                SaveProgress();
            }
            else if (placement == RewardAd.DoubleVictory && state == RunState.Won && !bonusClaimed)
            {
                bonusClaimed = true;
                progress.salvage += runReward;
                SaveProgress();
            }
        }

        private void ReturnToBase()
        {
            ResetRun();
            chapterIndex = stageIndex / ChapterSize;
            state = RunState.Ready;
        }
    }
}
