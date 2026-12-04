#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const string ReplayMenu = "Tools/边界防线/操作回放/";
        private const int TraceStage = 2;
        private static string BattleTracePath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/stage-3-input-trace.json"));

        private static string BattleTracePathForWeapon(int weapon) => weapon switch
        {
            PrecisionCannon => Path.ChangeExtension(BattleTracePath, "cannon.json"),
            SniperWeapon => Path.ChangeExtension(BattleTracePath, "sniper.json"),
            _ => BattleTracePath
        };
        private bool battleCaptureArmed;
        private BattleTrace battleCapture;
        private TraceFrame captureFrame;
        private BattleTrace battleReplay;
        private int replayFrameIndex;
        private int traceShots;
        private Progress progressBeforeReplay;
        private Random.State randomBeforeReplay;
        private int stageBeforeReplay;
        private int chapterBeforeReplay;
        private int weaponBeforeReplay;

        private enum TracePointerAction { Begin, Move, End, Cancel }

        [Serializable]
        private struct TracePointer
        {
            public TracePointerAction action;
            public int pointer;
            public Vector2 position;
        }

        [Serializable]
        private sealed class TraceFrame
        {
            public float delta;
            public float horizontal;
            public float cannonX;
            public bool inputReady;
            public bool clearPointer;
            public List<TracePointer> pointers;
        }

        [Serializable]
        private struct TraceOutcome
        {
            public int shots;
            public int kills;
            public int wave;
            public float integrity;
            public float elapsed;
            public RunState state;
        }

        [Serializable]
        private sealed class BattleTrace
        {
            public int version = 1;
            public int stage;
            public int weapon;
            public Progress progress;
            public Random.State random;
            public List<TraceFrame> frames = new();
            public TraceOutcome outcome;
        }

        [MenuItem(ReplayMenu + "准备录制第3关首波")]
        private static void ArmReplayMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game == null || !game.ArmBattleCapture())
                Debug.LogWarning("请在 Unity Play Mode 的备战界面解锁第 3 关后准备录制。");
        }

        [MenuItem(ReplayMenu + "准备录制直射炮首波")]
        private static void ArmCannonReplayMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game == null || !game.ArmBattleCapture())
            {
                Debug.LogWarning("请在 Unity Play Mode 的备战界面解锁第 3 关后准备录制。");
                return;
            }

            game.SelectControlWeapon(PrecisionCannon);
        }

        [MenuItem(ReplayMenu + "停止录制")]
        private static void StopReplayCaptureMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game != null)
                game.SaveBattleCapture();
        }

        [MenuItem(ReplayMenu + "回放最近一次录制")]
        private static void PlayReplayMenu()
        {
            DefensePrototype game = FindObjectOfType<DefensePrototype>();
            if (game == null)
                return;
            try
            {
                string latestPath = BattleTracePath;
                DateTime latestTime = File.GetLastWriteTimeUtc(latestPath);
                for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
                {
                    string path = BattleTracePathForWeapon(weapon);
                    DateTime time = File.GetLastWriteTimeUtc(path);
                    if (time <= latestTime)
                        continue;
                    latestPath = path;
                    latestTime = time;
                }
                game.StartBattleReplay(latestPath);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"无法开始回放。{error.Message}", game);
            }
        }

        private bool ArmBattleCapture()
        {
            if (!Application.isPlaying || state != RunState.Ready || UnlockedStage < TraceStage ||
                campaignAudit != null || battleReplay != null || battleCapture != null)
                return false;

            if (battleCaptureArmed && stageIndex == TraceStage)
                return true;

            stageIndex = TraceStage;
            chapterIndex = TraceStage / ChapterSize;
            ReturnToBase();
            battleCaptureArmed = true;
            Debug.Log("第 3 关已准备录制。选择主控并开始战斗，首波结束后会自动保存。", this);
            return true;
        }

        private void BeginBattleCaptureIfArmed()
        {
            if (!battleCaptureArmed || state != RunState.Ready)
                return;
            battleCaptureArmed = false;
            if (stageIndex != TraceStage)
                return;

            battleCapture = new BattleTrace
            {
                stage = stageIndex,
                weapon = requestedWeapon,
                progress = JsonUtility.FromJson<Progress>(JsonUtility.ToJson(progress)),
                random = Random.state
            };
            traceShots = 0;
            Debug.Log($"已开始录制第 3 关首波。主控 {ControlWeaponName(requestedWeapon)}。", this);
        }

        private void BeginTraceFrame(float delta)
        {
            if (battleCapture == null || delta <= 0f)
                return;

            captureFrame = new TraceFrame { delta = delta };
            battleCapture.frames.Add(captureFrame);
        }

        private void EndTraceFrame()
        {
            if (captureFrame == null)
                return;

            if (battleCapture.weapon == PrecisionCannon)
                captureFrame.cannonX = WeaponPosition(PrecisionCannon);
            captureFrame = null;
            battleCapture.outcome = BattleTraceOutcome();
            if (state != RunState.Fighting)
                SaveBattleCapture();
        }

        private void CapturePointer(TracePointerAction action, int pointer, Vector2 position)
        {
            if (captureFrame == null)
                return;

            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            if (viewport.width <= 0f || viewport.height <= 0f)
                return;
            float bottom = Screen.height - viewport.yMax;
            captureFrame.pointers ??= new List<TracePointer>(1);
            captureFrame.pointers.Add(new TracePointer
            {
                action = action,
                pointer = pointer,
                position = new Vector2((position.x - viewport.x) / viewport.width, (position.y - bottom) / viewport.height)
            });
        }

        private void CountTraceShot(int weapon)
        {
            if ((battleCapture != null || battleReplay != null) && selectedWeapon == weapon)
                traceShots++;
        }

        private TraceOutcome BattleTraceOutcome() => new TraceOutcome
        {
            shots = traceShots,
            kills = kills,
            wave = Wave,
            integrity = integrity,
            elapsed = elapsed,
            state = state
        };

        private void SaveBattleCapture(string path = null)
        {
            battleCaptureArmed = false;
            if (battleCapture == null)
                return;

            BattleTrace saved = battleCapture;
            battleCapture = null;
            captureFrame = null;
            if (saved.frames.Count == 0)
                return;

            try
            {
                path ??= BattleTracePathForWeapon(saved.weapon);
                File.WriteAllText(path, JsonUtility.ToJson(saved));
                Debug.Log($"第 3 关操作已保存。{saved.frames.Count} 帧，{saved.outcome.shots} 次开火。{path}", this);
            }
            catch (IOException error)
            {
                Debug.LogError($"写入战斗录制失败。{error.Message}", this);
            }
        }

        private void StartBattleReplay(string path)
        {
            if (!Application.isPlaying || state != RunState.Ready || campaignAudit != null || battleReplay != null || battleCapture != null ||
                rewardAd != RewardAd.None)
                throw new InvalidOperationException("请先结束当前录制或测试，并返回备战界面。");
            BattleTrace trace = JsonUtility.FromJson<BattleTrace>(File.ReadAllText(path));
            if (trace == null || trace.version != 1 || trace.stage != TraceStage || trace.weapon < 0 ||
                trace.weapon > SniperWeapon || trace.progress?.stageBuilds?.Length != Stages.Length ||
                trace.progress.stageBuildWeapons?.Length != Stages.Length || trace.frames == null || trace.frames.Count == 0)
                throw new InvalidDataException("录制文件不完整或版本不匹配。");

            battleCaptureArmed = false;
            progressBeforeReplay = progress;
            randomBeforeReplay = Random.state;
            stageBeforeReplay = stageIndex;
            chapterBeforeReplay = chapterIndex;
            weaponBeforeReplay = requestedWeapon;
            battleReplay = trace;
            replayFrameIndex = traceShots = 0;
            progress = trace.progress;
            Random.state = trace.random;
            stageIndex = trace.stage;
            chapterIndex = stageIndex / ChapterSize;
            requestedWeapon = trace.weapon;
            state = RunState.Ready;
            ResetRun();
        }

        private void AdvanceBattleReplay()
        {
            if (replayFrameIndex >= battleReplay.frames.Count || state != RunState.Fighting)
            {
                FinishBattleReplay();
                return;
            }

            TraceFrame frame = battleReplay.frames[replayFrameIndex++];
            if (frame.inputReady && FormationReady)
            {
                float before = WeaponPosition(selectedWeapon);
                ApplyHorizontalWeaponInput(frame.horizontal, frame.delta);
                if (frame.pointers != null)
                {
                    Rect viewport = PortraitViewport(Screen.width, Screen.height);
                    float bottom = Screen.height - viewport.yMax;
                    foreach (TracePointer input in frame.pointers)
                    {
                        var point = new Vector2(viewport.x + input.position.x * viewport.width,
                            bottom + input.position.y * viewport.height);
                        switch (input.action)
                        {
                            case TracePointerAction.Begin: BeginWeaponDrag(input.pointer, point); break;
                            case TracePointerAction.Move: MoveWeaponDrag(point); break;
                            case TracePointerAction.End: EndWeaponDrag(point, false); break;
                            case TracePointerAction.Cancel: EndWeaponDrag(point, true); break;
                        }
                    }
                }
                if (frame.clearPointer)
                    dragPointer = NoPointer;
                AdvanceWeaponGesture(before, frame.delta);
            }
            AdvanceRun(frame.delta);
            UpdateHoverFields(frame.delta);
            UpdateHudMotion(frame.delta);
        }

        private TraceOutcome lastReplayOutcome;
        private bool lastReplayMatched;

        private void FinishBattleReplay()
        {
            TraceOutcome expected = battleReplay.outcome;
            TraceOutcome actual = BattleTraceOutcome();
            lastReplayOutcome = actual;
            lastReplayMatched = replayFrameIndex == battleReplay.frames.Count &&
                expected.shots == actual.shots && expected.kills == actual.kills && expected.wave == actual.wave &&
                expected.state == actual.state && Mathf.Abs(expected.integrity - actual.integrity) < 0.05f &&
                Mathf.Abs(expected.elapsed - actual.elapsed) < 0.02f;
            string summary = $"开火 {expected.shots}/{actual.shots}，击倒 {expected.kills}/{actual.kills}，" +
                $"防线 {expected.integrity:0.0}/{actual.integrity:0.0}";
            Debug.Log($"回放{(lastReplayMatched ? "一致" : "有差异")}。录制值/回放值。{summary}", this);
            progress = progressBeforeReplay;
            stageIndex = stageBeforeReplay;
            chapterIndex = chapterBeforeReplay;
            requestedWeapon = weaponBeforeReplay;
            state = RunState.Ready;
            ResetRun();
            state = RunState.Ready;
            Random.state = randomBeforeReplay;
            battleReplay = null;
        }
    }
}
#endif
