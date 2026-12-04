using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float CombatAnimationFps = 12f;

        [Header("Combat Animation")]
        [SerializeField] private Sprite[] turretBaseFrames;
        [SerializeField] private Sprite[] muzzleFrames;
        [SerializeField] private SpriteRenderer turretBaseView;
        [SerializeField] private SpriteRenderer cannonView;

        private SpriteRenderer muzzleView;
        private Vector3 cannonRestPosition;
        private float cannonShotAge;
        private Vector2 cannonFacing = Vector2.up;
        private const float MaxCannonBarrelYaw = 55f;
        private const float CannonBarrelPivot = 0.71f;
        private static readonly int CannonBarrelPose = Shader.PropertyToID("_CannonBarrelPose");
        private MaterialPropertyBlock cannonPaintProperties;
        private float cannonBarrelYaw;
        private Sprite[] emplacementSmoke;
        private Sprite[] casingFrames;
        private AudioClip casingTick;
        private float nextCasingTick;

        private void PrepareBattleAnimation()
        {
            if (cannonView != null)
                cannonRestPosition = cannonView.transform.localPosition;

            Sprite[] flash = Resources.LoadAll<Sprite>("DefenseArena/PrecisionMuzzleFlash");
            if (flash.Length == 0)
                flash = Resources.LoadAll<Sprite>("DefenseArena/EmplacementFlash");
            if (flash.Length > 0)
            {
                System.Array.Sort(flash, (left, right) => string.CompareOrdinal(left.name, right.name));
                muzzleFrames = flash;
            }
            emplacementSmoke = Resources.LoadAll<Sprite>("DefenseArena/EmplacementSmoke");
            System.Array.Sort(emplacementSmoke, (left, right) => string.CompareOrdinal(left.name, right.name));
            Sprite casing = Resources.Load<Sprite>("DefenseArena/BrassCasing");
            if (casing != null)
                casingFrames = new[] { casing };
            casingTick = Resources.Load<AudioClip>("DefenseArena/CasingTick");

            if (muzzleFrames == null || muzzleFrames.Length == 0)
                return;

            muzzleView = Shape("Muzzle Flash", muzzleFrames[0], Vector2.zero, Vector2.one, Color.white, 8);
            muzzleView.transform.SetParent(barrel.transform, false);
            muzzleView.transform.localScale = Vector3.one * 0.34f;
            muzzleView.enabled = false;
        }

        private void ResetBattleAnimation()
        {
            cannonShotAge = float.PositiveInfinity;
            cannonFacing = Vector2.up;
            nextCasingTick = 0f;
            UpdateTurretAnimation(0f);
        }

        private void PlayEmplacementEffects(Vector2 aim)
        {
            Vector2 forward = aim.normalized;
            Vector2 right = new Vector2(forward.y, -forward.x);
            Vector2 muzzle = heavyTravelArt != null ? CannonVisualMuzzle() : ShotOrigin + forward * (1.13f * HeavyCannonArtScale);
            PlayBattleEffect(emplacementSmoke, muzzle, 0.91f, 16f,
                forward * 0.43f);
            PlayBattleEffect(casingFrames, ShotOrigin + right * (0.28f * HeavyCannonArtScale), 0.22f, 1f,
                right * 2.4f - forward * 0.35f, true);
        }

        private void UpdateEnemyAnimation(Enemy enemy, float delta)
        {
            bool slowStride = enemy.Type == EnemyType.EmberRunner || enemy.Type == EnemyType.BuildCarrier ||
                enemy.Type == EnemyType.Moonwing || enemy.Type == EnemyType.Stonekin || enemy.Type <= EnemyType.Heavy;
            float poseDelta = Mathf.Max(0f, delta - enemy.PoseHold);
            enemy.PoseHold = Mathf.Max(0f, enemy.PoseHold - delta);
            enemy.ArtAge += slowStride && enemy.SlowTime > 0f ? poseDelta * 0.48f : poseDelta;
            if (enemy.HordeRenderer != null && enemy.HordeRenderer.enabled)
            {
                UpdateHordeMotion(enemy, delta, poseDelta);
                return;
            }
            if (enemy.HordeFrames != null)
            {
                UpdateHordeSprite(enemy, delta);
                return;
            }
            switch (enemy.Type)
            {
                case EnemyType.BuildCarrier: UpdateBuildCarrierAnimation(enemy, delta); break;
                case EnemyType.Critter: UpdateCritterAnimation(enemy, delta); break;
                case EnemyType.Colossus: UpdateColossusAnimation(enemy, delta); break;
                case EnemyType.EmberRunner: UpdateEmberAnimation(enemy); break;
                case EnemyType.BoneOgre:
                case EnemyType.Boss: UpdateOgreAnimation(enemy, delta); break;
                default: UpdateBeastStride(enemy, delta); break;
            }
        }

        private void UpdateTurretAnimation(float delta)
        {
            cannonShotAge += delta;
            if (turretBaseView != null && turretBaseFrames != null && turretBaseFrames.Length > 0)
                turretBaseView.sprite = LoopFrame(turretBaseFrames, elapsed);

            float recovery = Mathf.Clamp01(1f - cannonShotAge / 0.16f);
            float recoil = recovery * recovery * 0.23f;
            Quaternion facing = CannonShotRotation(cannonFacing);
            barrel.transform.localRotation = facing;
            if (cannonView != null)
                cannonView.transform.localPosition = cannonRestPosition + Vector3.down * recoil;
            if (heavyTravelArt != null)
            {
                heavyTravelArt.transform.localRotation = Quaternion.identity;
                heavyTravelArt.transform.localPosition = Vector3.up * (0.20f * HeavyCannonArtScale +
                    HoverBodyOffset(PrecisionCannon)) - (Vector3)cannonFacing * (recoil * 0.43f * HeavyCannonArtScale);
                float aim = Mathf.Atan2(cannonFacing.x, cannonFacing.y) * Mathf.Rad2Deg;
                float yaw = vehicleMaterials != null ? Mathf.Clamp(aim, -MaxCannonBarrelYaw, MaxCannonBarrelYaw) : 0f;
                if (!UpdateCannonAimFrame(aim) && (yaw != cannonBarrelYaw || cannonPaintProperties == null))
                {
                    cannonBarrelYaw = yaw;
                    cannonPaintProperties ??= new MaterialPropertyBlock();
                    Vector3 dimensions = Vector3.Scale(heavyTravelArt.sprite.bounds.size, heavyTravelArt.transform.localScale);
                    float radians = yaw * Mathf.Deg2Rad;
                    heavyTravelArt.GetPropertyBlock(cannonPaintProperties);
                    cannonPaintProperties.SetVector(CannonBarrelPose,
                        new Vector4(Mathf.Sin(radians), Mathf.Cos(radians), dimensions.x / dimensions.y, CannonBarrelPivot));
                    heavyTravelArt.SetPropertyBlock(cannonPaintProperties);
                }
                heavyTravelArt.transform.localPosition += CannonDockAlignment();
            }

            if (muzzleView == null)
                return;

            const float flashDuration = 0.14f;
            muzzleView.enabled = cannonShotAge < flashDuration;
            if (!muzzleView.enabled)
                return;

            muzzleView.transform.localPosition = Vector3.up * ((0.47f - recoil) * HeavyCannonArtScale);
            if (heavyTravelArt != null)
            {
                muzzleView.transform.position = transform.TransformPoint(CannonVisualMuzzle());
                muzzleView.transform.localRotation = Quaternion.Euler(0f, 0f, -cannonBarrelYaw) * Quaternion.Inverse(facing);
            }
            int flashFrame = Mathf.Min(muzzleFrames.Length - 1,
                Mathf.FloorToInt(cannonShotAge * muzzleFrames.Length / flashDuration));
            muzzleView.sprite = muzzleFrames[flashFrame];
        }

        private Vector2 CannonVisualMuzzle()
        {
            if (cannonAimFrames == null || cannonAimFrames.Length != CannonMuzzleUv.Length)
                return RotatedBarrelMuzzle(heavyTravelArt, CannonBarrelPivot, cannonBarrelYaw);
            Bounds bounds = heavyTravelArt.sprite.bounds;
            Vector2 uv = CannonMuzzleUv[cannonAimIndex];
            Vector3 tip = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, uv.x),
                Mathf.Lerp(bounds.min.y, bounds.max.y, uv.y), 0f);
            return transform.InverseTransformPoint(heavyTravelArt.transform.TransformPoint(tip));
        }

        private Vector2 RotatedBarrelMuzzle(SpriteRenderer art, float pivot, float yaw)
        {
            Bounds bounds = art.sprite.bounds;
            Transform hull = art.transform;
            float pivotY = Mathf.Lerp(bounds.min.y, bounds.max.y, pivot);
            Vector3 worldPivot = hull.TransformPoint(new Vector3(bounds.center.x, pivotY, 0f));
            Vector3 barrel = hull.TransformVector(Vector3.up * (bounds.max.y - pivotY));
            Vector3 tip = worldPivot + Quaternion.AngleAxis(-yaw, hull.forward) * barrel;
            return transform.InverseTransformPoint(tip);
        }

        private static Sprite LoopFrame(Sprite[] frames, float age)
        {
            if (frames.Length == 1)
                return frames[0];

            int cycle = (frames.Length - 1) * 2;
            int frame = Mathf.FloorToInt(age * CombatAnimationFps) % cycle;
            return frames[Mathf.Min(frame, cycle - frame)];
        }
    }
}
