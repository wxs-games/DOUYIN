using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const int GateWardenWalkFrames = 16;
        private const int GateWardenAttackFrames = 64;
        private const float GateWardenAttackPeriod = 3.6f;
        // Source frames 124 and 160 are the two wall contacts.
        private const float GateWardenFirstImpact = GateWardenAttackPeriod * (124f - 84f) / 126f;
        private const float GateWardenSecondImpact = GateWardenAttackPeriod * (160f - 84f) / 126f;
        private Texture2D[] gateWardenMotionSheets;

        private bool UsesGateWardenMotion(Enemy enemy) =>
            enemy.Type == EnemyType.Boss && enemy.Variant == null && gateWardenMotionSheets?.Length == 5 &&
            enemy.HordeRenderer != null && enemy.HordeRenderer.enabled;

        private static float NextGateWardenImpact(float age)
        {
            if (age < GateWardenFirstImpact)
                return GateWardenFirstImpact;
            if (age < GateWardenSecondImpact)
                return GateWardenSecondImpact;
            return GateWardenAttackPeriod + GateWardenFirstImpact;
        }

        private void UpdateGateWardenSlam(Enemy enemy, float delta)
        {
            float previous = Mathf.Max(0f, enemy.SlamAge);
            if (enemy.SlamAge < 0f)
                PlayBattleSound(ogreSlamWindupClip, ref nextOgreSlamWindupSound, 0.40f, 0.42f);
            float current = previous + delta;
            float contact = NextGateWardenImpact(previous);
            if (current >= contact)
            {
                ApplySlamDamage(enemy, GateWardenAttackPeriod * 0.5f, 1);
                PlayBattleSound(ogreSlamImpactClip, ref nextOgreSlamImpactSound, 0.28f, 0.61f);
                PlayHeavyGateImpact(enemy.Position.x, true);
            }
            if (current >= GateWardenAttackPeriod)
                enemy.ColossusHasAttacked = true;
            enemy.SlamAge = Mathf.Repeat(current, GateWardenAttackPeriod);
        }

        private void SetGateWardenMotionFrame(Enemy enemy)
        {
            float cycle = enemy.StrideAngle / (Mathf.PI * 2f);
            int walk = Mathf.Min(GateWardenWalkFrames - 1, Mathf.FloorToInt(cycle * GateWardenWalkFrames));
            int frame = walk;
            float blend = 1f;
            if (enemy.SlamAge >= 0f)
            {
                float progress = enemy.SlamAge / GateWardenAttackPeriod;
                frame = GateWardenWalkFrames + Mathf.RoundToInt(progress * (GateWardenAttackFrames - 1));
                blend = Mathf.SmoothStep(0f, 1f, enemy.SlamAge / 0.12f);
                if (blend < 1f)
                {
                    int previous = enemy.ColossusHasAttacked ? GateWardenWalkFrames + GateWardenAttackFrames - 1 : walk;
                    SetHordeVideoAtlasRegion(gateWardenMotionSheets, previous, ColossusPreviousTexture, ColossusPreviousUv);
                }
            }
            SetHordeVideoAtlasRegion(gateWardenMotionSheets, frame, ColossusSlamTexture, ColossusSlamUv);
            hordeMotionProperties.SetVector(PaletteBandsProperty, Vector4.zero);
            hordeMotionProperties.SetVector(ColossusSlamPose, new Vector4(1.12f, 1.82f, 0.18f, 1f));
            hordeMotionProperties.SetFloat(ColossusBlend, blend);
        }
    }
}
