using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float ShellSpeed = 13f;
        private const float ShellMuzzleOffset = 0.82f;
        private const float CannonAftershockRadius = 0.86f;
        private const float CannonMainDirectDamageMultiplier = 1.80f;
        private float StraightShellSpeed => ShellSpeed *
            (1f + 0.16f * Mathf.Min(UpgradeRank(Upgrade.MuzzleVelocity, PrecisionCannon), 5));
        private bool OpeningWeaponRoles => stageIndex == 0 && Wave >= 2;

        private static Vector2 GroundWeaponAimPoint(Enemy enemy) =>
            EnemyAimPoint(enemy) - Vector2.up * (enemy.Type == EnemyType.Colossus ? enemy.Size * 0.30f : 0f);

        private sealed class Projectile
        {
            public SpriteRenderer View;
            public Vector2 Origin;
            public Vector2 Landing;
            public Vector2 Direction;
            public float Age;
            public float FlightTime;
            public bool Lobbed;
            public SpriteRenderer Marker;
            public float Damage;
            public float AmmoPackBonus;
            public float DamageScale;
            public int ClusterCountAtLaunch;
            public bool Precision;
            public bool QuickMortar;
        }

        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly Stack<Projectile> projectilePool = new Stack<Projectile>();
        private Sprite shellSprite;
        private Sprite standardShellSprite;
        private Sprite mortarSilverShellSprite;
        private Sprite[] standardShellSparks;
        private AudioClip standardShellFlight;
        private AudioClip standardShellHit;
        private float nextShellFlightSound;
        private ShellArt heavyShell;
        private ShellArt iceShell;
        private ShellArt burstShell;

        private sealed class ShellArt
        {
            public Sprite Body;
            public Sprite[] Impact;
            public AudioClip Flight;
            public AudioClip Hit;
        }

        private ShellArt UpgradedShell => UpgradeRank(Upgrade.Chill, PrecisionCannon) > 0 ? iceShell :
            UpgradeRank(Upgrade.Power, PrecisionCannon) > 0 ? heavyShell : null;

        private bool UsesStandardShell => UpgradeRank(Upgrade.Power, PrecisionCannon) == 0 &&
            UpgradeRank(Upgrade.Chill, PrecisionCannon) == 0;

        private void PrepareProjectiles()
        {
            shellSprite = Resources.Load<Sprite>("OrganicCombat/CannonShell");
            standardShellSprite = Resources.Load<Sprite>("DefenseArena/StandardShell");
            mortarSilverShellSprite = Resources.Load<Sprite>("DefenseArena/MortarSilverShell");
            standardShellSparks = Resources.LoadAll<Sprite>("DefenseArena/StandardShellSparks");
            System.Array.Sort(standardShellSparks, (left, right) => string.CompareOrdinal(left.name, right.name));
            standardShellFlight = Resources.Load<AudioClip>("DefenseArena/StandardShellFlight");
            standardShellHit = Resources.Load<AudioClip>("DefenseArena/StandardShellHit");
            heavyShell = LoadShellArt("HeavyShell");
            iceShell = LoadShellArt("IceShell");
            burstShell = LoadShellArt("BurstShell");
        }

        private static ShellArt LoadShellArt(string name)
        {
            string path = "DefenseArena/" + name;
            Sprite[] impact = Resources.LoadAll<Sprite>(path + "Impact");
            System.Array.Sort(impact, (left, right) => string.CompareOrdinal(left.name, right.name));
            return new ShellArt
            {
                Body = Resources.Load<Sprite>(path),
                Impact = impact,
                Flight = Resources.Load<AudioClip>(path + "Flight"),
                Hit = Resources.Load<AudioClip>(path + "Hit")
            };
        }

        private void LaunchStraightShell(float damage, float lateralOffset, bool primary, Vector2 direction, float ammoPackBonus,
            bool precision = false)
        {
            ShellArt upgraded = UpgradedShell;
            Sprite art = (UsesStandardShell ? standardShellSprite : upgraded?.Body) ?? shellSprite;
            Vector2 right = new Vector2(direction.y, -direction.x);
            Vector2 origin = ShotOrigin + right * lateralOffset + direction * (ShellMuzzleOffset * HeavyCannonArtScale);
            float size = primary ? 0.68f + Mathf.Min(UpgradeRank(Upgrade.Power, PrecisionCannon), 3) * 0.04f : 0.51f;
            SpawnProjectile(art, origin, size, damage, false, Vector2.zero,
                WeaponDamageScale(PrecisionCannon), direction, ammoPackBonus, precision: precision);
            if (primary)
                PlayBattleSound(UsesStandardShell ? standardShellFlight : upgraded?.Flight,
                    ref nextShellFlightSound, 0.24f, WeaponSoundVolume(PrecisionCannon, 0.23f));
        }

        private void LaunchMortarShell(Vector2 origin, Vector2 landing, float damage, bool rewardsClusterHit,
            bool precision, bool quick)
        {
            SpawnProjectile(mortarSilverShellSprite ?? burstShell?.Body ?? shellSprite, origin, 0.78f, damage, true, landing,
                WeaponDamageScale(MortarWeapon),
                clusterCountAtLaunch: rewardsClusterHit ? CountMortarCluster(landing) : -1, precision: precision, quickMortar: quick);
            PlayBattleSound(mortarLaunchClip != null ? mortarLaunchClip : burstShell?.Flight,
                ref nextMortarSound, 0.45f, WeaponSoundVolume(MortarWeapon, 0.38f));
        }

        private void SpawnProjectile(Sprite art, Vector2 origin, float size, float damage, bool lobbed, Vector2 landing,
            float damageScale, Vector2 direction = default, float ammoPackBonus = 0f, int clusterCountAtLaunch = -1,
            bool precision = false, bool quickMortar = false)
        {
            if (projectilePool.Count == 0)
            {
                SpriteRenderer view = Shape("Cannon shell", square, origin, Vector2.one, Color.white, 8);
                projectilePool.Push(new Projectile { View = view });
            }

            Projectile shell = projectilePool.Pop();
            shell.Origin = origin;
            shell.Landing = landing;
            shell.Direction = direction;
            shell.Age = 0f;
            shell.Lobbed = lobbed;
            shell.Damage = damage;
            shell.AmmoPackBonus = ammoPackBonus;
            shell.DamageScale = damageScale;
            shell.ClusterCountAtLaunch = clusterCountAtLaunch;
            shell.Precision = precision;
            shell.QuickMortar = quickMortar;
            shell.View.sprite = art != null ? art : square;
            shell.View.color = precision && !lobbed ? Color.Lerp(Color.white, Amber, 0.55f) : Color.white;
            shell.View.transform.localScale = new Vector3(art != null ? size : size * 0.44f, size, 1f);
            shell.View.transform.localPosition = origin;
            shell.View.transform.localRotation = lobbed ? Quaternion.identity : CannonShotRotation(direction);
            shell.View.gameObject.SetActive(true);
            if (lobbed)
            {
                shell.FlightTime = selectedWeapon == MortarWeapon
                    ? quickMortar ? QuickMortarFlightTime : ManualMortarFlightTime
                    : MortarFlightTime;
                if (shell.Marker == null)
                    shell.Marker = Shape("Mortar landing point", circle, landing, Vector2.one * 0.14f,
                        new Color(1f, 0.66f, 0.21f, 0.58f), 3);
                shell.Marker.transform.localPosition = landing;
                shell.Marker.gameObject.SetActive(true);
            }
            projectiles.Add(shell);
        }

        private void UpdateProjectiles(float delta)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile shell = projectiles[i];
                if (shell.Lobbed)
                {
                    shell.Age += delta;
                    float progress = Mathf.Clamp01(shell.Age / shell.FlightTime);
                    Vector2 arc = new Vector2(0.38f, 2.15f) * (4f * progress * (1f - progress));
                    shell.View.transform.localPosition = Vector2.Lerp(shell.Origin, shell.Landing, progress) + arc;
                    shell.View.transform.localRotation = Quaternion.Euler(0f, 0f, -progress * 135f);
                    if (progress < 1f)
                        continue;
                    ResolveMortarImpact(shell.Landing, shell.Damage, shell.DamageScale, shell.ClusterCountAtLaunch,
                        shell.Precision, shell.QuickMortar);
                    ReleaseProjectile(i);
                    continue;
                }

                Vector2 position = shell.View.transform.localPosition;
                Vector2 next = position + shell.Direction * (StraightShellSpeed * delta);
                Enemy target = FindStraightCollision(position, next);
                if (target != null)
                {
                    bool mainCannon = selectedWeapon == PrecisionCannon;
                    int fastEnemySixths = mainCannon ? 3 : 2;
                    float damage = IsFastEnemy(target.Type)
                        ? FastEnemyDamage(target, fastEnemySixths) + shell.AmmoPackBonus : shell.Damage;
                    if (IsLargeEnemy(target.Type))
                    {
                        bool boss = target.Type == EnemyType.Colossus || target.Type == EnemyType.Boss;
                        float bossScale = IsSecondStage && mainCannon ? 0.46f : 0.28f;
                        damage *= boss ? bossScale : 0.68f;
                    }
                    float directDamageScale = shell.DamageScale * (mainCannon ? CannonMainDirectDamageMultiplier : 1f);
                    float guardBreakDamage = 0f;
                    if (mainCannon && shell.Precision)
                    {
                        if (TryBreakBossGuard(target))
                            guardBreakDamage = target.MaxHealth * BossGuardBreakDamageFraction;
                        directDamageScale *= 2.25f;
                    }
                    Hit(target, damage * directDamageScale + guardBreakDamage, shell.Direction);
                    if (target.Type != EnemyType.BuildCarrier)
                        ApplyCannonAftershock(target, shell.Damage, shell.DamageScale);
                    ReleaseProjectile(i);
                }
                else if (Mathf.Abs(next.y) > PortraitCameraSize + 0.8f ||
                    Mathf.Abs(next.x) > PortraitCameraSize * LayoutWidth / LayoutHeight + 0.8f)
                {
                    ReleaseProjectile(i);
                }
                else
                {
                    shell.View.transform.localPosition = next;
                }
            }

            RemoveDefeatedEnemies();
        }

        private void ApplyCannonAftershock(Enemy target, float shellDamage, float damageScale)
        {
            Vector2 point = EnemyAimPoint(target);
            float radius = CannonAftershockRadius +
                0.08f * Mathf.Min(UpgradeRank(Upgrade.Shockwave, PrecisionCannon), 6);
            float pressure = 1f + 0.18f * Mathf.Min(UpgradeRank(Upgrade.BlastPressure, PrecisionCannon), 6);
            bool hit = false;
            foreach (Enemy enemy in enemies)
            {
                if (enemy == target || enemy.Health <= 0f || enemy.Type == EnemyType.BuildCarrier ||
                    (EnemyAimPoint(enemy) - point).sqrMagnitude > radius * radius)
                    continue;

                float damage = IsFastEnemy(enemy.Type) ? FastEnemyDamage(enemy, 2) :
                    shellDamage * (enemy.Type == EnemyType.Critter ? 0.85f : 0.65f) * pressure;
                if (IsLargeEnemy(enemy.Type))
                    damage *= 0.28f;
                DamageEnemy(enemy, damage * damageScale, 0, EnemyAimPoint(enemy) - point, 0.35f);
                hit = true;
            }

            if (hit)
                PlayBattleEffect(areaBurstEffect, point, radius * 2f, 32f, waitForWaveEnd: true);
        }

        private bool TryAimStraightCannon(out Vector2 direction)
        {
            Vector2 origin = ShotOrigin;
            direction = Vector2.up;
            if (selectedWeapon == PrecisionCannon)
                return FindStraightCollision(origin, new Vector2(origin.x, PortraitCameraSize)) != null;

            Enemy best = null;
            float bestScore = float.PositiveInfinity;
            foreach (Enemy enemy in enemies)
            {
                if (!CanStraightHit(enemy))
                    continue;

                Vector2 point = GroundWeaponAimPoint(enemy);
                if (point.y > PortraitCameraSize || (point - origin).sqrMagnitude < 0.01f)
                    continue;

                float urgency = Mathf.Max(0f, enemy.Position.y - EnemyStopY(enemy));
                float score = urgency + 0.22f * Vector2.Distance(origin, point);
                if (score >= bestScore)
                    continue;
                best = enemy;
                bestScore = score;
            }

            if (best == null)
                return false;

            Vector2 target = GroundWeaponAimPoint(best);
            float speed = StraightShellSpeed;
            float muzzleDistance = ShellMuzzleOffset * HeavyCannonArtScale;
            float flight = Mathf.Max(0f, (Vector2.Distance(origin, target) - muzzleDistance) / speed);
            target.y += NextEnemyY(best, EnemyStopY(best), flight) - best.Position.y;
            direction = (target - origin).normalized;
            return direction != Vector2.zero;
        }

        private bool CanStraightHit(Enemy enemy) =>
            enemy.Health > 0f &&
            (enemy.Type != EnemyType.BuildCarrier || selectedWeapon == PrecisionCannon);

        private static Quaternion CannonShotRotation(Vector2 direction) =>
            Quaternion.Euler(0f, 0f, Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);

        private Enemy FindStraightCollision(Vector2 start, Vector2 end)
        {
            Enemy closest = null;
            Vector2 travel = end - start;
            float entry = travel.magnitude;
            if (entry <= 0f)
                return null;
            var ray = new Ray(start, travel / entry);
            foreach (Enemy enemy in enemies)
            {
                if (!CanStraightHit(enemy))
                    continue;
                Vector2 center = GroundWeaponAimPoint(enemy);
                float halfWidth = enemy.Size * (enemy.Type == EnemyType.Moonwing ? 0.75f :
                    enemy.Type == EnemyType.Colossus ? 0.32f : 0.46f) + 0.14f;
                float halfHeight = enemy.Size * (enemy.Type == EnemyType.Colossus ? 0.20f : 0.43f);
                var bounds = new Bounds(center, new Vector3(halfWidth * 2f, halfHeight * 2f, 1f));
                if (!bounds.IntersectRay(ray, out float distance) || distance > entry ||
                    (closest != null && distance == entry))
                    continue;
                closest = enemy;
                entry = distance;
            }
            return closest;
        }

        private void ReleaseProjectile(int index)
        {
            Projectile shell = projectiles[index];
            if (shell.Marker != null)
                shell.Marker.gameObject.SetActive(false);
            shell.View.gameObject.SetActive(false);
            projectiles.RemoveAt(index);
            projectilePool.Push(shell);
        }

        private void ClearProjectiles()
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
                ReleaseProjectile(i);
        }
    }
}
