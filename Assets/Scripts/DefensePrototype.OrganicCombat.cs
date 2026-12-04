using System.Collections.Generic;
using Array = System.Array;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private Sprite critterSprite;
        private Sprite buildCarrierSprite;
        private Material buildCarrierStride;
        private readonly Sprite[] beastSprites = new Sprite[(int)EnemyType.Stonekin + 1];
        private readonly Material[] beastStrideMaterials = new Material[(int)EnemyType.Stonekin + 1];
        private readonly Dictionary<string, Sprite[]> hordeArt = new Dictionary<string, Sprite[]>();
        private readonly Dictionary<string, Material> hordeMotionMaterials = new Dictionary<string, Material>();
        private static readonly int HordeMotionProperty = Shader.PropertyToID("_Motion");
        private static readonly int HordeWallSlamProperty = Shader.PropertyToID("_WallSlam");
        private static readonly int HordeStepTravelProperty = Shader.PropertyToID("_StepTravel");
        private static readonly int HordeTintProperty = Shader.PropertyToID("_HordeTint");
        private static readonly int HordeFeedbackProperty = Shader.PropertyToID("_Feedback");
        private static readonly int HordeReactionProperty = Shader.PropertyToID("_Reaction");
        private static readonly int HordePoseTexture = Shader.PropertyToID("_PoseTex");
        private static readonly int OgreStrikePoseProperty = Shader.PropertyToID("_OgreStrikePose");
        private static readonly int OgreWalkPoseProperty = Shader.PropertyToID("_OgreWalkPose");
        private static readonly int StonekinClawStrike = Shader.PropertyToID("_StonekinClawStrike");
        private static readonly int ColossusSlamTexture = Shader.PropertyToID("_ColossusSlamTex");
        private static readonly int ColossusSlamUv = Shader.PropertyToID("_ColossusSlamUv");
        private static readonly int ColossusSlamPose = Shader.PropertyToID("_ColossusSlamPose");
        private static readonly int ColossusPreviousTexture = Shader.PropertyToID("_ColossusPreviousTex");
        private static readonly int ColossusPreviousUv = Shader.PropertyToID("_ColossusPreviousUv");
        private static readonly int ColossusBlend = Shader.PropertyToID("_ColossusBlend");
        private static readonly int ColossusWalkOffset = Shader.PropertyToID("_ColossusWalkOffset");
        private static readonly int EmberFuseProgress = Shader.PropertyToID("_EmberFuseProgress");
        private static readonly int PaletteBandsProperty = Shader.PropertyToID("_PaletteBands");
        private Sprite colossusContactSprite;
        private const float ColossusVideoImpact = 1.06f;
        private const float SlamCounterWindow = 0.32f;
        private const float WeakenedSlamDamageScale = 0.35f;
        private const float BossGuardBreakDamageFraction = 0.26f;
        private const float OgreSlamImpact = 23f / 24f;
        private const float StandardColossusSlamImpact = 0.58f;
        private const float MossColossusRecoveryEnd = 1.50f;
        private const float StonekinStrikeInterval = 0.94f;
        private const float StonekinFirstContact = StonekinStrikeInterval * 0.53f;
        private const int StonekinWalkFrames = 17;
        private const int StonekinOpeningContact = StonekinWalkFrames + 88 - 80;
        private const int StonekinSecondContact = StonekinWalkFrames + 116 - 80;
        private const int StonekinLoopStart = StonekinWalkFrames + 130 - 80;
        private const int StonekinLoopOpposite = StonekinLoopStart + 146 - 130;
        private const int StonekinLoopEnd = StonekinLoopStart + 159 - 130;
        private const float MossKickTime = 0.58f;
        private const float MossFirstPunchTime = MossKickTime + ColossusSlamPeriod;
        private const int MossWalkFrameCount = 34;
        private const int MossRearmFrame = MossWalkFrameCount + 198 - 181;
        private const int MossRaisedFrame = MossWalkFrameCount + 218 - 181;
        private const int MossLastSwingFrame = MossWalkFrameCount + 220 - 181;
        private const int MossOpeningStart = 5 * 16;
        private const int MossKickFrame = MossOpeningStart + 95 - 86;
        private const int MossTurnFrame = MossOpeningStart + 121 - 86;
        private const int MossOpeningPunchFrame = MossOpeningStart + 145 - 86;
        private const float ColossusSlamPeriod = 1.65f;
        private const float ColossusFirstRoar = 0.66f;
        private const float ColossusLoopRoar = 1.25f;
        private const int ColossusWalkFrameCount = 24;
        private const float ColossusPixelsPerWalkFrame = 3.35f;
        private const float ColossusArtWidth = 211f;
        private const float ColossusArtHeight = 391f;
        // Hand-marked center claw tips in source-atlas pixels, starting at each touchdown.
        private static readonly Vector2[] ColossusLeftPlant =
        {
            new(55, 430), new(55, 426), new(55, 423), new(56, 419), new(56, 412), new(55, 410),
            new(56, 405), new(56, 398), new(56, 396), new(56, 389), new(57, 384), new(56, 381)
        };
        private static readonly Vector2[] ColossusRightPlant =
        {
            new(203, 426), new(202, 427), new(203, 425), new(203, 421), new(203, 412), new(203, 410),
            new(203, 404), new(203, 397), new(203, 394), new(203, 385), new(203, 380), new(203, 377)
        };
        private static readonly Vector2[] ColossusRearLeft =
        {
            new(57, 272), new(56, 261), new(57, 260), new(57, 255), new(58, 252), new(58, 251), new(59, 244)
        };
        private static readonly Vector2[] ColossusRearRight =
        {
            new(210, 282), new(211, 274), new(211, 268), new(213, 266), new(212, 259), new(213, 255), new(212, 251)
        };
        private const int ColossusWindupFrame = 24 + 172 - 137;
        private const int ColossusSwingFrame = 24 + 197 - 137;
        private const int ColossusImpactFrame = 24 + 201 - 137;
        private const int ColossusBraceFrame = 24 + 153 - 137;
        private const int ColossusRecoilFrame = ColossusImpactFrame + 9;
        private const int ColossusLoopStartFrame = ColossusImpactFrame - 1;
        private const int ColossusInterpolatedStart = 8 * 16;
        private const int ColossusLoopSamplesPerFrame = 6;
        private const float ColossusRearSupportY = 315f;
        // Rear-claw midpoint measured in the attack atlas; only translate the pose.
        private static readonly Vector2[] ColossusRearSupportTrack =
        {
            new(137, 275), new(148, 274), new(153, 276), new(160, 277), new(174, 278),
            new(183, 287), new(190, 287), new(197, 287), new(200, 286), new(201, 282),
            new(207, 281), new(213, 277), new(222, 271), new(240, 272)
        };
        private Texture2D[] colossusSlamSheets;
        private Texture2D[] mossMotionSheets;
        private Texture2D[] stonekinMotionSheets;
        private MaterialPropertyBlock hordeMotionProperties;
        private Shader hordeMotionShader;
        private Mesh hordeMesh;
        private MaterialPropertyBlock strideProperties;
        private static readonly int StridePhase = Shader.PropertyToID("_StridePhase");
        private const float MoonwingWingbeat = 2.8f;
        private const float SpitterWindup = 0.32f;
        private const float SpitterRecovery = 0.31f;
        private const float SpitterInterval = 1.30f;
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
        private Texture2D[] emberFoxMotionSheets;
        private AudioClip emberStepClip;
        private AudioClip emberBurstChargeCue;
        private AudioClip emberBurstImpactCue;
        private float nextEmberStepSound;
        private float nextEmberBurstChargeSound;
        private float nextEmberBurstImpactSound;
        private const float EmberBurstFps = 24f;
        private const float EmberBurstWindup = 16f / EmberBurstFps;
        private const float EmberPlantTime = 0.44f;
        private const int EmberFoxWalkFrames = 30;
        private const int EmberFoxStopStart = 2 * 16;
        private const int EmberFoxFeetPlanted = EmberFoxStopStart + 91 - 68;
        private const int EmberFoxStopEnd = EmberFoxStopStart + 103 - 68;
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
        private float nextGateChargeSound;
        private Sprite gateChargeArt;
        private static readonly int GateChargeTexture = Shader.PropertyToID("_GateChargeTex");
        private static readonly int GateChargeFit = Shader.PropertyToID("_GateChargeFit");

        private void PrepareOrganicCombat()
        {
            critterSprite = Resources.Load<Sprite>("OrganicCombat/ShellCrawler");
            gateChargeArt = Resources.Load<Sprite>("OrganicCombat/GateChargeSatchel");
            strideProperties = new MaterialPropertyBlock();
            hordeMotionProperties = new MaterialPropertyBlock();
            hordeMotionShader = Resources.Load<Shader>("OrganicCombat/HordeMotion");
            PrepareBeastStride();
            buildCarrierSprite = Resources.Load<Sprite>("OrganicCombat/BuildCarrier");
            Shader strideShader = Resources.Load<Shader>("OrganicCombat/BuildCarrierStride");
            if (buildCarrierSprite != null && strideShader != null && strideShader.isSupported)
            {
                buildCarrierStride = new Material(strideShader);
                buildCarrierStride.SetTexture("_CarrierTex", buildCarrierSprite.texture);
                ApplyCreaturePalette(buildCarrierStride, EnemyType.BuildCarrier);
            }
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
            emberFoxMotionSheets = Resources.LoadAll<Texture2D>("OrganicCombat/EmberFoxMotion");
            Array.Sort(emberFoxMotionSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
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
            colossusSlamSheets = Resources.LoadAll<Texture2D>("OrganicCombat/ColossusSlamVideo");
            Array.Sort(colossusSlamSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
            mossMotionSheets = Resources.LoadAll<Texture2D>("OrganicCombat/MossMotionVideo");
            Array.Sort(mossMotionSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
            stonekinMotionSheets = Resources.LoadAll<Texture2D>("OrganicCombat/StonekinMotionVideo");
            Array.Sort(stonekinMotionSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
            gateWardenMotionSheets = Resources.LoadAll<Texture2D>("OrganicCombat/GateWardenMotion");
            Array.Sort(gateWardenMotionSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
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

        private void PrepareBeastStride()
        {
            Shader shader = Resources.Load<Shader>("OrganicCombat/BeastStride");
            LoadBeast(EnemyType.Grunt, "Bristleback", shader, new Vector4(0.225f, 0.105f, 0.320f, 0.31f),
                new Vector4(0.170f, 0.390f, 0.270f, 0.59f));
            LoadBeast(EnemyType.Runner, "VioletStalker", shader, new Vector4(0.245f, 0.087f, 0.351f, 0.30f),
                new Vector4(0.185f, 0.348f, 0.302f, 0.58f));
            LoadBeast(EnemyType.Heavy, "Hornhide", shader, new Vector4(0.227f, 0.092f, 0.333f, 0.32f),
                new Vector4(0.122f, 0.363f, 0.259f, 0.57f));
            LoadBeast(EnemyType.Stonekin, "Stonekin", shader, new Vector4(0.41f, 0.075f, 0.42f, 0.43f),
                new Vector4(0.23f, 0.34f, 0.36f, 0.70f));
            LoadBeast(EnemyType.Moonwing, "Moonwing", shader, Vector4.zero, Vector4.zero);
        }

        private void LoadBeast(EnemyType type, string name, Shader shader, Vector4 front, Vector4 rear)
        {
            Sprite art = Resources.Load<Sprite>("OrganicCombat/" + name);
            beastSprites[(int)type] = art;
            if (art == null || shader == null || !shader.isSupported)
                return;
            var material = new Material(shader);
            material.SetTexture("_BeastTex", art.texture);
            material.SetVector("_FrontLeg", front);
            material.SetVector("_RearLeg", rear);
            material.SetFloat("_Winged", type == EnemyType.Moonwing ? 1f : 0f);
            material.SetFloat("_Biped", type == EnemyType.Stonekin ? 1f : 0f);
            ApplyCreaturePalette(material, type);
            beastStrideMaterials[(int)type] = material;
        }

        private Material EnemyStrideMaterial(EnemyType type)
        {
            if (type == EnemyType.BuildCarrier)
                return buildCarrierStride;
            return beastStrideMaterials[(int)type];
        }

        private void UpdateBeastStride(Enemy enemy, float delta)
        {
            if (beastSprites[(int)enemy.Type] == null)
            {
                UpdateCritterAnimation(enemy, delta);
                return;
            }
            if (enemy.Type == EnemyType.Moonwing)
            {
                SetStridePhase(enemy, MoonwingWingbeat);
                return;
            }
            float cycleSpeed = enemy.Type == EnemyType.Runner ? 3.35f : enemy.Type == EnemyType.Heavy ? 1.5f :
                enemy.Type == EnemyType.Stonekin ? 1.8f : 2.15f;
            SetStridePhase(enemy, cycleSpeed);
            int quarter = Mathf.FloorToInt(enemy.ArtAge * cycleSpeed * 4f) % 4;
            if (enemy.Position.y <= PortraitCameraSize - 0.7f && quarter % 2 == 1)
                PlayBattleSound(critterStepClip, ref nextCritterStepSound, 0.32f, 0.24f);
        }

        private void SetStridePhase(Enemy enemy, float cyclesPerSecond)
        {
            strideProperties.SetFloat(StridePhase, enemy.ArtAge * (2f * Mathf.PI * cyclesPerSecond));
            enemy.Body.SetPropertyBlock(strideProperties);
        }

        private float MoonwingLift(Enemy enemy, float groundY)
        {
            float wallDistance = groundY - (GateY + 0.18f + enemy.Size * 0.5f);
            float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wallDistance / 1.65f));
            float wingbeat = Mathf.Cos(enemy.ArtAge * (2f * Mathf.PI * MoonwingWingbeat));
            return (0.48f + 0.085f * wingbeat) * approach;
        }

        private void UpdateEnemyRenderPosition(Enemy enemy)
        {
            float lift = enemy.CrowdLift;
            Vector2 hitOffset = EnemyHitOffset(enemy);
            // Use the ground contact for draw order and keep the shadow planted during visual recoil.
            enemy.Body.transform.localPosition = new Vector3(enemy.Position.x + hitOffset.x,
                enemy.Position.y + lift + hitOffset.y, enemy.CrowdFoot.y * 0.1f);
            if (hitOffset != Vector2.zero || enemy.HitDisplacement != Vector2.zero || enemy.Type == EnemyType.Moonwing)
            {
                Vector3 scale = enemy.Body.transform.localScale;
                enemy.GroundShadow.transform.localPosition = new Vector3(-hitOffset.x / scale.x,
                    (enemy.CrowdFootOffset - lift - hitOffset.y) / scale.y, 0f);
                if (hitOffset == Vector2.zero)
                    enemy.HitDisplacement = Vector2.zero;
            }
        }

        private static Vector2 EnemyAimPoint(Enemy enemy) => enemy.Position + Vector2.up * enemy.CrowdLift;

        private void ResetOrganicEnemyCues()
        {
            nextCritterCue = 0f;
            nextCritterStepSound = 0f;
            nextCritterHissSound = 0f;
            nextColossusStepSound = 0f;
            nextColossusRoarSound = 0f;
            nextColossusSlamSound = 0f;
            nextGateChargeSound = 0f;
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
            float contactY = EnemyStopY(enemy) + 0.01f;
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
                    float chargeAge = Mathf.Max(0f, enemy.EmberBurstAge - EmberPlantDelay(enemy));
                    int frame = Mathf.Min(Mathf.FloorToInt(chargeAge * EmberBurstFps), emberBurstCharge.Length - 1);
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
            float plantTime = EmberPlantDelay(enemy);
            if (enemy.EmberBurstAge < 0f)
            {
                enemy.EmberBurstAge = 0f;
                if (plantTime > 0f)
                    PlayBattleSound(emberStepClip, ref nextEmberStepSound, 0.12f, 0.31f);
                else
                    PlayBattleSound(emberBurstChargeCue, ref nextEmberBurstChargeSound, 0.10f, 0.40f);
                return false;
            }

            float previousAge = enemy.EmberBurstAge;
            enemy.EmberBurstAge += delta;
            if (previousAge < plantTime && enemy.EmberBurstAge >= plantTime)
            {
                PlayBattleSound(emberBurstChargeCue, ref nextEmberBurstChargeSound, 0.10f, 0.40f);
                PlayImpactAccent(impactRing, new Vector2(enemy.Position.x, EnemyGateLine + 0.12f),
                    new Vector2(enemy.Size * 0.50f, enemy.Size * 0.24f), Vector2.zero, 0f, EmberBurstWindup,
                    new Color(1f, 0.55f, 0.18f, 0.7f), 1.65f);
            }
            if (enemy.EmberBurstAge < plantTime + EmberBurstWindup)
                return false;

            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * 1.5f);
            NotifyGateContact(enemy.Position.x);
            PlayGateExplosion(enemy.Position.x, 1.75f, ref nextEmberBurstImpactSound);
            return true;
        }

        private static float EmberPlantDelay(Enemy enemy) => enemy.Variant == null ? EmberPlantTime : 0f;

        private void PlayGateExplosion(float x, float size, ref float nextSound)
        {
            Vector2 blastCenter = new Vector2(x, GateY + 0.24f);
            Sprite[] frames = emberBurstImpact.Length > 0 ? emberBurstImpact : areaBurstEffect;
            if (battleEffects.Count >= MaxBattleEffects)
                ReleaseBattleEffect(0);
            if (PlayBattleEffect(frames, blastCenter, size, EmberBurstFps))
                destructionTimeLeft = Mathf.Max(destructionTimeLeft, frames.Length / EmberBurstFps);
            PlayBattleSound(emberBurstImpactCue ?? burstImpactClip, ref nextSound, 0.08f, 0.56f);
        }

        private bool WaveHasGateCharges(int number)
        {
            // The tutorial and each stage's early waves introduce the ordinary giants first.
            return stageIndex > 0 && number >= 4 && number <= CurrentStage.Waves &&
                (number == CurrentStage.Waves || FormationForWave(number) is WaveFormation.Pincer or WaveFormation.Surround);
        }

        private void PrepareGateCharge(Enemy enemy)
        {
            float chance = enemy.Type switch
            {
                EnemyType.BoneOgre => 0.35f,
                EnemyType.Colossus => 0.50f,
                _ => 0f
            };
            enemy.CarriesGateCharge = chance > 0f && WaveHasGateCharges(Wave) && UnityEngine.Random.value < chance;
            if (!enemy.CarriesGateCharge)
            {
                ClearGateCharge(enemy);
                return;
            }

            if (UsesFittedGateCharge(enemy))
            {
                if (enemy.ChargePack != null)
                    enemy.ChargePack.gameObject.SetActive(false);
                return;
            }

            if (enemy.ChargePack == null)
            {
                enemy.ChargePack = Shape("Gate charge satchel", gateChargeArt ?? square, Vector2.zero, Vector2.one,
                    Color.white, 7);
                enemy.ChargePack.transform.SetParent(enemy.Body.transform, false);
            }

            bool colossus = enemy.Type == EnemyType.Colossus;
            float width = colossus ? 0.99f : 0.43f;
            Vector3 bodyScale = enemy.Body.transform.localScale;
            float artScale = width / enemy.ChargePack.sprite.bounds.size.x;
            enemy.ChargePack.transform.localScale = new Vector3(artScale / bodyScale.x, artScale / bodyScale.y, 1f);
            enemy.ChargePack.transform.localPosition = colossus
                ? new Vector3(-0.035f, 0.085f, 0f)
                : new Vector3(0.18f, 0.20f, 0f);
            enemy.ChargePack.gameObject.SetActive(true);
            UpdateGateChargeArt(enemy);
        }

        private bool UsesFittedGateCharge(Enemy enemy) =>
            gateChargeArt != null && enemy.HordeRenderer != null && enemy.HordeRenderer.enabled;

        private static void UpdateGateChargeArt(Enemy enemy)
        {
            if (!enemy.CarriesGateCharge || enemy.ChargePack == null || !enemy.ChargePack.gameObject.activeSelf)
                return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(enemy.ArtAge * 8f);
            enemy.ChargePack.color = Color.Lerp(new Color32(224, 213, 205, 255), Color.white, pulse);
        }

        private void ClearGateCharge(Enemy enemy)
        {
            bool wasCarrying = enemy.CarriesGateCharge;
            enemy.CarriesGateCharge = false;
            if (enemy.ChargePack != null)
                enemy.ChargePack.gameObject.SetActive(false);
            if (wasCarrying && UsesFittedGateCharge(enemy))
            {
                enemy.HordeRenderer.GetPropertyBlock(hordeMotionProperties);
                hordeMotionProperties.SetVector(GateChargeFit, Vector4.zero);
                enemy.HordeRenderer.SetPropertyBlock(hordeMotionProperties);
            }
        }

        private void DetonateGateCharge(Enemy enemy)
        {
            ClearGateCharge(enemy);
            enemy.SlamCooldown = 0.55f;
            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * 2f);
            NotifyGateContact(enemy.Position.x);
            PlayGateExplosion(enemy.Position.x, enemy.Type == EnemyType.Colossus ? 2.70f : 1.60f, ref nextGateChargeSound);
        }

        private void UpdateColossusAnimation(Enemy enemy, float delta)
        {
            bool advancing = enemy.Position.y > EnemyStopY(enemy) + 0.01f;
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

        private static bool HasHeavyMelee(Enemy enemy)
        {
            return enemy.Type == EnemyType.Colossus || enemy.Type == EnemyType.Boss || enemy.Type == EnemyType.BoneOgre;
        }

        private bool UsesAnimatedWallSlam(Enemy enemy)
        {
            return HasHeavyMelee(enemy) && ((enemy.HordeRenderer != null && enemy.HordeRenderer.enabled) || enemy.HordeFrames != null ||
                (enemy.Type == EnemyType.Colossus ? colossusSlam.Length : ogreWallSlam.Length) > 0);
        }

        private Sprite[] LoadHordeFrames(string key)
        {
            if (hordeArt.TryGetValue(key, out Sprite[] frames))
                return frames;
            Texture2D atlas = Resources.Load<Texture2D>("OrganicCombat/Horde/" + key);
            if (atlas == null || atlas.width != atlas.height || (atlas.width % 2) != 0)
            {
                Debug.LogError($"Expected a square 2-by-2 enemy sprite sheet at OrganicCombat/Horde/{key}.");
                hordeArt.Add(key, null);
                return null;
            }

            int cell = atlas.width / 2;
            frames = new Sprite[4];
            for (int i = 0; i < frames.Length; i++)
            {
                var cellRect = new Rect((i % 2) * cell, (1 - i / 2) * cell, cell, cell);
                frames[i] = Sprite.Create(atlas, cellRect, new Vector2(0.5f, 0.5f), cell, 0, SpriteMeshType.FullRect);
                frames[i].name = key + "_" + i;
            }
            hordeArt.Add(key, frames);
            return frames;
        }

        private static Mesh CreateHordeMesh()
        {
            const int divisions = 20;
            const int width = divisions + 1;
            var vertices = new Vector3[width * width];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[divisions * divisions * 6];
            int next = 0;
            for (int y = 0; y < width; y++)
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                var uv = new Vector2((float)x / divisions, (float)y / divisions);
                vertices[index] = uv - Vector2.one * 0.5f;
                uvs[index] = uv;
                if (x == divisions || y == divisions)
                    continue;
                triangles[next++] = index;
                triangles[next++] = index + width;
                triangles[next++] = index + 1;
                triangles[next++] = index + 1;
                triangles[next++] = index + width;
                triangles[next++] = index + width + 1;
            }
            return new Mesh
            {
                name = "Horde joint mesh",
                vertices = vertices,
                uv = uvs,
                triangles = triangles,
                bounds = new Bounds(Vector3.zero, new Vector3(1.8f, 1.8f, 0.1f))
            };
        }

        private void BindHordeRenderer(Enemy enemy, string key)
        {
            Material material = HordeMotionMaterial(enemy, key);
            enemy.Body.enabled = material == null;
            if (material == null)
            {
                if (enemy.HordeRenderer != null)
                    enemy.HordeRenderer.enabled = false;
                return;
            }

            if (enemy.HordeRenderer == null)
            {
                if (hordeMesh == null)
                    hordeMesh = CreateHordeMesh();
                var view = new GameObject("Horde joint mesh", typeof(MeshFilter), typeof(MeshRenderer));
                view.transform.SetParent(enemy.Body.transform, false);
                view.GetComponent<MeshFilter>().sharedMesh = hordeMesh;
                enemy.HordeRenderer = view.GetComponent<MeshRenderer>();
                enemy.HordeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                enemy.HordeRenderer.receiveShadows = false;
            }
            enemy.HordeRenderer.sharedMaterial = material;
            enemy.HordeRenderer.sortingLayerID = enemy.Body.sortingLayerID;
            enemy.HordeRenderer.sortingOrder = enemy.Body.sortingOrder;
            Bounds spriteBounds = UsesBoneOgreStrikePoses(enemy) ? ogreWallSlam[0].bounds : enemy.Body.sprite.bounds;
            enemy.HordeRenderer.transform.localPosition = spriteBounds.center;
            enemy.HordeRenderer.transform.localScale = new Vector3(spriteBounds.size.x, spriteBounds.size.y, 1f);
            enemy.HordeRenderer.enabled = true;
        }

        private void UpdateHordeSprite(Enemy enemy, float delta)
        {
            Sprite[] frames = enemy.HordeFrames;
            bool atGate = enemy.Position.y <= EnemyStopY(enemy) + 0.01f;
            if (atGate && UsesAnimatedWallSlam(enemy))
            {
                if (!UpdateWallSlam(enemy, delta, enemy.Type != EnemyType.Colossus))
                    enemy.Body.sprite = frames[0];
                return;
            }
            if (enemy.EmberBurstAge >= 0f)
            {
                enemy.Body.sprite = frames[enemy.EmberBurstAge < EmberBurstWindup * 0.76f ? 2 : 3];
                return;
            }
            if (atGate && enemy.Variant?.Trait == HordeTrait.Spitter)
            {
                enemy.Body.sprite = frames[enemy.TraitTimer > 1.1f ? 3 : enemy.TraitTimer < 0.34f ? 2 : 0];
                return;
            }
            if (atGate)
            {
                float swipe = Mathf.Repeat(enemy.ArtAge, 1.06f);
                enemy.Body.sprite = frames[swipe < 0.42f ? 2 : swipe < 0.65f ? 3 : 0];
                return;
            }
            if (enemy.Variant?.Trait == HordeTrait.Regrowth && enemy.Health < enemy.MaxHealth && enemy.TraitTimer <= 0f)
            {
                float pulse = Mathf.Repeat(-enemy.TraitTimer, 1.45f);
                if (pulse < 0.36f)
                {
                    enemy.Body.sprite = frames[pulse < 0.17f ? 2 : 3];
                    return;
                }
            }

            float pace = Mathf.Clamp(enemy.Speed * 2.4f, 1.8f, 6.4f);
            if (enemy.Variant?.Trait == HordeTrait.Rush && enemy.Health < enemy.MaxHealth * 0.55f)
                pace *= 1.4f;
            enemy.Body.sprite = frames[Mathf.FloorToInt(enemy.ArtAge * pace) % 2];
        }

        private Material HordeMotionMaterial(Enemy enemy, string key)
        {
            if (hordeMotionShader == null || !hordeMotionShader.isSupported)
                return null;
            bool atlas = enemy.HordeFrames != null;
            key = atlas ? key : enemy.Type.ToString();
            if (hordeMotionMaterials.TryGetValue(key, out Material material))
                return material;
            Sprite pose = atlas ? enemy.HordeFrames[0] : enemy.Body.sprite;
            material = new Material(hordeMotionShader) { name = key + " Joint Motion" };
            bool useOgreStrike = UsesBoneOgreStrikePoses(enemy);
            material.SetTexture(HordePoseTexture, useOgreStrike ? ogreWallSlam[0].texture : pose.texture);
            Rect cell = pose.rect;
            if (!useOgreStrike)
                material.SetVector("_PoseUv", new Vector4(cell.width / pose.texture.width, cell.height / pose.texture.height,
                    cell.x / pose.texture.width, cell.y / pose.texture.height));
            ConfigureHordeJoints(material, key);
            if (key == nameof(EnemyType.BoneOgre))
                material.SetFloat("_BoneOgreRig", 1f);
            if (!atlas)
            {
                ApplyCreaturePalette(material, enemy.Type);
            }
            material.SetFloat("_Upright", IsUprightHorde(enemy.Type) && key != "EmberRam" && key != "IronHeel" ? 1f : 0f);
            float attackKind = enemy.Variant?.Trait == HordeTrait.Spitter ? 5f : enemy.Type switch
            {
                EnemyType.Runner => 1f,
                EnemyType.Heavy => 2f,
                EnemyType.Stonekin => 3f,
                EnemyType.Moonwing => 4f,
                EnemyType.EmberRunner => 6f,
                EnemyType.BuildCarrier => 7f,
                _ => 0f
            };
            material.SetFloat("_AttackKind", attackKind);
            hordeMotionMaterials.Add(key, material);
            return material;
        }

        private static bool IsUprightHorde(EnemyType type) =>
            type == EnemyType.Stonekin || type == EnemyType.EmberRunner;

        private bool UsesBoneOgreStrikePoses(Enemy enemy) =>
            enemy.Type == EnemyType.BoneOgre && enemy.Variant == null && ogreWallSlam.Length > 23;

        // Locations are measured on each neutral sprite from the top left, in percent of the cell.
        private static Vector4 Joint(int rootX, int rootY, int tipX, int tipY) =>
            new Vector4(rootX * 0.01f, 1f - rootY * 0.01f, tipX * 0.01f, 1f - tipY * 0.01f);

        private static void ConfigureHordeJoints(Material material, string key)
        {
            Vector4 left = Joint(39, 53, 26, 81);
            Vector4 right = Joint(61, 53, 75, 81);
            Vector4 third = Vector4.zero;
            Vector4 action = Vector4.zero;
            var rig = new Vector4(0.15f, 0f, 0.10f, 0.10f);
            switch (key)
            {
                case nameof(EnemyType.Critter):
                    left = Joint(32, 57, 20, 85);
                    right = Joint(68, 55, 81, 84);
                    third = Joint(33, 38, 10, 55);
                    action = Joint(56, 66, 50, 96);
                    rig = new Vector4(0.14f, 0f, 0.10f, 0.09f);
                    break;
                case nameof(EnemyType.Grunt):
                case nameof(EnemyType.Runner):
                    left = Joint(36, 59, 19, 88);
                    right = Joint(65, 60, 82, 88);
                    third = Joint(32, 37, 12, 58);
                    action = Joint(53, 60, 51, 93);
                    break;
                case nameof(EnemyType.Heavy):
                    left = Joint(36, 61, 21, 93);
                    right = Joint(64, 61, 80, 93);
                    third = Joint(32, 44, 15, 62);
                    action = Joint(51, 59, 51, 91);
                    rig = new Vector4(0.19f, 0f, 0.13f, 0.08f);
                    break;
                case nameof(EnemyType.Stonekin):
                case nameof(EnemyType.EmberRunner):
                    left = Joint(46, 57, 42, 96);
                    right = Joint(56, 56, 59, 86);
                    third = Joint(35, 36, 21, 68);
                    action = Joint(65, 36, 74, 68);
                    rig = new Vector4(0.12f, 0f, 0.13f, 0.15f);
                    break;
                case nameof(EnemyType.Moonwing):
                    left = Joint(46, 49, 5, 24);
                    right = Joint(54, 49, 95, 24);
                    action = Joint(50, 55, 50, 79);
                    rig = new Vector4(0.28f, 0f, 0.13f, 0.12f);
                    break;
                case nameof(EnemyType.BoneOgre):
                case nameof(EnemyType.Boss):
                    left = Joint(35, 36, 15, 70);
                    right = Joint(65, 36, 85, 73);
                    third = Joint(48, 56, 38, 95);
                    rig = new Vector4(0.19f, 1f, 0.24f, 0.27f);
                    break;
                case nameof(EnemyType.Colossus):
                    left = Joint(39, 60, 14, 88);
                    right = Joint(62, 60, 86, 88);
                    third = Joint(28, 44, 13, 62);
                    action = Joint(51, 55, 51, 97);
                    rig = new Vector4(0.18f, 1f, 0.17f, 0.20f);
                    break;
                case nameof(EnemyType.BuildCarrier):
                    left = Joint(37, 68, 27, 91);
                    right = Joint(65, 68, 77, 91);
                    third = Joint(26, 55, 13, 74);
                    action = Joint(75, 53, 88, 72);
                    rig = new Vector4(0.15f, 0f, 0.055f, 0.10f);
                    break;
                case "Jawcrab":
                    left = Joint(27, 44, 8, 66);
                    right = Joint(69, 24, 93, 38);
                    third = Joint(32, 51, 29, 67);
                    action = Joint(71, 42, 57, 88);
                    rig = new Vector4(0.15f, 0f, 0.16f, 0.12f);
                    break;
                case "FenWalker":
                    left = Joint(47, 47, 45, 83);
                    right = Joint(55, 46, 55, 85);
                    third = Joint(33, 30, 32, 57);
                    action = Joint(68, 30, 68, 54);
                    rig = new Vector4(0.095f, 0f, 0.055f, 0.105f);
                    material.SetVector("_Mouth", new Vector4(0.507f, 0.56f, 0.038f, 0.029f));
                    material.SetColor("_MouthInk", Vibe20.Ink);
                    break;
                case "BoneRavager":
                    left = Joint(29, 35, 25, 89);
                    right = Joint(73, 34, 78, 67);
                    third = Joint(53, 57, 57, 78);
                    rig = new Vector4(0.19f, 1f, 0.17f, 0.24f);
                    break;
                case "Spineshield":
                    left = Joint(36, 59, 25, 81);
                    right = Joint(62, 60, 69, 90);
                    action = Joint(52, 40, 47, 73);
                    break;
                case "HuskMender":
                    left = Joint(31, 57, 13, 74);
                    right = Joint(66, 55, 88, 63);
                    third = Joint(51, 58, 46, 90);
                    action = Joint(48, 31, 49, 57);
                    break;
                case "AcidSpine":
                    left = Joint(33, 55, 20, 81);
                    right = Joint(62, 54, 76, 70);
                    action = Joint(50, 39, 50, 61);
                    break;
                case "BoulderMaw":
                    left = Joint(29, 63, 22, 84);
                    right = Joint(72, 63, 77, 84);
                    action = Joint(49, 54, 50, 74);
                    break;
                case "MossHorn":
                    left = Joint(38, 68, 42, 91);
                    right = Joint(63, 63, 65, 81);
                    action = Joint(47, 40, 48, 72);
                    break;
                case "SilverStalker":
                    left = Joint(42, 58, 49, 89);
                    right = Joint(55, 54, 54, 73);
                    action = Joint(62, 42, 74, 68);
                    rig = new Vector4(0.09f, 0f, 0.08f, 0.10f);
                    break;
                case "StitchHunter":
                    left = Joint(42, 57, 49, 89);
                    right = Joint(53, 56, 55, 77);
                    third = Joint(42, 32, 13, 58);
                    action = Joint(59, 32, 89, 57);
                    rig = new Vector4(0.10f, 0f, 0.10f, 0.13f);
                    break;
                case "SaltAcolyte":
                    left = Joint(44, 59, 38, 77);
                    right = Joint(53, 57, 57, 88);
                    action = Joint(50, 34, 51, 53);
                    rig = new Vector4(0.09f, 0f, 0.08f, 0.10f);
                    break;
                case "MistSpitter":
                    left = Joint(36, 49, 23, 78);
                    right = Joint(67, 48, 79, 75);
                    third = Joint(52, 55, 64, 88);
                    action = Joint(50, 35, 50, 55);
                    break;
                case "GloamGlider":
                case "AmberScythe":
                    left = Joint(39, 48, 8, 39);
                    right = Joint(59, 48, 92, 38);
                    action = Joint(51, 50, 51, 72);
                    rig = new Vector4(0.23f, 0f, 0.10f, 0.08f);
                    break;
                case "IronHeel":
                    left = Joint(32, 51, 27, 80);
                    right = Joint(65, 50, 69, 84);
                    third = Joint(51, 62, 51, 94);
                    rig = new Vector4(0.18f, 1f, 0.13f, 0.20f);
                    break;
                case "Tideback":
                    left = Joint(34, 49, 22, 69);
                    right = Joint(68, 49, 79, 70);
                    third = Joint(46, 63, 38, 88);
                    action = Joint(60, 49, 82, 46);
                    rig = new Vector4(0.17f, 1f, 0.11f, 0.17f);
                    break;
                case "EmberRam":
                    left = Joint(37, 53, 24, 78);
                    right = Joint(64, 53, 75, 80);
                    action = Joint(50, 35, 50, 66);
                    break;
                case "Stormhorn":
                    left = Joint(34, 37, 18, 65);
                    right = Joint(67, 37, 81, 65);
                    third = Joint(51, 59, 53, 91);
                    rig = new Vector4(0.17f, 1f, 0.16f, 0.24f);
                    break;
                case "GateWarden":
                    left = Joint(31, 38, 13, 56);
                    right = Joint(67, 34, 87, 57);
                    third = Joint(51, 54, 51, 91);
                    rig = new Vector4(0.16f, 1f, 0.14f, 0.20f);
                    break;
                case "MossColossus":
                    left = Joint(37, 60, 33, 87);
                    right = Joint(65, 60, 71, 86);
                    action = Joint(51, 51, 50, 77);
                    rig = new Vector4(0.18f, 1f, 0.10f, 0.12f);
                    break;
            }
            material.SetVector("_LeftJoint", left);
            material.SetVector("_RightJoint", right);
            material.SetVector("_ThirdJoint", third);
            material.SetVector("_ActionJoint", action);
            material.SetVector("_Rig", rig);
        }

        private void UpdateHordeMotion(Enemy enemy, float delta, float poseDelta)
        {
            bool colossusVideo = UsesColossusVideo(enemy);
            bool mossVideo = UsesMossMotionVideo(enemy);
            bool foxVideo = UsesEmberFoxMotionVideo(enemy);
            bool stonekinVideo = UsesStonekinMotionVideo(enemy);
            bool gateWardenVideo = UsesGateWardenMotion(enemy);
            bool atGate = enemy.Position.y <= EnemyStopY(enemy) + (colossusVideo || mossVideo || stonekinVideo ? 0f : 0.01f);
            bool airborne = enemy.Type == EnemyType.Moonwing;
            bool stoppingEmber = enemy.Type == EnemyType.EmberRunner && enemy.Variant == null &&
                enemy.EmberBurstAge >= 0f;
            float pace = HordeStridePace(enemy);
            if (enemy.SlowTime > 0f)
                pace *= 0.48f;
            float previousStride = enemy.StrideAngle;
            if ((colossusVideo || mossVideo || foxVideo || stonekinVideo || gateWardenVideo) && !stoppingEmber)
            {
                float travel = delta > 0f ? Mathf.Max(0f, enemy.PreviousStrideY - enemy.Position.y) : 0f;
                float strideLength = gateWardenVideo ? 0.46f : foxVideo ? 0.72f : mossVideo ? 0.34f : stonekinVideo ? 0.58f :
                    ColossusPixelsPerWalkFrame * ColossusWalkFrameCount / ColossusArtHeight;
                float cycleDistance = enemy.HordeRenderer.transform.lossyScale.y * strideLength;
                enemy.StrideAngle = Mathf.Repeat(previousStride + travel / cycleDistance * (Mathf.PI * 2f), Mathf.PI * 2f);
            }
            else if (!stoppingEmber)
                enemy.StrideAngle = Mathf.Repeat(previousStride + Mathf.PI * pace * poseDelta, Mathf.PI * 2f);
            float targetWeight = atGate ? (airborne ? 0.48f : 0f) : 1f;
            enemy.StrideWeight = Mathf.MoveTowards(enemy.StrideWeight, targetWeight, delta * 7f);
            float contactPhase = colossusVideo ? Mathf.PI * 2f / ColossusWalkFrameCount : 0f;
            bool plantedFootChanged = (Mathf.Repeat(previousStride + contactPhase, Mathf.PI * 2f) < Mathf.PI) !=
                (Mathf.Repeat(enemy.StrideAngle + contactPhase, Mathf.PI * 2f) < Mathf.PI);
            if (!airborne && !atGate && enemy.Position.y <= PortraitCameraSize - 0.7f && plantedFootChanged)
            {
                if (colossusVideo || mossVideo)
                    PlayBattleSound(colossusStepClip, ref nextColossusStepSound, 0.42f, 0.52f);
                else
                    PlayHordeFootstep(enemy.Type);
            }

            if (atGate && HasHeavyMelee(enemy))
            {
                if (gateWardenVideo)
                {
                    UpdateGateWardenSlam(enemy, delta);
                    PushHordeMotionProperties(enemy, false);
                    return;
                }
                bool ogre = enemy.Type != EnemyType.Colossus;
                float phase = 0f;
                if (UpdateWallSlam(enemy, delta, ogre))
                {
                    float strike = ogre ? OgreSlamImpact : StandardColossusSlamImpact;
                    float recovery = enemy.Variant == MossColossus ? MossColossusRecoveryEnd : strike + 0.32f;
                    float chamber = enemy.Variant == MossColossus ? 0.32f : strike * 0.76f;
                    phase = AttackMotion(enemy.SlamAge, chamber, strike, recovery);
                }
                // Sample the attack clock directly so the fist can arrive without a pose snap.
                enemy.MotionAction = phase;
                PushHordeMotionProperties(enemy, airborne);
                return;
            }

            float action = 0f;
            if (enemy.EmberBurstAge >= 0f)
                action = AttackMotion(enemy.EmberBurstAge - EmberPlantDelay(enemy),
                    EmberBurstWindup * 0.73f, EmberBurstWindup, EmberBurstWindup + 0.20f);
            else if (atGate && enemy.Variant?.Trait == HordeTrait.Spitter)
            {
                float timer = enemy.TraitTimer;
                action = timer >= SpitterInterval - SpitterRecovery
                    ? 2f + (SpitterInterval - timer) / SpitterRecovery
                    : AttackMotion(SpitterWindup - timer, SpitterWindup * 0.73f, SpitterWindup, SpitterWindup + SpitterRecovery);
            }
            else if (atGate && enemy.Type != EnemyType.BuildCarrier)
            {
                if (stonekinVideo)
                {
                    AdvanceStonekinVideoStrike(enemy, delta);
                    enemy.MotionAction = 0f;
                    PushHordeMotionProperties(enemy, airborne);
                    return;
                }
                float interval = enemy.Type == EnemyType.Runner ? 0.73f :
                    enemy.Type == EnemyType.Heavy ? 1.18f : 0.94f;
                const float strike = 0.53f;
                float previous = enemy.ContactAge / interval;
                enemy.ContactAge = Mathf.Repeat(enemy.ContactAge + delta, interval);
                float cycle = enemy.ContactAge / interval;
                action = AttackMotion(cycle, 0.38f, strike, 0.91f);
                if (previous < strike && cycle >= strike)
                {
                    if (UsesStonekinWallStrike(enemy))
                    {
                        integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * interval);
                        PlayStonekinWallContact(enemy);
                    }
                    else
                        PlayHordeContact(enemy);
                }
            }
            else if (enemy.Variant?.Trait == HordeTrait.Regrowth && enemy.Health < enemy.MaxHealth && enemy.TraitTimer <= 0f)
            {
                float pulse = Mathf.Repeat(-enemy.TraitTimer, 1.45f);
                action = AttackMotion(pulse, 0.22f, 0.38f, 0.74f);
            }

            if (!atGate)
                enemy.ContactAge = 0f;
            enemy.MotionAction = action;
            PushHordeMotionProperties(enemy, airborne);
        }

        private static float HordeStridePace(Enemy enemy)
        {
            if (enemy.Type == EnemyType.Moonwing)
                return MoonwingWingbeat * 2f;
            float pace = enemy.Type == EnemyType.EmberRunner ? 7.1f : Mathf.Clamp(enemy.Speed * 2.6f, 1.65f, 6.8f);
            if (enemy.Variant?.Trait == HordeTrait.Rush && enemy.Health < enemy.MaxHealth * 0.55f)
                pace *= 1.4f;
            return pace;
        }

        private static bool UsesStonekinWallStrike(Enemy enemy) =>
            enemy.Type == EnemyType.Stonekin && enemy.Variant == null &&
            enemy.HordeRenderer != null && enemy.HordeRenderer.enabled;

        private void PlayHordeFootstep(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Colossus:
                    PlayBattleSound(colossusStepClip, ref nextColossusStepSound, 0.58f, 0.52f);
                    break;
                case EnemyType.BoneOgre:
                case EnemyType.Boss:
                    PlayBattleSound(ogreStepClip, ref nextOgreStepSound, 0.35f, 0.37f);
                    break;
                case EnemyType.EmberRunner:
                    PlayBattleSound(emberStepClip, ref nextEmberStepSound, 0.22f, 0.27f);
                    break;
                default:
                    PlayBattleSound(critterStepClip, ref nextCritterStepSound, 0.28f, 0.21f);
                    break;
            }
        }

        private void PushHordeMotionProperties(Enemy enemy, bool airborne)
        {
            hordeMotionProperties.Clear();
            hordeMotionProperties.SetVector(HordeMotionProperty,
                new Vector4(enemy.StrideAngle, enemy.StrideWeight, enemy.MotionAction, airborne ? 1f : 0f));
            hordeMotionProperties.SetFloat(HordeStepTravelProperty, Mathf.Clamp(
                enemy.Speed / (Mathf.PI * HordeStridePace(enemy) * enemy.Size), 0.042f, 0.145f));
            hordeMotionProperties.SetColor(HordeTintProperty, enemy.Body.color);
            if (enemy.CarriesGateCharge && UsesFittedGateCharge(enemy))
            {
                hordeMotionProperties.SetTexture(GateChargeTexture, gateChargeArt.texture);
                hordeMotionProperties.SetVector(GateChargeFit,
                    new Vector4(enemy.Type == EnemyType.Colossus ? 2f : 1f, enemy.ArtAge * 7f, 0f, 0f));
            }
            bool atWall = HasHeavyMelee(enemy) && enemy.Position.y <= EnemyStopY(enemy) + 0.01f;
            hordeMotionProperties.SetFloat(HordeWallSlamProperty, atWall && enemy.DeathDuration <= 0f ? enemy.MotionAction : 0f);
            if (UsesStonekinWallStrike(enemy) && !UsesStonekinMotionVideo(enemy))
                hordeMotionProperties.SetFloat(StonekinClawStrike, 1f);
            hordeMotionProperties.SetVector(HordeFeedbackProperty, new Vector4(
                Mathf.Clamp01(enemy.HitReactionTime / HitReactionDuration), Mathf.Clamp01(enemy.FlashTime / 0.075f),
                enemy.DeathAge / Mathf.Max(0.01f, enemy.DeathDuration), 0f));
            Vector2 direction = enemy.HitDisplacement.normalized;
            hordeMotionProperties.SetVector(HordeReactionProperty, new Vector4(direction.x, direction.y,
                enemy.SlowTime > 0f ? 1f : 0f, 0f));
            if (UsesBoneOgreStrikePoses(enemy) && enemy.SlamAge >= 0f && (atWall || enemy.DeathDuration > 0f))
            {
                int frame = Mathf.Min(ogreWallSlam.Length - 1, Mathf.FloorToInt(enemy.SlamAge * 24f));
                hordeMotionProperties.SetTexture(HordePoseTexture, ogreWallSlam[frame].texture);
                hordeMotionProperties.SetFloat(OgreStrikePoseProperty, 1f);
            }
            else if (UsesBoneOgreStrikePoses(enemy) && !atWall && ogreWalk.Length > 0)
            {
                float cycle = enemy.StrideAngle / (Mathf.PI * 2f);
                int frame = Mathf.Min(ogreWalk.Length - 1, Mathf.FloorToInt(cycle * ogreWalk.Length));
                hordeMotionProperties.SetTexture(HordePoseTexture, ogreWalk[frame].texture);
                hordeMotionProperties.SetFloat(OgreWalkPoseProperty, 1f);
            }
            if (UsesGateWardenMotion(enemy))
                SetGateWardenMotionFrame(enemy);
            else if (UsesColossusVideo(enemy))
                SetColossusVideoFrame(enemy, enemy.Position.y <= EnemyStopY(enemy));
            else if (UsesMossMotionVideo(enemy))
                SetMossMotionFrame(enemy, enemy.Position.y <= EnemyStopY(enemy));
            else if (UsesStonekinMotionVideo(enemy))
                SetStonekinMotionFrame(enemy);
            else if (enemy.Type == EnemyType.EmberRunner && enemy.Variant == null)
            {
                if (UsesEmberFoxMotionVideo(enemy))
                    SetEmberFoxMotionFrame(enemy);
                if (enemy.EmberBurstAge >= 0f)
                {
                    float chargeAge = enemy.EmberBurstAge - EmberPlantTime;
                    hordeMotionProperties.SetFloat(EmberFuseProgress, Mathf.Clamp01(chargeAge / EmberBurstWindup));
                }
            }
            enemy.HordeRenderer.SetPropertyBlock(hordeMotionProperties);
        }

        private bool UsesColossusVideo(Enemy enemy) =>
            enemy.Type == EnemyType.Colossus && enemy.Variant == null && colossusSlamSheets?.Length >= 8;

        private bool UsesMossMotionVideo(Enemy enemy) => enemy.Variant == MossColossus && mossMotionSheets?.Length == 9;

        private bool UsesStonekinMotionVideo(Enemy enemy) => UsesStonekinWallStrike(enemy) && stonekinMotionSheets?.Length == 6;

        private void AdvanceStonekinVideoStrike(Enemy enemy, float delta)
        {
            float previousAge = enemy.ContactAge;
            enemy.ContactAge += delta;
            int previousStrikes = Mathf.FloorToInt((previousAge - StonekinFirstContact) / StonekinStrikeInterval);
            int currentStrikes = Mathf.FloorToInt((enemy.ContactAge - StonekinFirstContact) / StonekinStrikeInterval);
            if (currentStrikes <= previousStrikes)
                return;
            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * StonekinStrikeInterval * (currentStrikes - previousStrikes));
            float clawX = currentStrikes == 0 ? -0.13f : currentStrikes == 1 ? 0.12f :
                currentStrikes % 2 == 0 ? 0.42f : -0.13f;
            PlayStonekinWallContact(enemy, clawX);
        }

        private void SetStonekinMotionFrame(Enemy enemy)
        {
            float cycle = enemy.StrideAngle / (Mathf.PI * 2f);
            int frame = Mathf.Min(StonekinWalkFrames - 1, Mathf.FloorToInt(cycle * StonekinWalkFrames));
            float blend = 1f;
            if (enemy.ContactAge > 0f)
            {
                float age = enemy.ContactAge;
                blend = Mathf.SmoothStep(0f, 1f, age / 0.10f);
                if (blend < 1f)
                    SetHordeVideoAtlasRegion(stonekinMotionSheets, frame, ColossusPreviousTexture, ColossusPreviousUv);
                frame = Mathf.FloorToInt(StonekinVideoFrameAtAge(age));
            }
            SetHordeVideoAtlasRegion(stonekinMotionSheets, frame, ColossusSlamTexture, ColossusSlamUv);
            hordeMotionProperties.SetVector(PaletteBandsProperty, Vector4.zero);
            hordeMotionProperties.SetVector(ColossusSlamPose, new Vector4(256f / 175f, 456f / 185f, 0.36f, 1f));
            hordeMotionProperties.SetFloat(ColossusBlend, blend);
        }

        private static float StonekinVideoFrameAtAge(float age)
        {
            if (age < StonekinFirstContact)
                return Mathf.Lerp(StonekinWalkFrames, StonekinOpeningContact, age / StonekinFirstContact);
            float time = (age - StonekinFirstContact) / StonekinStrikeInterval;
            if (time < 1f)
                return Mathf.Lerp(StonekinOpeningContact, StonekinSecondContact, time);
            if (time < 2f)
                return Mathf.Lerp(StonekinSecondContact, StonekinLoopStart, time - 1f);

            float phase = Mathf.Repeat(time - 2f, 2f);
            return phase < 1f
                ? Mathf.Lerp(StonekinLoopStart, StonekinLoopOpposite, phase)
                : Mathf.Lerp(StonekinLoopOpposite, StonekinLoopEnd, phase - 1f);
        }

        private bool UsesEmberFoxMotionVideo(Enemy enemy) =>
            enemy.Type == EnemyType.EmberRunner && enemy.Variant == null && emberFoxMotionSheets?.Length == 5;

        private void SetEmberFoxMotionFrame(Enemy enemy)
        {
            float cycle = enemy.StrideAngle / (Mathf.PI * 2f);
            int frame = Mathf.Min(EmberFoxWalkFrames - 1, Mathf.FloorToInt(cycle * EmberFoxWalkFrames));
            float blend = 1f;
            if (enemy.EmberBurstAge >= 0f)
            {
                float age = enemy.EmberBurstAge;
                blend = Mathf.SmoothStep(0f, 1f, age / 0.08f);
                if (blend < 1f)
                    SetHordeVideoAtlasRegion(emberFoxMotionSheets, frame, ColossusPreviousTexture, ColossusPreviousUv);
                const float feetDown = 0.33f;
                frame = Mathf.FloorToInt(age < feetDown
                    ? Mathf.Lerp(EmberFoxStopStart, EmberFoxFeetPlanted, age / feetDown)
                    : Mathf.Lerp(EmberFoxFeetPlanted, EmberFoxStopEnd, Mathf.InverseLerp(feetDown, EmberPlantTime, age)));
            }

            SetHordeVideoAtlasRegion(emberFoxMotionSheets, frame, ColossusSlamTexture, ColossusSlamUv);
            hordeMotionProperties.SetVector(PaletteBandsProperty, Vector4.zero);
            hordeMotionProperties.SetVector(ColossusSlamPose, new Vector4(256f / 175f, 456f / 365f, -0.03f, 1f));
            hordeMotionProperties.SetFloat(ColossusBlend, blend);
        }

        private void SetMossMotionFrame(Enemy enemy, bool atWall)
        {
            float cycle = enemy.StrideAngle / (Mathf.PI * 2f);
            int frame = Mathf.Min(MossWalkFrameCount - 1, Mathf.FloorToInt(cycle * MossWalkFrameCount));
            float blend = 1f;
            if (atWall && enemy.SlamAge >= 0f)
            {
                float age = enemy.SlamAge;
                if (age < MossFirstPunchTime)
                {
                    blend = Mathf.SmoothStep(0f, 1f, age / 0.12f);
                    if (blend < 1f)
                        SetHordeVideoAtlasRegion(mossMotionSheets, frame, ColossusPreviousTexture, ColossusPreviousUv);
                    frame = Mathf.FloorToInt(age < MossKickTime
                        ? Mathf.Lerp(MossOpeningStart, MossKickFrame, age / MossKickTime)
                        : age < 1.43f
                            ? Mathf.Lerp(MossKickFrame, MossTurnFrame, Mathf.InverseLerp(0.62f, 1.43f, age))
                            : Mathf.Lerp(MossTurnFrame, MossOpeningPunchFrame, Mathf.InverseLerp(1.43f, MossFirstPunchTime, age)));
                }
                else
                {
                    // The source recovery leads into a fresh raise; keep it on one clock across impacts.
                    float elapsedSinceFirstPunch = age - MossFirstPunchTime;
                    float phase = Mathf.Repeat(elapsedSinceFirstPunch, ColossusSlamPeriod);
                    frame = Mathf.FloorToInt(phase < 0.38f
                        ? Mathf.Lerp(MossWalkFrameCount, MossRearmFrame, phase / 0.38f)
                        : phase < 1.48f
                            ? Mathf.Lerp(MossRearmFrame, MossRaisedFrame, Mathf.InverseLerp(0.38f, 1.48f, phase))
                            : Mathf.Lerp(MossRaisedFrame, MossLastSwingFrame, Mathf.InverseLerp(1.48f, ColossusSlamPeriod, phase)));
                    if (elapsedSinceFirstPunch < 0.12f)
                    {
                        SetHordeVideoAtlasRegion(mossMotionSheets, MossOpeningPunchFrame, ColossusPreviousTexture, ColossusPreviousUv);
                        blend = Mathf.SmoothStep(0f, 1f, elapsedSinceFirstPunch / 0.12f);
                    }
                }
            }

            SetHordeVideoAtlasRegion(mossMotionSheets, frame, ColossusSlamTexture, ColossusSlamUv);
            hordeMotionProperties.SetVector(ColossusSlamPose, new Vector4(256f / 225f, 456f / 260f, 0.232f, 1f));
            hordeMotionProperties.SetFloat(ColossusBlend, blend);
        }

        private void SetColossusVideoFrame(Enemy enemy, bool atWall)
        {
            float walkPhase = enemy.StrideAngle / (Mathf.PI * 2f) * ColossusWalkFrameCount;
            int walkFrame = Mathf.Min(ColossusWalkFrameCount - 1, Mathf.FloorToInt(walkPhase));
            bool fromWalk = !atWall || !enemy.ColossusHasAttacked;
            int frame = fromWalk ? walkFrame : ColossusBraceFrame;
            Vector2 walkOffset = fromWalk ? ColossusContactOffset(walkPhase) : Vector2.zero;
            float blend = 1f;
            float groundOffset = fromWalk ? 0f : ColossusRearSupportOffset(ColossusBraceFrame);
            float previousGroundOffset = groundOffset;
            float rearContactY = ColossusRearSupportY;
            if (atWall && enemy.SlamAge >= 0f)
            {
                float age = enemy.SlamAge;
                float attackFrame = ColossusSlamFrameAtAge(age);
                blend = fromWalk ? Mathf.SmoothStep(0f, 1f, age / 0.065f) : 1f;
                if (blend < 1f)
                    SetHordeVideoAtlasRegion(colossusSlamSheets, frame, ColossusPreviousTexture, ColossusPreviousUv);
                frame = Mathf.FloorToInt(attackFrame);
                float supportFrame = frame;
                if (age >= ColossusVideoImpact && colossusSlamSheets.Length == 12)
                {
                    int sample = Mathf.FloorToInt((attackFrame - ColossusLoopStartFrame) * ColossusLoopSamplesPerFrame);
                    frame = ColossusInterpolatedStart + sample;
                    supportFrame = ColossusLoopStartFrame + sample / (float)ColossusLoopSamplesPerFrame;
                }
                groundOffset = ColossusRearSupportOffset(supportFrame);
                if (fromWalk)
                {
                    // Match the last stride's height, then settle the rear claws before the torso lifts.
                    float plantedOffset = groundOffset;
                    float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.065f, 0.42f, age));
                    groundOffset = Mathf.Lerp(walkOffset.y / ColossusArtHeight, plantedOffset, settle);
                    rearContactY += (groundOffset - plantedOffset) * ColossusArtHeight;
                }
            }
            SetHordeVideoAtlasRegion(colossusSlamSheets, frame, ColossusSlamTexture, ColossusSlamUv);
            hordeMotionProperties.SetVector(ColossusSlamPose,
                new Vector4(256f / ColossusArtWidth, 456f / ColossusArtHeight, -0.015f - groundOffset, 1f));
            hordeMotionProperties.SetVector(ColossusWalkOffset, new Vector4(
                walkOffset.x / 256f, -walkOffset.y / 456f, atWall && enemy.SlamAge >= 0f ? 1f : 0f,
                (previousGroundOffset - groundOffset) * ColossusArtHeight / 456f));
            hordeMotionProperties.SetFloat(ColossusBlend, blend);
            float brace = !atWall ? 0f : fromWalk ? blend : 1f;
            SetColossusGrounding(enemy, walkPhase, walkOffset, brace, rearContactY);
        }

        private static float ColossusSlamFrameAtAge(float age)
        {
            if (age < 0.46f)
                return Mathf.Lerp(ColossusWalkFrameCount, ColossusWindupFrame, age / 0.46f);
            if (age < 0.92f)
                return Mathf.Lerp(ColossusWindupFrame, ColossusSwingFrame, Mathf.InverseLerp(0.46f, 0.92f, age));
            if (age < ColossusVideoImpact)
                return Mathf.Lerp(ColossusSwingFrame, ColossusImpactFrame, Mathf.InverseLerp(0.92f, ColossusVideoImpact, age));

            // The repeating section starts at impact. Recoil feeds directly into lifting the claws again.
            float phase = Mathf.Repeat(age - ColossusVideoImpact, ColossusSlamPeriod);
            if (phase < 0.38f)
                return Mathf.Lerp(ColossusImpactFrame, ColossusRecoilFrame, Mathf.InverseLerp(0.022f, 0.38f, phase));
            const float clawLift = 1.22f;
            if (phase < clawLift)
                return Mathf.Lerp(ColossusRecoilFrame, ColossusImpactFrame, Mathf.InverseLerp(0.38f, clawLift, phase));
            const float clawApex = 1.49f;
            if (phase < clawApex)
                return Mathf.Lerp(ColossusImpactFrame, ColossusLoopStartFrame, Mathf.InverseLerp(clawLift, clawApex, phase));
            return Mathf.Lerp(ColossusLoopStartFrame, ColossusImpactFrame, Mathf.InverseLerp(clawApex, ColossusSlamPeriod, phase));
        }

        private static float ColossusRearSupportOffset(float atlasFrame)
        {
            float sourceFrame = atlasFrame - ColossusWalkFrameCount + 137f;
            float rearY = ColossusRearSupportTrack[0].y;
            for (int i = 1; i < ColossusRearSupportTrack.Length; i++)
            {
                Vector2 from = ColossusRearSupportTrack[i - 1];
                Vector2 to = ColossusRearSupportTrack[i];
                rearY = Mathf.Lerp(from.y, to.y, Mathf.InverseLerp(from.x, to.x, sourceFrame));
                if (sourceFrame <= to.x)
                    break;
            }
            return (ColossusRearSupportY - rearY) / ColossusArtHeight;
        }

        private void SetColossusGrounding(Enemy enemy, float phase, Vector2 offset, float brace, float rearContactY)
        {
            if (enemy.DeathDuration > 0f)
            {
                if (enemy.ColossusFrontContact != null)
                {
                    enemy.ColossusFrontContact.enabled = false;
                    enemy.ColossusRearContact.enabled = false;
                }
                return;
            }

            if (enemy.ColossusFrontContact == null)
            {
                if (colossusContactSprite == null)
                    colossusContactSprite = MakeSprite(true, 8f);
                enemy.ColossusFrontContact = Shape("Claw contact shadow 1", colossusContactSprite, Vector2.zero,
                    Vector2.one, Color.white, 2);
                enemy.ColossusFrontContact.transform.SetParent(enemy.Body.transform, false);
                enemy.ColossusRearContact = Shape("Claw contact shadow 2", colossusContactSprite, Vector2.zero,
                    Vector2.one, Color.white, 2);
                enemy.ColossusRearContact.transform.SetParent(enemy.Body.transform, false);
            }

            Color shadow = enemy.GroundShadow.color;
            shadow.a = Mathf.Lerp(0.50f, 0.18f, brace);
            enemy.GroundShadow.color = shadow;
            if (brace > 0f)
            {
                SetColossusContactShadow(enemy, enemy.ColossusFrontContact, new Vector2(51f, rearContactY), 0.9f * brace, 0.17f);
                SetColossusContactShadow(enemy, enemy.ColossusRearContact, new Vector2(204f, rearContactY), 0.9f * brace, 0.17f);
                return;
            }

            float step = Mathf.Repeat(phase + 1f, ColossusWalkFrameCount);
            bool left = step < 12f;
            float age = Mathf.Repeat(step, 12f);
            int index = Mathf.FloorToInt(age);
            Vector2 front = (left ? ColossusLeftPlant : ColossusRightPlant)[index] + offset;
            float foreAlpha = 0.80f * Mathf.SmoothStep(0f, 1f, age / 1.25f) *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 9.5f, age));
            SetColossusContactShadow(enemy, enemy.ColossusFrontContact, front, foreAlpha, 0.24f);

            Vector2[] rear = left ? ColossusRearLeft : ColossusRearRight;
            float rearAlpha = 0.58f * Mathf.SmoothStep(0f, 1f, age / 0.75f) *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7f, 4.5f, age));
            SetColossusContactShadow(enemy, enemy.ColossusRearContact, rear[Mathf.Min(index, rear.Length - 1)] + offset,
                rearAlpha, 0.17f);
        }

        private static void SetColossusContactShadow(Enemy enemy, SpriteRenderer shadow, Vector2 claw,
            float alpha, float width)
        {
            Transform mesh = enemy.HordeRenderer.transform;
            float localY = (228f - claw.y) / ColossusArtHeight - 0.015f;
            var point = new Vector3((claw.x - 128f) / ColossusArtWidth, localY + 0.025f, 0f);
            shadow.transform.localPosition = mesh.localPosition + Vector3.Scale(mesh.localScale, point);
            shadow.transform.localScale = new Vector3(width * mesh.localScale.x, 0.09f * mesh.localScale.y, 1f);
            shadow.color = new Color(0.015f, 0.021f, 0.065f, alpha);
            shadow.enabled = alpha > 0.01f;
        }

        private static Vector2 ColossusContactOffset(float phase)
        {
            float step = Mathf.Repeat(phase + 1f, ColossusWalkFrameCount);
            bool left = step < 12f;
            float age = Mathf.Repeat(step, 12f);
            Vector2[] plant = left ? ColossusLeftPlant : ColossusRightPlant;
            int sample = Mathf.Min(11, Mathf.FloorToInt(age));
            Vector2 offset = plant[0] - plant[sample] - Vector2.up * (ColossusPixelsPerWalkFrame * age);
            // Finish releasing the old support at the handoff rather than snapping the whole sprite.
            Vector2[] previous = left ? ColossusRightPlant : ColossusLeftPlant;
            Vector2 previousOffset = previous[0] - previous[11] - Vector2.up * (ColossusPixelsPerWalkFrame * (12f + age));
            return Vector2.Lerp(previousOffset, offset, Mathf.SmoothStep(0f, 1f, age / 1.5f));
        }

        private void SetHordeVideoAtlasRegion(Texture2D[] sheets, int frame, int textureProperty, int uvProperty)
        {
            const float atlasWidth = 1034f;
            const float atlasHeight = 1834f;
            int x = 2 + frame % 4 * 258;
            float y = atlasHeight - 2 - (frame % 16 / 4) * 458 - 456;
            hordeMotionProperties.SetTexture(textureProperty, sheets[frame / 16]);
            hordeMotionProperties.SetVector(uvProperty, new Vector4(
                255f / atlasWidth, 455f / atlasHeight, (x + 0.5f) / atlasWidth, (y + 0.5f) / atlasHeight));
        }

        private static float AttackMotion(float time, float anticipation, float impact, float recovery)
        {
            if (time < anticipation)
                return Mathf.InverseLerp(0f, anticipation, time);
            if (time < impact)
                return 1f + Mathf.InverseLerp(anticipation, impact, time);
            if (time < recovery)
                return 2f + Mathf.InverseLerp(impact, recovery, time);
            return 0f;
        }

        private bool UpdateWallSlam(Enemy enemy, float delta, bool ogre)
        {
            bool procedural = enemy.HordeRenderer != null && enemy.HordeRenderer.enabled;
            bool greenStrike = procedural && UsesBoneOgreStrikePoses(enemy);
            bool colossusVideo = procedural && UsesColossusVideo(enemy);
            bool originalFrames = enemy.HordeFrames == null && (!procedural || greenStrike);
            Sprite[] frames = enemy.HordeFrames ?? (ogre ? ogreWallSlam : colossusSlam);
            if ((!procedural && frames.Length == 0) || delta <= 0f)
                return false;
            if (procedural && UsesMossMotionVideo(enemy))
            {
                float previousMossAge = enemy.SlamAge;
                enemy.SlamAge = Mathf.Max(0f, previousMossAge) + delta;
                if (previousMossAge < MossKickTime && enemy.SlamAge >= MossKickTime)
                    ApplyColossusVideoImpact(enemy, 1, enemy.Body.transform.localScale.x * 0.10f);
                int hits = ColossusSlamEventsThrough(enemy.SlamAge, MossFirstPunchTime) -
                    ColossusSlamEventsThrough(previousMossAge, MossFirstPunchTime);
                if (hits > 0)
                    ApplyColossusVideoImpact(enemy, hits);
                return true;
            }
            if (colossusVideo)
            {
                UpdateColossusContinuousSlam(enemy, delta);
                return true;
            }

            float fps = ogre ? 24f : CombatAnimationFps;
            float attackPeriod = ogre ? 1.80f : 1.65f;
            float impactTime = ogre ? OgreSlamImpact : StandardColossusSlamImpact;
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

            float heldTime = procedural ? 0f : Mathf.Min(delta, enemy.SlamPoseHold);
            enemy.SlamPoseHold -= heldTime;
            float previousAge = enemy.SlamAge;
            enemy.SlamAge += delta - heldTime;
            if (previousAge < impactTime && enemy.SlamAge >= impactTime)
            {
                // Frame sequences keep their impact hold. The shader follows through
                // continuously while the fist stays against the wall.
                if (!procedural)
                {
                    enemy.SlamAge = impactTime;
                    enemy.SlamPoseHold = ogre ? 0.075f : 0.095f;
                }
                ApplySlamDamage(enemy, attackPeriod, 1);
                if (ogre)
                    PlayBattleSound(ogreSlamImpactClip, ref nextOgreSlamImpactSound, 0.28f, 0.61f);
                else
                    PlayBattleSound(colossusSlamClip, ref nextColossusSlamSound, 0.9f, 0.68f);
                float contactX = enemy.Position.x;
                if (greenStrike)
                    contactX += enemy.Body.transform.localScale.x * 0.04f;
                else if (enemy.Type == EnemyType.BoneOgre && procedural)
                    contactX -= enemy.Body.transform.localScale.x * enemy.HordeRenderer.transform.localScale.x * 0.25f;
                PlayHeavyGateImpact(contactX, ogre);
            }

            if (!originalFrames)
            {
                float recovery = enemy.Variant == MossColossus ? MossColossusRecoveryEnd : impactTime + 0.32f;
                if (enemy.SlamAge < recovery)
                {
                    if (enemy.Body.enabled)
                        enemy.Body.sprite = frames[enemy.SlamAge < impactTime ? 2 : 3];
                    return true;
                }
                enemy.SlamAge = -1f;
                return false;
            }

            int frame = Mathf.FloorToInt(enemy.SlamAge * fps);
            if (frame < frames.Length)
            {
                if (!procedural)
                    enemy.Body.sprite = frames[frame];
                return true;
            }
            enemy.SlamAge = -1f;
            return false;
        }

        private void UpdateColossusContinuousSlam(Enemy enemy, float delta)
        {
            float previousAge = enemy.SlamAge;
            enemy.SlamAge = Mathf.Max(0f, previousAge) + delta;
            float age = enemy.SlamAge;
            if ((previousAge < ColossusFirstRoar && age >= ColossusFirstRoar) ||
                ColossusSlamEventsThrough(age, ColossusVideoImpact + ColossusLoopRoar) >
                ColossusSlamEventsThrough(previousAge, ColossusVideoImpact + ColossusLoopRoar))
            {
                PlayBattleSound(colossusRoarClip, ref nextColossusRoarSound, 1f, 0.38f);
            }
            int hits = ColossusSlamEventsThrough(age, ColossusVideoImpact) -
                ColossusSlamEventsThrough(previousAge, ColossusVideoImpact);
            if (hits <= 0)
                return;
            enemy.ColossusHasAttacked = true;
            ApplyColossusVideoImpact(enemy, hits);
        }

        private void ApplyColossusVideoImpact(Enemy enemy, int hits, float lateralOffset = 0f)
        {
            ApplySlamDamage(enemy, ColossusSlamPeriod, hits);
            PlayBattleSound(colossusSlamClip, ref nextColossusSlamSound, 0.9f, 0.68f);
            PlayHeavyGateImpact(enemy.Position.x + lateralOffset, false);
        }

        private bool CanWeakenSlam(Enemy enemy)
        {
            if (enemy.Type is not (EnemyType.Boss or EnemyType.Colossus) ||
                enemy.Health <= 0f || enemy.SlamAge < 0f || enemy.SlamWeakened ||
                enemy.Position.y > EnemyStopY(enemy) + 0.01f)
                return false;

            float nextImpact = UsesGateWardenMotion(enemy) ? NextGateWardenImpact(enemy.SlamAge) :
                enemy.Type == EnemyType.Colossus ? StandardColossusSlamImpact : OgreSlamImpact;
            if (enemy.HordeRenderer != null && enemy.HordeRenderer.enabled)
            {
                if (UsesMossMotionVideo(enemy))
                    nextImpact = enemy.SlamAge < MossKickTime ? MossKickTime :
                        MossFirstPunchTime + ColossusSlamEventsThrough(enemy.SlamAge, MossFirstPunchTime) * ColossusSlamPeriod;
                else if (UsesColossusVideo(enemy))
                    nextImpact = ColossusVideoImpact +
                        ColossusSlamEventsThrough(enemy.SlamAge, ColossusVideoImpact) * ColossusSlamPeriod;
            }
            float remaining = nextImpact - enemy.SlamAge;
            return remaining > 0f && remaining <= SlamCounterWindow;
        }

        private bool IsGuardedStageBoss(Enemy enemy) => IsSecondStage && enemy.Type == EnemyType.Boss;

        private bool TryBreakBossGuard(Enemy enemy)
        {
            if (!IsGuardedStageBoss(enemy) || !CanWeakenSlam(enemy))
                return false;

            enemy.GuardOpenTime = 2.2f;
            enemy.SlamWeakened = true;
            ShowBattleTechnique("破防成功 · 趁势进攻");
            return true;
        }

        private void ApplySlamDamage(Enemy enemy, float period, int hits)
        {
            float effectiveHits = hits;
            if (enemy.SlamWeakened)
            {
                effectiveHits -= 1f - WeakenedSlamDamageScale;
                enemy.SlamWeakened = false;
                ShowBattleTechnique("狙击卸力 · 防线减伤");
            }
            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * period * effectiveHits);
        }

        private static int ColossusSlamEventsThrough(float age, float first) =>
            age < first ? 0 : 1 + Mathf.FloorToInt((age - first) / ColossusSlamPeriod);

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

        private enum WaveFormation
        {
            Broad, Flank, Armor, Center, Pincer, BossEscort,
            Feint, HeavyScreen, Surround, BossPursuit, BossSiege
        }

        private enum HordeTrait { Armored, Rush, Regrowth, Spitter }

        private sealed class HordeVariant
        {
            public readonly string ArtKey;
            public readonly string Name;
            public readonly EnemyType Species;
            public readonly int FirstStage;
            public readonly HordeTrait Trait;
            public readonly Color Accent;
            public readonly float Health;
            public readonly float Speed;
            public readonly float Size;

            public HordeVariant(string artKey, string name, EnemyType species, int firstStage, HordeTrait trait,
                Color accent, float health, float speed, float size)
            {
                ArtKey = artKey;
                Name = name;
                Species = species;
                FirstStage = firstStage;
                Trait = trait;
                Accent = accent;
                Health = health;
                Speed = speed;
                Size = size;
            }
        }

        private static readonly HordeVariant[] HordeReinforcements =
        {
            new HordeVariant("Jawcrab", "冲锋绿螯", EnemyType.Critter, 4, HordeTrait.Rush, Vibe20.Lime, 1.6f, 1.18f, 0.94f),
            new HordeVariant("Spineshield", "赤脊盾兽", EnemyType.Grunt, 5, HordeTrait.Armored, Vibe20.Sand, 1.5f, 0.85f, 1.08f),
            new HordeVariant("FenWalker", "沼地行者", EnemyType.Stonekin, 6, HordeTrait.Spitter, Vibe20.Green, 1.25f, 0.94f, 1.12f),
            new HordeVariant("HuskMender", "回生甲螯", EnemyType.Critter, 7, HordeTrait.Regrowth, Vibe20.Mint, 2.5f, 0.89f, 1.20f),
            new HordeVariant("GloamGlider", "暮翼游掠兽", EnemyType.Moonwing, 8, HordeTrait.Rush, Vibe20.Cyan, 1.43f, 1.16f, 1.23f),
            new HordeVariant("AcidSpine", "酸脊兽", EnemyType.Grunt, 9, HordeTrait.Spitter, Vibe20.Gold, 0.91f, 0.85f, 1.06f),
            new HordeVariant("BoulderMaw", "厚壳噬岩兽", EnemyType.Critter, 10, HordeTrait.Armored, Vibe20.Rust, 3.50f, 0.74f, 1.30f),
            new HordeVariant("SilverStalker", "银面猎手", EnemyType.Runner, 11, HordeTrait.Rush, Vibe20.Silver, 2.1f, 1.12f, 1.10f),
            new HordeVariant("MossHorn", "苔壳角兽", EnemyType.Heavy, 12, HordeTrait.Regrowth, Vibe20.Green, 1.7f, 0.83f, 1.65f),
            new HordeVariant("MistSpitter", "雾翼喷吐兽", EnemyType.Moonwing, 13, HordeTrait.Spitter, Vibe20.Mint, 1.6f, 0.95f, 1.25f),
            new HordeVariant("IronHeel", "铁踵守卫", EnemyType.Stonekin, 14, HordeTrait.Armored, Vibe20.Slate, 2.0f, 0.82f, 1.48f),
            new HordeVariant("BoneRavager", "碎骨狂徒", EnemyType.BoneOgre, 15, HordeTrait.Rush, Vibe20.Orange, 2.2f, 1.19f, 1.35f),
            new HordeVariant("StitchHunter", "缝甲追猎兽", EnemyType.Runner, 16, HordeTrait.Regrowth, Vibe20.Plum, 2.2f, 0.86f, 1.11f),
            new HordeVariant("AmberScythe", "琥珀镰翼", EnemyType.Moonwing, 17, HordeTrait.Armored, Vibe20.Yellow, 2.8f, 0.83f, 1.44f),
            new HordeVariant("SaltAcolyte", "盐蚀祭徒", EnemyType.Stonekin, 18, HordeTrait.Spitter, Vibe20.Ivory, 2.0f, 0.79f, 1.36f),
            new HordeVariant("EmberRam", "熔心冲兽", EnemyType.EmberRunner, 19, HordeTrait.Rush, Vibe20.Red, 2.55f, 1.19f, 1.25f),
            new HordeVariant("Tideback", "潮背重兽", EnemyType.BoneOgre, 20, HordeTrait.Regrowth, Vibe20.Navy, 2.5f, 0.86f, 1.45f)
        };

        private static readonly HordeVariant Stormhorn = new HordeVariant("Stormhorn", "裂角督军", EnemyType.Boss,
            15, HordeTrait.Rush, Vibe20.Orange, 1.15f, 1.09f, 1.10f);
        private static readonly HordeVariant MossColossus = new HordeVariant("MossColossus", "万苔巨兽", EnemyType.Colossus,
            25, HordeTrait.Regrowth, Vibe20.Mint, 1.16f, 0.94f, 1.04f);

        private void SpawnStageBoss()
        {
            int chapterEnd = stageIndex + 1;
            HordeVariant variant = chapterEnd % ChapterSize != 0 ? null :
                chapterEnd >= MossColossus.FirstStage ? MossColossus :
                chapterEnd >= Stormhorn.FirstStage ? Stormhorn : null;
            if (variant != null)
                SpawnEnemyWithVariant(variant.Species, null, variant);
            else
                Spawn(stageIndex % 2 == 0 ? EnemyType.Colossus : EnemyType.Boss);
        }

        private int UnlockedHordeCount()
        {
            int count = 0;
            while (count < HordeReinforcements.Length && stageIndex + 1 >= HordeReinforcements[count].FirstStage)
                count++;
            return count;
        }

        private void SpawnReinforcementOrCommon(int unlocked, int row, int lane, EnemyType commonType, Vector2 position)
        {
            // Teach one new behavior at a time, then mix earlier variants into later formations.
            if (unlocked <= 0 || Wave < 2 || (row != 2 && row != 4) || (lane != 1 && lane != 4))
            {
                SpawnEnemy(commonType, position);
                return;
            }
            bool introducing = HordeReinforcements[unlocked - 1].FirstStage == stageIndex + 1;
            int index = row == 2 && (lane == 1 || introducing)
                ? unlocked - 1 : (waveSwarmIndex + lane + Wave) % unlocked;
            HordeVariant variant = HordeReinforcements[index];
            SpawnEnemyWithVariant(variant.Species, position, variant);
        }

        private void StrikeGateFromRange(Enemy enemy, float delta)
        {
            enemy.TraitTimer -= delta;
            if (enemy.TraitTimer > 0f)
                return;
            enemy.TraitTimer = SpitterInterval;
            integrity = Mathf.Max(0f, integrity - enemy.ContactDamage * 0.65f);
            Vector2 contact = new Vector2(enemy.Position.x, EnemyGateLine);
            Vector2 origin = EnemyAimPoint(enemy);
            const float flight = 0.16f;
            PlayImpactAccent(impactDisc, origin, Vector2.one * 0.14f, (contact - origin) / flight, 0f,
                flight, enemy.Variant.Accent, 1f);
            PlayImpactSparks(contact, Vector2.up, 0.68f, enemy.Variant.Accent, 3);
            NotifyGateContact(enemy.Position.x);
        }

        private readonly List<Vector2> swarmPositions = new List<Vector2>(72);
        private const int BuildCarrierSwarm = 3;
        private const float BuildCarrierSize = 2.76f;
        private const float BuildCarrierHalfWidth = 0.40f * BuildCarrierSize * EnemyScaleMultiplier;
        private const float BuildHealthBarY = 0.52f;
        private const float BuildHealthBarWidth = 1.20f;
        private int waveSwarmIndex;

        private float OpeningSwarmInterval()
        {
            switch (Wave)
            {
                case 2: return waveSwarmIndex % 2 == 1 ? 9.5f : 10.0f;
                case 3: return waveSwarmIndex % 3 == 0 ? 13.0f : 10.0f;
                case 4: return waveSwarmIndex == 1 ? 20.0f : 12.0f;
                default: return waveSwarmIndex % 3 == 0 ? 10.2f : 7.1f;
            }
        }

        private WaveFormation FormationForWave(int number) => CurrentStage.Formations[number - 1];

        private static WaveFormation FormationForSwarm(WaveFormation waveFormation, int swarmIndex, bool bossSpawned)
        {
            bool firstBatch = swarmIndex % 2 == 0;
            return waveFormation switch
            {
                WaveFormation.Feint => firstBatch ? WaveFormation.Flank : WaveFormation.Center,
                WaveFormation.HeavyScreen => firstBatch ? WaveFormation.Armor : WaveFormation.Flank,
                WaveFormation.Surround => firstBatch ? WaveFormation.Pincer : WaveFormation.Center,
                WaveFormation.BossPursuit => !firstBatch && bossSpawned ? WaveFormation.Flank : WaveFormation.BossEscort,
                WaveFormation.BossSiege => firstBatch ? WaveFormation.BossEscort :
                    bossSpawned ? WaveFormation.Center : WaveFormation.Armor,
                _ => waveFormation
            };
        }

        private string WaveFormationName(int number)
        {
            switch (FormationForWave(number))
            {
                case WaveFormation.Flank: return "左右接力";
                case WaveFormation.Armor: return "重甲纵队";
                case WaveFormation.Center: return "兽潮集群";
                case WaveFormation.Pincer: return "两翼夹击";
                case WaveFormation.Feint: return "侧袭与集群";
                case WaveFormation.HeavyScreen: return "重甲掩护";
                case WaveFormation.Surround: return "两翼与中路轮攻";
                case WaveFormation.BossEscort: return "首领压阵";
                case WaveFormation.BossPursuit: return "首领与侧袭";
                case WaveFormation.BossSiege: return "首领与集群";
                default: return "全线入侵";
            }
        }

        private void SpawnSwarm()
        {
            WaveFormation waveFormation = FormationForWave(Wave);
            WaveFormation formation = FormationForSwarm(waveFormation, waveSwarmIndex, bossSpawned);
            if (IsSecondStage && Wave == 2 && waveSwarmIndex < 2)
                formation = waveSwarmIndex == 0 ? WaveFormation.Center : WaveFormation.Flank;
            int columns = formation == WaveFormation.Center || formation == WaveFormation.Pincer ||
                formation == WaveFormation.Armor || formation == WaveFormation.BossEscort ? 9 : 7;
            if (IsOpeningWave)
                columns = 7;
            else if (stageIndex == 0 && Wave == 4)
                columns = 4;
            int rosterGroups = stageIndex == 0 ? Wave switch
            {
                1 => 6,
                2 => waveSwarmIndex < 5 ? 3 : 4,
                3 => 3,
                _ => waveSwarmIndex == 0 ? 3 : 4
            } : CampaignSwarmRows;
            int sideSequence = waveFormation is WaveFormation.Feint or WaveFormation.HeavyScreen or
                WaveFormation.Surround or WaveFormation.BossPursuit ? waveSwarmIndex / 2 : waveSwarmIndex;
            float side = (stageIndex + sideSequence) % 2 == 0 ? -1f : 1f;
            waveSwarmIndex++;
            EnemyPattern pattern = CurrentStage.Pattern;
            bool alternating = pattern == EnemyPattern.Surges;
            bool fastGroup = formation == WaveFormation.Flank || pattern == EnemyPattern.Runners ||
                (alternating && waveSwarmIndex % 2 == 0);
            bool armoredGroup = formation == WaveFormation.Armor || pattern == EnemyPattern.Armor ||
                (alternating && waveSwarmIndex % 2 != 0);
            float halfWidth = spawnBand.localScale.x * 0.48f;
            float spawnY = transform.InverseTransformPoint(spawnBand.position).y;
            float entranceHeight = Mathf.Max(0f, 6.9f - spawnY);
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Type != EnemyType.Colossus)
                    continue;
                // The giant spans the lane. Incoming waves queue behind it at the entrance.
                entranceHeight = Mathf.Max(entranceHeight, enemy.Position.y + enemy.CrowdBodyHalfSize.y + 1f - spawnY);
                break;
            }
            bool buildCarrierWave = Wave == 1 || stageIndex == 0 && Wave < CurrentStage.Waves;
            int buildColumn = !stageBuildApplied && buildDrop == BuildDrop.Waiting && buildCarrierWave &&
                waveSwarmIndex == BuildCarrierSwarm
                ? side < 0f ? 0 : columns - 1 : -1;
            bool openingCarrierEncounter = buildColumn >= 0 && stageIndex < 2 && Wave == 1;
            if (buildColumn >= 0)
            {
                float laneLimit = Mathf.Clamp(spawnBand.localScale.x * 0.5f - BuildCarrierHalfWidth, 0f, WeaponLimit);
                float lane = openingCarrierEncounter ? side * 0.29f : FormationLane(formation, buildColumn / (float)(columns - 1), side);
                float x = Mathf.Clamp(lane * halfWidth,
                    -laneLimit, laneLimit);
                float y = entranceHeight + (openingCarrierEncounter ? 0.85f : Random.Range(0.10f, 0.44f));
                buildDrop = BuildDrop.InSwarm;
                SpawnEnemy(EnemyType.BuildCarrier, new Vector2(x, y));
            }
            int count = columns * rosterGroups - (buildColumn >= 0 ? 1 : 0);
            int unlocked = UnlockedHordeCount();
            PrepareSwarmPositions(formation, count, side, halfWidth, entranceHeight);
            int positionIndex = 0;
            for (int column = 0; column < columns; column++)
            {
                if (column == buildColumn)
                    continue;
                EnemyType type = (column + waveSwarmIndex) % 4 == 0 ? EnemyType.Grunt : EnemyType.Critter;
                if (formation == WaveFormation.Armor && column == columns / 2)
                    type = EnemyType.Heavy;
                else if (formation == WaveFormation.Armor && column == columns / 2 + 1)
                    type = EnemyType.BoneOgre;
                else if (formation == WaveFormation.Flank && column % 3 != 0)
                    type = MortarAvailable && (stageIndex > 0 || column == 2) ? EnemyType.EmberRunner : EnemyType.Runner;
                else if (formation == WaveFormation.Center)
                    type = column % 4 == 0 ? EnemyType.Grunt : EnemyType.Critter;
                else if (column == columns / 2 || (formation == WaveFormation.BossEscort && column == 1))
                    type = ChooseEnemyType();
                else if (column == 2 || column == columns - 2)
                    type = EnemyType.EmberRunner;
                else if (column == columns - 3 && Wave >= 2)
                    type = EnemyType.BoneOgre;
                if ((!MortarAvailable && type == EnemyType.EmberRunner) ||
                    (!SniperAvailable && IsLargeEnemy(type) && !(stageIndex == 0 && Wave == 3)))
                    type = EnemyType.Grunt;
                Vector2 entry = swarmPositions[positionIndex++];
                if (openingCarrierEncounter && IsSecondStage && column >= 2 && column <= 4)
                {
                    type = EnemyType.Runner;
                    entry.x = -side * halfWidth * (0.64f + (column - 2) * 0.10f);
                    entry.y = entranceHeight + 0.7f + (column - 2) * 0.3f;
                }
                else if (stageIndex == 0 && Wave == 1 && waveSwarmIndex == 1 && column < 4)
                {
                    // Give the first sniper volley a readable line of small enemies.
                    type = EnemyType.Critter;
                    entry = new Vector2(side * halfWidth * 0.12f, entranceHeight + 0.3f + column * 0.68f);
                }
                SpawnEnemy(type, entry);
            }

            // Keep the wave's enemy mix independent of the randomized positions.
            for (int group = 1; group < rosterGroups; group++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int lane = (column + group * 2 + waveSwarmIndex * 3) % columns;
                    EnemyType type = formation == WaveFormation.Center && lane % 4 != 0
                        ? EnemyType.Critter : ChooseRearSwarmEnemy(group, lane, fastGroup, armoredGroup);
                    SpawnReinforcementOrCommon(unlocked, group, lane, type, swarmPositions[positionIndex++]);
                }
            }
        }

        private void PrepareSwarmPositions(WaveFormation formation, int count, float side, float halfWidth, float entranceHeight)
        {
            int packCount = Mathf.Min(8, count / 4);
            swarmPositions.Clear();
            int leadPack = Random.Range(0, packCount);
            for (int pack = 0; pack < packCount; pack++)
            {
                int remaining = count - swarmPositions.Count;
                int remainingPacks = packCount - pack;
                int packSize = remainingPacks == 1 ? remaining :
                    Mathf.Clamp(remaining / remainingPacks + Random.Range(-2, 3), 4, remaining - (remainingPacks - 1) * 4);
                float slot = (pack + Random.Range(0.08f, 0.92f)) / packCount;
                float x = FormationLane(formation, slot, side) * halfWidth;
                float y = pack == leadPack ? 0.36f : Random.Range(0.55f, 2.35f);
                float radiusX = halfWidth * Random.Range(0.15f, 0.23f);
                float radiusY = Random.Range(0.38f, 0.67f);
                switch (formation)
                {
                    case WaveFormation.Flank:
                        y = slot < 0.75f ? Random.Range(0.34f, 1.05f) : Random.Range(1.65f, 2.25f);
                        break;
                    case WaveFormation.Armor:
                        // Keep successive ranks in the same firing line, with room between them.
                        y = 0.40f + pack * 0.47f + Random.Range(-0.12f, 0.12f);
                        radiusX = halfWidth * 0.14f;
                        radiusY = 0.26f;
                        break;
                    case WaveFormation.Center:
                        // Separate two compact packs in depth, with a different lead side each spawn.
                        y = slot < 0.5f ? Random.Range(0.36f, 0.85f) : Random.Range(1.55f, 2.12f);
                        radiusX = halfWidth * 0.18f;
                        break;
                    case WaveFormation.Pincer:
                    case WaveFormation.BossEscort:
                        radiusX = halfWidth * 0.13f;
                        break;
                }
                for (int i = 0; i < packSize; i++)
                {
                    Vector2 offset = Random.insideUnitCircle;
                    swarmPositions.Add(new Vector2(
                        Mathf.Lerp(Mathf.Max(-halfWidth, x - radiusX), Mathf.Min(halfWidth, x + radiusX), offset.x * 0.5f + 0.5f),
                        entranceHeight + Mathf.Lerp(Mathf.Max(0f, y - radiusY), y + radiusY, offset.y * 0.5f + 0.5f)));
                }
            }
            swarmPositions.Sort(CompareSwarmEntryDepth);
        }

        private static int CompareSwarmEntryDepth(Vector2 left, Vector2 right) => left.y.CompareTo(right.y);

        private void RouteAroundBuildCarrier(Enemy enemy, float carrierY, float maxLaneStep)
        {
            Enemy carrier = activeBuildCarrier;
            if (enemy == carrier)
                return;

            if (carrier == null || enemy.Type == EnemyType.Colossus)
            {
                enemy.Position.x = Mathf.MoveTowards(enemy.Position.x, enemy.SpawnLaneX, maxLaneStep * 0.18f);
                return;
            }

            float renderY = enemy.Position.y;
            if (enemy.Type == EnemyType.Moonwing)
                renderY += MoonwingLift(enemy, renderY);

            float distance = Mathf.Abs(renderY - carrierY);
            float depth = carrier.CrowdBodyHalfSize.y + enemy.CrowdHalfSize.y + CrowdGap;
            float separation = carrier.CrowdBodyHalfSize.x + enemy.CrowdHalfSize.x + CrowdGap;
            float inward = carrier.Position.x < 0f ? 1f : -1f;
            float laneShift = Mathf.Max(0f, separation - (enemy.SpawnLaneX - carrier.Position.x) * inward);
            float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(depth, depth + 0.85f, distance));
            float desiredX = enemy.SpawnLaneX + inward * laneShift * blend;
            bool movingInward = laneShift * blend > 0f && (desiredX - enemy.Position.x) * inward > 0f;
            enemy.Position.x = Mathf.MoveTowards(enemy.Position.x, desiredX, movingInward ? maxLaneStep : maxLaneStep * 0.18f);
        }

        private EnemyType ChooseRearSwarmEnemy(int row, int lane, bool fastGroup, bool armoredGroup)
        {
            // Ground infantry appear from the opening wave. The first airborne group arrives with the mortar.
            if (lane == 5 && (row == 1 || row == 3 || (armoredGroup && row == 5)))
                return EnemyType.Stonekin;
            if (lane == 6 && MortarAvailable && (row == 1 || row == 4 || (fastGroup && row == 6)))
                return EnemyType.Moonwing;
            if (lane == 0 || (lane == 1 && row % 2 != 0))
                return EnemyType.Grunt;
            if (lane == 2 && (row == 2 || row == 5 || (fastGroup && row % 2 != 0)))
                return EnemyType.Runner;
            if (lane == 3 && MortarAvailable && (row == 4 || (fastGroup && row == 6)))
                return EnemyType.EmberRunner;
            if (lane == 4 && (SniperAvailable || (stageIndex == 0 && Wave == 3)) && Wave >= 2 && armoredGroup)
            {
                if (row == 3)
                    return EnemyType.Heavy;
                if (row == 6)
                    return EnemyType.BoneOgre;
            }
            return EnemyType.Critter;
        }

        private void PrepareEnemyHealthTrack(Enemy enemy)
        {
            bool carriesBuild = enemy.Type == EnemyType.BuildCarrier;
            bool boss = enemy.Type is EnemyType.Boss or EnemyType.Colossus;
            bool visible = carriesBuild || boss;
            if (visible && enemy.HealthTrack == null)
            {
                enemy.HealthTrack = Shape("Enemy health track", square, Vector2.zero, Vector2.one, new Color32(40, 28, 35, 255), 9);
                enemy.HealthTrack.transform.SetParent(enemy.Body.transform, false);
            }
            if (enemy.HealthTrack == null)
                return;

            enemy.HealthTrack.gameObject.SetActive(visible);
            if (boss)
            {
                float barWidth = enemy.Type == EnemyType.Colossus ? 2.40f : 1.60f;
                enemy.HealthTrack.transform.localScale = new Vector3(barWidth / enemy.Body.transform.localScale.x, 0.12f / enemy.Size, 1f);
                enemy.HealthTrack.transform.localPosition = Vector2.down * (enemy.Type == EnemyType.Colossus ? 0.48f : 0.63f);
            }
            else if (carriesBuild)
            {
                enemy.HealthTrack.transform.localScale = new Vector3(BuildHealthBarWidth / BuildCarrierSize, 0.135f / BuildCarrierSize, 1f);
                enemy.HealthTrack.transform.localPosition = Vector2.up * BuildHealthBarY;
            }
            enemy.HealthBar.sortingOrder = visible ? 10 : 5;
        }

        private void UpdateBuildCarrierAnimation(Enemy enemy, float delta)
        {
            if (buildCarrierSprite == null)
            {
                UpdateCritterAnimation(enemy, delta);
                return;
            }

            const float cyclesPerSecond = 1.85f;
            if (buildCarrierStride != null)
                SetStridePhase(enemy, cyclesPerSecond);
            int frame = Mathf.FloorToInt(enemy.ArtAge * cyclesPerSecond * 8f) % 8;
            if (enemy.Position.y <= PortraitCameraSize - 0.7f && (frame == 2 || frame == 6))
                PlayBattleSound(critterStepClip, ref nextCritterStepSound, 0.24f, 0.29f);
        }

        private static float FormationLane(WaveFormation formation, float slot, float side)
        {
            switch (formation)
            {
                case WaveFormation.Flank:
                    return side * (slot < 0.75f ? Mathf.Lerp(0.48f, 0.92f, slot / 0.75f)
                        : Mathf.Lerp(-0.24f, -0.47f, (slot - 0.75f) / 0.25f));
                case WaveFormation.Armor:
                    return Mathf.Lerp(-0.11f, 0.11f, slot);
                case WaveFormation.Center:
                    return side * (slot < 0.5f ? -0.29f : 0.29f);
                case WaveFormation.Pincer:
                case WaveFormation.BossEscort:
                    return slot < 0.5f ? Mathf.Lerp(-0.88f, -0.58f, slot * 2f)
                        : Mathf.Lerp(0.58f, 0.88f, (slot - 0.5f) * 2f);
                default:
                    return Mathf.Lerp(-1f, 1f, slot);
            }
        }

        private void ApplyOrganicArt(Enemy enemy)
        {
            Sprite sprite;
            switch (enemy.Type)
            {
                case EnemyType.BuildCarrier: sprite = buildCarrierSprite ?? critterSprite; break;
                case EnemyType.Critter: sprite = critterSprite; break;
                case EnemyType.Colossus: sprite = colossusSprite; break;
                case EnemyType.EmberRunner: sprite = emberRunnerSprite; break;
                case EnemyType.Boss:
                case EnemyType.BoneOgre: sprite = boneOgreSprite; break;
                default: sprite = beastSprites[(int)enemy.Type] ?? critterSprite; break;
            }

            enemy.Body.gameObject.name = enemy.Type.ToString();
            enemy.Body.flipX = false;
            enemy.Body.flipY = false;
            if (sprite != null)
            {
                enemy.Body.sprite = sprite;
                enemy.Color = enemy.Type == EnemyType.Boss && enemyPalettes[(int)EnemyType.Boss] == null
                    ? new Color32(235, 195, 146, 255) : Color.white;
                enemy.Body.color = enemy.Color;
            }
        }

    }
}
