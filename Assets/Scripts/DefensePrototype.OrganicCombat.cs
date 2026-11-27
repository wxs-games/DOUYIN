using Array = System.Array;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private Sprite critterSprite;
        private Sprite[] critterCrawl;
        private Sprite[] critterHiss;
        private AudioClip critterStepClip;
        private AudioClip critterHissClip;
        private float nextCritterCue;
        private float nextCritterStepSound;
        private float nextCritterHissSound;
        private Sprite colossusSprite;
        private Sprite emberRunnerSprite;
        private Sprite[] emberRun;
        private Sprite[] emberBurstCharge;
        private Sprite[] emberBurstImpact;
        private AudioClip emberStepClip;
        private AudioClip emberBurstChargeCue;
        private AudioClip emberBurstImpactCue;
        private float nextEmberStepSound;
        private float nextEmberBurstChargeSound;
        private float nextEmberBurstImpactSound;
        private const float EmberBurstFps = 24f;
        private const float EmberBurstWindup = 16f / EmberBurstFps;
        private Sprite boneOgreSprite;
        private Sprite[] ogreWalk;
        private Sprite[] ogreGrowl;
        private Sprite[] ogreWallSlam;
        private AudioClip ogreStepClip;
        private AudioClip ogreGrowlClip;
        private AudioClip ogreSlamWindupClip;
        private AudioClip ogreSlamImpactClip;
        private float nextOgreGrowlCue;
        private float nextOgreStepSound;
        private float nextOgreGrowlSound;
        private float nextOgreSlamWindupSound;
        private float nextOgreSlamImpactSound;
        private Sprite[] colossusWalk;
        private Sprite[] colossusRoar;
        private Sprite[] colossusSlam;
        private AudioClip colossusStepClip;
        private AudioClip colossusRoarClip;
        private AudioClip colossusSlamClip;
        private float nextColossusStepSound;
        private float nextColossusRoarSound;
        private float nextColossusSlamSound;

        private void PrepareOrganicCombat()
        {
            critterSprite = Resources.Load<Sprite>("OrganicCombat/ShellCrawler");
            critterCrawl = Resources.LoadAll<Sprite>("OrganicCombat/Crawl");
            critterHiss = Resources.LoadAll<Sprite>("OrganicCombat/Hiss");
            Array.Sort(critterCrawl, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(critterHiss, (left, right) => string.CompareOrdinal(left.name, right.name));
            critterStepClip = Resources.Load<AudioClip>("OrganicCombat/CrawlerFootstep");
            critterHissClip = Resources.Load<AudioClip>("OrganicCombat/CrawlerHiss");
            colossusSprite = Resources.Load<Sprite>("OrganicCombat/HornedColossus");
            emberRunnerSprite = Resources.Load<Sprite>("OrganicCombat/EmberRunner");
            emberRun = Resources.LoadAll<Sprite>("OrganicCombat/EmberRun");
            emberBurstCharge = Resources.LoadAll<Sprite>("OrganicCombat/EmberBurstCharge");
            emberBurstImpact = Resources.LoadAll<Sprite>("OrganicCombat/EmberBurstImpact");
            Array.Sort(emberRun, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(emberBurstCharge, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(emberBurstImpact, (left, right) => string.CompareOrdinal(left.name, right.name));
            emberStepClip = Resources.Load<AudioClip>("OrganicCombat/EmberFootstep");
            emberBurstChargeCue = Resources.Load<AudioClip>("OrganicCombat/EmberBurstChargeCue");
            emberBurstImpactCue = Resources.Load<AudioClip>("OrganicCombat/EmberBurstImpactCue");
            boneOgreSprite = Resources.Load<Sprite>("OrganicCombat/BoneOgre");
            ogreWalk = Resources.LoadAll<Sprite>("OrganicCombat/OgreWalk");
            ogreGrowl = Resources.LoadAll<Sprite>("OrganicCombat/OgreGrowlFrames");
            ogreWallSlam = Resources.LoadAll<Sprite>("OrganicCombat/OgreWallSlam");
            Array.Sort(ogreWalk, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(ogreGrowl, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(ogreWallSlam, (left, right) => string.CompareOrdinal(left.name, right.name));
            ogreStepClip = Resources.Load<AudioClip>("OrganicCombat/OgreFootstep");
            ogreGrowlClip = Resources.Load<AudioClip>("OrganicCombat/OgreGrowl");
            ogreSlamWindupClip = Resources.Load<AudioClip>("OrganicCombat/OgreWallSlamWindupCue");
            ogreSlamImpactClip = Resources.Load<AudioClip>("OrganicCombat/OgreWallSlamImpactCue");
            colossusWalk = Resources.LoadAll<Sprite>("OrganicCombat/SiegeBeastWalk");
            colossusRoar = Resources.LoadAll<Sprite>("OrganicCombat/SiegeBeastRoarFrames");
            colossusSlam = Resources.LoadAll<Sprite>("OrganicCombat/SiegeBeastSlamFrames");
            if (colossusWalk.Length == 0)
                colossusWalk = Resources.LoadAll<Sprite>("OrganicCombat/ColossusWalk");
            if (colossusRoar.Length == 0)
                colossusRoar = Resources.LoadAll<Sprite>("OrganicCombat/ColossusRoar");
            Array.Sort(colossusWalk, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(colossusRoar, (left, right) => string.CompareOrdinal(left.name, right.name));
            Array.Sort(colossusSlam, (left, right) => string.CompareOrdinal(left.name, right.name));
            colossusStepClip = Resources.Load<AudioClip>("OrganicCombat/SiegeBeastFootstep") ??
                Resources.Load<AudioClip>("OrganicCombat/ColossusFootstep");
            colossusRoarClip = Resources.Load<AudioClip>("OrganicCombat/SiegeBeastRoar") ??
                Resources.Load<AudioClip>("OrganicCombat/ColossusRoar");
            colossusSlamClip = Resources.Load<AudioClip>("OrganicCombat/SiegeBeastSlam");
        }

        private void ResetOrganicEnemyCues()
        {
            nextCritterCue = 0f;
            nextCritterStepSound = 0f;
            nextCritterHissSound = 0f;
            nextColossusStepSound = 0f;
            nextColossusRoarSound = 0f;
            nextColossusSlamSound = 0f;
            nextEmberStepSound = 0f;
            nextEmberBurstChargeSound = 0f;
            nextEmberBurstImpactSound = 0f;
            nextOgreGrowlCue = 0f;
            nextOgreStepSound = 0f;
            nextOgreGrowlSound = 0f;
            nextOgreSlamWindupSound = 0f;
            nextOgreSlamImpactSound = 0f;
        }

        private void UpdateOgreAnimation(Enemy enemy, float delta)
        {
            float contactY = GateY + 0.18f + enemy.Size * 0.5f;
            if (enemy.Position.y <= contactY && ogreWallSlam.Length > 0)
            {
                if (!UpdateWallSlam(enemy, delta, true))
                    enemy.Body.sprite = ogreWallSlam[0];
                return;
            }

            if (enemy.HissAge < 0f && enemy.Position.y <= contactY + 1.3f &&
                elapsed >= nextOgreGrowlCue && ogreGrowl.Length > 0)
            {
                enemy.HissAge = 0f;
                nextOgreGrowlCue = elapsed + 4f;
            }

            if (enemy.HissAge >= 0f)
            {
                const float soundOffset = 0.157f;
                float previousAge = enemy.HissAge;
                enemy.HissAge += delta;
                if (previousAge < soundOffset && enemy.HissAge >= soundOffset)
                    PlayBattleSound(ogreGrowlClip, ref nextOgreGrowlSound, 1.2f, 0.51f);

                int growlFrame = Mathf.FloorToInt(enemy.HissAge * CombatAnimationFps);
                if (growlFrame < ogreGrowl.Length)
                {
                    enemy.Body.sprite = ogreGrowl[growlFrame];
                    return;
                }
            }

            if (ogreWalk.Length == 0)
                return;

            if (enemy.Position.y <= contactY)
            {
                enemy.Body.sprite = boneOgreSprite != null ? boneOgreSprite : ogreWalk[0];
                return;
            }

            int frame = Mathf.FloorToInt(enemy.ArtAge * CombatAnimationFps * 0.88f) % ogreWalk.Length;
            enemy.Body.sprite = ogreWalk[frame];
            if (enemy.Position.y + enemy.Size * 0.5f <= PortraitCameraSize && (frame == 1 || frame == 7))
                PlayBattleSound(ogreStepClip, ref nextOgreStepSound, 0.52f, 0.37f);
        }

        private void UpdateEmberAnimation(Enemy enemy)
        {
            if (enemy.EmberBurstAge >= 0f)
            {
                if (emberBurstCharge.Length > 0)
                {
                    int frame = Mathf.Min(Mathf.FloorToInt(enemy.EmberBurstAge * EmberBurstFps), emberBurstCharge.Length - 1);
                    enemy.Body.sprite = emberBurstCharge[frame];
                }
                return;
            }

            if (emberRun.Length == 0)
                return;

            int runFrame = Mathf.FloorToInt(enemy.ArtAge * CombatAnimationFps) % emberRun.Length;
            enemy.Body.sprite = emberRun[runFrame];
            if (enemy.Position.y <= PortraitCameraSize - 0.7f && (runFrame == 3 || runFrame == 9))
                PlayBattleSound(emberStepClip, ref nextEmberStepSound, 0.30f, 0.27f);
        }

        private bool AdvanceEmberBurst(Enemy enemy, float delta)
        {
            if (enemy.EmberBurstAge < 0f)
            {
                enemy.EmberBurstAge = 0f;
                PlayBattleSound(emberBurstChargeCue, ref nextEmberBurstChargeSound, 0.10f, 0.40f);
                return false;
            }

            enemy.EmberBurstAge += delta;
            if (enemy.EmberBurstAge < EmberBurstWindup)
                return false;

            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * 1.5f);
            NotifyGateContact(enemy.Position.x);
            Vector2 blastCenter = new Vector2(enemy.Position.x, GateY + 0.24f);
            Sprite[] frames = emberBurstImpact.Length > 0 ? emberBurstImpact : areaBurstEffect;
            if (battleEffects.Count >= MaxBattleEffects)
                ReleaseBattleEffect(0);
            if (PlayBattleEffect(frames, blastCenter, 1.75f, EmberBurstFps))
                destructionTimeLeft = Mathf.Max(destructionTimeLeft, frames.Length / EmberBurstFps);
            PlayBattleSound(emberBurstImpactCue ?? burstImpactClip, ref nextEmberBurstImpactSound, 0.08f, 0.56f);
            return true;
        }

        private void UpdateColossusAnimation(Enemy enemy, float delta)
        {
            bool advancing = enemy.Position.y > GateY + 0.18f + enemy.Size * 0.5f;
            if (!advancing && UpdateColossusSlam(enemy, delta))
                return;

            bool onScreen = enemy.Position.y - enemy.Size * 0.35f <= PortraitCameraSize - 1.2f;
            if (onScreen && enemy.HissAge < 0f && colossusRoar.Length > 0)
                enemy.HissAge = 0f;

            if (enemy.HissAge >= 0f)
            {
                float roarSoundOffset = colossusSlam.Length > 0 ? 0.14f : 0.47f;
                float previousAge = enemy.HissAge;
                enemy.HissAge += delta;
                if (previousAge < roarSoundOffset && enemy.HissAge >= roarSoundOffset)
                    PlayBattleSound(colossusRoarClip, ref nextColossusRoarSound, 1f, 0.70f);

                int frame = Mathf.FloorToInt(enemy.HissAge * CombatAnimationFps);
                if (frame < colossusRoar.Length)
                {
                    enemy.Body.sprite = colossusRoar[frame];
                    return;
                }
            }

            if (colossusWalk.Length == 0)
                return;

            float walkAge = enemy.ArtAge * 0.8f;
            enemy.Body.sprite = advancing ? LoopFrame(colossusWalk, walkAge) : colossusWalk[0];
            int cycleLength = Mathf.Max(1, (colossusWalk.Length - 1) * 2);
            int stepFrame = Mathf.FloorToInt(walkAge * CombatAnimationFps) % cycleLength;
            if (onScreen && advancing && stepFrame == 6)
                PlayBattleSound(colossusStepClip, ref nextColossusStepSound, 0.7f, 0.44f);
        }

        private bool UpdateColossusSlam(Enemy enemy, float delta)
        {
            return UpdateWallSlam(enemy, delta, false);
        }

        private bool UpdateWallSlam(Enemy enemy, float delta, bool ogre)
        {
            Sprite[] frames = ogre ? ogreWallSlam : colossusSlam;
            if (frames.Length == 0 || delta <= 0f)
                return false;

            float fps = ogre ? 24f : CombatAnimationFps;
            float attackPeriod = ogre ? 1.80f : 1.65f;
            float impactTime = ogre ? 23f / fps : 0.58f;
            enemy.SlamCooldown = Mathf.Max(0f, enemy.SlamCooldown - delta);
            if (enemy.SlamAge < 0f)
            {
                if (enemy.SlamCooldown > 0f)
                    return false;
                enemy.SlamAge = 0f;
                enemy.SlamCooldown = attackPeriod;
                if (ogre)
                    PlayBattleSound(ogreSlamWindupClip, ref nextOgreSlamWindupSound, 0.40f, 0.42f);
            }

            float previousAge = enemy.SlamAge;
            enemy.SlamAge += delta;
            if (previousAge < impactTime && enemy.SlamAge >= impactTime)
            {
                integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * attackPeriod);
                if (ogre)
                    PlayBattleSound(ogreSlamImpactClip, ref nextOgreSlamImpactSound, 0.28f, 0.61f);
                else
                    PlayBattleSound(colossusSlamClip, ref nextColossusSlamSound, 0.9f, 0.68f);
                NotifyGateContact(enemy.Position.x);
            }

            int frame = Mathf.FloorToInt(enemy.SlamAge * fps);
            if (frame < frames.Length)
            {
                enemy.Body.sprite = frames[frame];
                return true;
            }
            enemy.SlamAge = -1f;
            return false;
        }

        private void UpdateCritterAnimation(Enemy enemy, float delta)
        {
            if (enemy.HissAge < 0f && enemy.Position.y <= PortraitCameraSize - 1f && elapsed >= nextCritterCue &&
                critterHiss.Length > 0)
            {
                enemy.HissAge = 0f;
                nextCritterCue = elapsed + 4f;
            }

            if (enemy.HissAge >= 0f)
            {
                const float audioOffset = 0.123f;
                float previousAge = enemy.HissAge;
                enemy.HissAge += delta;
                if (previousAge < audioOffset && enemy.HissAge >= audioOffset)
                    PlayBattleSound(critterHissClip, ref nextCritterHissSound, 1f, 0.47f);

                int frame = Mathf.FloorToInt(enemy.HissAge * CombatAnimationFps);
                if (frame < critterHiss.Length)
                {
                    enemy.Body.sprite = critterHiss[frame];
                    return;
                }
            }

            if (critterCrawl.Length == 0)
                return;

            int stepFrame = Mathf.FloorToInt(enemy.ArtAge * CombatAnimationFps) % critterCrawl.Length;
            enemy.Body.sprite = critterCrawl[stepFrame];
            if (stepFrame == 5 && enemy.Position.y <= PortraitCameraSize - 1f &&
                enemy.Position.y > GateY + 0.4f)
                PlayBattleSound(critterStepClip, ref nextCritterStepSound, 0.34f, 0.21f);
        }

        private enum WaveFormation { Broad, Flank, Armor, Center, Pincer, BossEscort }
        private int waveSwarmIndex;

        private WaveFormation FormationForWave(int number)
        {
            if (number >= CurrentStage.Waves)
                return WaveFormation.BossEscort;
            switch (number)
            {
                case 2: return WaveFormation.Flank;
                case 3: return WaveFormation.Armor;
                case 4: return WaveFormation.Center;
                case 5: return WaveFormation.Pincer;
                default: return WaveFormation.Broad;
            }
        }

        private string WaveFormationName(int number)
        {
            switch (FormationForWave(number))
            {
                case WaveFormation.Flank: return "快怪侧袭";
                case WaveFormation.Armor: return "重甲推进";
                case WaveFormation.Center: return "中路兽潮";
                case WaveFormation.Pincer: return "两翼夹击";
                case WaveFormation.BossEscort: return "首领压阵";
                default: return "全线入侵";
            }
        }

        private void SpawnSwarm()
        {
            WaveFormation formation = FormationForWave(Wave);
            int columns = formation == WaveFormation.Center || formation == WaveFormation.Pincer ||
                formation == WaveFormation.Armor || formation == WaveFormation.BossEscort ? 9 : 7;
            float side = (stageIndex + waveSwarmIndex) % 2 == 0 ? -1f : 1f;
            waveSwarmIndex++;
            float halfWidth = spawnBand.localScale.x * 0.42f;
            if (!MortarAvailable)
                halfWidth *= 0.73f;
            float entranceHeight = Mathf.Max(0f, 6.9f - transform.InverseTransformPoint(spawnBand.position).y);
            for (int column = 0; column < columns; column++)
            {
                float x = FormationLane(formation, column / (float)(columns - 1), side) * halfWidth;
                float y = entranceHeight + Random.Range(0f, 0.36f) + (column % 2) * 0.43f;
                EnemyType type = EnemyType.Critter;
                if (formation == WaveFormation.Armor && column == columns / 2)
                    type = EnemyType.Heavy;
                else if (formation == WaveFormation.Armor && column == columns / 2 + 1)
                    type = EnemyType.BoneOgre;
                else if (formation == WaveFormation.Flank && (column == 1 || column == 2 || column == 4))
                    type = EnemyType.EmberRunner;
                else if (column == columns / 2 || (formation == WaveFormation.BossEscort && column == 1))
                    type = ChooseEnemyType();
                else if (column == 2 || column == columns - 2)
                    type = EnemyType.EmberRunner;
                else if (column == columns - 3 && Wave >= 2)
                    type = EnemyType.BoneOgre;
                if ((!MortarAvailable && IsFastEnemy(type)) || (!SniperAvailable && IsLargeEnemy(type)))
                    type = EnemyType.Critter;
                SpawnEnemy(type, new Vector2(x, y));
            }

            // The rear row fills the gaps without stacking directly on the front row.
            for (int column = 0; column < columns; column++)
            {
                float x = FormationLane(formation, (column + 0.5f) / columns, side) * halfWidth;
                float y = entranceHeight + 0.96f + Random.Range(0f, 0.44f);
                SpawnEnemy(EnemyType.Critter, new Vector2(x, y));
            }
        }

        private static float FormationLane(WaveFormation formation, float slot, float side)
        {
            switch (formation)
            {
                case WaveFormation.Flank:
                    return side * (slot < 0.72f ? Mathf.Lerp(0.12f, 1f, slot / 0.72f)
                        : Mathf.Lerp(-0.48f, -0.92f, (slot - 0.72f) / 0.28f));
                case WaveFormation.Armor:
                case WaveFormation.Center:
                    return Mathf.Lerp(-0.64f, 0.64f, slot);
                case WaveFormation.Pincer:
                    return slot < 0.5f ? Mathf.Lerp(-1f, -0.39f, slot * 2f)
                        : Mathf.Lerp(0.39f, 1f, (slot - 0.5f) * 2f);
                default:
                    return Mathf.Lerp(-1f, 1f, slot);
            }
        }

        private bool ApplyOrganicArt(Enemy enemy)
        {
            Sprite sprite;
            switch (enemy.Type)
            {
                case EnemyType.Critter: sprite = critterSprite; break;
                case EnemyType.Colossus: sprite = colossusSprite; break;
                case EnemyType.EmberRunner: sprite = emberRunnerSprite; break;
                case EnemyType.BoneOgre: sprite = boneOgreSprite; break;
                default: return false;
            }

            enemy.Body.gameObject.name = enemy.Type.ToString();
            enemy.Body.flipX = false;
            enemy.Body.flipY = false;
            if (sprite != null)
            {
                enemy.Body.sprite = sprite;
                enemy.Color = Color.white;
                enemy.Body.color = Color.white;
            }
            return true;
        }

    }
}
