#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [MenuItem(ReplayMenu + "用真人节奏测试迫击炮（30关）")]
        private static void StartMortarTimingAuditMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game == null)
            {
                Debug.LogWarning("进入 Play Mode 后再开始真人节奏测试。");
                return;
            }

            try
            {
                string report = Path.Combine(Application.dataPath, "../Library/mortar-human-audit.tsv");
                game.StartHumanMortarAudit(Stages.Length, Path.GetFullPath(report));
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or ArgumentException)
            {
                Debug.LogWarning(error.Message, game);
            }
        }

        private string StartHumanMortarAudit(int lastStage, string outputPath)
        {
            return StartHumanPointerAudit(lastStage, outputPath, MortarWeapon);
        }

        [MenuItem(ReplayMenu + "用真人节奏测试狙击手（30关）")]
        private static void StartSniperTimingAuditMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game == null)
            {
                Debug.LogWarning("进入 Play Mode 后再开始真人节奏测试。");
                return;
            }

            try
            {
                string report = Path.Combine(Application.dataPath, "../Library/sniper-human-audit.tsv");
                game.StartHumanPointerAudit(Stages.Length, Path.GetFullPath(report), SniperWeapon);
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or ArgumentException)
            {
                Debug.LogWarning(error.Message, game);
            }
        }

        private string StartHumanPointerAudit(int lastStage, string outputPath, int weapon)
        {
            PointerTimingProfile timing = PointerTimingProfile.Load(BattleTracePathForWeapon(weapon), weapon);
            StartAudit(lastStage, outputPath, true, timing);
            Debug.Log($"已读取 {timing.Gestures.Length} 次{ControlWeaponName(weapon)}操作，开始战役测试。", this);
            return outputPath;
        }

        private sealed class PointerTimingProfile
        {
            public struct Gesture
            {
                public float Hold;
                public float GapAfter;
            }

            public Gesture[] Gestures { get; private set; }
            public float FirstTargetDelay { get; private set; }
            public float TypicalHold { get; private set; }
            public int Weapon { get; private set; }

            public static PointerTimingProfile Load(string path, int weapon)
            {
                BattleTrace trace = JsonUtility.FromJson<BattleTrace>(File.ReadAllText(path));
                if (trace == null || trace.version != 1 || trace.weapon != weapon || trace.frames == null)
                    throw new InvalidOperationException($"请先录制一局由{ControlWeaponName(weapon)}主控的第三关首波。");

                var gestures = new List<Gesture>();
                var gaps = new List<float>();
                float now = 0f;
                float start = -1f;
                float pressEnd = -1f;
                int pointer = NoPointer;
                foreach (TraceFrame frame in trace.frames)
                {
                    if (frame.clearPointer)
                        start = -1f;
                    if (frame.inputReady && frame.pointers != null)
                    {
                        foreach (TracePointer input in frame.pointers)
                        {
                            switch (input.action)
                            {
                                case TracePointerAction.Begin:
                                    pointer = input.pointer;
                                    start = now;
                                    break;
                                case TracePointerAction.End when start >= 0f && input.pointer == pointer:
                                    if (pressEnd >= 0f)
                                    {
                                        float gap = start - pressEnd;
                                        Gesture previous = gestures[gestures.Count - 1];
                                        previous.GapAfter = gap;
                                        gestures[gestures.Count - 1] = previous;
                                        gaps.Add(gap);
                                    }
                                    gestures.Add(new Gesture { Hold = now - start });
                                    pressEnd = now;
                                    start = -1f;
                                    break;
                                case TracePointerAction.Cancel:
                                    start = -1f;
                                    break;
                            }
                        }
                    }
                    now += frame.delta;
                }

                if (gaps.Count == 0)
                    throw new InvalidOperationException("录制中需要至少两次完整的按住和松手操作。");

                gaps.Sort();
                float median = gaps[gaps.Count / 2];
                var holdTimes = gestures.ConvertAll(gesture => gesture.Hold);
                holdTimes.Sort();
                Gesture last = gestures[gestures.Count - 1];
                last.GapAfter = median;
                gestures[gestures.Count - 1] = last;
                return new PointerTimingProfile
                {
                    Gestures = gestures.ToArray(), FirstTargetDelay = median,
                    TypicalHold = holdTimes[holdTimes.Count / 2], Weapon = weapon
                };
            }
        }

        private sealed partial class CampaignAudit
        {
            private readonly PointerTimingProfile timing;
            private int gestureIndex;
            private float nextPressAt;
            private float profilePressAt;
            private Vector2 pendingAim;
            private Vector2 firstLanding;
            private int quickShots;
            private int chargedShots;
            private int cooldownRejections;

            private string ProfileHeader => timing == null ? "" : "\tquick_shots\tcharged_shots\tcooldown_rejections\t" +
                (weapon == SniperWeapon ? "first_shot_direction" : "first_landing");
            private PointerTimingProfile.Gesture CurrentGesture => timing.Gestures[gestureIndex];
            private float ProfileMortarFlightTime
            {
                get
                {
                    bool holding = game.dragPointer == AuditPointer;
                    float remainingHold = CurrentGesture.Hold - (holding ? ticks * Step - profilePressAt : 0f);
                    float expectedCharge = (holding ? game.mortarAimHeld : 0f) + Mathf.Max(0f, remainingHold - game.mortarDelay);
                    return expectedCharge >= MortarChargeTime ? ManualMortarFlightTime : QuickMortarFlightTime;
                }
            }

            private void ResetProfileRoute()
            {
                gestureIndex = 0;
                quickShots = chargedShots = cooldownRejections = 0;
                ResetProfileGesture();
            }

            private void ResetProfileGesture() => nextPressAt = -1f;

            private void PlayProfilePointer()
            {
                float now = ticks * Step;
                if (game.dragPointer != AuditPointer)
                {
                    if (!hasTarget)
                    {
                        nextPressAt = -1f;
                        return;
                    }
                    if (nextPressAt < 0f)
                        nextPressAt = now + timing.FirstTargetDelay;
                    if (now + 0.0001f < nextPressAt)
                        return;
                    // A new mortar charge requires a loaded shell in the current input rules.
                    if (weapon == MortarWeapon && game.mortarDelay > 0f)
                        return;

                    pendingAim = target;
                    if (weapon == SniperWeapon)
                    {
                        Vector2 deck = game.sniperDeck.bounds.center;
                        Press(game.arenaCamera.WorldToScreenPoint(deck + (Vector2)game.impactCameraOffset));
                    }
                    else
                        Press(ArenaScreen(pendingAim));
                    profilePressAt = now;
                    return;
                }

                if (hasTarget && (weapon == SniperWeapon || game.CanAimManualMortar(target)))
                    pendingAim = target;
                Vector2 cursor = ArenaScreen(pendingAim);
                game.MoveWeaponDrag(cursor);
                float held = now - profilePressAt + 0.0001f;
                if (held < CurrentGesture.Hold &&
                    !(tactical && weapon == SniperWeapon && held >= timing.TypicalHold && HasCleanSniperShot()))
                    return;

                bool reloading = weapon == SniperWeapon ? game.sniperCooldown > 0f : game.mortarDelay > MortarInputBuffer;
                if (reloading)
                    cooldownRejections++;
                game.EndWeaponDrag(cursor, false);

                nextPressAt = now + CurrentGesture.GapAfter;
                gestureIndex = (gestureIndex + 1) % timing.Gestures.Length;
                reactionClock = 0f;
            }

            private bool HasCleanSniperShot()
            {
                if (!game.sniperAiming || game.sniperHeld < game.SniperAimDuration || !game.TrySniperDirection(out Vector2 direction))
                    return false;

                int hits = 0;
                foreach (Enemy enemy in game.enemies)
                {
                    if (enemy.Health <= 0f || !game.TrySniperIntersection(enemy, game.SniperPivot, direction, SniperRange,
                        out _, SniperFullChargeMargin))
                        continue;
                    if (enemy.Type is EnemyType.Boss or EnemyType.Colossus or EnemyType.BuildCarrier || ++hits >= 3)
                        return true;
                }
                return false;
            }

            public void CountProfilePointerShot(int firedWeapon, Vector2 landing, bool charged)
            {
                if (timing == null || timing.Weapon != firedWeapon)
                    return;
                if (attacks == 0)
                    firstLanding = landing;
                attacks++;
                if (compareSkill && firedWeapon == MortarWeapon && game.activeBuildCarrier != null)
                {
                    carrierWindowShots++;
                    carrierHealthRemaining = game.activeBuildCarrier.Health;
                }
                if (charged)
                    chargedShots++;
                else
                    quickShots++;
            }

            private string ProfileReportColumns()
            {
                if (timing == null)
                    return "";

                string landing = attacks == 0 ? "" : firstLanding.x.ToString("0.00", Invariant) + "," +
                    firstLanding.y.ToString("0.00", Invariant);
                return "\t" + string.Join("\t", quickShots.ToString(Invariant), chargedShots.ToString(Invariant),
                    cooldownRejections.ToString(Invariant), landing);
            }
        }
    }
}
#endif
