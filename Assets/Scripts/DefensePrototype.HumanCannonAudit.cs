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
        [MenuItem(ReplayMenu + "用真人节奏测试直射炮（30关）")]
        private static void StartCannonTimingAuditMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game == null)
            {
                Debug.LogWarning("进入 Play Mode 后再开始真人节奏测试。");
                return;
            }

            try
            {
                string report = Path.Combine(Application.dataPath, "../Library/cannon-human-audit.tsv");
                game.StartHumanCannonAudit(Stages.Length, Path.GetFullPath(report));
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or ArgumentException)
            {
                Debug.LogWarning(error.Message, game);
            }
        }

        private string StartHumanCannonAudit(int lastStage, string outputPath)
        {
            CannonTimingProfile profile = CannonTimingProfile.Load(BattleTracePathForWeapon(PrecisionCannon));
            StartAudit(lastStage, outputPath, true, null, profile);
            Debug.Log($"已从直射炮实战读取 {profile.Windows.Length} 段横移和停留节奏，开始战役测试。", this);
            return outputPath;
        }

        private sealed class CannonTimingProfile
        {
            public const float SampleInterval = 0.12f;
            private const float MovementThreshold = 0.20f;
            public (float Duration, float Speed)[] Windows { get; private set; }

            public static CannonTimingProfile Load(string path)
            {
                BattleTrace trace = JsonUtility.FromJson<BattleTrace>(File.ReadAllText(path));
                if (trace == null || trace.version != 1 || trace.weapon != PrecisionCannon || trace.frames == null)
                    throw new InvalidOperationException("请先录制一局由直射炮主控的第三关首波。");

                var windows = new List<(float Duration, float Speed)>();
                float seconds = 0f;
                float lastX = 0f;
                bool initialized = false;
                bool observedMovement = false;
                foreach (TraceFrame frame in trace.frames)
                {
                    if (!frame.inputReady)
                        continue;
                    if (!initialized)
                    {
                        lastX = frame.cannonX;
                        initialized = true;
                        continue;
                    }

                    seconds += frame.delta;
                    if (seconds < SampleInterval)
                        continue;
                    float speed = Mathf.Abs(frame.cannonX - lastX) / seconds;
                    bool moving = speed >= MovementThreshold;
                    windows.Add((seconds, moving ? speed : 0f));
                    observedMovement |= moving;
                    lastX = frame.cannonX;
                    seconds = 0f;
                }

                if (!observedMovement)
                    throw new InvalidOperationException("录制里没有可用于匹配的直射炮横移操作。");

                return new CannonTimingProfile { Windows = windows.ToArray() };
            }
        }

        private sealed partial class CampaignAudit
        {
            private readonly CannonTimingProfile cannonTiming;
            private int cannonWindow;
            private float cannonWindowElapsed;
            private float cannonTravel;
            private int cannonPrecisionShots;

            private string CannonProfileHeader => cannonTiming == null ? "" : "\ttravel_world_units\tprecision_shots";

            private void ResetCannonProfile()
            {
                cannonWindow = cannonPrecisionShots = 0;
                cannonWindowElapsed = cannonTravel = 0f;
            }

            private float AdvanceCannonTiming()
            {
                float speed = cannonTiming.Windows[cannonWindow].Speed;
                cannonWindowElapsed += Step;
                if (cannonWindowElapsed >= cannonTiming.Windows[cannonWindow].Duration)
                {
                    cannonWindowElapsed -= cannonTiming.Windows[cannonWindow].Duration;
                    cannonWindow = (cannonWindow + 1) % cannonTiming.Windows.Length;
                }
                return speed;
            }

            public void CountProfileCannonShot(bool precision)
            {
                if (cannonTiming == null)
                    return;
                attacks++;
                if (precision)
                    cannonPrecisionShots++;
            }

            private string CannonReportColumns() => cannonTiming == null ? "" :
                "\t" + cannonTravel.ToString("0.0", Invariant) + "\t" + cannonPrecisionShots.ToString(Invariant);
        }
    }
}
#endif
