using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Header("Combat Effects")]
        [SerializeField] private Sprite[] normalHitEffect;
        [SerializeField] private Sprite[] heavyShotEffect;
        [SerializeField] private Sprite[] areaBurstEffect;
        [SerializeField] private Sprite[] frostEffect;

        [Header("Enemy Destruction")]
        [SerializeField] private Sprite[] scoutDestruction;
        [SerializeField] private Sprite[] runnerDestruction;
        [SerializeField] private Sprite[] heavyDestruction;
        [SerializeField] private Sprite[] bossDestruction;

        private const float DestructionFps = 24f;
        private float destructionTimeLeft;
        private const int MaxBattleEffects = 36;
        private sealed class BattleEffect
        {
            public SpriteRenderer Renderer;
            public Sprite[] Frames;
            public float Age;
            public float FramesPerSecond;
            public Vector2 Origin;
            public Vector2 Velocity;
            public bool IsCasing;
        }

        private readonly List<BattleEffect> battleEffects = new List<BattleEffect>(MaxBattleEffects);
        private readonly Stack<BattleEffect> battleEffectPool = new Stack<BattleEffect>();

        private bool PlayBattleEffect(Sprite[] frames, Vector2 position, float size, float framesPerSecond,
            Vector2 velocity = default, bool isCasing = false)
        {
            if (frames == null || frames.Length == 0 || battleEffects.Count >= MaxBattleEffects)
                return false;

            BattleEffect effect = battleEffectPool.Count > 0
                ? battleEffectPool.Pop()
                : new BattleEffect { Renderer = Shape("Combat Effect", frames[0], position, Vector2.one, Color.white, 6) };
            effect.Frames = frames;
            effect.Age = 0f;
            effect.FramesPerSecond = framesPerSecond;
            effect.Origin = position;
            effect.Velocity = velocity;
            effect.IsCasing = isCasing;
            effect.Renderer.sprite = frames[0];
            effect.Renderer.transform.localPosition = position;
            effect.Renderer.transform.localScale = new Vector3(size, size, 1f);
            effect.Renderer.transform.localRotation = Quaternion.identity;
            effect.Renderer.gameObject.SetActive(true);
            battleEffects.Add(effect);
            return true;
        }

        private void PlayDestruction(Enemy enemy)
        {
            Sprite[] frames;
            switch (enemy.Type)
            {
                case EnemyType.Critter:
                case EnemyType.EmberRunner:
                case EnemyType.BoneOgre:
                case EnemyType.Colossus: frames = normalHitEffect; break;
                case EnemyType.Runner: frames = runnerDestruction; break;
                case EnemyType.Heavy: frames = heavyDestruction; break;
                case EnemyType.Boss: frames = bossDestruction; break;
                default: frames = scoutDestruction; break;
            }

            if (PlayBattleEffect(frames, enemy.Position, enemy.Size, DestructionFps))
                destructionTimeLeft = Mathf.Max(destructionTimeLeft, frames.Length / DestructionFps);
        }

        private void UpdateBattleEffects(float delta)
        {
            destructionTimeLeft = Mathf.Max(0f, destructionTimeLeft - delta);
            for (int i = battleEffects.Count - 1; i >= 0; i--)
            {
                BattleEffect effect = battleEffects[i];
                float previousAge = effect.Age;
                effect.Age += delta;
                int frame = Mathf.FloorToInt(effect.Age * effect.FramesPerSecond);
                if (frame >= effect.Frames.Length)
                    ReleaseBattleEffect(i);
                else
                {
                    effect.Renderer.sprite = effect.Frames[frame];
                    float motionAge = effect.Age;
                    Vector2 lift = Vector2.zero;
                    if (effect.IsCasing)
                    {
                        const float landingTime = 0.31f;
                        motionAge = Mathf.Min(effect.Age, landingTime);
                        float progress = motionAge / landingTime;
                        lift = Vector2.up * (progress * (1f - progress) * 0.72f);
                        effect.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, motionAge * 940f);
                        if (previousAge < landingTime && effect.Age >= landingTime)
                            PlayBattleSound(casingTick, ref nextCasingTick, 0.25f, 0.25f);
                    }
                    effect.Renderer.transform.localPosition = effect.Origin + effect.Velocity * motionAge + lift;
                }
            }
        }

        private void ClearBattleEffects()
        {
            destructionTimeLeft = 0f;
            for (int i = battleEffects.Count - 1; i >= 0; i--)
                ReleaseBattleEffect(i);
        }

        private void ReleaseBattleEffect(int index)
        {
            BattleEffect effect = battleEffects[index];
            battleEffects.RemoveAt(index);
            effect.Renderer.gameObject.SetActive(false);
            battleEffectPool.Push(effect);
        }
    }
}
