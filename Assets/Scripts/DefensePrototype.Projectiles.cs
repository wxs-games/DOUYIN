using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float ShellSpeed = 13f;
        private const float ShellMuzzleOffset = 0.82f;
        private const float CannonAftershockRadius = 1.05f;

        private sealed class Projectile
        {
            public SpriteRenderer View;
            public Vector2 Origin;
            public Vector2 Landing;
            public float Age;
            public bool Lobbed;
            public SpriteRenderer Marker;
            public float Damage;
        }

        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly Stack<Projectile> projectilePool = new Stack<Projectile>();
        private Sprite shellSprite;
        private Sprite standardShellSprite;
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

        private ShellArt UpgradedShell => upgradeRanks[(int)Upgrade.Chill] > 0 ? iceShell :
            upgradeRanks[(int)Upgrade.Power] > 0 ? heavyShell : null;

        private bool UsesStandardShell => upgradeRanks[(int)Upgrade.Power] == 0 &&
            upgradeRanks[(int)Upgrade.Chill] == 0;

        private void PrepareProjectiles()
        {
            shellSprite = Resources.Load<Sprite>("OrganicCombat/CannonShell");
            standardShellSprite = Resources.Load<Sprite>("DefenseArena/StandardShell");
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

        private void LaunchStraightShell(float damage, float lateralOffset, bool primary)
        {
            ShellArt upgraded = UpgradedShell;
            Sprite art = (UsesStandardShell ? standardShellSprite : upgraded?.Body) ?? shellSprite;
            Vector2 origin = ShotOrigin + new Vector2(lateralOffset, ShellMuzzleOffset * HeavyCannonArtScale);
            float size = primary ? 0.68f + Mathf.Min(upgradeRanks[(int)Upgrade.Power], 3) * 0.04f : 0.51f;
            SpawnProjectile(art, origin, size, damage, false, Vector2.zero);
            if (primary)
                PlayBattleSound(UsesStandardShell ? standardShellFlight : upgraded?.Flight,
                    ref nextShellFlightSound, 0.24f, 0.23f);
        }

        private void LaunchMortarShell(Vector2 origin, Vector2 landing, float damage)
        {
            SpawnProjectile(burstShell?.Body ?? shellSprite, origin, 0.78f, damage, true, landing);
            PlayBattleSound(mortarLaunchClip != null ? mortarLaunchClip : burstShell?.Flight,
                ref nextMortarSound, 0.45f, 0.38f);
        }

        private void SpawnProjectile(Sprite art, Vector2 origin, float size, float damage, bool lobbed, Vector2 landing)
        {
            if (projectilePool.Count == 0)
            {
                SpriteRenderer view = Shape("Cannon shell", square, origin, Vector2.one, Color.white, 8);
                projectilePool.Push(new Projectile { View = view });
            }

            Projectile shell = projectilePool.Pop();
            shell.Origin = origin;
            shell.Landing = landing;
            shell.Age = 0f;
            shell.Lobbed = lobbed;
            shell.Damage = damage;
            shell.View.sprite = art != null ? art : square;
            shell.View.transform.localScale = new Vector3(art != null ? size : size * 0.44f, size, 1f);
            shell.View.transform.localPosition = origin;
            shell.View.transform.localRotation = Quaternion.identity;
            shell.View.gameObject.SetActive(true);
            if (lobbed)
            {
                if (shell.Marker == null)
                    shell.Marker = Shape("Mortar landing", circle, landing, Vector2.one,
                        new Color(1f, 0.66f, 0.21f, 0.24f), 3);
                shell.Marker.transform.localPosition = landing;
                shell.Marker.transform.localScale = Vector3.one * MortarRankRadius * 2f;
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
                    float progress = Mathf.Clamp01(shell.Age / MortarFlightTime);
                    Vector2 arc = new Vector2(0.38f, 2.15f) * (4f * progress * (1f - progress));
                    shell.View.transform.localPosition = Vector2.Lerp(shell.Origin, shell.Landing, progress) + arc;
                    shell.View.transform.localRotation = Quaternion.Euler(0f, 0f, -progress * 135f);
                    if (progress < 1f)
                        continue;
                    ResolveMortarImpact(shell.Landing, shell.Damage);
                    ReleaseProjectile(i);
                    continue;
                }

                Vector2 position = shell.View.transform.localPosition;
                Vector2 next = position + Vector2.up * (ShellSpeed * delta);
                Enemy target = FindStraightCollision(position, next);
                if (target != null)
                {
                    Hit(target, IsFastEnemy(target.Type) ? FastEnemyDamage(target, 2) : shell.Damage);
                    ApplyCannonAftershock(target, shell.Damage);
                    ReleaseProjectile(i);
                }
                else if (next.y > PortraitCameraSize + 0.8f)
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

        private void ApplyCannonAftershock(Enemy target, float shellDamage)
        {
            Vector2 point = target.Position;
            bool hit = false;
            foreach (Enemy enemy in enemies)
            {
                if (enemy == target || enemy.Health <= 0f ||
                    (enemy.Position - point).sqrMagnitude > CannonAftershockRadius * CannonAftershockRadius)
                    continue;

                float damage = IsFastEnemy(enemy.Type) ? FastEnemyDamage(enemy, 2) : shellDamage * 0.65f;
                DamageEnemy(enemy, damage, 0);
                hit = true;
            }

            if (hit)
                PlayBattleEffect(areaBurstEffect, point, CannonAftershockRadius * 2f, 32f);
        }

        private Enemy FindStraightCollision(Vector2 start, Vector2 end)
        {
            Enemy closest = null;
            float entry = float.PositiveInfinity;
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Health <= 0f || IsLargeEnemy(enemy.Type))
                    continue;
                float halfWidth = enemy.Type == EnemyType.Colossus ? 2.25f : enemy.Size * 0.46f + 0.14f;
                float halfHeight = enemy.Size * 0.43f;
                float bottom = enemy.Position.y - halfHeight;
                float top = enemy.Position.y + halfHeight;
                if (Mathf.Abs(enemy.Position.x - start.x) > halfWidth || end.y < bottom || start.y > top)
                    continue;
                float distance = Mathf.Max(start.y, bottom);
                if (distance >= entry)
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
