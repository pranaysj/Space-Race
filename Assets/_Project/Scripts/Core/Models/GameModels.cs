using System;
using UnityEngine;

namespace SpaceRace.Core
{
    public enum GameMode
    {
        Endless = 0,
        Level = 1
    }

    public enum RunState
    {
        Title = 0,
        Playing = 1,
        Paused = 2,
        Won = 3,
        Lost = 4
    }

    public enum HazardKind
    {
        TopSpike = 0,
        BottomSpike = 1,
        CenterBlock = 2,
        RotatingBar = 3
    }

    [Serializable]
    public struct NeonPaletteData
    {
        public Color SpaceBackground;
        public Color GridAccent;
        public Color CorridorWall;
        public Color CorridorBorder;
        public Color ShipPrimary;
        public Color ShipSecondary;
        public Color HazardPrimary;
        public Color HazardSecondary;
        public Color GoalAccent;
        public Color ClearMint;
        public Color UiPanel;
        public Color UiPanelBorder;
        public Color UiTextPrimary;
        public Color UiTextSecondary;

        public static NeonPaletteData CreateDefault()
        {
            return new NeonPaletteData
            {
                SpaceBackground = Hex("#070B18"),
                GridAccent = Hex("#131B36"),
                CorridorWall = Hex("#152042"),
                CorridorBorder = Hex("#2B59FF"),
                ShipPrimary = Hex("#19E3FF"),
                ShipSecondary = Hex("#B8F8FF"),
                HazardPrimary = Hex("#FF2A7A"),
                HazardSecondary = Hex("#9D4EDD"),
                GoalAccent = Hex("#F7E04B"),
                ClearMint = Hex("#2CF5A5"),
                UiPanel = new Color(0.051f, 0.075f, 0.149f, 0.92f),
                UiPanelBorder = Hex("#2B59FF"),
                UiTextPrimary = Hex("#F2F7FF"),
                UiTextSecondary = Hex("#8EA4D2")
            };
        }

        private static Color Hex(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out var color) ? color : Color.magenta;
        }
    }

    public readonly struct WaveMovementInput
    {
        public readonly bool IsThrustHeld;
        public readonly bool WasThrustHeld;
        public readonly float ForwardSpeed;
        public readonly float WaveAngleDegrees;
        public readonly float VerticalResponsiveness;
        public readonly float CurrentVerticalVelocity;
        public readonly float DeltaTime;

        public WaveMovementInput(
            bool isThrustHeld,
            bool wasThrustHeld,
            float forwardSpeed,
            float waveAngleDegrees,
            float verticalResponsiveness,
            float currentVerticalVelocity,
            float deltaTime)
        {
            IsThrustHeld = isThrustHeld;
            WasThrustHeld = wasThrustHeld;
            ForwardSpeed = forwardSpeed;
            WaveAngleDegrees = waveAngleDegrees;
            VerticalResponsiveness = verticalResponsiveness;
            CurrentVerticalVelocity = currentVerticalVelocity;
            DeltaTime = deltaTime;
        }
    }

    public readonly struct WaveStepResult
    {
        public readonly Vector2 Velocity;
        public readonly float HeadingDegrees;
        public readonly bool DirectionFlipped;

        public WaveStepResult(Vector2 velocity, float headingDegrees, bool directionFlipped)
        {
            Velocity = velocity;
            HeadingDegrees = headingDegrees;
            DirectionFlipped = directionFlipped;
        }
    }

    public readonly struct DifficultySnapshot
    {
        public readonly float ForwardSpeed;
        public readonly float HalfGap;
        public readonly float HazardDensity;
        public readonly int Tier;

        public DifficultySnapshot(float forwardSpeed, float halfGap, float hazardDensity, int tier)
        {
            ForwardSpeed = forwardSpeed;
            HalfGap = halfGap;
            HazardDensity = hazardDensity;
            Tier = tier;
        }
    }

    public readonly struct HazardPlacement
    {
        public readonly HazardKind Kind;
        public readonly Vector2 LocalPosition;
        public readonly Vector2 Size;
        public readonly float RotationDegrees;
        public readonly float AngularSpeedDegrees;

        public HazardPlacement(
            HazardKind kind,
            Vector2 localPosition,
            Vector2 size,
            float rotationDegrees = 0f,
            float angularSpeedDegrees = 0f)
        {
            Kind = kind;
            LocalPosition = localPosition;
            Size = size;
            RotationDegrees = rotationDegrees;
            AngularSpeedDegrees = angularSpeedDegrees;
        }
    }

    public sealed class CorridorSegmentData
    {
        public int Index { get; }
        public float StartX { get; }
        public float Length { get; }
        public float CenterY { get; }
        public float HalfGap { get; }
        public float PreviousTopEdge { get; }
        public float PreviousBottomEdge { get; }
        public bool IsFinishSegment { get; }
        public HazardPlacement[] Hazards { get; }

        public CorridorSegmentData(
            int index,
            float startX,
            float length,
            float centerY,
            float halfGap,
            bool isFinishSegment,
            HazardPlacement[] hazards,
            float? previousTopEdge = null,
            float? previousBottomEdge = null)
        {
            Index = index;
            StartX = startX;
            Length = length;
            CenterY = centerY;
            HalfGap = halfGap;
            PreviousTopEdge = previousTopEdge ?? (centerY + halfGap);
            PreviousBottomEdge = previousBottomEdge ?? (centerY - halfGap);
            IsFinishSegment = isFinishSegment;
            Hazards = hazards ?? Array.Empty<HazardPlacement>();
        }
    }

    public sealed class LevelDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int Seed { get; }
        public float TargetDistanceMeters { get; }
        public float BaseSpeed { get; }
        public float MaxSpeed { get; }
        public float BaseHalfGap { get; }
        public float MinHalfGap { get; }

        public LevelDefinition(
            string id,
            string displayName,
            int seed,
            float targetDistanceMeters,
            float baseSpeed,
            float maxSpeed,
            float baseHalfGap,
            float minHalfGap)
        {
            Id = id;
            DisplayName = displayName;
            Seed = seed;
            TargetDistanceMeters = targetDistanceMeters;
            BaseSpeed = baseSpeed;
            MaxSpeed = maxSpeed;
            BaseHalfGap = baseHalfGap;
            MinHalfGap = minHalfGap;
        }
    }
}
