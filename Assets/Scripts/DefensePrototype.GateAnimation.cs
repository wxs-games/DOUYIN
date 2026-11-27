using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float GateHitFrameRate = 30f;
        private const float GateBreakFrameRate = 24f;

        [Header("Gate Animation")]
        [SerializeField] private SpriteRenderer[] gatePanels;
        [SerializeField] private Sprite[] gateHitFrames;
        [SerializeField] private Sprite[] gateBreakFrames;

        private Sprite[] intactGateSprites;
        private Vector3[] intactGateScales;
        private int hitGatePanel = -1;
        private float gateHitAge;
        private float gateBreachAge;
        private const float WallBreachFrameRate = 20f;
        private Sprite[] wallHitSparks;
        private Sprite[] wallBreachFrames;
        private SpriteRenderer wallBreachView;
        private AudioClip wallHitClip;
        private float nextWallHitSound;
        private float wallHitCooldown;

        private void PrepareGateAnimation()
        {
            if (blastWallFace != null)
            {
                wallHitSparks = Resources.LoadAll<Sprite>("DefenseArena/WallHitSparks");
                wallBreachFrames = Resources.LoadAll<Sprite>("DefenseArena/WallBreach");
                System.Array.Sort(wallHitSparks, (left, right) => string.CompareOrdinal(left.name, right.name));
                System.Array.Sort(wallBreachFrames, (left, right) => string.CompareOrdinal(left.name, right.name));
                wallHitClip = Resources.Load<AudioClip>("DefenseArena/BlastWallHit");
                if (wallBreachFrames.Length > 0)
                {
                    // The source crop includes extra space below the wall for falling debris.
                    Sprite first = wallBreachFrames[0];
                    Vector2 intactSize = blastWallFace.bounds.size;
                    Vector2 animationSize = new Vector2(intactSize.x * 920f / 850f, intactSize.y * 640f / 128f);
                    Vector2 center = blastWallFace.transform.localPosition;
                    center.y -= intactSize.y * 160f / 128f;
                    wallBreachView = Shape("Blast wall breach", first, center,
                        new Vector2(animationSize.x / first.bounds.size.x, animationSize.y / first.bounds.size.y),
                        Color.white, blastWallFace.sortingOrder);
                    wallBreachView.enabled = false;
                }
            }

            if (gatePanels == null || gatePanels.Length == 0)
                return;

            intactGateSprites = new Sprite[gatePanels.Length];
            intactGateScales = new Vector3[gatePanels.Length];
            for (int i = 0; i < gatePanels.Length; i++)
            {
                intactGateSprites[i] = gatePanels[i].sprite;
                intactGateScales[i] = gatePanels[i].transform.localScale;
            }
        }

        private void ResetGateAnimation()
        {
            hitGatePanel = -1;
            gateHitAge = 0f;
            gateBreachAge = 0f;
            wallHitCooldown = 0f;
            nextWallHitSound = 0f;
            if (wallBreachView != null)
                wallBreachView.enabled = false;
            if (blastWallFace != null)
                blastWallFace.enabled = true;
            if (intactGateSprites == null)
                return;

            for (int i = 0; i < gatePanels.Length; i++)
                RestoreGatePanel(i);
        }

        private void NotifyGateContact(float contactX)
        {
            if (wallHitSparks != null && wallHitSparks.Length > 0)
            {
                if (wallHitCooldown <= 0f)
                {
                    PlayBattleEffect(wallHitSparks, new Vector2(contactX, GateY + 0.55f), 1.45f, 30f);
                    PlayBattleSound(wallHitClip, ref nextWallHitSound, 0.65f, 0.26f);
                    wallHitCooldown = 0.65f;
                }
                return;
            }

            if (intactGateSprites == null || gateHitFrames == null || gateHitFrames.Length == 0 || hitGatePanel >= 0)
                return;

            float nearest = float.PositiveInfinity;
            for (int i = 0; i < gatePanels.Length; i++)
            {
                float panelX = transform.InverseTransformPoint(gatePanels[i].transform.position).x;
                float distance = Mathf.Abs(panelX - contactX);
                if (distance >= nearest)
                    continue;

                nearest = distance;
                hitGatePanel = i;
            }

            gateHitAge = 0f;
            ShowGateFrame(hitGatePanel, gateHitFrames[0]);
        }

        private void AdvanceGateHit(float delta)
        {
            wallHitCooldown = Mathf.Max(0f, wallHitCooldown - delta);
            if (hitGatePanel < 0)
                return;

            gateHitAge += delta;
            int frame = Mathf.FloorToInt(gateHitAge * GateHitFrameRate);
            if (frame >= gateHitFrames.Length)
            {
                RestoreGatePanel(hitGatePanel);
                hitGatePanel = -1;
                return;
            }

            ShowGateFrame(hitGatePanel, gateHitFrames[frame]);
        }

        private void StartGateBreach()
        {
            ClearProjectiles();
            PlayBattleSound(gateBrokenClip, ref nextGateBrokenSound, 0.8f, 0.43f);
            if (wallBreachView == null && (intactGateSprites == null || gateBreakFrames == null || gateBreakFrames.Length == 0))
            {
                EndRun(false);
                return;
            }

            hitGatePanel = -1;
            gateBreachAge = 0f;
            state = RunState.Breaching;
            if (blastWallFace != null)
                blastWallFace.enabled = false;
            if (wallBreachView != null)
            {
                wallBreachView.enabled = true;
                if (gatePanels != null)
                {
                    foreach (SpriteRenderer panel in gatePanels)
                        panel.enabled = false;
                }
            }
            AdvanceGateBreach(0f);
        }

        private void AdvanceGateBreach(float delta)
        {
            UpdateBattleEffects(delta);
            UpdateTurretAnimation(delta);
            gateBreachAge += delta;
            if (wallBreachView != null)
            {
                int breachFrame = Mathf.FloorToInt(gateBreachAge * WallBreachFrameRate);
                wallBreachView.sprite = wallBreachFrames[Mathf.Min(breachFrame, wallBreachFrames.Length - 1)];
                if (breachFrame >= wallBreachFrames.Length)
                    EndRun(false);
                return;
            }

            int frame = Mathf.FloorToInt(gateBreachAge * GateBreakFrameRate);
            for (int i = 0; i < gatePanels.Length; i++)
                ShowGateFrame(i, gateBreakFrames[Mathf.Min(frame, gateBreakFrames.Length - 1)]);

            if (frame >= gateBreakFrames.Length)
                EndRun(false);
        }

        private void ShowGateFrame(int index, Sprite sprite)
        {
            SpriteRenderer view = gatePanels[index];
            view.enabled = true;
            if (view.sprite == sprite)
                return;

            view.sprite = sprite;
            Vector3 scale = intactGateScales[index];
            Vector2 original = intactGateSprites[index].bounds.size;
            Vector2 current = sprite.bounds.size;
            view.transform.localScale = new Vector3(scale.x * original.x / current.x, scale.y * original.y / current.y, scale.z);
        }

        private void RestoreGatePanel(int index)
        {
            gatePanels[index].sprite = intactGateSprites[index];
            gatePanels[index].transform.localScale = intactGateScales[index];
            gatePanels[index].enabled = blastWallFace == null;
        }
    }
}
