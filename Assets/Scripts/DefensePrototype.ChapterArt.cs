using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private static class Vibe20
        {
            // Original sRGB swatches from SpicyGame's CC0 VIBE-20 palette.
            public static readonly Color32 Ink = new Color32(28, 22, 45, 255);
            public static readonly Color32 Plum = new Color32(102, 11, 97, 255);
            public static readonly Color32 Red = new Color32(218, 36, 36, 255);
            public static readonly Color32 Coral = new Color32(255, 115, 115, 255);
            public static readonly Color32 Sand = new Color32(255, 208, 156, 255);
            public static readonly Color32 Ivory = new Color32(255, 238, 229, 255);
            public static readonly Color32 Yellow = new Color32(254, 231, 97, 255);
            public static readonly Color32 Gold = new Color32(255, 183, 0, 255);
            public static readonly Color32 Orange = new Color32(247, 118, 34, 255);
            public static readonly Color32 Rust = new Color32(185, 79, 56, 255);
            public static readonly Color32 Maroon = new Color32(132, 36, 15, 255);
            public static readonly Color32 Steel = new Color32(62, 74, 109, 255);
            public static readonly Color32 Slate = new Color32(90, 112, 136, 255);
            public static readonly Color32 Silver = new Color32(150, 163, 176, 255);
            public static readonly Color32 Mint = new Color32(7, 229, 160, 255);
            public static readonly Color32 Cyan = new Color32(0, 153, 219, 255);
            public static readonly Color32 Navy = new Color32(18, 78, 137, 255);
            public static readonly Color32 Forest = new Color32(0, 122, 73, 255);
            public static readonly Color32 Green = new Color32(67, 189, 53, 255);
            public static readonly Color32 Lime = new Color32(167, 255, 25, 255);
        }

        [Header("Chapter Grounds")]
        [SerializeField] private SpriteRenderer battlefieldArt;
        [SerializeField] private Sprite[] chapterGrounds;

        private static readonly Vector2 BattlefieldSize = new Vector2(
            2f * PortraitCameraSize * LayoutWidth / LayoutHeight, 2f * PortraitCameraSize) +
            Vector2.one * (2f * MaximumImpactCameraOffset + 0.02f);
        private Texture2D preparationPortrait;
        private Texture2D[] beaconLoopSheets;
        private Material interfacePalette;
        private RenderTexture preparationPaletteView;
        private RenderTexture beaconPaletteView;
        private int paintedBeaconFrame = -1;
        private static readonly int InterfaceSourceRect = Shader.PropertyToID("_SourceRect");
        private const int BeaconSheetColumns = 6;
        private const int BeaconFramesPerSheet = 36;
        private const int BeaconFrameWidth = 320;
        private const int BeaconFrameHeight = 292;
        private const int BeaconFramePadding = 2;
        private const int BeaconFramesPerSecond = 12;
        [SerializeField] private SpriteRenderer blastWallFace;
        [SerializeField] private SpriteRenderer gunEmplacement;
        private readonly SpriteRenderer[] runwayLights = new SpriteRenderer[8];
        private Material battlefieldPalette;
        private readonly Material[] enemyPalettes = new Material[(int)EnemyType.Stonekin + 1];

        private void PrepareBattlePalette()
        {
            Shader shader = Resources.Load<Shader>("DefenseArena/BattlePalette");
            if (shader == null || !shader.isSupported)
                return;

            if (battlefieldArt != null)
            {
                battlefieldPalette = new Material(shader) { name = "VIBE-20 battlefield" };
                SetArtPalette(battlefieldPalette, new Vector4(1f, 0f, 0f, 0f), Vibe20.Ink, Vibe20.Steel,
                    Vibe20.Slate, 0.37f, 0.65f);
                battlefieldArt.sharedMaterial = battlefieldPalette;
            }

            foreach (EnemyType type in new[] { EnemyType.Critter, EnemyType.EmberRunner, EnemyType.BoneOgre,
                         EnemyType.Boss, EnemyType.Colossus })
            {
                var material = new Material(shader) { name = "VIBE-20 " + type };
                ApplyCreaturePalette(material, type);
                enemyPalettes[(int)type] = material;
            }
        }

        private static void ApplyCreaturePalette(Material material, EnemyType type)
        {
            var red = new Vector4(0f, 1f, 0f, 0f);
            var teal = new Vector4(1f, 0f, 0f, 0f);
            var plum = new Vector4(0f, 1f, 0f, 0f);
            switch (type)
            {
                case EnemyType.Critter:
                    SetArtPalette(material, new Vector4(0f, 0f, 1f, 0f), Vibe20.Forest,
                        Vibe20.Green, Vibe20.Lime, 0.49f, 0.70f);
                    break;
                case EnemyType.Grunt:
                    SetArtPalette(material, red, Vibe20.Maroon, Vibe20.Rust, Vibe20.Orange, 0.38f, 0.65f);
                    break;
                case EnemyType.Runner:
                    SetArtPalette(material, new Vector4(0f, 0f, 0f, 1f), Vibe20.Ink, Vibe20.Plum,
                        Vibe20.Silver, 0.42f, 0.74f);
                    break;
                case EnemyType.Heavy:
                    SetArtPalette(material, Vector4.zero, Vibe20.Rust, Vibe20.Sand,
                        Vibe20.Ivory, 0.61f, 0.84f, new Vector4(0f, 0f, 1f, 0f));
                    break;
                case EnemyType.Stonekin:
                    SetArtPalette(material, Vector4.zero, Vibe20.Ink, Vibe20.Steel, Vibe20.Silver, 0.33f, 0.58f, plum);
                    break;
                case EnemyType.Moonwing:
                    SetArtPalette(material, Vector4.zero, Vibe20.Navy, Vibe20.Cyan, Vibe20.Mint, 0.40f, 0.75f, teal);
                    break;
                case EnemyType.EmberRunner:
                    SetArtPalette(material, red, Vibe20.Maroon, Vibe20.Orange, Vibe20.Yellow, 0.53f, 0.85f);
                    break;
                case EnemyType.BoneOgre:
                    SetArtPalette(material, Vector4.zero, Vibe20.Ink, Vibe20.Forest, Vibe20.Green, 0.33f, 0.57f, teal);
                    break;
                case EnemyType.Boss:
                    SetArtPalette(material, Vector4.zero, Vibe20.Maroon, Vibe20.Rust, Vibe20.Coral, 0.33f, 0.57f, teal);
                    break;
                case EnemyType.Colossus:
                    SetArtPalette(material, Vector4.zero, Vibe20.Ink, Vibe20.Plum, Vibe20.Coral, 0.32f, 0.76f, plum);
                    break;
                case EnemyType.BuildCarrier:
                    SetArtPalette(material, Vector4.zero, Vibe20.Ink, Vibe20.Navy, Vibe20.Cyan, 0.30f, 0.54f, teal);
                    break;
            }
        }

        private static void SetArtPalette(Material material, Vector4 source, Color dark, Color middle, Color light,
            float shadowEdge, float highlightEdge, Vector4 extraSource = default)
        {
            material.SetVector("_PaletteSource", source);
            material.SetVector("_PaletteSourceExtra", extraSource);
            material.SetVector("_PaletteBands", new Vector4(shadowEdge, highlightEdge, 1f, 0f));
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            material.SetVector("_PaletteDark", linear ? dark.linear : dark);
            material.SetVector("_PaletteMiddle", linear ? middle.linear : middle);
            material.SetVector("_PaletteLight", linear ? light.linear : light);
        }

        private void PrepareChapterGrounds()
        {
            if (battlefieldArt != null && battlefieldArt.sprite != null)
            {
                FitBattlefieldArt();
                for (int i = 0; i < runwayLights.Length; i++)
                {
                    var light = new GameObject("Runway edge light").AddComponent<SpriteRenderer>();
                    light.transform.SetParent(battlefieldArt.transform, false);
                    light.sprite = square;
                    light.sortingLayerID = battlefieldArt.sortingLayerID;
                    light.sortingOrder = battlefieldArt.sortingOrder + 1;
                    runwayLights[i] = light;
                }
                UpdateRunwayLights();
            }
        }

        private void PrepareDefenseDepth()
        {
            Sprite wall = blastWallFace == null ? Resources.Load<Sprite>("DefenseArena/BlastWall") : null;
            if (wall != null)
            {
                blastWallFace = Shape("Blast wall facing", wall, new Vector2(0f, GateY - 0.20f * FormationArtScale),
                    new Vector2(5.58f / wall.bounds.size.x, 0.85f * FormationArtScale / wall.bounds.size.y), Color.white, 2);
                Shape("Blast wall contact shadow", square, new Vector2(0f, GateY - 0.52f * FormationArtScale),
                    new Vector2(5.65f, 0.32f * FormationArtScale), new Color(0.03f, 0.07f, 0.17f, 0.45f), 1);
            }

            Sprite platform = gunEmplacement == null ? Resources.Load<Sprite>("DefenseArena/GunEmplacement") : null;
            if (platform != null)
            {
                Vector2 origin = ShotOrigin;
                Shape("Gun emplacement contact shadow", circle, origin + Vector2.down * (0.61f * HeavyCannonArtScale),
                    new Vector2(2.52f, 0.54f) * HeavyCannonArtScale, new Color(0.03f, 0.07f, 0.17f, 0.50f), 1);
                gunEmplacement = Shape("Gun emplacement", platform, origin + Vector2.down * (0.27f * FormationArtScale),
                    new Vector2(2.34f / platform.bounds.size.x, 1.48f / platform.bounds.size.y), Color.white, 5);
            }
        }

        private void UpdateRunwayLights()
        {
            if (runwayLights[0] == null || battlefieldArt.sprite == null)
                return;

            Bounds ground = battlefieldArt.sprite.bounds;
            Vector2 lightSpriteSize = square.bounds.size;
            float time = Time.time;
            for (int i = 0; i < runwayLights.Length; i++)
            {
                int side = i / 4;
                int lamp = i % 4;
                float phase = Mathf.Repeat(time / 2.8f + side * 0.5f - lamp * 0.17f, 1f);
                float brightness = Mathf.Clamp01(1f - Mathf.Abs(phase - 0.25f) * 4f);
                float x = side == 0 ? 0.032f : 0.968f;
                float y = 0.20f + lamp * 0.20f;
                SpriteRenderer light = runwayLights[i];
                light.transform.localPosition = new Vector3(
                    Mathf.Lerp(ground.min.x, ground.max.x, x), Mathf.Lerp(ground.min.y, ground.max.y, y), 0f);
                light.transform.localScale = new Vector3(
                    ground.size.x * 0.012f / lightSpriteSize.x, ground.size.y * 0.012f / lightSpriteSize.y, 1f);
                light.color = new Color(1f, 0.68f + brightness * 0.27f, 0.23f + brightness * 0.36f,
                    0.18f + brightness * 0.77f);
            }
        }

        private void SelectChapterGround()
        {
            if (battlefieldArt == null || chapterGrounds == null)
                return;

            int chapter = stageIndex / ChapterSize;
            if (chapter >= chapterGrounds.Length || chapterGrounds[chapter] == null)
                return;

            Sprite ground = chapterGrounds[chapter];
            battlefieldArt.sprite = ground;
            FitBattlefieldArt();
        }

        private void FitBattlefieldArt()
        {
            Vector2 bounds = battlefieldArt.sprite.bounds.size;
            battlefieldArt.transform.localScale = new Vector3(
                BattlefieldSize.x / bounds.x, BattlefieldSize.y / bounds.y, battlefieldArt.transform.localScale.z);
        }

        private void DrawPreparationBackground()
        {
            if (preparationPortrait == null || Event.current.type != EventType.Repaint)
                return;

            if (preparationPaletteView != null && !preparationPaletteView.IsCreated())
                RecolorInterfaceArt(preparationPortrait, preparationPaletteView, new Rect(0f, 0f, 1f, 1f));
            GUI.DrawTexture(new Rect(0f, 0f, LayoutWidth, LayoutHeight),
                preparationPaletteView != null ? (Texture)preparationPaletteView : preparationPortrait);
            if (beaconLoopSheets == null || beaconLoopSheets.Length == 0)
                return;

            int frameCount = beaconLoopSheets.Length * BeaconFramesPerSheet;
            int frame = (int)(Time.unscaledTimeAsDouble * BeaconFramesPerSecond % frameCount);
            Texture2D sheet = beaconLoopSheets[frame / BeaconFramesPerSheet];
            Rect area = new Rect(LayoutWidth - BeaconFrameWidth, 0f, BeaconFrameWidth, BeaconFrameHeight);
            Rect uv = BeaconFrameUv(frame % BeaconFramesPerSheet, sheet);
            if (beaconPaletteView == null)
            {
                GUI.DrawTextureWithTexCoords(area, sheet, uv);
                return;
            }
            if (paintedBeaconFrame != frame || !beaconPaletteView.IsCreated())
            {
                RecolorInterfaceArt(sheet, beaconPaletteView, uv);
                paintedBeaconFrame = frame;
            }
            GUI.DrawTexture(area, beaconPaletteView);
        }

        private void PrepareInterfacePalette()
        {
            Shader shader = Resources.Load<Shader>("DefenseUI/InterfacePalette");
            if (preparationPortrait == null || shader == null || !shader.isSupported)
                return;

            interfacePalette = new Material(shader) { name = "VIBE-20 interface art" };
            Color[] colors =
            {
                Vibe20.Ink, Vibe20.Steel, Vibe20.Slate, Vibe20.Silver, Vibe20.Navy, Vibe20.Cyan,
                Vibe20.Maroon, Vibe20.Rust, Vibe20.Orange, Vibe20.Gold, Vibe20.Sand, Vibe20.Ivory, Vibe20.Yellow,
                Vibe20.Forest, Vibe20.Mint
            };
            var swatches = new Vector4[colors.Length];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < swatches.Length; i++)
                swatches[i] = linear ? colors[i].linear : colors[i];
            interfacePalette.SetVectorArray("_Swatches", swatches);

            preparationPaletteView = new RenderTexture((int)LayoutWidth, (int)LayoutHeight, 0, RenderTextureFormat.ARGB32);
            RecolorInterfaceArt(preparationPortrait, preparationPaletteView, new Rect(0f, 0f, 1f, 1f));
            if (beaconLoopSheets.Length > 0)
                beaconPaletteView = new RenderTexture(BeaconFrameWidth, BeaconFrameHeight, 0, RenderTextureFormat.ARGB32);
        }

        private void RecolorInterfaceArt(Texture source, RenderTexture destination, Rect uv)
        {
            interfacePalette.SetVector(InterfaceSourceRect, new Vector4(uv.width, uv.height, uv.x, uv.y));
            RenderTexture previous = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            try
            {
                GL.sRGBWrite = destination.sRGB;
                Graphics.Blit(source, destination, interfacePalette);
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgbWrite;
            }
        }

        private void ReleaseInterfacePalette()
        {
            Destroy(interfacePalette);
            Destroy(preparationPaletteView);
            Destroy(beaconPaletteView);
            if (upgradePaletteViews != null)
                foreach (RenderTexture view in upgradePaletteViews)
                    Destroy(view);
        }

        private static Rect BeaconFrameUv(int frame, Texture2D sheet)
        {
            int x = frame % BeaconSheetColumns * (BeaconFrameWidth + 2 * BeaconFramePadding) + BeaconFramePadding;
            int y = frame / BeaconSheetColumns * (BeaconFrameHeight + 2 * BeaconFramePadding) + BeaconFramePadding;
            return new Rect((float)x / sheet.width, 1f - (float)(y + BeaconFrameHeight) / sheet.height,
                (float)BeaconFrameWidth / sheet.width, (float)BeaconFrameHeight / sheet.height);
        }
    }
}
