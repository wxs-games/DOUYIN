using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Header("Chapter Grounds")]
        [SerializeField] private SpriteRenderer battlefieldArt;
        [SerializeField] private Sprite[] chapterGrounds;

        private static readonly Vector2 BattlefieldSize = new Vector2(
            2f * PortraitCameraSize * LayoutWidth / LayoutHeight + 0.01f, 2f * PortraitCameraSize + 0.02f);
        private Texture2D preparationPortrait;
        private Texture2D[] beaconLoopSheets;
        private const int BeaconSheetColumns = 6;
        private const int BeaconFramesPerSheet = 36;
        private const int BeaconFrameWidth = 320;
        private const int BeaconFrameHeight = 292;
        private const int BeaconFramePadding = 2;
        private const int BeaconFramesPerSecond = 12;
        [SerializeField] private SpriteRenderer blastWallFace;
        [SerializeField] private SpriteRenderer gunEmplacement;
        private readonly SpriteRenderer[] runwayLights = new SpriteRenderer[8];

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

            GUI.DrawTexture(new Rect(0f, 0f, LayoutWidth, LayoutHeight), preparationPortrait);
            if (beaconLoopSheets == null || beaconLoopSheets.Length == 0)
                return;

            int frameCount = beaconLoopSheets.Length * BeaconFramesPerSheet;
            int frame = (int)(Time.unscaledTimeAsDouble * BeaconFramesPerSecond % frameCount);
            Texture2D sheet = beaconLoopSheets[frame / BeaconFramesPerSheet];
            Rect area = new Rect(LayoutWidth - BeaconFrameWidth, 0f, BeaconFrameWidth, BeaconFrameHeight);
            GUI.DrawTextureWithTexCoords(area, sheet, BeaconFrameUv(frame % BeaconFramesPerSheet, sheet));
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
