using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private enum PanelSkin { List, Hud, Action, Overlay, Secondary, Disabled }
        private const PanelSkin listPanelSkin = PanelSkin.List;
        private const PanelSkin hudPanelSkin = PanelSkin.Hud;
        private const PanelSkin actionPanelSkin = PanelSkin.Action;
        private const PanelSkin overlayPanelSkin = PanelSkin.Overlay;
        private Texture2D[] upgradeIcons;
        private Texture2D salvageIcon;
        private RenderTexture[] upgradePaletteViews;
        private Texture2D[] weaponShowcaseArt;
        private Texture2D sniperShowcaseDeck;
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

            if (state == RunState.Fighting && hudWave != Wave && FormationReady)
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
                Fill(new Rect(area.x, area.y + 5f, area.width, area.height), Vibe20.Ink);
                Fill(face, held ? Vibe20.Orange : Vibe20.Gold);
                Fill(new Rect(face.x, face.y, face.width, 3f), Vibe20.Yellow);
                float sweep = Mathf.Repeat(Time.unscaledTime * 0.34f, 1f) * (face.width + 82f) - 82f;
                float sweepStart = Mathf.Max(0f, sweep);
                float sweepEnd = Mathf.Min(face.width, sweep + 24f);
                if (sweepEnd > sweepStart)
                    Fill(new Rect(face.x + sweepStart, face.y + 5f, sweepEnd - sweepStart, face.height - 10f),
                        WithOpacity(Vibe20.Ivory, 0.12f));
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
            salvageIcon = CreateSalvageIcon();
            preparationPortrait = LoadComponent("PreparationPortrait");
            beaconLoopSheets = Resources.LoadAll<Texture2D>("DefenseUI/BeaconLoop");
            System.Array.Sort(beaconLoopSheets, (left, right) => string.CompareOrdinal(left.name, right.name));
            PrepareInterfacePalette();
            upgradeIcons = new[]
            {
                LoadComponent("UpgradePower"), LoadComponent("UpgradeRate"), LoadComponent("UpgradeTwin"),
                LoadComponent("UpgradeBlast"), LoadComponent("UpgradeChill"), LoadComponent("UpgradeRepair")
            };
            if (interfacePalette != null)
                upgradePaletteViews = new RenderTexture[upgradeIcons.Length];
            weaponShowcaseArt = new[]
            {
                Resources.Load<Texture2D>("DefenseArena/CannonAim/Aim_07"),
                Resources.Load<Texture2D>("DefenseArena/MortarAim/Aim_07"),
                Resources.Load<Texture2D>("DefenseArena/TrackedSniperScout")
            };
            sniperShowcaseDeck = Resources.Load<Texture2D>("DefenseArena/TrackedSniperDeck");
            weaponShowcaseTitle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter };
        }

        private static Texture2D CreateSalvageIcon()
        {
            const int size = 64;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Salvage hex nut",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f);
                float rim = Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.x) * 0.5f + Mathf.Abs(point.y) * 0.866f);
                if (rim > 0.82f)
                    continue;

                float bore = point.sqrMagnitude;
                bool lit = point.y > point.x * 0.35f;
                pixels[y * size + x] = rim > 0.76f || bore < 0.081f ? Vibe20.Ink :
                    bore < 0.168f ? lit ? Vibe20.Rust : Vibe20.Sand :
                    rim > 0.60f ? lit ? Vibe20.Ivory : Vibe20.Rust : Vibe20.Gold;
            }
            icon.SetPixels32(pixels);
            icon.Apply(false, true);
            return icon;
        }

        private void DrawSalvageAmount(Rect area, string label, int amount, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            const float iconSize = 25f;
            const float gap = 5f;
            string value = amount.ToString();
            float labelWidth = style.CalcSize(new GUIContent(label)).x;
            float valueWidth = style.CalcSize(new GUIContent(value)).x;
            float width = labelWidth + valueWidth + iconSize + gap * 2f;
            float x = area.center.x - width * 0.5f;

            GUI.Label(new Rect(x, area.y, labelWidth, area.height), label, style);
            x += labelWidth + gap;
            GUI.DrawTexture(new Rect(x, area.center.y - iconSize * 0.5f, iconSize, iconSize), salvageIcon);
            GUI.Label(new Rect(x + iconSize + gap, area.y, valueWidth, area.height), value, style);
        }

        private void DrawWeaponReveal()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float enter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(weaponRevealAge / 0.27f));
            float leave = Mathf.Clamp01((WeaponRevealTime - weaponRevealAge) / 0.20f);
            float opacity = enter * leave;
            Color accent = WeaponAccent[deployingWeapon];
            Fill(new Rect(0, 0, LayoutWidth, LayoutHeight), WithOpacity(Vibe20.Ink, 0.84f * opacity));
            Color panel = WithOpacity(Vibe20.Steel, 0.95f * opacity);
            Fill(new Rect(48, 326, 444, 514), panel);
            accent.a = opacity * (0.57f + 0.40f * Mathf.Exp(-Mathf.Pow((weaponRevealAge - 0.25f) * 6f, 2f)));
            Fill(new Rect(48, 326, 444, 3), accent);
            Fill(new Rect(48, 837, 444, 3), accent);
            float beamY = 417f + Mathf.Clamp01(weaponRevealAge / 1.11f) * 269f;
            Fill(new Rect(57, beamY, 426, 3), new Color(accent.r, accent.g, accent.b, 0.46f * opacity));

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.Label(new Rect(80, 346, 380, 42), "即将部署", buttonStyle);
            float artSize = Mathf.Lerp(230f, 305f, enter);
            const float artCenterY = 539f;
            Texture2D source = weaponShowcaseArt[deployingWeapon];
            Texture art = deployingWeapon == SniperWeapon ? PaintedWeaponPreview(source, deployingWeapon) : source;
            if (deployingWeapon == SniperWeapon && sniperShowcaseDeck != null)
                GUI.DrawTexture(new Rect((LayoutWidth - artSize * 0.57f) * 0.5f, artCenterY + artSize * 0.28f,
                    artSize * 0.57f, artSize * 0.30f), PaintedWeaponPreview(sniperShowcaseDeck, SniperWeapon),
                    ScaleMode.ScaleToFit, true);
            if (art != null)
                GUI.DrawTexture(new Rect((LayoutWidth - artSize) * 0.5f, artCenterY - artSize * 0.5f, artSize, artSize),
                    art, ScaleMode.ScaleToFit, true);
            string name = ControlWeaponName(deployingWeapon);
            string hint = deployingWeapon == PrecisionCannon ? "横移对线，优先截击快怪" : deployingWeapon == MortarWeapon ?
                "预判兽群落点，轰炸成团目标" : "按住蓄力，松手贯穿一线";
            GUI.Label(new Rect(80, 722, 380, 64), name, weaponShowcaseTitle);
            GUI.Label(new Rect(75, 789, 390, 40), hint, buttonStyle);
            GUI.color = previous;
        }

        private static Texture2D LoadComponent(string name)
        {
            return Resources.Load<Texture2D>("DefenseUI/Components/" + name);
        }

        private void DrawUpgradeIcon(Rect rect, Upgrade upgrade)
        {
            Upgrade art = upgrade;
            if (upgrade == Upgrade.RepairGate)
                art = Upgrade.Mortar;
            else if (upgrade > Upgrade.Mortar)
            {
                int weapon = UpgradeWeapon(upgrade);
                art = weapon == MortarWeapon ? Upgrade.Blast : weapon == SniperWeapon ? Upgrade.Twin : Upgrade.Power;
            }
            int index = (int)art;
            Texture icon = upgradeIcons[index];
            if (icon != null && upgradePaletteViews != null && Event.current.type == EventType.Repaint)
            {
                RenderTexture themed = upgradePaletteViews[index];
                if (themed == null)
                {
                    themed = new RenderTexture(Mathf.Min(128, icon.width), Mathf.Min(128, icon.height),
                        0, RenderTextureFormat.ARGB32);
                    upgradePaletteViews[index] = themed;
                }
                if (!themed.IsCreated())
                    RecolorInterfaceArt(icon, themed, new Rect(0f, 0f, 1f, 1f));
                icon = themed;
            }
            if (icon != null)
                GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
        }

        private static Color WithOpacity(Color color, float opacity)
        {
            color.a = opacity;
            return color;
        }

        private static void DrawPanelSkin(Rect rect, PanelSkin skin)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Color panel = skin switch
            {
                PanelSkin.Action => Vibe20.Navy,
                PanelSkin.Disabled => Vibe20.Ink,
                _ => Vibe20.Steel
            };
            Color border = skin == PanelSkin.Disabled ? Vibe20.Steel : Vibe20.Slate;
            Fill(new Rect(rect.x + 2, rect.y + 4, rect.width, rect.height), Vibe20.Ink);
            Fill(rect, panel);
            Fill(new Rect(rect.x, rect.y, rect.width, 1f), border);
            if (skin is PanelSkin.Action or PanelSkin.Secondary or PanelSkin.Hud)
            {
                Color accent = skin == PanelSkin.Secondary ? Vibe20.Gold : Vibe20.Cyan;
                Fill(new Rect(rect.x, rect.y + 5f, 3f, rect.height - 10f), accent);
            }
        }
    }
}
