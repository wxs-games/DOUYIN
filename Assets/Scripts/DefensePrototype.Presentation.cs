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
        private const float BattleHudHeight = 78f;
        private const float BattleHudLineHeight = 30f;
        private GUIStyle captionStyle;
        private GUIStyle statusStyle;
        private GUIStyle compactHudHintStyle;
        private GUIStyle labelStyle;
        private GUIStyle titleStyle;
        private GUIStyle waveTransitionStyle;
        private GUIStyle buttonStyle;
        private GUIStyle weaponCardCaptionStyle;
        private GUIStyle primaryButtonStyle;
        private GUIStyle homeStageTitleStyle;
        private GUIStyle homeWeaponTitleStyle;
        private GUIStyle homeWeaponCaptionStyle;
        private GUIStyle homeWeaponStatusStyle;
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

        private static Sprite MakeSprite(bool round, float edgeSoftness = 1f)
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
                    byte alpha = round ? (byte)(255f * Mathf.Clamp01((size / 2f - distance) / edgeSoftness)) : (byte)255;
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
            if (mortarArcMaterial != null)
                Destroy(mortarArcMaterial);
            ReleaseDouyinAd();
            ReleaseVehiclePaint();
            ReleaseInterfacePalette();
            Destroy(salvageIcon);
            if (battlefieldPalette != null)
                Destroy(battlefieldPalette);
            foreach (Material palette in enemyPalettes)
                if (palette != null)
                    Destroy(palette);
            if (hoverMaterial != null)
                Destroy(hoverMaterial);
            if (supportLiftMaterial != null)
                Destroy(supportLiftMaterial);
            if (buildCarrierStride != null)
                Destroy(buildCarrierStride);
            foreach (Sprite[] frames in hordeArt.Values)
                if (frames != null)
                    foreach (Sprite frame in frames)
                        Destroy(frame);
            foreach (Material material in hordeMotionMaterials.Values)
                if (material != null)
                    Destroy(material);
            if (hordeMesh != null)
                Destroy(hordeMesh);
            foreach (Material stride in beastStrideMaterials)
                if (stride != null)
                    Destroy(stride);
            if (sniperReticleArt != null)
            {
                Destroy(sniperReticleArt.texture);
                Destroy(sniperReticleArt);
            }
            if (impactRing != null)
            {
                Destroy(impactRing[0].texture);
                Destroy(impactRing[0]);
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

            GetPortraitSafeInsets(viewport, scale, out float safeTop, out float safeBottom);
            Vector3 position = new Vector3(viewport.x, viewport.y, 0f);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.BeginGroup(new Rect(0f, 0f, LayoutWidth, LayoutHeight));

            RewardAd activeAd = rewardAd;
            bool wasEnabled = GUI.enabled;
            bool workshopPrompt = state == RunState.Ready && workshopSupplyRequest.HasValue;
            GUI.enabled = wasEnabled && activeAd == RewardAd.None && !DouyinAdFailed && !workshopPrompt;
#if UNITY_EDITOR
            GUI.enabled &= battleReplay == null;
#endif
            if (state == RunState.Ready)
            {
                Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), Ink);
                DrawPreparationBackground();
                DrawBase(safeTop, safeBottom);
            }
            else
            {
                DrawHud(safeBottom);
                DrawMortarHoldFeedback(viewport, scale);
                if (IsWeaponReveal && state == RunState.Fighting)
                    DrawWeaponReveal();
                if (state == RunState.BetweenWaves)
                    DrawWaveTransition();
                if (state == RunState.Paused || state == RunState.ChoosingSupport || state == RunState.ChoosingWaveControl ||
                    state == RunState.Choosing ||
                    state == RunState.Won || state == RunState.Lost)
                {
                    DrawFullShade();
                    BeginCenteredContent();
                    switch (state)
                    {
                        case RunState.Choosing: DrawUpgrades(); break;
                        case RunState.ChoosingSupport: DrawSupportUnlock(); break;
                        case RunState.ChoosingWaveControl: DrawWaveControlChoice(); break;
                        case RunState.Paused: DrawBattlePause(); break;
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

            bool pauseKey = input.keyCode == KeyCode.Escape || input.keyCode == KeyCode.P;
            if (state == RunState.Paused && pauseKey)
            {
                ResumeBattle();
                input.Use();
            }
            else if ((state == RunState.Fighting || state == RunState.BetweenWaves) && pauseKey)
            {
                PauseBattle();
                input.Use();
            }
            else if (state == RunState.Paused && input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)
            {
                SelectControlWeapon(input.keyCode - KeyCode.Alpha1);
                input.Use();
            }
            else if (state == RunState.ChoosingWaveControl &&
                (input.keyCode == KeyCode.Escape || (input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)))
            {
                SelectWaveControlWeapon(input.keyCode == KeyCode.Escape ? selectedWeapon : input.keyCode - KeyCode.Alpha1);
                input.Use();
            }
            else if (state == RunState.ChoosingSupport && (input.keyCode == KeyCode.Alpha1 || input.keyCode == KeyCode.Alpha2))
            {
                SelectFirstSupportWeapon(OpeningSupportOption(input.keyCode - KeyCode.Alpha1));
                input.Use();
            }
            else if (state == RunState.Choosing && input.keyCode >= KeyCode.Alpha1 && input.keyCode <= KeyCode.Alpha3)
            {
                int index = input.keyCode - KeyCode.Alpha1;
                if (selectedUpgradeCard >= 0)
                    AssignUpgrade(index);
                else
                    PickUpgrade(index);
                input.Use();
            }
            else if (state == RunState.Choosing && input.keyCode == KeyCode.Escape && selectedUpgradeCard >= 0)
            {
                selectedUpgradeCard = -1;
                input.Use();
            }
            else if (state == RunState.Ready && choosingStage && input.keyCode == KeyCode.Escape)
            {
                choosingStage = false;
                input.Use();
            }
            else if (state == RunState.Ready && !choosingStage && (input.keyCode == KeyCode.Return || input.keyCode == KeyCode.Space))
            {
                StartBattleFromBase();
                input.Use();
            }
        }

        private void InitializeStyles()
        {
            if (captionStyle != null)
                return;

            Font font = Resources.Load<Font>("GateDefenseUI");
            captionStyle = new GUIStyle(GUIStyle.none)
            {
                font = font, fontSize = 19, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip
            };
            captionStyle.normal.textColor = Vibe20.Ivory;
            statusStyle = new GUIStyle(captionStyle) { alignment = TextAnchor.MiddleRight };
            compactHudHintStyle = new GUIStyle(statusStyle) { fontSize = 16 };
            labelStyle = new GUIStyle(captionStyle) { fontSize = 24, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = Vibe20.Ivory;
            titleStyle = new GUIStyle(labelStyle) { fontSize = 42 };
            waveTransitionStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUIStyle.none)
            {
                font = font, fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
            };
            buttonStyle.normal.textColor = Vibe20.Ivory;
            buttonStyle.hover.textColor = Vibe20.Ivory;
            buttonStyle.active.textColor = Vibe20.Ivory;
            weaponCardCaptionStyle = new GUIStyle(captionStyle) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            homeWeaponTitleStyle = new GUIStyle(buttonStyle) { fontSize = 28 };
            homeWeaponCaptionStyle = new GUIStyle(weaponCardCaptionStyle) { clipping = TextClipping.Overflow };
            homeWeaponStatusStyle = new GUIStyle(homeWeaponCaptionStyle) { fontSize = 18, fontStyle = FontStyle.Bold };
            primaryButtonStyle = new GUIStyle(labelStyle) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            primaryButtonStyle.normal.textColor = Ink;
            homeStageTitleStyle = new GUIStyle(labelStyle) { fontSize = 32, clipping = TextClipping.Clip };
            InitializePanelSkins();
        }

        private void DrawBase(float safeTop, float safeBottom)
        {
            const float margin = 32f;
            const float startHeight = 80f;
            float headerY = Mathf.Max(87f, safeTop + 14f);
            Fill(new Rect(margin, headerY + 12f, 4f, 41f), Vibe20.Gold);
            GUI.Label(new Rect(48f, headerY, 214f, 63f), "边界防线", titleStyle);

            float footerY = LayoutHeight - startHeight - Mathf.Max(56f, safeBottom + 20f);
            if (choosingStage)
            {
                DrawStagePicker(footerY);
                return;
            }

            DrawPanelSkin(new Rect(margin, 318f, 476f, 104f), hudPanelSkin);
            GUI.Label(new Rect(49f, 326f, 314f, 29f),
                $"第 {stageIndex + 1} 关  ·  {CurrentStage.Brief}  ·  {CurrentStage.Waves} 波", captionStyle);
            GUI.Label(new Rect(48f, 355f, 318f, 50f), CurrentStage.Name, homeStageTitleStyle);
            DrawButton(new Rect(378f, 343f, 113f, 57f), "选关", Mint, () =>
            {
                chapterIndex = stageIndex / ChapterSize;
                choosingStage = true;
            });

            DrawControlWeaponPicker(434f);

            float workshopY = Mathf.Min(713f, footerY - 252f);
            GUI.Label(new Rect(margin, workshopY, 228f, 41f), "基地强化", labelStyle);
            var balance = new Rect(328f, workshopY + 3f, 180f, 35f);
            Fill(balance, Vibe20.Steel);
            Fill(new Rect(balance.x, balance.y + 5f, 3f, 25f), Vibe20.Gold);
            DrawSalvageAmount(balance, "持有", progress.salvage, captionStyle);
            DrawWorkshopRow(workshopY + 48f, WorkshopUpgradeName(true), $"起始伤害 {23 + 2 * progress.gunRank}  ·  每级 +2",
                progress.gunRank, true);
            DrawWorkshopRow(workshopY + 140f, WorkshopUpgradeName(false), $"防线耐久 {Mathf.CeilToInt(MaxIntegrity)}  ·  每级 +12",
                progress.gateRank, false);
            string startLabel = "开始战斗";
#if UNITY_EDITOR
            if (battleCaptureArmed && stageIndex == TraceStage)
                startLabel = "开始战斗 · 录制首波";
#endif
            DrawPrimaryAction(new Rect(margin, footerY, 476f, startHeight), startLabel, StartBattleFromBase);
        }

        private void DrawStagePicker(float footerY)
        {
            int chapterCount = Mathf.CeilToInt(Stages.Length / (float)ChapterSize);
            GUI.Label(new Rect(33, 316, 204, 48), "选择关卡", homeStageTitleStyle);
            GUI.Label(new Rect(35, 361, 185, 31), $"第 {chapterIndex + 1}/{chapterCount} 章", captionStyle);
            DrawButton(new Rect(280, 333, 106, 54), "上一章", Mint, () => chapterIndex--, chapterIndex > 0);
            DrawButton(new Rect(397, 333, 111, 54), "下一章", Mint, () => chapterIndex++, chapterIndex < chapterCount - 1);

            int firstStage = chapterIndex * ChapterSize;
            for (int i = firstStage; i < Mathf.Min(firstStage + ChapterSize, Stages.Length); i++)
            {
                Stage stage = Stages[i];
                Rect panel = new Rect(32, 410 + (i - firstStage) * 91, 476, 79);
                bool unlocked = i <= UnlockedStage;
                bool selected = i == stageIndex;
                DrawPanelSkin(panel, selected ? actionPanelSkin : unlocked ? listPanelSkin : PanelSkin.Disabled);

                GUI.Label(new Rect(50, panel.y + 9, 299, 32), $"{i + 1:00}   {stage.Name}", labelStyle);
                GUI.Label(new Rect(51, panel.y + 42, 295, 30), $"{stage.Brief}   ·   {stage.Waves} 波", captionStyle);
                string status = selected ? "当前关卡" : !unlocked ? "未解锁" : i < progress.clearedStages ? "已通关" : "可战斗";
                GUI.Label(new Rect(368, panel.y + 24, 118, 32), status, statusStyle);
                if (unlocked && GUI.Button(panel, GUIContent.none, GUIStyle.none))
                {
                    PlayUiSound(UiSound.Click);
                    stageIndex = i;
                    choosingStage = false;
                }
            }

            DrawButton(new Rect(32, footerY, 476, 80), "返回备战", Mint, () => choosingStage = false, sound: UiSound.Back);
        }

        private void DrawWorkshopRow(float y, string name, string description, int rank, bool gun)
        {
            DrawPanelSkin(new Rect(32, y, 476, 80), listPanelSkin);
            DrawUpgradeIcon(new Rect(46, y + 15, 44, 45), gun ? Upgrade.Power : Upgrade.Mortar);
            GUI.Label(new Rect(101, y + 5, 246, 32), $"{name}  {rank}/{MaxWorkshopRank}", labelStyle);
            GUI.Label(new Rect(101, y + 35, 245, 30), description, captionStyle);
            for (int i = 0; i < MaxWorkshopRank; i++)
                Fill(new Rect(103 + i * 19, y + 66, 14, 3), i < rank ? Vibe20.Mint : Vibe20.Slate);

            int cost = WorkshopCost(rank);
            bool capped = rank >= MaxWorkshopRank;
            DrawButton(new Rect(363, y + 13, 128, 54), capped ? "已满级" : "升级",
                progress.salvage >= cost ? Mint : Amber, () => BuyWorkshopUpgrade(gun), !capped,
                drawContent: capped ? null : face => DrawSalvageAmount(face, "升级", cost, buttonStyle));
        }

        private void DrawWorkshopSupplyPrompt(bool gun)
        {
            string upgrade = WorkshopUpgradeName(gun);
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

        private static void GetPortraitSafeInsets(Rect viewport, float scale, out float safeTop, out float safeBottom)
        {
            Rect safeArea = Screen.safeArea;
            safeTop = Mathf.Clamp((Screen.height - safeArea.yMax - viewport.yMin) / scale, 0f, ContentTop);
            safeBottom = Mathf.Clamp((safeArea.yMin - (Screen.height - viewport.yMax)) / scale, 0f, ContentTop);
        }

        private static Rect BattleHudRect(float safeBottom) =>
            new Rect(18f, LayoutHeight - safeBottom - 6f - BattleHudHeight, LayoutWidth - 36f, BattleHudHeight);

        private void DrawHud(float safeBottom)
        {
            Rect area = BattleHudRect(safeBottom);
            GUI.BeginGroup(area);
            const float firstRow = 8f;
            const float secondRow = 40f;
            Fill(new Rect(0f, 0f, area.width, area.height), WithOpacity(Vibe20.Ink, 0.94f));
            DrawBar(new Rect(10f, 0f, area.width - 20f, 6f), hudWaveProgress, Vibe20.Cyan);
            GUI.Label(new Rect(12, firstRow, 193, BattleHudLineHeight), $"第 {stageIndex + 1} 关 · 第 {Wave}/{CurrentStage.Waves} 波", captionStyle);
            int seconds = Mathf.CeilToInt(WaveTimeLeft);
            bool forming = state == RunState.Fighting && !FormationReady;
            bool betweenWaves = state == RunState.BetweenWaves;
            GUI.Label(new Rect(211, firstRow, 130, BattleHudLineHeight),
                state == RunState.Paused ? "已暂停" : betweenWaves ? "本波结束" : forming ? "阵地就位中" : seconds == 0 ? "清理剩余" :
                $"本波 {seconds / 60:00}:{seconds % 60:00}", captionStyle);
            GUI.Label(new Rect(338, firstRow, 78, BattleHudLineHeight), $"击退 {kills}", compactHudHintStyle);
            if (state == RunState.Fighting || betweenWaves)
                DrawButton(new Rect(423, firstRow, 69, 30), "暂停", Steel, PauseBattle);
            GUI.Label(new Rect(12, secondRow, 163, BattleHudLineHeight), $"防线 {Mathf.CeilToInt(integrity)}/{Mathf.CeilToInt(MaxIntegrity)}", captionStyle);
            GUI.Label(new Rect(175, secondRow, 88, BattleHudLineHeight), $"构筑 {BuildRankCount}", captionStyle);
            string controlHint = waveBannerTime > 0f && state == RunState.Fighting
                ? WaveFormationName(Wave) : $"拖动{ControlWeaponName(selectedWeapon)}横移";
            if (forming)
            {
                controlHint = swapDock >= 0 ? $"{ControlWeaponName(requestedWeapon)}换到前排" :
                    deployingWeapon >= 0 ? $"{ControlWeaponName(deployingWeapon)}部署中" : "支援武器就位中";
            }
            else if (selectedWeapon == SniperWeapon)
            {
                bool validAim = sniperAiming && TrySniperDirection(out _);
                int charge = Mathf.FloorToInt(Mathf.Clamp01(sniperHeld / SniperAimDuration) * 100f);
                controlHint = sniperAiming
                    ? !validAim ? "拖向敌人恢复瞄准" : charge == 100 ? "满蓄力 · 松手贯穿" :
                        sniperHeld >= SniperMinHold ? $"松手开火 · {charge}%" : $"按住蓄力 · {charge}%"
                    : sniperCooldown > 0f ? dragSniperAim && dragPointer != NoPointer
                        ? "装填中 · 完成后开始瞄准" : $"{ControlWeaponName(SniperWeapon)}装填 {sniperCooldown:0.0}s"
                    : "按住拖动瞄准 · 松手开火";
            }
            else if (selectedWeapon == MortarWeapon && state == RunState.Fighting)
            {
                controlHint = mortarShotPending ? "已锁定落点 · 装填后发射" : dragPointer != NoPointer && dragMortarAim
                    ? mortarDelay > 0f ? "装填中 · 完成后开始蓄力"
                        : mortarAimHeld >= MortarChargeTime ? "蓄力完成 · 松手发射" : "蓄力中 · 可拖动选点"
                    : mortarDelay > 0f ? $"迫击炮装填 {mortarDelay:0.0}s" : "点击快射 · 按住蓄力";
            }
            else if (selectedWeapon == PrecisionCannon && state == RunState.Fighting && waveBannerTime <= 0f)
            {
                controlHint = CannonPrecisionReady ? "已稳炮 · 对线自动破甲" : "拖动对线 · 自动直射";
            }
            if (state == RunState.Fighting && !forming && !sniperAiming && !dragMortarAim && !stageBuildApplied)
            {
                if (selectedWeapon == MortarWeapon)
                {
                    if (buildDrop == BuildDrop.InSwarm && mortarDelay <= 0f && !dragMortarAim)
                        controlHint = "点击金色怪 · 夺取构筑";
                }
                else if (buildDrop == BuildDrop.InSwarm)
                    controlHint = "用主控击破金色怪";
                else if (buildDrop == BuildDrop.Recovered)
                    controlHint = "已夺取构筑 · 波末选";
                else if (buildDrop == BuildDrop.Missed)
                    controlHint = "构筑携带怪已逃脱";
            }
            bool loading = selectedWeapon == MortarWeapon && mortarDelay > 0f ||
                selectedWeapon == SniperWeapon && sniperCooldown > 0f;
            if (!forming && !sniperAiming && !loading && queuedControlWeapon >= 0)
                controlHint = $"下一波主控 {ControlWeaponName(queuedControlWeapon)}";
            if (state == RunState.Fighting && Time.unscaledTime < battleTechniqueUntil)
                controlHint = battleTechniqueHint;
            var hintArea = new Rect(266, secondRow, 224, BattleHudLineHeight);
            GUIContent hint = new GUIContent(controlHint);
            GUI.Label(hintArea, hint, statusStyle.CalcSize(hint).x <= hintArea.width ? statusStyle : compactHudHintStyle);
            bool critical = hudIntegrity < 0.3f;
            Color health = critical
                ? WithOpacity(Vibe20.Coral, 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 8f))
                : Vibe20.Mint;
            DrawBar(new Rect(10f, area.height - 6f, area.width - 20f, 6f), hudIntegrity, health);
            GUI.EndGroup();
        }

        private void DrawMortarHoldFeedback(Rect viewport, float scale)
        {
            if (state != RunState.Fighting || selectedWeapon != MortarWeapon ||
                dragPointer == NoPointer || !dragMortarAim || mortarMount == null)
                return;

            Vector3 screen = arenaCamera.WorldToScreenPoint(mortarMount.position + Vector3.up * 1.05f);
            float x = Mathf.Clamp((screen.x - viewport.x) / scale - 94f, 8f, LayoutWidth - 196f);
            float y = Mathf.Clamp((Screen.height - screen.y - viewport.y) / scale - 45f, 80f, LayoutHeight - 90f);
            bool reloading = mortarDelay > 0f;
            bool charged = !reloading && mortarAimHeld >= MortarChargeTime;
            float progress = reloading
                ? 1f - Mathf.Clamp01(mortarDelay / Mathf.Max(mortarReloadDuration, mortarDelay))
                : Mathf.Clamp01(mortarAimHeld / MortarChargeTime);
            string label = reloading ? $"装填 {mortarDelay:0.0}s · 保持按住" :
                charged ? "蓄力完成 · 松手发射" : "正在蓄力";
            Color accent = reloading ? Vibe20.Cyan : charged ? Vibe20.Mint : Vibe20.Gold;
            Fill(new Rect(x, y, 188f, 49f), WithOpacity(Vibe20.Ink, 0.94f));
            Fill(new Rect(x, y, 3f, 49f), accent);
            GUI.Label(new Rect(x + 10f, y + 5f, 174f, 28f), label, compactHudHintStyle);
            DrawBar(new Rect(x + 10f, y + 37f, 168f, 6f), progress, accent);
        }

        private string battleTechniqueHint;
        private float battleTechniqueUntil;

        private void ShowBattleTechnique(string hint)
        {
            battleTechniqueHint = hint;
            battleTechniqueUntil = Time.unscaledTime + 1.3f;
        }

        private void DrawWaveTransition()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            float fadeIn = (WaveTransitionDuration - waveTransitionRemaining) / 0.18f;
            float opacity = Mathf.Clamp01(Mathf.Min(fadeIn, waveTransitionRemaining / 0.24f));
            string title = $"第 {Wave + 1} 波即将开始";
            var titleArea = new Rect(30f, LayoutHeight * 0.5f - 28f, LayoutWidth - 60f, 56f);
            Color previous = GUI.color;
            GUI.color = WithOpacity(Vibe20.Ink, opacity);
            GUI.Label(new Rect(titleArea.position + Vector2.one * 2f, titleArea.size), title, waveTransitionStyle);
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.Label(titleArea, title, waveTransitionStyle);
            GUI.color = previous;
        }

        private void DrawBattlePause()
        {
            DrawOverlay(new Rect(30, 234, 480, 498), Mint);
            GUI.Label(new Rect(55, 252, 430, 61), "战斗暂停", titleStyle);
            bool hasNextWave = Wave < CurrentStage.Waves;
            string instruction = hasNextWave ? "选择下一波的主控武器" : "本关最后一波";
            GUI.Label(new Rect(56, 313, 430, 32), instruction, captionStyle);
            int nextWeapon = queuedControlWeapon >= 0 ? queuedControlWeapon : requestedWeapon;
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                int choice = weapon;
                bool unlocked = WeaponAvailableAt(weapon, Wave);
                bool available = CanQueueControlWeapon(weapon);
                string role = hasNextWave && weapon == nextWeapon ? "下一波主控" :
                    !unlocked ? (available ? "下波可用" : "未解锁") :
                    weapon == requestedWeapon ? "本波主控" : $"支援倍率 {SupportDamageScale(weapon):0%}";
                DrawButton(new Rect(55, 358 + weapon * 83, 430, 66), $"{ControlWeaponName(weapon)}    {role}",
                    weapon == nextWeapon ? Mint : Steel, () => SelectControlWeapon(choice), available);
            }
            DrawButton(new Rect(55, 626, 430, 54), "继续战斗", Mint, ResumeBattle);
        }

        private void DrawWaveControlChoice()
        {
            DrawOverlay(new Rect(30, 234, 480, 430), Mint);
            GUI.Label(new Rect(55, 252, 430, 61), "选择本波主控", titleStyle);
            string subtitle = choosingRetryWeapon ? $"防线已修复 · 重打第 {Wave} 波" : "新武器已就位";
            GUI.Label(new Rect(56, 313, 430, 32), subtitle, captionStyle);
            int row = 0;
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                if (!WeaponAvailableAt(weapon, Wave))
                    continue;

                int choice = weapon;
                bool current = weapon == selectedWeapon;
                string label = current ? $"继续使用{ControlWeaponName(weapon)}" : $"换成{ControlWeaponName(weapon)}";
                DrawButton(new Rect(55, 356 + row * 83, 430, 66), label,
                    current ? Steel : Mint, () => SelectWaveControlWeapon(choice), true, null);
                row++;
            }
        }

        private static string ControlWeaponName(int weapon)
        {
            return weapon switch
            {
                PrecisionCannon => "赤隼",
                MortarWeapon => "坠星",
                SniperWeapon => "夜哨",
                _ => string.Empty
            };
        }

        private static string WorkshopUpgradeName(bool gun) =>
            gun ? $"{ControlWeaponName(PrecisionCannon)}火力" : "防线加固";

        private void DrawControlWeaponPicker(float y)
        {
            bool openingStage = stageIndex == 0;
            GUI.Label(new Rect(32, y, 202, 40), openingStage ? "首发武器" : "前排主控", labelStyle);
            GUI.Label(new Rect(246, y, 261, 40), openingStage ? "开战前任选一把" : "其他武器自动支援", statusStyle);
            int choice = openingStage ? openingWeapon : requestedWeapon;
            for (int i = PrecisionCannon; i <= SniperWeapon; i++)
            {
                int weapon = i;
                bool chosen = choice == weapon;
                string role = chosen ? openingStage ? "当前首发" : "当前主控" : openingStage ? "可选首发" : "自动支援";
                Rect card = new Rect(32 + i * 162, y + 49, 152, 218);
                Color accent = WeaponAccent[weapon];
                bool held = GUI.enabled && card.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
                Rect face = card;
                if (held)
                    face.y += 2f;
                Rect status = new Rect(face.x + 8f, face.y + 8f, face.width - 16f, 35f);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(new Rect(face.x, face.y + 4f, face.width, face.height), Vibe20.Ink);
                    Fill(face, chosen ? Vibe20.Navy : Vibe20.Steel);
                    Fill(new Rect(face.x, face.y, face.width, chosen ? 3f : 1f),
                        chosen ? accent : (Color)Vibe20.Slate);
                    Fill(status, chosen ? Vibe20.Ink : Vibe20.Steel);
                    Fill(new Rect(face.x + 13f, face.y + 130f, face.width - 26f, 1f), Vibe20.Slate);
                    DrawHomeWeaponArt(face, weapon, chosen, accent);
                }

                if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    PlayUiSound(UiSound.Click);
                    SelectControlWeapon(weapon);
                }
                GUI.Label(status, role, homeWeaponStatusStyle);
                GUI.Label(new Rect(face.x, face.y + 132f, face.width, 44f), ControlWeaponName(weapon),
                    homeWeaponTitleStyle);
                string specialty = weapon == PrecisionCannon ? "横移截击" :
                    weapon == MortarWeapon ? "范围清潮" : "蓄力斩首";
                GUI.Label(new Rect(face.x, face.y + 177f, face.width, 29f), specialty,
                    homeWeaponCaptionStyle);
            }
        }

        private void DrawHomeWeaponArt(Rect card, int weapon, bool chosen, Color accent)
        {
            Texture art = PaintedWeaponPreview(weaponShowcaseArt[weapon], weapon);
            if (art == null)
                return;

            float pulse = chosen ? Mathf.Sin(Time.unscaledTime * 3.4f) : 0f;
            var pad = new Rect(card.x + 39f, card.y + 125f, card.width - 78f, 3f);
            Fill(pad, new Color(accent.r, accent.g, accent.b, chosen ? 0.69f + 0.18f * pulse : 0.23f));

            if (weapon == SniperWeapon && sniperShowcaseDeck != null)
                GUI.DrawTexture(new Rect(card.x + 43f, card.y + 103f, 66f, 22f),
                    PaintedWeaponPreview(sniperShowcaseDeck, weapon), ScaleMode.ScaleToFit, true);
            GUI.DrawTexture(new Rect(card.x + 11f, card.y + 45f + pulse * 2.3f, card.width - 22f, 79f),
                art, ScaleMode.ScaleToFit, true);
        }

        private void DrawSupportUnlock()
        {
            DrawOverlay(new Rect(30, 260, 480, 416), Mint);
            GUI.Label(new Rect(55, 281, 430, 61), "选择支援武器", titleStyle);
            GUI.Label(new Rect(56, 347, 430, 34), "本波解锁一把 · 另一把第 4 波到达", captionStyle);
            for (int index = 0; index < 2; index++)
            {
                int choice = OpeningSupportOption(index);
                Color accent = WeaponAccent[choice];
                Rect card = new Rect(55f + index * 222f, 399f, 208f, 230f);
                DrawButton(card, string.Empty, Mint, () => SelectFirstSupportWeapon(choice), true, null, face =>
                {
                    Fill(new Rect(face.x + 12f, face.y + 12f, face.width - 24f, 3f), accent);
                    DrawHomeWeaponArt(face, choice, false, accent);
                    GUI.Label(new Rect(face.x, face.y + 139f, face.width, 42f), ControlWeaponName(choice), homeWeaponTitleStyle);
                    string specialty = choice == PrecisionCannon ? "快速直射 · 连续压制" :
                        choice == MortarWeapon ? "全场抛射 · 范围清群" : "贯穿弹道 · 一枪清线";
                    GUI.Label(new Rect(face.x, face.y + 185f, face.width, 33f), specialty, homeWeaponCaptionStyle);
                });
            }
        }

        private void DrawResults(bool won)
        {
            Color accent = won ? Mint : Coral;
            DrawOverlay(new Rect(30, 250, 480, 500), accent);
            GUI.Label(new Rect(55, 298, 430, 66), won ? "防线守住了" : "防线失守", titleStyle);
            GUI.Label(new Rect(55, 371, 430, 42), $"{CurrentStage.Name}   ·   第 {Wave}/{CurrentStage.Waves} 波", labelStyle);
            string rewardLabel = won ? (firstClear ? "首通零件" : "重打零件") : "零件";
            GUI.Label(new Rect(55, 427, 430, 40), $"击倒 {kills}     构筑 {BuildRankCount}     {rewardLabel} +{runReward * (bonusClaimed ? 2 : 1)}", captionStyle);
            if (won && stageIndex == 0)
            {
                string buildStatus = progress.stageBuilds[0] > 0 ? "已保存本关构筑 · 后续关卡生效" :
                    "本局未夺取构筑 · 可重打本关";
                GUI.Label(new Rect(55, 467, 430, 28), buildStatus, captionStyle);
            }

            if (won && stageIndex < UnlockedStage)
                DrawButton(new Rect(55, 496, 430, 67), "进入下一战区", Mint, StartNextStage);
            else
                DrawButton(new Rect(55, 496, 430, 67), "再战一局", Mint, ResetRun);

            if (won)
                DrawButton(new Rect(55, 575, 430, 58), bonusClaimed ? "双倍奖励已领" : "观看广告 · 双倍零件",
                    Amber, () => OpenAd(RewardAd.DoubleVictory), !bonusClaimed);
            else if (CanRetryWave)
                DrawButton(new Rect(55, 575, 430, 58), $"看广告重打本波 · 耐久 {RetryWaveIntegrityScale:0%}",
                    Amber, () => OpenAd(RewardAd.RetryWave));

            DrawButton(new Rect(55, won || CanRetryWave ? 650 : 580, 430, 58),
                "返回备战", Amber, ReturnToBase, sound: UiSound.Back);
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
                Color backdrop = Vibe20.Steel;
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
                string status = placement == RewardAd.RetryWave
                    ? AdFinished ? "播放完成，关闭可重打本波" : $"剩余 {seconds} 秒 · 完整观看可重打本波"
                    : AdFinished ? $"播放完成，关闭可领 {amount} 个零件" : $"剩余 {seconds} 秒 · 完整观看可领 {amount} 个零件";
                GUI.Label(new Rect(28, 772, 484, 46), status, labelStyle);
            }

            if (!confirmAdExit)
                return;

            Fill(new Rect(0f, 0f, LayoutWidth, ContentHeight), WithOpacity(Vibe20.Ink, 0.74f));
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
            if (selectedUpgradeCard >= 0)
            {
                DrawUpgradeRecipient(choices[selectedUpgradeCard]);
                return;
            }

            GUI.Label(new Rect(55, 252, 430, 61), "选择武器构筑", titleStyle);
            GUI.Label(new Rect(56, 313, 430, 30), "三选一 · 武器强化可指定装配", captionStyle);

            for (int i = 0; i < Mathf.Min(choices.Length, eligibleUpgrades.Count); i++)
            {
                Rect card = new Rect(55, 365 + i * 108, 430, 93);
                Upgrade upgrade = choices[i];
                bool focused = card.Contains(Event.current.mousePosition);
                UpgradeKind kind = GetUpgradeKind(upgrade);
                Color panel = kind == UpgradeKind.Mechanic ? Vibe20.Plum : kind == UpgradeKind.Repair ? Vibe20.Forest : Vibe20.Navy;
                Color accent = kind == UpgradeKind.Mechanic ? Vibe20.Coral : kind == UpgradeKind.Repair ? Vibe20.Mint : Vibe20.Cyan;
                Fill(new Rect(card.x + 2f, card.y + 4f, card.width, card.height), Vibe20.Ink);
                Fill(card, focused ? Color.Lerp(panel, Vibe20.Ivory, 0.12f) : panel);
                Fill(new Rect(card.x + 5f, card.y + 12f, 3f, card.height - 24f), accent);
                Fill(new Rect(card.xMax - 108f, card.y + 12f, 96f, 30f), Vibe20.Ink);
                DrawUpgradeIcon(new Rect(card.x + 27, card.y + 17, 54, 58), upgrade);
                GUI.Label(new Rect(card.x + 98, card.y + 8, 215, 38), $"{i + 1}   {UpgradeName(upgrade)}", labelStyle);
                GUI.Label(new Rect(card.xMax - 102f, card.y + 12f, 84f, 30f), UpgradeKindName(kind), compactHudHintStyle);
                GUI.Label(new Rect(card.x + 98, card.y + 49, 308, 28), UpgradeDescription(upgrade), captionStyle);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                {
                    PickUpgrade(i);
                    break;
                }
            }
        }

        private static string UpgradeKindName(UpgradeKind kind) => kind switch
        {
            UpgradeKind.Mechanic => "机制改造",
            UpgradeKind.Repair => "应急修复",
            _ => "数值强化"
        };

        private void DrawUpgradeRecipient(Upgrade upgrade)
        {
            GUI.Label(new Rect(55, 252, 430, 61), "装配" + UpgradeName(upgrade), titleStyle);
            GUI.Label(new Rect(56, 313, 430, 30),
                $"{UpgradeKindName(GetUpgradeKind(upgrade))} · 支援位也生效", captionStyle);
            int owner = UpgradeWeapon(upgrade);
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                int recipient = weapon;
                bool allowed = CanAssignUpgrade(upgrade, weapon);
                string detail = !WeaponAvailableAt(weapon, Wave) ? "未解锁" :
                    !allowed ? (owner >= 0 && owner != weapon ? "不兼容" : "已满级") :
                    weapon == selectedWeapon ? "当前主控" : "自动支援";
                var row = new Rect(55, 358 + weapon * 83, 430, 66);
                DrawButton(row, $"{ControlWeaponName(weapon)}    {detail}", Mint,
                    () => AssignUpgrade(recipient), allowed, null);
            }
            DrawButton(new Rect(55, 626, 430, 54), "返回强化列表", Steel, () => selectedUpgradeCard = -1);
        }

        private static int UpgradeUnlockStage(Upgrade upgrade)
        {
            if (upgrade <= Upgrade.Mortar)
                return 1;
            if (upgrade <= Upgrade.ArmorBreaker)
                return 4;
            return upgrade <= Upgrade.MortarRim ? 7 : 10;
        }

        private static int UpgradeWeapon(Upgrade upgrade)
        {
            if (upgrade == Upgrade.Power || upgrade == Upgrade.Rate || upgrade == Upgrade.Chill ||
                upgrade == Upgrade.Mortar || upgrade == Upgrade.Twin)
                return -1;
            if (upgrade >= Upgrade.SniperFocus)
                return SniperWeapon;
            if (upgrade == Upgrade.Blast ||
                (upgrade >= Upgrade.MortarCycle && upgrade <= Upgrade.MortarRim))
                return MortarWeapon;
            return PrecisionCannon;
        }

        private static int UpgradeRankLimit(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.ArmorBreaker: return 4;
                case Upgrade.Twin: return 4;
                case Upgrade.MuzzleVelocity:
                case Upgrade.MortarChill:
                case Upgrade.SniperFocus:
                case Upgrade.SniperReload:
                case Upgrade.SniperStagger: return 5;
                default: return upgrade > Upgrade.Mortar ? 6 : int.MaxValue;
            }
        }

        private static string UpgradeName(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Power: return "重型弹";
                case Upgrade.Rate: return "加速供弹";
                case Upgrade.Twin: return "双列射击";
                case Upgrade.Blast: return "落点震爆";
                case Upgrade.Chill: return "低温弹";
                case Upgrade.Mortar: return "增强药包";
                case Upgrade.MuzzleVelocity: return "高速导轨";
                case Upgrade.Shockwave: return "冲击扩散";
                case Upgrade.BlastPressure: return "余震增压";
                case Upgrade.ArmorBreaker: return "破甲弹芯";
                case Upgrade.MortarCycle: return "连发装填";
                case Upgrade.MortarCenter: return "集中爆点";
                case Upgrade.MortarChill: return "寒霜爆圈";
                case Upgrade.MortarRim: return "外圈破片";
                case Upgrade.SniperFocus: return "快速聚焦";
                case Upgrade.SniperHunter: return "巨兽猎手";
                case Upgrade.SniperFinish: return "压线终结";
                case Upgrade.SniperReload: return "滑轨装填";
                case Upgrade.SniperStagger: return "遏制射击";
                case Upgrade.RepairGate: return "修复防线";
                default: return string.Empty;
            }
        }

        private string UpgradeDescription(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Power: return "提高所选武器每发的基础伤害";
                case Upgrade.Rate: return "供弹加快 · 坠星 12%，其余 24%";
                case Upgrade.Twin: return "追加副弹 · 基础伤害 52% 起";
                case Upgrade.Blast: return "迫击炮爆炸半径 +0.12，伤害 +2";
                case Upgrade.Chill: return "命中减速 52% · 首级 1.35 秒";
                case Upgrade.Mortar: return "所选武器每发基础伤害 +5";
                case Upgrade.MuzzleVelocity: return "直射弹每级增加 16% 基础弹速";
                case Upgrade.Shockwave: return "直射命中余波半径 +0.08";
                case Upgrade.BlastPressure: return "直射余波伤害每级增加 18%";
                case Upgrade.ArmorBreaker: return "直射弹对带甲壳的变种更有效";
                case Upgrade.MortarCycle: return $"缩短{ControlWeaponName(MortarWeapon)}发射间隔，上限 6 级";
                case Upgrade.MortarCenter: return "强化落点中心的伤害，上限 6 级";
                case Upgrade.MortarChill: return $"{ControlWeaponName(MortarWeapon)}爆炸附带减速，上限 5 级";
                case Upgrade.MortarRim: return "提高爆炸外圈伤害，上限 6 级";
                case Upgrade.SniperFocus: return "瞄准范围收束更快，上限 5 级";
                case Upgrade.SniperHunter: return "狙击大型目标增伤，上限 6 级";
                case Upgrade.SniperFinish: return "对血量低于 30% 的敌人增伤";
                case Upgrade.SniperReload: return $"{ControlWeaponName(SniperWeapon)}换弹更快，上限 5 级";
                case Upgrade.SniperStagger: return $"{ControlWeaponName(SniperWeapon)}命中短暂减速，上限 5 级";
                case Upgrade.RepairGate: return "立即回满防线耐久";
                default: return string.Empty;
            }
        }

        private void DrawButton(Rect area, string text, Color color, System.Action action, bool available = true,
            UiSound? sound = UiSound.Click, System.Action<Rect> drawContent = null)
        {
            PanelSkin skin = !available ? PanelSkin.Disabled : color == Mint ? actionPanelSkin : PanelSkin.Secondary;
            bool held = available && GUI.enabled && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            Rect face = area;
            if (held)
            {
                face.y += 2f;
            }
            DrawPanelSkin(face, skin);

            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && available;
            if (GUI.Button(area, drawContent == null ? text : string.Empty, buttonStyle))
            {
                if (sound.HasValue)
                    PlayUiSound(sound.Value);
                action();
            }
            GUI.enabled = wasEnabled;
            drawContent?.Invoke(face);
        }

        private static void BeginCenteredContent()
        {
            GUI.BeginGroup(new Rect(0f, ContentTop, LayoutWidth, ContentHeight));
        }

        private static void DrawFullShade()
        {
            Fill(new Rect(0f, 0f, LayoutWidth, LayoutHeight), WithOpacity(Vibe20.Ink, 0.74f));
        }

        private void DrawOverlay(Rect panel, Color accent)
        {
            DrawPanelSkin(panel, overlayPanelSkin);
            Fill(new Rect(panel.x + 55, panel.y + 16, panel.width - 110, 2), accent);
        }

        private void DrawBar(Rect area, float fraction, Color fill)
        {
            Fill(area, Vibe20.Steel);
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
