using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private enum PanelSkin { List, Hud, Action, Overlay }
        private const PanelSkin listPanelSkin = PanelSkin.List;
        private const PanelSkin hudPanelSkin = PanelSkin.Hud;
        private const PanelSkin actionPanelSkin = PanelSkin.Action;
        private const PanelSkin overlayPanelSkin = PanelSkin.Overlay;
        private Texture2D[] upgradeIcons;
        private Texture2D[] weaponShowcaseArt;
        private GUIStyle weaponShowcaseTitle;
        private float hudIntegrity;
        private float hudWaveProgress;
        private float waveBannerTime;
        private int hudWave;

        private void ResetHudMotion()
        {
            hudIntegrity = 1f;
            hudWaveProgress = 0f;
            hudWave = 0;
            waveBannerTime = 0f;
        }

        private void UpdateHudMotion(float delta)
        {
            if (state == RunState.Ready)
                return;

            if (state == RunState.Fighting && hudWave != Wave)
            {
                hudWave = Wave;
                hudWaveProgress = 0f;
                waveBannerTime = 1.35f;
            }
            waveBannerTime = Mathf.Max(0f, waveBannerTime - delta);
            float easing = 1f - Mathf.Exp(-12f * delta);
            hudIntegrity = Mathf.Lerp(hudIntegrity, integrity / MaxIntegrity, easing);
            hudWaveProgress = Mathf.Lerp(hudWaveProgress, 1f - WaveTimeLeft / WaveDuration, easing);
        }

        private void DrawPrimaryAction(Rect area, string label, System.Action action)
        {
            bool held = GUI.enabled && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Rect face = area;
            if (held)
                face.y += 3f;
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(area.x, area.y + 5f, area.width, area.height), new Color32(7, 16, 34, 220));
                Fill(face, held ? new Color32(226, 152, 62, 255) : new Color32(255, 184, 74, 255));
                Fill(new Rect(face.x, face.y, face.width, 3f), new Color32(255, 232, 150, 255));
                float sweep = Mathf.Repeat(Time.unscaledTime * 0.34f, 1f) * (face.width + 82f) - 82f;
                float sweepStart = Mathf.Max(0f, sweep);
                float sweepEnd = Mathf.Min(face.width, sweep + 24f);
                if (sweepEnd > sweepStart)
                    Fill(new Rect(face.x + sweepStart, face.y + 5f, sweepEnd - sweepStart, face.height - 10f),
                        new Color(1f, 1f, 0.9f, 0.12f));
            }
            if (GUI.Button(area, GUIContent.none, GUIStyle.none))
            {
                PlayUiSound(UiSound.Click);
                action();
            }
            GUI.Label(face, label, primaryButtonStyle);
        }

        private void InitializePanelSkins()
        {
            preparationPortrait = LoadComponent("PreparationPortrait");
            beaconLoopSheets = Resources.LoadAll<Texture2D>("DefenseUI/BeaconLoop");
            System.Array.Sort(beaconLoopSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
            upgradeIcons = new[]
            {
                LoadComponent("UpgradePower"), LoadComponent("UpgradeRate"), LoadComponent("UpgradeTwin"),
                LoadComponent("UpgradeBlast"), LoadComponent("UpgradeChill"), LoadComponent("UpgradeRepair")
            };
            weaponShowcaseArt = new[]
            {
                Resources.Load<Texture2D>("DefenseArena/HeavyCannonShowcase"),
                Resources.Load<Texture2D>("DefenseArena/MobileMortar"),
                Resources.Load<Texture2D>("DefenseArena/TrackedSniperShowcase")
            };
            weaponShowcaseTitle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter };
        }

        private void DrawWeaponReveal()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float enter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(weaponRevealAge / 0.27f));
            float leave = Mathf.Clamp01((WeaponRevealTime - weaponRevealAge) / 0.20f);
            float opacity = enter * leave;
            Color accent = deployingWeapon == PrecisionCannon ? Mint : deployingWeapon == MortarWeapon ? Amber : Violet;
            Fill(new Rect(0, 0, LayoutWidth, LayoutHeight), new Color(0.025f, 0.044f, 0.10f, 0.84f * opacity));
            Color panel = new Color(0.055f, 0.103f, 0.20f, 0.95f * opacity);
            Fill(new Rect(48, 326, 444, 514), panel);
            accent.a = opacity * (0.57f + 0.40f * Mathf.Exp(-Mathf.Pow((weaponRevealAge - 0.25f) * 6f, 2f)));
            Fill(new Rect(48, 326, 444, 3), accent);
            Fill(new Rect(48, 837, 444, 3), accent);
            float beamY = 417f + Mathf.Clamp01(weaponRevealAge / 1.11f) * 269f;
            Fill(new Rect(57, beamY, 426, 3), new Color(accent.r, accent.g, accent.b, 0.46f * opacity));

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.Label(new Rect(80, 346, 380, 42), "即将部署", buttonStyle);
            Texture2D[] frames = weaponRevealFrames[deployingWeapon];
            float artSize = frames.Length > 0 ? 328f : Mathf.Lerp(230f, 305f, enter);
            int frame = Mathf.Min(Mathf.FloorToInt(weaponRevealAge * frames.Length / 1.5f), frames.Length - 1);
            Texture2D source = frame >= 0 ? frames[frame] : weaponShowcaseArt[deployingWeapon];
            Texture art = (deployingWeapon == PrecisionCannon && frame >= 0) || deployingWeapon == SniperWeapon
                ? source
                : PaintedWeaponPreview(source, deployingWeapon);
            if (art != null)
                GUI.DrawTexture(new Rect((LayoutWidth - artSize) * 0.5f, 554f - artSize * 0.5f, artSize, artSize),
                    art, ScaleMode.ScaleToFit, true);
            string name = deployingWeapon == PrecisionCannon ? "直射重炮" : deployingWeapon == MortarWeapon ? "范围迫击炮" : "狙击手";
            string hint = deployingWeapon == PrecisionCannon ? "对准前方直射，命中产生爆炸余波" : deployingWeapon == MortarWeapon ?
                "抛射范围打击，克制奔袭怪" : "拖底座横移 · 按住瞄准，松手开火";
            GUI.Label(new Rect(80, 716, 380, 58), name, weaponShowcaseTitle);
            GUI.Label(new Rect(75, 782, 390, 38), hint, buttonStyle);
            GUI.color = previous;
        }

        private static Texture2D LoadComponent(string name)
        {
            return Resources.Load<Texture2D>("DefenseUI/Components/" + name);
        }

        private void DrawUpgradeIcon(Rect rect, Upgrade upgrade)
        {
            Texture2D icon = upgradeIcons[(int)upgrade];
            if (icon != null)
                GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
        }

        private static void DrawPanelSkin(Rect rect, PanelSkin skin, Color tint)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Color navy = new Color32(17, 33, 66, 255);
            Color panel = skin == PanelSkin.Action ? new Color32(33, 81, 142, 255) :
                skin == PanelSkin.Hud ? new Color32(22, 47, 89, 244) :
                skin == PanelSkin.Overlay ? new Color32(17, 36, 71, 255) : new Color32(23, 43, 77, 244);

            Fill(new Rect(rect.x + 2, rect.y + 4, rect.width, rect.height), navy);
            Fill(rect, panel * tint);
            Fill(new Rect(rect.x, rect.y, rect.width, 1f), new Color32(99, 136, 183, 180) * tint);
            if (skin == PanelSkin.Action)
                Fill(new Rect(rect.x, rect.y + 5f, 3f, rect.height - 10f), new Color32(255, 192, 100, 255) * tint);
            else if (skin == PanelSkin.Hud)
                Fill(new Rect(rect.x, rect.y + 6f, 3f, rect.height - 12f), new Color32(104, 210, 222, 205) * tint);
        }
    }
}
