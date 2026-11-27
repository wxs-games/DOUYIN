using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float LayoutWidth = 540f;
        private const float LayoutHeight = 1170f;
        private const float ContentHeight = 960f;
        private const float ContentTop = (LayoutHeight - ContentHeight) * 0.5f;
        private const float PortraitCameraSize = 6.825f;
        private const float BattleHudBottom = 193f;
        private GUIStyle captionStyle;
        private GUIStyle statusStyle;
        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private GUIStyle primaryButtonStyle;
        private bool choosingStage;

        private void CreateArena()
        {
            if (arenaCamera != null && gate != null && barrel != null && spawnBand != null && square != null && circle != null)
            {
                FitCamera();
                return;
            }

            ownsSprites = true;
            GameObject cameraObject = new GameObject("Battle Camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
            arenaCamera = cameraObject.AddComponent<Camera>();
            arenaCamera.orthographic = true;
            arenaCamera.clearFlags = CameraClearFlags.SolidColor;
            arenaCamera.backgroundColor = Ink;
            FitCamera();

            square = MakeSprite(false);
            circle = MakeSprite(true);
            Shape("Field", square, new Vector2(0f, 0.62f), new Vector2(5.7f, 8.35f), Steel, 0);
            for (int i = -2; i <= 2; i++)
                Shape("Lane marker", square, new Vector2(i * 0.95f, 0.65f), new Vector2(0.018f, 8.05f),
                    new Color32(57, 74, 84, 255), 1);
            for (int i = -3; i <= 4; i++)
                Shape("Range marker", square, new Vector2(0f, i), new Vector2(5.62f, 0.012f),
                    new Color32(57, 74, 84, 255), 1);

            gate = Shape("Gate", square, new Vector2(0f, DefaultGateY), new Vector2(5.7f, 0.56f), Mint, 2).transform;
            for (int i = -5; i <= 5; i++)
                Shape("Gate segment", square, new Vector2(i * 0.51f, DefaultGateY), new Vector2(0.46f, 0.08f), Steel, 3).transform.SetParent(gate, true);

            Shape("Turret base", circle, DefaultShotOrigin, new Vector2(1.30f, 1.30f), Mint, 6);
            barrel = Shape("Turret barrel pivot", square, DefaultShotOrigin, Vector2.one, Color.white, 7);
            barrel.enabled = false;
            SpriteRenderer muzzle = Shape("Barrel", square, Vector2.zero, new Vector2(0.27f, 0.98f), Color.white, 7);
            muzzle.transform.SetParent(barrel.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.39f, 0f);

            spawnBand = new GameObject("Enemy Spawn Band").transform;
            spawnBand.SetParent(transform, false);
            spawnBand.localPosition = new Vector3(0f, 4.55f, 0f);
            spawnBand.localScale = new Vector3(5.34f, 1f, 1f);
        }

        private void FitCamera()
        {
            lastScreenWidth = Mathf.Max(1, Screen.width);
            lastScreenHeight = Mathf.Max(1, Screen.height);
            Rect viewport = PortraitViewport(lastScreenWidth, lastScreenHeight);
            arenaCamera.orthographicSize = PortraitCameraSize;
            arenaCamera.rect = new Rect(viewport.x / lastScreenWidth, viewport.y / lastScreenHeight,
                viewport.width / lastScreenWidth, viewport.height / lastScreenHeight);
        }

        private static Rect PortraitViewport(float width, float height)
        {
            float scale = Mathf.Min(width / LayoutWidth, height / LayoutHeight);
            float contentWidth = LayoutWidth * scale;
            float contentHeight = LayoutHeight * scale;
            return new Rect((width - contentWidth) * 0.5f, (height - contentHeight) * 0.5f, contentWidth, contentHeight);
        }

        private static Sprite MakeSprite(bool round)
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
                    byte alpha = round ? (byte)(255f * Mathf.Clamp01(size / 2f - distance)) : (byte)255;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private SpriteRenderer Shape(string objectName, Sprite sprite, Vector2 position, Vector2 size, Color color, int order)
        {
            GameObject shape = new GameObject(objectName);
            shape.transform.SetParent(transform, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = shape.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void OnDrawGizmos()
        {
            if (spawnBand == null)
                return;

            Gizmos.color = Amber;
            Gizmos.DrawLine(spawnBand.TransformPoint(Vector3.left * 0.5f), spawnBand.TransformPoint(Vector3.right * 0.5f));
        }

        private void OnDestroy()
        {
            ReleaseDouyinAd();
            ReleaseVehiclePaint();
            if (supportLiftMaterial != null)
                Destroy(supportLiftMaterial);
            if (sniperReticleArt != null)
            {
                Destroy(sniperReticleArt.texture);
                Destroy(sniperReticleArt);
            }
            if (!ownsSprites)
                return;

            if (square != null)
            {
                Destroy(square.texture);
                Destroy(square);
            }
            if (circle != null)
            {
                Destroy(circle.texture);
                Destroy(circle);
            }
        }

        private void OnGUI()
        {
            InitializeStyles();
            HandleKeyboard();
            Rect viewport = PortraitViewport(Screen.width, Screen.height);
            float scale = viewport.width / LayoutWidth;
            if (scale <= 0f)
                return;

            Rect safeArea = Screen.safeArea;
            float safeTop = Mathf.Clamp((Screen.height - safeArea.yMax - viewport.yMin) / scale, 0f, ContentTop);
            float safeBottom = Mathf.Clamp((safeArea.yMin - viewport.yMin) / scale, 0f, ContentTop);
            Vector3 position = new Vector3(viewport.x, viewport.y, 0f);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.BeginGroup(new Rect(0f, 0f, LayoutWidth, LayoutHeight));

            RewardAd activeAd = rewardAd;
            bool wasEnabled = GUI.enabled;
            bool workshopPrompt = state == RunState.Ready && workshopSupplyRequest.HasValue;
            GUI.enabled = wasEnabled && activeAd == RewardAd.None && !DouyinAdFailed && !workshopPrompt;
            if (state == RunState.Ready)
            {
                Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), Ink);
                DrawPreparationBackground();
                DrawBase(safeTop, safeBottom);
            }
            else
            {
                DrawHud(safeTop);
                if (IsWeaponReveal && state == RunState.Fighting)
                    DrawWeaponReveal();
                if (state == RunState.Choosing || state == RunState.Paused || state == RunState.Won || state == RunState.Lost)
                {
                    DrawFullShade();
                    BeginCenteredContent();
                    switch (state)
                    {
                        case RunState.Choosing: DrawUpgrades(); break;
                        case RunState.Paused: DrawPause(); break;
                        case RunState.Won:
                        case RunState.Lost: DrawResults(state == RunState.Won); break;
                    }
                    GUI.EndGroup();
                }
            }

            GUI.enabled = wasEnabled;
            if (DouyinAdFailed || (UseLiveAds && activeAd != RewardAd.None))
            {
                DrawFullShade();
                BeginCenteredContent();
                DrawDouyinAdStatus();
                GUI.EndGroup();
            }
            else if (activeAd != RewardAd.None)
            {
                Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), Ink);
                BeginCenteredContent();
                DrawAdPreview(activeAd);
                GUI.EndGroup();
            }
            else if (workshopPrompt)
            {
                DrawFullShade();
                BeginCenteredContent();
                DrawWorkshopSupplyPrompt(workshopSupplyRequest.Value);
                GUI.EndGroup();
            }

            GUI.EndGroup();
            GUI.matrix = previousMatrix;
        }

        private void HandleKeyboard()
        {
            Event input = Event.current;
            if (input.type != EventType.KeyDown)
                return;

            if (DouyinAdFailed || (UseLiveAds && rewardAd != RewardAd.None))
            {
                if (DouyinAdFailed && input.keyCode == KeyCode.Escape)
                    DismissDouyinAdError();
                input.Use();
                return;
            }

            if (rewardAd != RewardAd.None)
            {
                if (input.keyCode == KeyCode.Escape)
                {
                    if (confirmAdExit)
                        confirmAdExit = false;
                    else
                        RequestAdClose();
                }
                input.Use();
                return;
            }

            if (state == RunState.Ready && workshopSupplyRequest.HasValue)
            {
                if (input.keyCode == KeyCode.Escape)
                    CloseWorkshopSupplyPrompt();
                input.Use();
                return;
            }

            if (state == RunState.Choosing && input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)
            {
                PickUpgrade(input.keyCode - KeyCode.Alpha1);
                input.Use();
            }
            else if (state == RunState.Paused && (input.keyCode == KeyCode.Escape || input.keyCode == KeyCode.Return))
            {
                ContinueNextWave();
                input.Use();
            }
            else if (state == RunState.Ready && choosingStage && input.keyCode == KeyCode.Escape)
            {
                choosingStage = false;
                input.Use();
            }
            else if (state == RunState.Ready && !choosingStage && (input.keyCode == KeyCode.Return || input.keyCode == KeyCode.Space))
            {
                ResetRun();
                input.Use();
            }
        }

        private void InitializeStyles()
        {
            if (captionStyle != null)
                return;

            Font font = Resources.Load<Font>("GateDefenseUI");
            captionStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 19, alignment = TextAnchor.MiddleLeft };
            captionStyle.normal.textColor = new Color32(182, 200, 210, 255);
            statusStyle = new GUIStyle(captionStyle) { alignment = TextAnchor.MiddleRight };
            labelStyle = new GUIStyle(captionStyle) { fontSize = 24, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = Color.white;
            titleStyle = new GUIStyle(labelStyle) { fontSize = 42 };
            buttonStyle = new GUIStyle(GUIStyle.none)
            {
                font = font, fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;
            primaryButtonStyle = new GUIStyle(labelStyle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            primaryButtonStyle.normal.textColor = Ink;
            InitializePanelSkins();
        }

        private void DrawBase(float safeTop, float safeBottom)
        {
            float headerY = Mathf.Max(105f, safeTop + 14f);
            Fill(new Rect(30, headerY + 9, 4, 55), Amber);
            GUI.Label(new Rect(49, headerY, 225, 58), "边界防线", titleStyle);

            float footerY = LayoutHeight - 115f - Mathf.Max(safeBottom, 16f);
            if (choosingStage)
            {
                GUI.BeginGroup(new Rect(0f, 57f, LayoutWidth, LayoutHeight - 57f));
                DrawStagePicker(footerY - 57f);
                GUI.EndGroup();
                return;
            }

            DrawPanelSkin(new Rect(27, 319, 486, 119), hudPanelSkin, Color.white);
            GUI.Label(new Rect(48, 332, 304, 31), $"第 {stageIndex + 1} 关   ·   {CurrentStage.Name}", labelStyle);
            GUI.Label(new Rect(49, 377, 281, 28), $"{CurrentStage.Brief}   ·   {CurrentStage.Waves} 波", captionStyle);
            DrawButton(new Rect(374, 351, 119, 54), "选关", Mint, () =>
            {
                chapterIndex = stageIndex / ChapterSize;
                choosingStage = true;
            });

            GUI.Label(new Rect(34, 463, 214, 38), "永久强化", labelStyle);
            DrawPanelSkin(new Rect(311, 462, 202, 40), hudPanelSkin, Color.white);
            GUI.Label(new Rect(322, 463, 180, 36), $"持有零件  {progress.salvage}", labelStyle);
            DrawWorkshopRow(511, "炮塔火力", "每级增加 2 点起始伤害", progress.gunRank, true);
            DrawWorkshopRow(625, "防线加固", "每级增加 12 点防线耐久", progress.gateRank, false);
            DrawControlWeaponPicker(751, 1);

            float statsY = footerY - 79f;
            Fill(new Rect(32, statsY, 476, 1f), new Color32(99, 136, 183, 150));
            GUI.Label(new Rect(38, statsY + 14f, 216, 38), $"起始火力  {23 + 2 * progress.gunRank}", labelStyle);
            GUI.Label(new Rect(278, statsY + 14f, 222, 38), $"防线耐久  {Mathf.CeilToInt(MaxIntegrity)}", labelStyle);
            DrawPrimaryAction(new Rect(27, footerY, 486, 78), "开始战斗", ResetRun);
        }

        private void DrawStagePicker(float footerY)
        {
            int chapterCount = Mathf.CeilToInt(Stages.Length / (float)ChapterSize);
            GUI.Label(new Rect(34, 251, 210, 42), $"第 {chapterIndex + 1}/{chapterCount} 章", labelStyle);
            DrawButton(new Rect(282, 246, 108, 48), "上一章", Mint, () => chapterIndex--, chapterIndex > 0);
            DrawButton(new Rect(402, 246, 110, 48), "下一章", Mint, () => chapterIndex++, chapterIndex < chapterCount - 1);

            int firstStage = chapterIndex * ChapterSize;
            for (int i = firstStage; i < Mathf.Min(firstStage + ChapterSize, Stages.Length); i++)
            {
                Stage stage = Stages[i];
                Rect panel = new Rect(28, 312 + (i - firstStage) * 74, 484, 66);
                bool unlocked = i <= UnlockedStage;
                bool selected = i == stageIndex;
                Color rowTint = selected ? Color.white : unlocked ? new Color(0.88f, 0.94f, 1f) : new Color(0.56f, 0.63f, 0.68f);
                DrawPanelSkin(panel, selected ? actionPanelSkin : listPanelSkin, rowTint);

                GUI.Label(new Rect(50, panel.y + 7, 296, 27), $"{i + 1:00}   {stage.Name}", labelStyle);
                GUI.Label(new Rect(51, panel.y + 35, 295, 23), $"{stage.Brief}   ·   {stage.Waves} 波", captionStyle);
                string status = !unlocked ? "未解锁" : i < progress.clearedStages ? "已通关" : "可战斗";
                GUI.Label(new Rect(374, panel.y + 18, 98, 30), status, statusStyle);
                if (unlocked && GUI.Button(panel, GUIContent.none, GUIStyle.none))
                {
                    PlayUiSound(UiSound.Click);
                    stageIndex = i;
                    choosingStage = false;
                }
            }

            DrawButton(new Rect(28, footerY, 484, 67), "返回备战", Amber, () => choosingStage = false);
        }

        private void DrawWorkshopRow(float y, string name, string description, int rank, bool gun)
        {
            DrawPanelSkin(new Rect(27, y, 486, 101), listPanelSkin, Color.white);
            DrawUpgradeIcon(new Rect(43, y + 17, 52, 54), gun ? Upgrade.Power : Upgrade.Mortar);
            GUI.Label(new Rect(109, y + 9, 215, 34), $"{name}  {rank}/{MaxWorkshopRank}", labelStyle);
            GUI.Label(new Rect(109, y + 43, 245, 26), description, captionStyle);
            for (int i = 0; i < MaxWorkshopRank; i++)
                Fill(new Rect(109 + i * 24, y + 79, 17, 5), i < rank ? Mint : new Color32(60, 86, 122, 255));

            int cost = WorkshopCost(rank);
            bool capped = rank >= MaxWorkshopRank;
            DrawButton(new Rect(373, y + 24, 120, 53), capped ? "已满级" : $"升级 {cost}",
                Mint, () => BuyWorkshopUpgrade(gun), !capped);
        }

        private void DrawWorkshopSupplyPrompt(bool gun)
        {
            string upgrade = gun ? "炮塔火力" : "防线加固";
            int rank = gun ? progress.gunRank : progress.gateRank;
            int missing = WorkshopCost(rank) - progress.salvage;
            DrawOverlay(new Rect(32, 330, 476, 300), Amber);
            GUI.Label(new Rect(56, 368, 428, 48), "零件不足", titleStyle);
            GUI.Label(new Rect(56, 425, 428, 35), $"升级{upgrade}还差 {missing} 个零件", labelStyle);

            if (SuppliesAvailable)
            {
                GUI.Label(new Rect(56, 470, 428, 30), $"每日补给可领取 {SupplyReward} 个零件", captionStyle);
                DrawButton(new Rect(56, 545, 146, 54), "暂不领取", Mint, CloseWorkshopSupplyPrompt);
                DrawButton(new Rect(218, 545, 266, 54), "看广告领补给", Amber, () => OpenAd(RewardAd.Supplies));
            }
            else
            {
                GUI.Label(new Rect(56, 470, 428, 30), "今日补给已领，战斗可获得零件", captionStyle);
                DrawButton(new Rect(56, 545, 428, 54), "返回备战", Mint, CloseWorkshopSupplyPrompt);
            }
        }

        private void CloseWorkshopSupplyPrompt()
        {
            workshopSupplyRequest = null;
        }

        private void DrawHud(float safeTop)
        {
            float height = BattleHudBottom - 18f;
            GUI.BeginGroup(new Rect(0f, safeTop + 14f, LayoutWidth, height + 3f));
            DrawPanelSkin(new Rect(18, 0, 504, height), hudPanelSkin, Color.white);
            GUI.Label(new Rect(36, 7, 225, 37), $"第 {stageIndex + 1} 关  ·  第 {Wave}/{CurrentStage.Waves} 波", labelStyle);
            int seconds = Mathf.CeilToInt(WaveTimeLeft);
            GUI.Label(new Rect(273, 8, 129, 35),
                seconds == 0 ? "清理剩余" : $"本波 {seconds / 60:00}:{seconds % 60:00}", captionStyle);
            GUI.Label(new Rect(36, 54, 94, 27), $"构筑 {BuildRankCount}", captionStyle);
            DrawBar(new Rect(138, 64, 359, 11), hudWaveProgress, Mint);
            GUI.Label(new Rect(36, 87, 198, 28), $"防线  {Mathf.CeilToInt(integrity)}/{Mathf.CeilToInt(MaxIntegrity)}", captionStyle);
            GUI.Label(new Rect(401, 87, 101, 28), $"击退 {kills}", statusStyle);
            string controlHint = MortarAvailable
                ? $"操控 {ControlWeaponName(selectedWeapon)} · 后排自动支援"
                : "拖动前排直射炮横移";
            if (selectedWeapon == SniperWeapon)
            {
                bool validAim = sniperAiming && TrySniperDirection(out _);
                string sniperStatus = IsDeploying(SniperWeapon) ? "狙击部署中" :
                    validAim ? $"狙击蓄力 {Mathf.CeilToInt(Mathf.Clamp01(sniperHeld / SniperChargeTime) * 100f)}%" :
                    sniperCooldown > 0f ? $"狙击装填 {sniperCooldown:0.0}s" : "狙击就绪";
                GUI.Label(new Rect(207, 87, 180, 28), sniperStatus, captionStyle);
                string sniperHint = "按住狙击手瞄准，松手开火 · 拖底座横移";
                if (sniperAiming)
                {
                    sniperHint = !validAim ? "拖向敌人恢复瞄准" :
                        sniperHeld >= SniperMinHold ? "拖动准星 · 松手开火" : "继续按住蓄力";
                }
                controlHint = sniperHint;
            }
            GUI.Label(new Rect(36, 137, 462, 31), controlHint, captionStyle);
            Color health = hudIntegrity < 0.3f ? Color.Lerp(Coral, Amber, 0.22f + 0.22f * Mathf.Sin(Time.unscaledTime * 8f)) : Mint;
            DrawBar(new Rect(36, 122, 462, 9), hudIntegrity, health);
            GUI.EndGroup();

            if (state == RunState.Fighting && waveBannerTime > 0f)
            {
                float opacity = Mathf.Clamp01(Mathf.Min(waveBannerTime * 4f, (1.35f - waveBannerTime) * 7f));
                GUI.BeginGroup(new Rect(0f, safeTop + BattleHudBottom + 10f - (1f - opacity) * 9f, LayoutWidth, 56f));
                Fill(new Rect(106, 0, 328, 48), new Color(0.04f, 0.11f, 0.24f, opacity * 0.91f));
                Fill(new Rect(106, 46, 328, 2), new Color(1f, 0.72f, 0.30f, opacity));
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, opacity);
                string banner = deployingWeapon >= 0
                    ? deployingWeapon == PrecisionCannon ? "直射重炮入场" : deployingWeapon == MortarWeapon ? "范围迫击炮入场" : "狙击手入场"
                    : $"第 {Wave} 波  ·  {WaveFormationName(Wave)}";
                GUI.Label(new Rect(106, 0, 328, 46), banner, buttonStyle);
                GUI.color = previous;
                GUI.EndGroup();
            }
        }

        private void DrawPause()
        {
            DrawOverlay(new Rect(27, 320, 486, 437), Mint);
            GUI.Label(new Rect(55, 350, 430, 65), $"第 {Wave} 波结束", titleStyle);
            GUI.Label(new Rect(55, 414, 430, 31), $"下一波  ·  {WaveFormationName(Wave + 1)}", labelStyle);
            if (stageIndex == 0 && (Wave == 1 || Wave == 3))
                GUI.Label(new Rect(55, 451, 430, 30), Wave == 1 ? "下一波解锁  ·  范围迫击炮" : "下一波解锁  ·  狙击手", captionStyle);
            else if (pendingStageBuild > 0)
                GUI.Label(new Rect(55, 451, 430, 30), $"本关构筑  ·  {UpgradeName((Upgrade)(pendingStageBuild - 1))}", captionStyle);
            DrawControlWeaponPicker(492, Wave + 1);
            DrawButton(new Rect(55, 604, 430, 60), $"开始第 {Wave + 1} 波", Mint, ContinueNextWave);
            DrawButton(new Rect(55, 679, 430, 56), "撤回备战 · 本局无奖励", Amber, ReturnToBase, sound: UiSound.Back);
        }

        private static string ControlWeaponName(int weapon)
        {
            return weapon == PrecisionCannon ? "直射炮" : weapon == MortarWeapon ? "迫击炮" : "狙击手";
        }

        private void DrawControlWeaponPicker(float y, int atWave)
        {
            GUI.Label(new Rect(50, y, 442, 33), "选择前排操控武器", labelStyle);
            int choice = WeaponAvailableAt(requestedWeapon, atWave) ? requestedWeapon : PrecisionCannon;
            for (int i = PrecisionCannon; i <= SniperWeapon; i++)
            {
                int weapon = i;
                string name = ControlWeaponName(weapon);
                bool chosen = choice == weapon;
                DrawButton(new Rect(50 + i * 149, y + 42, 142, 49),
                    chosen ? "已选 " + name : name, chosen ? Mint : Amber,
                    () => requestedWeapon = weapon, WeaponAvailableAt(weapon, atWave));
            }
        }

        private void DrawResults(bool won)
        {
            Color accent = won ? Mint : Coral;
            DrawOverlay(new Rect(30, 250, 480, 500), accent);
            GUI.Label(new Rect(55, 298, 430, 66), won ? "防线守住了" : "防线失守", titleStyle);
            GUI.Label(new Rect(55, 371, 430, 42), $"{CurrentStage.Name}   ·   第 {Wave}/{CurrentStage.Waves} 波", labelStyle);
            GUI.Label(new Rect(55, 427, 430, 40), $"击倒 {kills}     构筑 {BuildRankCount}     零件 +{runReward * (bonusClaimed ? 2 : 1)}", captionStyle);

            if (won && stageIndex < UnlockedStage)
                DrawButton(new Rect(55, 496, 430, 67), "进入下一战区", Mint, StartNextStage);
            else
                DrawButton(new Rect(55, 496, 430, 67), "再战一局", Mint, ResetRun);

            if (won)
                DrawButton(new Rect(55, 575, 430, 58), bonusClaimed ? "双倍奖励已领" : "观看广告 · 双倍零件",
                    Amber, () => OpenAd(RewardAd.DoubleVictory), !bonusClaimed);

            DrawButton(new Rect(55, won ? 650 : 580, 430, 58), "返回备战", Amber, ReturnToBase, sound: UiSound.Back);
        }

        private void DrawDouyinAdStatus()
        {
            DrawOverlay(new Rect(30, 325, 480, 310), Amber);
            string title = DouyinAdFailed ? "广告未加载" : douyinAdShowing ? "正在播放广告" : "正在加载广告";
            GUI.Label(new Rect(55, 349, 430, 65), title, titleStyle);
            if (DouyinAdFailed)
            {
                GUI.Label(new Rect(55, 414, 430, 36), "本次没有领取奖励", captionStyle);
                DrawButton(new Rect(55, 464, 430, 60), "重试", Mint, RetryDouyinAd);
                DrawButton(new Rect(55, 545, 430, 58), "关闭", Amber, DismissDouyinAdError, sound: UiSound.Back);
            }
            else
            {
                DrawButton(new Rect(55, 481, 430, 62), "退出广告", Amber, CancelDouyinAd, sound: UiSound.Back);
            }
        }

        private void DrawAdPreview(RewardAd placement)
        {
            GUI.Label(new Rect(28, 28, 310, 34), "广告 · 演示素材", captionStyle);
            DrawButton(new Rect(408, 26, 102, 44), "关闭", Amber, RequestAdClose, !confirmAdExit, UiSound.Back);

            if (adElapsed < AdLoadDuration)
            {
                GUI.Label(new Rect(48, 378, 444, 70), "正在加载广告", titleStyle);
                DrawBar(new Rect(48, 475, 444, 10), adElapsed / AdLoadDuration, Mint);
            }
            else
            {
                float playingTime = adElapsed - AdLoadDuration;
                float progress = Mathf.Clamp01(playingTime / AdVideoDuration);
                Color backdrop = new Color32(39, 64, 80, 255);
                Fill(new Rect(28, 120, 484, 586), backdrop);
                for (int i = 0; i < 6; i++)
                {
                    float x = 44f + i * 70f;
                    float y = 310f + Mathf.Sin(playingTime * 3f + i * 0.9f) * 48f;
                    Fill(new Rect(x, y, 49, 49), i % 2 == 0 ? Mint : Amber);
                }

                string headline = playingTime < 2f ? "轨道快递" : playingTime < 4f ? "穿越风暴" : "把补给准时送到";
                GUI.Label(new Rect(48, 460, 444, 76), headline, titleStyle);
                GUI.Label(new Rect(49, 552, 444, 42), "虚构广告 · 仅供流程演示", captionStyle);
                DrawBar(new Rect(28, 735, 484, 10), progress, Mint);

                int amount = placement == RewardAd.Supplies ? SupplyReward : runReward;
                int seconds = Mathf.CeilToInt(Mathf.Max(0f, AdVideoDuration - playingTime));
                string status = AdFinished ? $"播放完成，关闭可领 {amount} 个零件" : $"剩余 {seconds} 秒 · 完整观看可领 {amount} 个零件";
                GUI.Label(new Rect(28, 772, 484, 46), status, labelStyle);
            }

            if (!confirmAdExit)
                return;

            Fill(new Rect(0f, 0f, LayoutWidth, ContentHeight), new Color(0f, 0f, 0f, 0.74f));
            DrawOverlay(new Rect(30, 310, 480, 322), Amber);
            GUI.Label(new Rect(55, 330, 430, 66), "提前退出广告？", titleStyle);
            GUI.Label(new Rect(55, 392, 430, 35), "退出后不会获得本次奖励", captionStyle);
            DrawButton(new Rect(55, 453, 430, 58), "继续观看", Mint, () => confirmAdExit = false);
            DrawButton(new Rect(55, 532, 430, 58), "确认退出", Amber, CancelAd, sound: UiSound.Back);
        }

        private void StartNextStage()
        {
            if (state != RunState.Won || stageIndex >= UnlockedStage)
                return;

            stageIndex++;
            ResetRun();
        }

        private void DrawUpgrades()
        {
            DrawOverlay(new Rect(30, 234, 480, 498), Mint);
            GUI.Label(new Rect(55, 252, 430, 61), "选择武器构筑", titleStyle);
            GUI.Label(new Rect(56, 313, 430, 30), "本关选一次，通关后保留", captionStyle);

            for (int i = 0; i < choices.Length; i++)
            {
                Rect card = new Rect(55, 365 + i * 108, 430, 93);
                Upgrade upgrade = choices[i];
                bool focused = card.Contains(Event.current.mousePosition);
                DrawPanelSkin(card, focused ? actionPanelSkin : listPanelSkin, Color.white);
                DrawUpgradeIcon(new Rect(card.x + 27, card.y + 17, 54, 58), upgrade);
                GUI.Label(new Rect(card.x + 98, card.y + 8, 310, 38), $"{i + 1}   {UpgradeName(upgrade)}", labelStyle);
                GUI.Label(new Rect(card.x + 98, card.y + 49, 308, 28), UpgradeDescription(upgrade), captionStyle);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    PickUpgrade(i);
                    break;
                }
            }
        }

        private static string UpgradeName(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Power: return "重型弹";
                case Upgrade.Rate: return "加速供弹";
                case Upgrade.Twin: return "双列射击";
                case Upgrade.Blast: return "迫击炮爆裂";
                case Upgrade.Chill: return "低温弹";
                default: return "紧急修复";
            }
        }

        private string UpgradeDescription(Upgrade upgrade)
        {
            bool unlocked = upgradeRanks[(int)upgrade] > 0;
            switch (upgrade)
            {
                case Upgrade.Power: return "单点重炮每发增加 7 点伤害";
                case Upgrade.Rate: return "增加 24% 基础射速";
                case Upgrade.Twin: return unlocked ? "提高第二枚直射弹伤害" : "同时发射两枚平行直射弹";
                case Upgrade.Blast: return unlocked ? "提高迫击炮爆炸范围与伤害" : "提高迫击炮爆炸范围与伤害";
                case Upgrade.Chill: return unlocked ? "延长敌人的减速时间" : "命中的敌人短暂减速";
                default: return "迫击炮每发增加 5 点伤害";
            }
        }

        private void DrawButton(Rect area, string text, Color color, System.Action action, bool available = true,
            UiSound sound = UiSound.Click)
        {
            Color tint = !available ? new Color(0.55f, 0.62f, 0.66f) :
                color == Mint ? Color.white : new Color(1f, 0.83f, 0.63f);
            if (available && !area.Contains(Event.current.mousePosition))
                tint *= new Color(0.89f, 0.93f, 0.95f, 1f);
            PanelSkin skin = available && color == Mint ? actionPanelSkin : listPanelSkin;
            bool held = available && GUI.enabled && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Rect face = area;
            if (held)
            {
                face.y += 2f;
                tint *= 0.77f;
            }
            DrawPanelSkin(face, skin, tint);

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && available;
            if (GUI.Button(area, text, buttonStyle))
            {
                PlayUiSound(sound);
                action();
            }
            GUI.enabled = wasEnabled;
        }

        private static void BeginCenteredContent()
        {
            GUI.BeginGroup(new Rect(0f, ContentTop, LayoutWidth, ContentHeight));
        }

        private static void DrawFullShade()
        {
            Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), new Color(0f, 0f, 0f, 0.74f));
        }

        private void DrawOverlay(Rect panel, Color accent)
        {
            DrawPanelSkin(panel, overlayPanelSkin, Color.white);
            Fill(new Rect(panel.x + 55, panel.y + 16, panel.width - 110, 2), accent);
        }

        private void DrawBar(Rect area, float fraction, Color fill)
        {
            Fill(area, new Color32(15, 28, 57, 255));
            float width = (area.width - 4f) * Mathf.Clamp01(fraction);
            if (width > 0f)
                Fill(new Rect(area.x + 2f, area.y + 2f, width, area.height - 4f), fill);
        }

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
