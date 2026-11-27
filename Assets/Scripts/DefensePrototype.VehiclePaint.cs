using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private static readonly Color32[] VehicleArmor =
        {
            new Color32(174, 49, 57, 255),
            new Color32(190, 180, 129, 255),
            new Color32(171, 170, 199, 255)
        };

        private static readonly Color32[] VehicleFrame =
        {
            new Color32(49, 55, 68, 255),
            new Color32(65, 112, 67, 255),
            new Color32(68, 44, 107, 255)
        };

        private Material[] vehicleMaterials;
        private Material previewPaint;
        private readonly Dictionary<Texture2D, RenderTexture> paintedPreviews =
            new Dictionary<Texture2D, RenderTexture>();

        private void PrepareVehiclePaint()
        {
            Shader shader = Resources.Load<Shader>("DefenseArena/VehiclePaint");
            if (shader != null && shader.isSupported)
            {
                vehicleMaterials = new Material[VehicleArmor.Length];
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
                ApplyRingGlow(heavyTravelArt, "HeavyRingGlow", new Color(0.12f, 0.85f, 1f, 1f));
                ApplyRingGlow(mortarCarriageArt, "MortarRingGlow", new Color(1f, 0.59f, 0.13f, 1f));
            }

            Shader previewShader = Resources.Load<Shader>("DefenseArena/VehiclePaintPreview");
            if (previewShader != null && previewShader.isSupported)
                previewPaint = new Material(previewShader);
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
            material.SetColor("_Armor", VehicleArmor[weapon]);
            material.SetColor("_Frame", VehicleFrame[weapon]);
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
