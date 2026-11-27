using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float CombatAnimationFps = 12f;

        [Header("Combat Animation")]
        [SerializeField] private Sprite[] scoutFrames;
        [SerializeField] private Sprite[] runnerFrames;
        [SerializeField] private Sprite[] heavyFrames;
        [SerializeField] private Sprite[] heavyImpactFrames;
        [SerializeField] private Sprite[] bossFrames;
        [SerializeField] private Sprite[] turretBaseFrames;
        [SerializeField] private Sprite[] muzzleFrames;
        [SerializeField] private SpriteRenderer turretBaseView;
        [SerializeField] private SpriteRenderer cannonView;

        private SpriteRenderer muzzleView;
        private Vector3 cannonRestPosition;
        private float cannonShotAge;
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
            nextCasingTick = 0f;
            UpdateTurretAnimation(0f);
        }

        private void PlayEmplacementEffects(Vector2 aim)
        {
            Vector2 forward = aim.normalized;
            Vector2 right = new Vector2(forward.y, -forward.x);
            PlayBattleEffect(emplacementSmoke, ShotOrigin + forward * (1.13f * HeavyCannonArtScale), 0.91f, 16f,
                forward * 0.43f);
            PlayBattleEffect(casingFrames, ShotOrigin + right * (0.28f * HeavyCannonArtScale), 0.22f, 1f,
                right * 2.4f - forward * 0.35f, true);
        }

        private void UpdateEnemyAnimation(Enemy enemy, float delta)
        {
            enemy.ArtAge += enemy.Type == EnemyType.EmberRunner && enemy.SlowTime > 0f ? delta * 0.48f : delta;
            enemy.ImpactAge += delta;
            if (enemy.Type == EnemyType.Critter)
            {
                UpdateCritterAnimation(enemy, delta);
                return;
            }
            if (enemy.Type == EnemyType.Colossus)
            {
                UpdateColossusAnimation(enemy, delta);
                return;
            }

            if (enemy.Type == EnemyType.EmberRunner)
            {
                UpdateEmberAnimation(enemy);
                return;
            }

            if (enemy.Type == EnemyType.BoneOgre)
            {
                UpdateOgreAnimation(enemy, delta);
                return;
            }

            enemy.Body.flipX = false;
            Sprite[] frames;
            switch (enemy.Type)
            {
                case EnemyType.Runner: frames = runnerFrames; break;
                case EnemyType.Heavy: frames = heavyFrames; break;
                case EnemyType.Boss: frames = bossFrames; break;
                default: frames = scoutFrames; break;
            }

            if (enemy.Type == EnemyType.Heavy && heavyImpactFrames != null &&
                enemy.ImpactAge < heavyImpactFrames.Length / CombatAnimationFps)
            {
                enemy.Body.sprite = heavyImpactFrames[Mathf.FloorToInt(enemy.ImpactAge * CombatAnimationFps)];
                return;
            }

            if (frames == null || frames.Length == 0)
                return;

            enemy.Body.flipY = false;
            enemy.Body.sprite = LoopFrame(frames, enemy.ArtAge);
        }

        private void MarkImpact(Enemy enemy)
        {
            if (enemy.Type == EnemyType.Heavy && heavyImpactFrames != null && heavyImpactFrames.Length > 0 &&
                enemy.ImpactAge >= heavyImpactFrames.Length / CombatAnimationFps)
                enemy.ImpactAge = 0f;
        }

        private void UpdateTurretAnimation(float delta)
        {
            cannonShotAge += delta;
            if (turretBaseView != null && turretBaseFrames != null && turretBaseFrames.Length > 0)
                turretBaseView.sprite = LoopFrame(turretBaseFrames, elapsed);

            float recoil = Mathf.Clamp01(1f - cannonShotAge / 0.20f) * 0.13f;
            if (cannonView != null)
                cannonView.transform.localPosition = cannonRestPosition + Vector3.down * recoil;
            if (heavyTravelArt != null)
                heavyTravelArt.transform.localPosition = Vector3.up * ((0.20f - recoil * 0.43f) * HeavyCannonArtScale);

            if (muzzleView == null)
                return;

            muzzleView.enabled = cannonShotAge < muzzleFrames.Length / 24f;
            if (!muzzleView.enabled)
                return;

            muzzleView.transform.localPosition = Vector3.up * ((0.47f - recoil) * HeavyCannonArtScale);
            muzzleView.sprite = muzzleFrames[Mathf.FloorToInt(cannonShotAge * 24f)];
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
