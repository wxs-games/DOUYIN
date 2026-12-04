using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private readonly struct CampaignPressure
        {
            public readonly int Rows;
            public readonly float Interval;
            public readonly float ContactDamage;
            public readonly float BossHealth;

            public CampaignPressure(int rows, float interval, float contactDamage, float bossHealth)
            {
                Rows = rows;
                Interval = interval;
                ContactDamage = contactDamage;
                BossHealth = bossHealth;
            }
        }

        // Each chapter starts with a lighter stage and ends with its strongest formation.
        private static readonly CampaignPressure[] ChapterPressure =
        {
            new CampaignPressure(3, 12.5f, 0.24f, 0.62f),
            new CampaignPressure(3, 12.0f, 0.27f, 0.64f),
            new CampaignPressure(3, 11.5f, 0.30f, 0.66f),
            new CampaignPressure(5, 9.0f, 0.39f, 0.84f),
            new CampaignPressure(5, 8.7f, 0.43f, 0.89f),
            new CampaignPressure(5, 9.0f, 0.43f, 0.83f)
        };

        private CampaignPressure Pressure => ChapterPressure[stageIndex / ChapterSize];
        private bool IsChapterFinale => (stageIndex + 1) % ChapterSize == 0;
        private bool IsLateCampaign => stageIndex >= ChapterSize * 3;

        private int CampaignSwarmRows => Wave == CurrentStage.Waves && bossSpawned ? 2 :
            Pressure.Rows + (stageIndex == Stages.Length - 1 && Wave == CurrentStage.Waves ? 1 : 0);

        private float CampaignSwarmInterval(WaveFormation formation)
        {
            float interval = Pressure.Interval + (stageIndex % ChapterSize == 0 ? 1f : 0f);
            if (formation is WaveFormation.Flank or WaveFormation.Feint or WaveFormation.HeavyScreen or WaveFormation.Surround)
                interval += waveSwarmIndex % 2 == 1 ? -0.75f : 0.75f;
            if (Wave == CurrentStage.Waves && bossSpawned)
                interval += IsLateCampaign ? 4.5f : 3.5f;
            else if (Wave == CurrentStage.Waves && IsChapterFinale)
                interval -= 0.5f;
            return interval * CurrentStage.SpawnIntervalMultiplier;
        }

        private void ApplyCampaignEnemyPressure(Enemy enemy, EnemyType type)
        {
            if (type is EnemyType.Boss or EnemyType.Colossus)
            {
                enemy.MaxHealth *= Pressure.BossHealth * (IsChapterFinale ? 1.10f : 1f);
                if (IsLateCampaign && CurrentStage.Pattern == EnemyPattern.Armor)
                    enemy.MaxHealth *= 0.84f;
                if (stageIndex + 1 == MossColossus.FirstStage && type == EnemyType.Colossus)
                    enemy.MaxHealth *= 0.85f;
                enemy.Speed *= stageIndex < ChapterSize ? 0.90f : 1f;
                enemy.ContactDamage *= Mathf.Lerp(0.28f, 0.46f, stageIndex / (float)(Stages.Length - 1));
            }
            else
                enemy.ContactDamage *= Pressure.ContactDamage * (IsChapterFinale ? 1.12f : 1f);

            enemy.Health = enemy.MaxHealth;
        }
    }
}
