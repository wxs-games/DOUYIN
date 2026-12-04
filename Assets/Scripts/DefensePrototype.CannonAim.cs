using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private Sprite[] cannonAimFrames;
        private int cannonAimIndex = 7;
        private static readonly Vector2[] CannonFootUv =
        {
            new Vector2(.514f, .077f), new Vector2(.515f, .080f),
            new Vector2(.514f, .083f), new Vector2(.513f, .086f),
            new Vector2(.511f, .089f), new Vector2(.510f, .091f),
            new Vector2(.508f, .094f), new Vector2(.499f, .095f),
            new Vector2(.489f, .092f), new Vector2(.487f, .089f),
            new Vector2(.486f, .089f), new Vector2(.485f, .086f),
            new Vector2(.484f, .083f), new Vector2(.483f, .080f),
            new Vector2(.483f, .079f)
        };

        private Vector3 CannonDockAlignment()
        {
            if (cannonAimFrames == null || cannonAimFrames.Length != CannonFootUv.Length)
                return Vector3.zero;
            Vector2 drift = CannonFootUv[cannonAimIndex] - CannonFootUv[7];
            Vector3 size = Vector3.Scale(heavyTravelArt.sprite.bounds.size, heavyTravelArt.transform.localScale);
            int slot = System.Array.IndexOf(supportWeapons, PrecisionCannon);
            float lift = selectedWeapon != PrecisionCannon && slot >= 0 ? supportLift[slot] : 0f;
            // Keep the bottom of the enlarged hull at its existing dock height.
            float sizeCompensation = (0.5f - CannonFootUv[7].y) * (2.232f - 1.86f) * HeavyCannonArtScale;
            return new Vector3(-drift.x * size.x, -drift.y * size.y - 0.24f * lift + sizeCompensation, 0f);
        }
        private static readonly Vector2[] CannonMuzzleUv =
        {
            new Vector2(.322f, .921f), new Vector2(.348f, .923f),
            new Vector2(.373f, .924f), new Vector2(.397f, .927f),
            new Vector2(.422f, .929f), new Vector2(.447f, .930f),
            new Vector2(.472f, .930f), new Vector2(.499f, .930f),
            new Vector2(.540f, .930f), new Vector2(.564f, .929f),
            new Vector2(.585f, .929f), new Vector2(.608f, .927f),
            new Vector2(.631f, .926f), new Vector2(.654f, .923f),
            new Vector2(.678f, .921f)
        };

        private void PrepareCannonAimFrames()
        {
            cannonAimFrames = Resources.LoadAll<Sprite>("DefenseArena/CannonAim");
            System.Array.Sort(cannonAimFrames, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (cannonAimFrames.Length != CannonMuzzleUv.Length || heavyTravelArt == null)
                return;
            cannonAimIndex = 7;
            heavyTravelArt.sprite = cannonAimFrames[cannonAimIndex];
            heavyTravelArt.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            heavyTravelArt.SetPropertyBlock(null);
            Vector3 size = heavyTravelArt.sprite.bounds.size;
            heavyTravelArt.transform.localScale = new Vector3(2.46f / size.x, 2.232f / size.y, 1f) * HeavyCannonArtScale;
        }

        private bool UpdateCannonAimFrame(float yaw)
        {
            if (cannonAimFrames == null || cannonAimFrames.Length != CannonMuzzleUv.Length)
                return false;
            cannonBarrelYaw = Mathf.Clamp(yaw, -35f, 35f);
            cannonAimIndex = Mathf.RoundToInt(Mathf.InverseLerp(-35f, 35f, cannonBarrelYaw) * 14f);
            heavyTravelArt.sprite = cannonAimFrames[cannonAimIndex];
            return true;
        }
    }
}
