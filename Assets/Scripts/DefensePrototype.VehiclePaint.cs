using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private static readonly (Color32 Shadow, Color32 Armor, Color32 Highlight, Color32 Frame)[] VehicleColors =
        {
            (Vibe20.Maroon, Vibe20.Red, Vibe20.Coral, Vibe20.Steel),
            (Vibe20.Forest, Vibe20.Sand, Vibe20.Ivory, Vibe20.Forest),
            (Vibe20.Ink, Vibe20.Plum, Vibe20.Coral, Vibe20.Steel)
        };

        private static readonly Color[] WeaponAccent =
        {
            Vibe20.Cyan,
            Vibe20.Gold,
            Vibe20.Coral
        };

        private Material[] vehicleMaterials;
        private Material previewPaint;
        private static readonly int MortarWork = Shader.PropertyToID("_MortarWork");
        private MaterialPropertyBlock mortarPaintProperties;
        private bool mortarWorkVisible;
        private readonly Dictionary<Texture2D, RenderTexture> paintedPreviews =
            new Dictionary<Texture2D, RenderTexture>();

        private void PrepareVehiclePaint()
        {
            Shader shader = Resources.Load<Shader>("DefenseArena/VehiclePaint");
            if (shader != null && shader.isSupported)
            {
                vehicleMaterials = new Material[VehicleColors.Length];
                for (int i = 0; i < vehicleMaterials.Length; i++)
                {
                    vehicleMaterials[i] = new Material(shader);
                    SetVehiclePaint(vehicleMaterials[i], i);
                }
                PaintVehicleSprite(gunEmplacement, PrecisionCannon);
                PaintVehicleSprite(turretBaseView, PrecisionCannon);
                PaintVehicleSprite(cannonView, PrecisionCannon);
                PaintVehicleSprite(heavyTravelArt, PrecisionCannon);
                PaintVehicleSprite(mortarCarriageArt, MortarWeapon);
                PaintVehicleSprite(sniperDeck, SniperWeapon);
                PaintVehicleSprite(sniperCarriage, SniperWeapon);
                ApplyRingGlow(heavyTravelArt, "HeavyRingGlow", WeaponAccent[PrecisionCannon]);
                ApplyRingGlow(mortarCarriageArt, "MortarRingGlow", WeaponAccent[MortarWeapon]);
                mortarPaintProperties = new MaterialPropertyBlock();
            }

            Shader previewShader = Resources.Load<Shader>("DefenseArena/VehiclePaintPreview");
            if (previewShader != null && previewShader.isSupported)
                previewPaint = new Material(previewShader);
        }

        private void UpdateMortarPaint()
        {
            UpdateMortarReloadSound();
            if (mortarPaintProperties == null)
                return;

            float charge = selectedWeapon == MortarWeapon && dragMortarAim && dragPointer != NoPointer
                ? Mathf.Clamp01(mortarAimHeld / MortarChargeTime) : 0f;
            float heat = mortarReloadDuration > 0f ? Mathf.Clamp01(mortarDelay / mortarReloadDuration) : 0f;
            bool held = selectedWeapon == MortarWeapon && dragMortarAim && dragPointer != NoPointer;
            float readyFlash = held && mortarAimHeld >= MortarChargeTime
                ? 1f - Mathf.Clamp01((mortarAimHeld - MortarChargeTime) / 0.18f) : 0f;
            bool visible = charge > 0f || heat > 0f || held;
            if (!visible && !mortarWorkVisible)
                return;

            mortarCarriageArt.GetPropertyBlock(mortarPaintProperties);
            mortarPaintProperties.SetVector(MortarWork, new Vector4(charge, heat, Time.unscaledTime,
                held ? 1f + readyFlash : 0f));
            mortarCarriageArt.SetPropertyBlock(mortarPaintProperties);
            mortarWorkVisible = visible;
        }

        private static void ApplyRingGlow(SpriteRenderer view, string maskName, Color light)
        {
            if (view == null)
                return;
            Texture2D mask = Resources.Load<Texture2D>("DefenseArena/" + maskName);
            if (mask == null)
                return;

            var properties = new MaterialPropertyBlock();
            view.GetPropertyBlock(properties);
            properties.SetTexture("_RingGlow", mask);
            properties.SetColor("_RingColor", light);
            view.SetPropertyBlock(properties);
        }

        private static void SetVehiclePaint(Material material, int weapon)
        {
            var colors = VehicleColors[weapon];
            material.SetColor("_Shadow", colors.Shadow);
            material.SetColor("_Armor", colors.Armor);
            material.SetColor("_Highlight", colors.Highlight);
            material.SetColor("_Frame", colors.Frame);
            material.SetFloat("_Costume", weapon == SniperWeapon ? 1f : 0f);
        }

        private void PaintVehicleSprite(SpriteRenderer view, int weapon)
        {
            if (view != null && vehicleMaterials != null)
                view.sharedMaterial = vehicleMaterials[weapon];
        }

        private Texture PaintedWeaponPreview(Texture2D source, int weapon)
        {
            if (source == null || previewPaint == null)
                return source;
            if (paintedPreviews.TryGetValue(source, out RenderTexture cached))
                return cached;

            var result = new RenderTexture(
                Mathf.Min(source.width, 320), Mathf.Min(source.height, 320), 0, RenderTextureFormat.ARGB32);
            result.wrapMode = TextureWrapMode.Clamp;
            SetVehiclePaint(previewPaint, weapon);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, result, previewPaint);
            RenderTexture.active = previous;
            paintedPreviews.Add(source, result);
            return result;
        }

        private void ReleaseVehiclePaint()
        {
            if (vehicleMaterials != null)
                foreach (Material material in vehicleMaterials)
                    Destroy(material);
            if (previewPaint != null)
                Destroy(previewPaint);
            foreach (RenderTexture texture in paintedPreviews.Values)
                Destroy(texture);
        }
    }
}
