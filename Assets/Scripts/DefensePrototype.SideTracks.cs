using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private sealed class TrackAssembly
        {
            public Transform Root;
            public SpriteRenderer Left;
            public SpriteRenderer Right;
            public Vector2 PreviousPosition;
            public float TrackPhase;
            public float Separation;
            public Vector2 Scale;
            public float TrackDepth;
            public float HorizontalStretch;
        }

        private readonly TrackAssembly[] sideTracks = new TrackAssembly[SniperWeapon + 1];
        private Sprite[] sideTrackFrames;

        private void PrepareSideTracks()
        {
            sideTrackFrames = Resources.LoadAll<Sprite>("DefenseArena/SideTracks");
            System.Array.Sort(sideTrackFrames, (left, right) => string.CompareOrdinal(left.name, right.name));
            if (sideTrackFrames.Length == 0)
                return;

            for (int weapon = 0; weapon < sideTracks.Length; weapon++)
            {
                string name = weapon == PrecisionCannon ? "Cannon tracks" :
                    weapon == MortarWeapon ? "Mortar tracks" : "Sniper tracks";
                var root = new GameObject(name).transform;
                root.SetParent(transform, false);
                float separation = weapon == PrecisionCannon ? 0.54f * HeavyCannonArtScale :
                    (weapon == MortarWeapon ? 0.41f : 0.38f) * FormationArtScale;
                Vector2 dimensions = weapon == PrecisionCannon ? new Vector2(0.96f, 0.28f) * HeavyCannonArtScale :
                    (weapon == MortarWeapon ? new Vector2(0.74f, 0.22f) : new Vector2(0.63f, 0.22f)) * FormationArtScale;
                Vector2 spriteSize = sideTrackFrames[0].bounds.size;
                Vector2 scale = new Vector2(dimensions.x / spriteSize.x, dimensions.y / spriteSize.y);
                SpriteRenderer left = Shape(name + " left", sideTrackFrames[0], new Vector2(-separation, 0f),
                    scale, Color.white, 5);
                SpriteRenderer right = Shape(name + " right", sideTrackFrames[0], new Vector2(separation, 0f),
                    scale, Color.white, 5);
                left.transform.SetParent(root, false);
                right.transform.SetParent(root, false);
                sideTracks[weapon] = new TrackAssembly
                {
                    Root = root, Left = left, Right = right, Separation = separation, Scale = scale,
                    TrackDepth = dimensions.y * 0.53f,
                    HorizontalStretch = weapon == PrecisionCannon ? 1.95f : weapon == MortarWeapon ? 1.82f : 1.52f
                };
            }
        }

        private Vector2 TrackMountPosition(int weapon)
        {
            if (weapon == SniperWeapon)
                return SniperOrigin + SniperDeploymentOffset + Vector2.down * (0.94f * FormationArtScale);
            return weapon == PrecisionCannon ? ShotOrigin + Vector2.down * (0.76f * HeavyCannonArtScale) :
                (Vector2)mortarMount.localPosition + Vector2.down * (0.82f * FormationArtScale);
        }

        private void ResetSideTracks()
        {
            for (int i = 0; i < sideTracks.Length; i++)
            {
                TrackAssembly track = sideTracks[i];
                if (track == null)
                    continue;
                track.PreviousPosition = TrackMountPosition(i);
                track.TrackPhase = 0f;
            }
            UpdateSideTracks();
        }

        private void UpdateSideTracks()
        {
            for (int weapon = 0; weapon < sideTracks.Length; weapon++)
            {
                TrackAssembly track = sideTracks[weapon];
                if (track == null)
                    continue;

                Vector2 position = TrackMountPosition(weapon);
                bool deploying = IsDeploying(weapon);
                bool unlocked = weapon == PrecisionCannon || (weapon == MortarWeapon ? MortarAvailable : SniperAvailable);
                bool active = unlocked && weapon != pendingUnlockedWeapon && !(deploying && IsWeaponReveal);
                track.Root.gameObject.SetActive(active);
                bool docking = TrySupportTrackProgress(weapon, out float arrival);
                if (deploying)
                    arrival = Mathf.Clamp01(weaponDeploymentAge / WeaponDeploymentTime);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.53f, 0.93f, arrival));
                float angle = Mathf.Lerp(90f, 0f, turn);
                Vector2 movement = position - track.PreviousPosition;
                track.PreviousPosition = position;
                float roll = (deploying || docking) && turn < 0.95f ? movement.y : movement.x;
                if (active)
                    track.TrackPhase = Mathf.Repeat(track.TrackPhase + roll * 31f, sideTrackFrames.Length);

                int frame = Mathf.FloorToInt(track.TrackPhase);
                track.Root.localPosition = position;
                float spread = Mathf.Lerp(track.Separation, 0f, turn);
                float depth = track.TrackDepth * turn;
                track.Left.transform.localPosition = new Vector3(-spread, -depth * 0.34f, 0f);
                track.Right.transform.localPosition = new Vector3(spread, depth * 0.66f, 0f);
                float length = track.Scale.x * Mathf.Lerp(1f, track.HorizontalStretch, turn);
                track.Left.transform.localScale = new Vector3(length, track.Scale.y, 1f);
                track.Right.transform.localScale = track.Left.transform.localScale;
                track.Left.sortingOrder = 5;
                track.Right.sortingOrder = turn > 0.01f ? 4 : 5;
                track.Left.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                track.Right.transform.localRotation = track.Left.transform.localRotation;
                track.Left.sprite = sideTrackFrames[frame];
                track.Right.sprite = sideTrackFrames[frame];
            }
        }
    }
}
