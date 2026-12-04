using System.Collections.Generic;
using Unity.Cinemachine;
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

        private const float DestructionFps = 24f;
        private float destructionTimeLeft;
        private const int MaxBattleEffects = 36;
        private const float HitReactionDuration = 0.13f;
        private const float MaximumImpactCameraOffset = 0.17f;
        private const int WallImpulseChannel = 1 << 11;
        private const float WallImpulseDuration = 0.23f;
        private readonly CinemachineImpulseDefinition wallImpulse = new CinemachineImpulseDefinition
        {
            ImpulseChannel = WallImpulseChannel,
            ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
            ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Custom,
            ImpulseDuration = WallImpulseDuration,
            CustomImpulseShape = new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.24f, -0.50f),
                new Keyframe(0.52f, 0.21f), new Keyframe(0.76f, -0.07f), new Keyframe(1f, 0f))
        };
        private Sprite[] impactSpark;
        private Sprite[] impactDisc;
        private Sprite[] impactRing;
        private const float MortarArcDuration = 0.46f;
        private const int MortarArcTargetsPerEffect = 16;
        private static readonly int MortarArcAge = Shader.PropertyToID("_ArcAge");
        private static readonly int MortarArcTargets = Shader.PropertyToID("_ArcTargets");
        private static readonly int MortarArcTargetCount = Shader.PropertyToID("_ArcTargetCount");
        private readonly List<Vector4> mortarHitTargets = new List<Vector4>(MortarArcTargetsPerEffect);
        private MaterialPropertyBlock mortarArcProperties;
        private Material mortarArcMaterial;
        private Vector3 impactCameraOffset;
        private Vector2 impactCameraKick;
        private float impactCameraRemaining;
        private float impactCameraDuration;
        private float wallImpulseTime;
        private float nextArmorHitSound;
        private float nextHordeContactAccent;
        private readonly List<Enemy> enemyDeaths = new List<Enemy>();
        private sealed class BattleEffect
        {
            public SpriteRenderer Renderer;
            public Sprite[] Frames;
            public float Age;
            public float FramesPerSecond;
            public Vector2 Origin;
            public Vector2 Velocity;
            public bool IsCasing;
            public bool WaitForWaveEnd;
            public Color AccentTint;
            public Vector3 AccentScale;
            public float AccentExpansion;
            public bool IsMortarArc;
            public Material DefaultMaterial;
            public Vector4[] ArcTargets;
            public int ArcTargetCount;
            public bool ArcShowArea;
        }

        private readonly List<BattleEffect> battleEffects = new List<BattleEffect>(MaxBattleEffects);
        private readonly Stack<BattleEffect> battleEffectPool = new Stack<BattleEffect>();

        private bool PlayBattleEffect(Sprite[] frames, Vector2 position, float size, float framesPerSecond,
            Vector2 velocity = default, bool isCasing = false, bool waitForWaveEnd = false)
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
            effect.WaitForWaveEnd = waitForWaveEnd;
            effect.AccentExpansion = 0f;
            effect.IsMortarArc = false;
            effect.Renderer.sprite = frames[0];
            effect.Renderer.color = Color.white;
            effect.Renderer.transform.localPosition = position;
            effect.Renderer.transform.localScale = new Vector3(size, size, 1f);
            effect.Renderer.transform.localRotation = Quaternion.identity;
            effect.Renderer.gameObject.SetActive(true);
            battleEffects.Add(effect);
            return true;
        }

        private void PlayDestruction(Enemy enemy)
        {
            if (PlayBattleEffect(normalHitEffect, EnemyAimPoint(enemy) + EnemyHitOffset(enemy),
                Mathf.Max(0.50f, enemy.Size), DestructionFps))
                destructionTimeLeft = Mathf.Max(destructionTimeLeft, normalHitEffect.Length / DestructionFps);
        }

        private void UpdateBattleEffects(float delta)
        {
            AdvanceEnemyDeaths(delta);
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
                    if (effect.IsMortarArc)
                        SetMortarArcAge(effect);
                    if (effect.AccentExpansion > 0f)
                    {
                        float t = Mathf.Clamp01(effect.Age * effect.FramesPerSecond);
                        float remaining = 1f - t;
                        Color tint = effect.AccentTint;
                        tint.a *= remaining * remaining;
                        effect.Renderer.color = tint;
                        effect.Renderer.transform.localScale = effect.AccentScale *
                            Mathf.Lerp(1f, effect.AccentExpansion, 1f - remaining * remaining);
                    }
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

        private bool HasPendingWaveImpact()
        {
            foreach (Projectile projectile in projectiles)
                if (projectile.Lobbed)
                    return true;

            foreach (BattleEffect effect in battleEffects)
                if (effect.WaitForWaveEnd)
                    return true;

            return false;
        }

        private void ReleaseBattleEffect(int index)
        {
            BattleEffect effect = battleEffects[index];
            battleEffects.RemoveAt(index);
            if (effect.IsMortarArc)
            {
                effect.Renderer.SetPropertyBlock(null);
                effect.Renderer.sharedMaterial = effect.DefaultMaterial;
            }
            effect.Renderer.gameObject.SetActive(false);
            battleEffectPool.Push(effect);
        }

        private bool PlayMortarArcImpact(Vector2 point, float radius)
        {
            if (mortarArcMaterial == null)
            {
                Shader shader = Resources.Load<Shader>("DefenseArena/MortarArcImpact");
                if (shader == null || !shader.isSupported)
                    return false;
                mortarArcMaterial = new Material(shader) { name = "Mortar arc impact" };
                mortarArcProperties = new MaterialPropertyBlock();
            }
            for (int start = 0; start < Mathf.Max(1, mortarHitTargets.Count); start += MortarArcTargetsPerEffect)
            {
                if (!PlayBattleEffect(impactSpark, point, radius * 2f, 1f / MortarArcDuration, waitForWaveEnd: true))
                    return start > 0;

                BattleEffect effect = battleEffects[battleEffects.Count - 1];
                effect.DefaultMaterial = effect.Renderer.sharedMaterial;
                effect.Renderer.sharedMaterial = mortarArcMaterial;
                effect.IsMortarArc = true;
                effect.ArcShowArea = start == 0;
                effect.ArcTargetCount = Mathf.Min(MortarArcTargetsPerEffect, mortarHitTargets.Count - start);
                effect.ArcTargets ??= new Vector4[MortarArcTargetsPerEffect];
                mortarHitTargets.CopyTo(start, effect.ArcTargets, 0, effect.ArcTargetCount);
                SetMortarArcAge(effect);
            }
            return true;
        }

        private void SetMortarArcAge(BattleEffect effect)
        {
            mortarArcProperties.SetVector(MortarArcAge,
                new Vector4(effect.Age / MortarArcDuration, effect.Origin.x, effect.Origin.y, effect.ArcShowArea ? 1f : 0f));
            mortarArcProperties.SetFloat(MortarArcTargetCount, effect.ArcTargetCount);
            if (effect.ArcTargetCount > 0)
                mortarArcProperties.SetVectorArray(MortarArcTargets, effect.ArcTargets);
            effect.Renderer.SetPropertyBlock(mortarArcProperties);
        }

        private void PrepareImpactFeedback()
        {
            impactSpark = new[] { square };
            impactDisc = new[] { circle };
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude;
                    float alpha = Mathf.Clamp01(2.2f - Mathf.Abs(distance - 28.6f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false, true);
            impactRing = new[] { Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size) };
        }

        private static Vector2 EnemyHitOffset(Enemy enemy)
        {
            float recovery = Mathf.Clamp01(enemy.HitReactionTime / HitReactionDuration);
            return enemy.HitDisplacement * (recovery * recovery);
        }

        private static void UpdateEnemyHitColor(Enemy enemy)
        {
            Color baseColor = enemy.SlowTime > 0f ? new Color32(151, 238, 245, 255) : enemy.Color;
            Color flash = enemy.SlowTime > 0f ? new Color32(153, 248, 255, 255) : new Color32(255, 172, 113, 255);
            enemy.Body.color = Color.Lerp(baseColor, flash, Mathf.Clamp01(enemy.FlashTime / 0.055f));
        }

        private void ReactToEnemyHit(Enemy enemy, Vector2 direction, float strength)
        {
            bool armored = enemy.Type == EnemyType.Heavy || enemy.Variant?.Trait == HordeTrait.Armored;
            bool massive = HasHeavyMelee(enemy) || enemy.Type == EnemyType.BuildCarrier;
            float resistance = massive ? 0.46f : armored ? 0.62f : 1f;
            float flashTime = strength >= 1f ? 0.093f : strength < 0.50f ? 0.036f : armored || massive ? 0.074f : 0.055f;
            enemy.FlashTime = Mathf.Max(enemy.FlashTime, flashTime);
            if (strength >= 0.70f)
                enemy.PoseHold = Mathf.Max(enemy.PoseHold, strength >= 1f ? 0.054f : 0.027f);
            Vector2 displacement = direction.normalized * (strength * resistance * 0.31f / (1f + enemy.Size * 0.27f));
            if (displacement.sqrMagnitude >= EnemyHitOffset(enemy).sqrMagnitude)
            {
                enemy.HitReactionTime = HitReactionDuration;
                enemy.HitDisplacement = displacement;
            }

            UpdateEnemyHitColor(enemy);
            if (enemy.HordeRenderer != null && enemy.HordeRenderer.enabled)
                PushHordeMotionProperties(enemy, enemy.Type == EnemyType.Moonwing);
            UpdateEnemyRenderPosition(enemy);
            Vector2 point = EnemyAimPoint(enemy);
            if ((armored || massive) && point.y <= PortraitCameraSize && strength >= 0.55f)
            {
                PlayBattleSound(heavyImpactClip, ref nextArmorHitSound, 0.105f, massive ? 0.33f : 0.24f);
                PlayImpactAccent(impactRing, point - Vector2.up * (enemy.Size * 0.17f),
                    new Vector2(0.36f, 0.20f) * Mathf.Min(2.2f, enemy.Size + 0.45f), Vector2.zero,
                    0f, 0.13f, new Color32(255, 214, 138, 180), 1.65f);
            }
        }

        private void PlayHordeContact(Enemy enemy)
        {
            float now = Time.unscaledTime;
            if (now < nextHordeContactAccent)
                return;
            nextHordeContactAccent = now + 0.24f;
            bool armored = enemy.Type == EnemyType.Heavy || enemy.Variant?.Trait == HordeTrait.Armored;
            Color tint = armored ? new Color32(255, 190, 104, 210) : new Color32(211, 226, 251, 170);
            PlayImpactSparks(new Vector2(enemy.Position.x, EnemyGateLine), Vector2.up, armored ? 0.67f : 0.48f, tint, 3);
            NotifyGateContact(enemy.Position.x, armored);
        }

        private void BeginEnemyDeath(int index, bool burst = false)
        {
            Enemy enemy = enemies[index];
            bool wasCarryingCharge = enemy.CarriesGateCharge;
            ClearGateCharge(enemy);
            if (enemy.HordeRenderer == null || !enemy.HordeRenderer.enabled)
            {
                if (!burst && !wasCarryingCharge)
                    PlayDestruction(enemy);
                ReleaseEnemy(index);
                return;
            }

            if (!burst && !wasCarryingCharge)
                PlayEnemyDeathAccent(enemy);
            if (enemy == activeBuildCarrier)
                activeBuildCarrier = null;
            enemies.RemoveAt(index);
            enemy.HealthBar.enabled = false;
            enemy.GroundShadow.enabled = false;
            enemy.HealthTrack?.gameObject.SetActive(false);
            enemy.DeathDuration = burst ? 0.14f : HasHeavyMelee(enemy) ? 0.38f : 0.25f;
            enemyDeaths.Add(enemy);
            destructionTimeLeft = Mathf.Max(destructionTimeLeft, enemy.DeathDuration);
        }

        private void PlayEnemyDeathAccent(Enemy enemy)
        {
            Vector2 center = EnemyAimPoint(enemy);
            if (center.y > PortraitCameraSize)
                return;
            bool heavy = HasHeavyMelee(enemy) || enemy.Type == EnemyType.BuildCarrier;
            bool armored = enemy.Type == EnemyType.Heavy || enemy.Variant?.Trait == HordeTrait.Armored;
            int fragments = heavy ? 7 : armored ? 5 : 3;
            float size = Mathf.Clamp(enemy.Size, 0.52f, 2f);
            Color tint = enemy.Variant?.Accent ?? (enemy.Type switch
            {
                EnemyType.Moonwing => Vibe20.Cyan,
                EnemyType.Critter => Vibe20.Lime,
                EnemyType.Stonekin => Vibe20.Silver,
                EnemyType.Runner => Vibe20.Plum,
                _ => heavy || armored ? Vibe20.Sand : Vibe20.Orange
            });
            if (heavy)
                PlayImpactAccent(impactRing, center - Vector2.up * size * 0.28f, new Vector2(0.70f, 0.26f) * size,
                    Vector2.zero, 0f, 0.24f, tint, 2.3f);
            for (int i = 0; i < fragments; i++)
            {
                float lateral = Mathf.Lerp(-1f, 1f, i / (fragments - 1f));
                Vector2 ray = new Vector2(lateral * 2.9f, (enemy.Type == EnemyType.Moonwing ? -1.7f : 1.45f) + (i % 2) * 0.72f);
                Vector2 position = center + Vector2.right * (lateral * 0.15f * size);
                float angle = Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg;
                PlayImpactAccent(impactSpark, position, new Vector2(0.12f, 0.055f) * size, ray,
                    angle, 0.18f, tint, 0.48f);
            }
        }

        private void AdvanceEnemyDeaths(float delta)
        {
            for (int i = enemyDeaths.Count - 1; i >= 0; i--)
            {
                Enemy enemy = enemyDeaths[i];
                enemy.DeathAge += delta;
                if (enemy.DeathAge >= enemy.DeathDuration)
                {
                    enemyDeaths.RemoveAt(i);
                    PoolEnemy(enemy);
                    continue;
                }
                enemy.FlashTime = Mathf.Max(0f, enemy.FlashTime - delta);
                enemy.StrideWeight = Mathf.MoveTowards(enemy.StrideWeight, 0f, delta * 12f);
                enemy.HitReactionTime = Mathf.Max(0f, enemy.HitReactionTime - delta);
                PushHordeMotionProperties(enemy, enemy.Type == EnemyType.Moonwing);
                UpdateEnemyRenderPosition(enemy);
            }
        }

        private void ClearEnemyDeaths()
        {
            foreach (Enemy enemy in enemyDeaths)
                PoolEnemy(enemy);
            enemyDeaths.Clear();
            nextHordeContactAccent = 0f;
            nextArmorHitSound = 0f;
        }

        private void PlayImpactSparks(Vector2 point, Vector2 direction, float size, Color tint, int sparks)
        {
            if (point.y > PortraitCameraSize + 0.2f)
                return;

            float angle = direction == Vector2.zero ? 0f : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            PlayImpactAccent(impactDisc, point, Vector2.one * (0.25f * size), Vector2.zero,
                0f, 0.075f, Color.white, 2.2f);
            for (int i = 0; i < sparks; i++)
            {
                float spread = direction == Vector2.zero ? i * (360f / sparks) :
                    Mathf.Lerp(-76f, 76f, i / (sparks - 1f));
                float rotation = angle + spread;
                float radians = rotation * Mathf.Deg2Rad;
                Vector2 ray = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                float speed = (i % 2 == 0 ? 3.5f : 5.2f) * Mathf.Clamp(size, 0.7f, 1.45f);
                PlayImpactAccent(impactSpark, point + ray * (0.09f * size),
                    new Vector2(0.19f * size, 0.022f), ray * speed, rotation, 0.14f, tint, 0.32f);
            }
        }

        private void PlayWallImpactDebris(Vector2 point, float strength)
        {
            var light = new Color32(255, 228, 174, 255);
            PlayImpactAccent(impactSpark, point, new Vector2(0.71f, 0.045f) * strength, Vector2.zero,
                0f, 0.09f, light, 1.65f, true);
            PlayImpactAccent(impactRing, point, new Vector2(0.75f, 0.17f) * strength, Vector2.zero,
                0f, 0.22f, new Color32(255, 228, 174, 168), 2.8f, true);

            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float spread = i / 2;
                Vector2 velocity = new Vector2(side * (2.1f + spread * 1.55f),
                    2.9f - spread * 1.12f) * strength;
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                if (i < 4)
                    PlayImpactAccent(impactSpark, point, new Vector2(0.24f, 0.055f) * strength, velocity,
                        angle, 0.19f, new Color32(255, 176, 78, 255), 0.32f, true);
                else
                    PlayImpactAccent(impactSpark, point, new Vector2(0.14f, 0.08f) * strength, velocity,
                        angle, 0.25f, new Color32(205, 222, 235, 255), 0.58f, true);
            }
        }

        private void PlayImpactAccent(Sprite[] frames, Vector2 point, Vector2 size, Vector2 velocity,
            float angle, float duration, Color tint, float expansion, bool wallSlam = false)
        {
            // Reserve more room for the wall strike while keeping slots for weapon sprites.
            if (battleEffects.Count >= MaxBattleEffects - (wallSlam ? 2 : 10) ||
                !PlayBattleEffect(frames, point, 1f, 1f / duration, velocity))
                return;

            BattleEffect effect = battleEffects[battleEffects.Count - 1];
            effect.AccentTint = tint;
            effect.AccentScale = new Vector3(size.x, size.y, 1f);
            effect.AccentExpansion = expansion;
            effect.Renderer.color = tint;
            effect.Renderer.transform.localScale = effect.AccentScale;
            effect.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void KickImpactCamera(Vector2 direction, float strength, float duration)
        {
            strength = Mathf.Min(strength, MaximumImpactCameraOffset);
            if (impactCameraRemaining > 0f &&
                strength < impactCameraKick.magnitude * impactCameraRemaining / impactCameraDuration)
                return;

            impactCameraKick = direction.normalized * strength;
            impactCameraRemaining = impactCameraDuration = duration;
        }

        private void KickWallImpactCamera(float contactX, float strength)
        {
            if (wallImpulseTime > WallImpulseDuration - 0.10f)
                return;

            Vector3 direction = arenaCamera.transform.up * -0.125f
                + arenaCamera.transform.right * (contactX < 0f ? -0.030f : 0.030f);
            Vector3 cameraRestPosition = arenaCamera.transform.position - impactCameraOffset;
            wallImpulse.CreateEvent(cameraRestPosition, direction * strength);
            wallImpulseTime = WallImpulseDuration;
        }

        private void LateUpdate()
        {
            if (state == RunState.Paused)
                return;
            if (state != RunState.Fighting || (impactCameraRemaining <= 0f && wallImpulseTime <= 0f))
            {
                ResetImpactCamera();
                return;
            }

            Vector3 offset = Vector3.zero;
            if (impactCameraRemaining > 0f)
            {
                float recovery = impactCameraRemaining / impactCameraDuration;
                float pulse = recovery * recovery * Mathf.Cos((1f - recovery) * 8f);
                offset = (arenaCamera.transform.right * impactCameraKick.x +
                    arenaCamera.transform.up * impactCameraKick.y) * pulse;
            }

            if (wallImpulseTime > 0f)
            {
                CinemachineImpulseManager.Instance.GetImpulseAt(arenaCamera.transform.position - impactCameraOffset,
                    true, WallImpulseChannel, out Vector3 wallOffset, out _);
                offset += wallOffset;
                wallImpulseTime = Mathf.Max(0f, wallImpulseTime - Time.unscaledDeltaTime);
            }

            offset = Vector3.ClampMagnitude(offset, MaximumImpactCameraOffset);
            arenaCamera.transform.position += offset - impactCameraOffset;
            impactCameraOffset = offset;
            impactCameraRemaining = Mathf.Max(0f, impactCameraRemaining - Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            if (battleCapture != null)
                SaveBattleCapture(System.IO.Path.ChangeExtension(BattleTracePathForWeapon(battleCapture.weapon), "partial.json"));
#endif
            ResetImpactCamera();
        }

        private void ResetImpactCamera()
        {
            if (arenaCamera != null && impactCameraOffset != Vector3.zero)
                arenaCamera.transform.position -= impactCameraOffset;
            impactCameraOffset = Vector3.zero;
            impactCameraRemaining = 0f;
            wallImpulseTime = 0f;
        }
    }
}
