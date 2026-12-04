using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float DockApproachFraction = 0.82f;
        private const float HoverLightHeight = 0.71f;
        private const float HoverContactUv = 0.32f;
        private readonly SpriteRenderer[] hoverFields = new SpriteRenderer[SniperWeapon + 1];
        private readonly SpriteRenderer[] hoverEmitters = new SpriteRenderer[SniperWeapon + 1];
        private readonly Vector2[] hoverPreviousPosition = new Vector2[SniperWeapon + 1];
        private readonly float[] hoverThrust = new float[SniperWeapon + 1];
        private Material hoverMaterial;
        private MaterialPropertyBlock hoverProperties;

        private void PrepareHoverFields()
        {
            Shader shader = Resources.Load<Shader>("DefenseArena/MagneticHover");
            if (shader != null && shader.isSupported)
            {
                hoverMaterial = new Material(shader);
                hoverProperties = new MaterialPropertyBlock();
            }

            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                float width = weapon == PrecisionCannon ? 1.42f : weapon == MortarWeapon ? 1.28f : 0.99f;
                SpriteRenderer view = Shape("Magnetic hover field " + weapon, hoverMaterial != null ? square : circle,
                    Vector2.zero, new Vector2(width, hoverMaterial != null ? HoverLightHeight : 0.37f), Color.white, 4);
                hoverFields[weapon] = view;
                if (hoverMaterial == null)
                    continue;

                view.sharedMaterial = hoverMaterial;
                SpriteRenderer hull = weapon == PrecisionCannon ? heavyTravelArt :
                    weapon == MortarWeapon ? mortarCarriageArt : sniperDeck;
                if (hull == null)
                    continue;

                SpriteRenderer emitter = Shape("Magnetic chassis emitter " + weapon, hull.sprite,
                    Vector2.zero, Vector2.one, Color.white, hull.sortingOrder + 1);
                emitter.transform.SetParent(hull.transform, false);
                emitter.sortingLayerID = hull.sortingLayerID;
                emitter.sharedMaterial = hoverMaterial;
                hoverEmitters[weapon] = emitter;
            }
        }

        private Vector2 HoverAnchor(int weapon)
        {
            return weapon == PrecisionCannon ? ShotOrigin : weapon == MortarWeapon ?
                (Vector2)mortarMount.localPosition : SniperOrigin + SniperDeploymentOffset;
        }

        private static float HoverGroundDepth(int weapon)
        {
            return weapon == PrecisionCannon ? 0.445f : weapon == MortarWeapon ? 0.505f : 0.595f;
        }

        private void ResetHoverFields()
        {
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                hoverPreviousPosition[weapon] = HoverAnchor(weapon);
                hoverThrust[weapon] = 0f;
            }
            UpdateHoverFields(0f);
        }

        private float HoverBodyOffset(int weapon)
        {
            int slot = System.Array.IndexOf(supportWeapons, weapon);
            float lift = slot < 0 ? 0f : supportLift[slot];
            float clearance = weapon == MortarWeapon ? 0.035f : weapon == SniperWeapon ? 0.045f : 0f;
            return clearance + Mathf.Lerp(0.08f + Mathf.Sin(Time.time * 5f + weapon * 1.8f) * 0.023f, 0.045f, lift);
        }

        private void UpdateHoverFields(float delta)
        {
            mortarCarriageArt.transform.localPosition = Vector3.up *
                (HoverBodyOffset(MortarWeapon) - mortarRecoil * FormationArtScale);
            UpdateMortarPaint();
            for (int weapon = PrecisionCannon; weapon <= SniperWeapon; weapon++)
            {
                SpriteRenderer field = hoverFields[weapon];
                bool visible = WeaponAvailableAt(weapon, Wave) && weapon != pendingUnlockedWeapon &&
                    !(IsDeploying(weapon) && IsWeaponReveal);
                field.enabled = visible;
                SpriteRenderer emitter = hoverEmitters[weapon];
                if (emitter != null)
                    emitter.enabled = visible;
                Vector2 position = HoverAnchor(weapon);
                float distance = (position - hoverPreviousPosition[weapon]).magnitude;
                hoverPreviousPosition[weapon] = position;
                if (!visible)
                    continue;
                float targetThrust = delta > 0f ? Mathf.Clamp01(distance / (delta * 2.6f)) : 0f;
                hoverThrust[weapon] = Mathf.MoveTowards(hoverThrust[weapon], targetThrust, delta * 7f);
                float depth = HoverGroundDepth(weapon);
                Color color = WeaponAccent[weapon];
                if (hoverMaterial != null)
                {
                    float height = HoverLightHeight + HoverBodyOffset(weapon);
                    Vector3 scale = field.transform.localScale;
                    scale.y = height;
                    field.transform.localScale = scale;
                    // Keep the bottom of the field on the surface as the top follows the chassis.
                    float contactY = position.y - depth;
                    field.transform.localPosition = new Vector2(position.x, contactY + (0.5f - HoverContactUv) * height);
                    hoverProperties.SetColor("_FieldColor", color);
                    hoverProperties.SetFloat("_Thrust", hoverThrust[weapon]);
                    hoverProperties.SetFloat("_Phase", Time.time * 5f + weapon * 1.8f);
                    hoverProperties.SetFloat("_EmitterHeight", 0f);
                    float emitterHeight = weapon == SniperWeapon ? 0.073f : 0.052f;
                    if (emitter != null)
                        hoverProperties.SetVector("_FieldAnchor", ProjectHoverAnchor(emitter, field.transform, emitterHeight));
                    field.SetPropertyBlock(hoverProperties);
                    if (emitter != null)
                    {
                        hoverProperties.SetFloat("_EmitterHeight", emitterHeight);
                        hoverProperties.SetFloat("_EmitterThickness", weapon == SniperWeapon ? 1.8f : 1f);
                        emitter.SetPropertyBlock(hoverProperties);
                    }
                }
                else
                {
                    field.transform.localPosition = position + Vector2.down * depth;
                    color.a = 0.28f + hoverThrust[weapon] * 0.25f;
                    field.color = color;
                }
            }
        }

        private static Vector4 ProjectHoverAnchor(SpriteRenderer emitter, Transform field, float emitterHeight)
        {
            Bounds bounds = emitter.sprite.bounds;
            var center = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y, emitterHeight), 0f);
            Vector3 anchor = field.InverseTransformPoint(emitter.transform.TransformPoint(center));
            Vector3 halfWidth = field.InverseTransformVector(emitter.transform.TransformVector(Vector3.right * bounds.extents.x));
            return new Vector4(anchor.x * 2f, anchor.y + 0.5f, Mathf.Abs(halfWidth.x) * 2f, 0f);
        }
    }
}
