using System.Collections.Generic;
using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Gameplay
{
    public readonly struct CorridorVisualConfig
    {
        public readonly Sprite SolidSprite;
        public readonly Sprite SpikeSprite;
        public readonly NeonPaletteData Palette;

        public CorridorVisualConfig(Sprite solidSprite, Sprite spikeSprite, NeonPaletteData palette)
        {
            SolidSprite = solidSprite;
            SpikeSprite = spikeSprite;
            Palette = palette;
        }
    }

    public sealed class CorridorSegmentView : MonoBehaviour, IPoolable
    {
        private const float WallThickness = 6.5f;
        private const float BorderThickness = 0.14f;

        private Transform _topWall;
        private Transform _bottomWall;
        private Transform _topBorder;
        private Transform _bottomBorder;
        private Transform _topJoint;
        private Transform _bottomJoint;
        private Transform _finishGate;
        private readonly List<GameObject> _activeHazards = new();

        private CorridorVisualConfig _visuals;

        public float EndX { get; private set; }

        public void InitializeVisuals(CorridorVisualConfig visuals)
        {
            _visuals = visuals;
            EnsureStructure();
        }

        public void Configure(CorridorSegmentData data)
        {
            transform.position = new Vector3(data.StartX, 0f, 0f);
            EndX = data.StartX + data.Length;

            float topEdge = data.CenterY + data.HalfGap;
            float bottomEdge = data.CenterY - data.HalfGap;
            float centerOffsetX = data.Length * 0.5f;

            // Ceiling & Floor blocks (also act as HazardTrigger walls)
            SetWall(_topWall, centerOffsetX, topEdge + WallThickness * 0.5f, data.Length + 0.06f, WallThickness);
            SetWall(_bottomWall, centerOffsetX, bottomEdge - WallThickness * 0.5f, data.Length + 0.06f, WallThickness);

            // Neon inner rails along the corridor edges
            SetBar(_topBorder, centerOffsetX, topEdge + BorderThickness * 0.5f, data.Length + 0.06f, BorderThickness);
            SetBar(_bottomBorder, centerOffsetX, bottomEdge - BorderThickness * 0.5f, data.Length + 0.06f, BorderThickness);

            // Vertical neon joint connectors when corridor height steps between segments
            UpdateStepJoint(_topJoint, data.PreviousTopEdge + BorderThickness * 0.5f, topEdge + BorderThickness * 0.5f);
            UpdateStepJoint(_bottomJoint, data.PreviousBottomEdge - BorderThickness * 0.5f, bottomEdge - BorderThickness * 0.5f);

            ClearHazards();
            for (int i = 0; i < data.Hazards.Length; i++)
            {
                SpawnHazard(data.Hazards[i]);
            }

            if (_finishGate != null)
            {
                _finishGate.gameObject.SetActive(data.IsFinishSegment);
                if (data.IsFinishSegment)
                {
                    _finishGate.localPosition = new Vector3(data.Length * 0.5f, data.CenterY, 0f);
                    _finishGate.localScale = new Vector3(0.45f, data.HalfGap * 2f, 1f);
                }
            }
        }

        public void OnSpawned()
        {
            gameObject.SetActive(true);
        }

        public void OnDespawned()
        {
            ClearHazards();
            if (_finishGate != null) _finishGate.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void EnsureStructure()
        {
            if (_topWall != null) return;

            _topWall = CreateWallObject("TopWall", _visuals.Palette.CorridorWall, true);
            _bottomWall = CreateWallObject("BottomWall", _visuals.Palette.CorridorWall, true);
            _topBorder = CreateBarObject("TopNeonRail", _visuals.Palette.CorridorBorder, 2);
            _bottomBorder = CreateBarObject("BottomNeonRail", _visuals.Palette.CorridorBorder, 2);
            _topJoint = CreateBarObject("TopStepJoint", _visuals.Palette.CorridorBorder, 2);
            _bottomJoint = CreateBarObject("BottomStepJoint", _visuals.Palette.CorridorBorder, 2);

            var gateGo = new GameObject("FinishGate");
            gateGo.transform.SetParent(transform, false);
            var gateSr = gateGo.AddComponent<SpriteRenderer>();
            gateSr.sprite = _visuals.SolidSprite;
            gateSr.color = _visuals.Palette.GoalAccent;
            gateSr.sortingOrder = 1;
            var gateCol = gateGo.AddComponent<BoxCollider2D>();
            gateCol.isTrigger = true;
            gateGo.AddComponent<FinishGateTrigger>();
            gateGo.SetActive(false);
            _finishGate = gateGo.transform;
        }

        private Transform CreateWallObject(string name, Color color, bool isHazard)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _visuals.SolidSprite;
            sr.color = color;
            sr.sortingOrder = 0;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            if (isHazard)
            {
                go.AddComponent<HazardTrigger>();
            }
            return go.transform;
        }

        private Transform CreateBarObject(string name, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _visuals.SolidSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go.transform;
        }

        private static void SetWall(Transform t, float x, float y, float w, float h)
        {
            t.localPosition = new Vector3(x, y, 0f);
            t.localScale = new Vector3(w, h, 1f);
        }

        private static void SetBar(Transform t, float x, float y, float w, float h)
        {
            t.localPosition = new Vector3(x, y, 0f);
            t.localScale = new Vector3(w, h, 1f);
        }

        private static void UpdateStepJoint(Transform joint, float prevY, float nextY)
        {
            if (joint == null) return;
            float delta = Mathf.Abs(nextY - prevY);
            if (delta < 0.02f)
            {
                joint.gameObject.SetActive(false);
                return;
            }
            joint.gameObject.SetActive(true);
            joint.localPosition = new Vector3(0f, (prevY + nextY) * 0.5f, 0f);
            joint.localScale = new Vector3(BorderThickness, delta + BorderThickness, 1f);
        }

        private void SpawnHazard(in HazardPlacement h)
        {
            var go = new GameObject($"Hazard_{h.Kind}");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(h.LocalPosition.x, h.LocalPosition.y, 0f);
            go.transform.localScale = new Vector3(h.Size.x, h.Size.y, 1f);

            float rotZ = h.RotationDegrees;
            if (h.Kind == HazardKind.TopSpike) rotZ = 180f;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            var sr = go.AddComponent<SpriteRenderer>();
            bool isSpike = h.Kind == HazardKind.TopSpike || h.Kind == HazardKind.BottomSpike;
            sr.sprite = isSpike ? _visuals.SpikeSprite : _visuals.SolidSprite;
            sr.color = h.Kind == HazardKind.RotatingBar ? _visuals.Palette.HazardSecondary : _visuals.Palette.HazardPrimary;
            sr.sortingOrder = 3;

            if (isSpike)
            {
                var poly = go.AddComponent<PolygonCollider2D>();
                poly.isTrigger = true;
                poly.points = new[]
                {
                    new Vector2(-0.36f, -0.45f),
                    new Vector2(0.36f, -0.45f),
                    new Vector2(0f, 0.42f)
                };
            }
            else
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(0.88f, 0.88f);
            }

            go.AddComponent<HazardTrigger>();

            if (Mathf.Abs(h.AngularSpeedDegrees) > 0.01f)
            {
                var rotator = go.AddComponent<ContinuousRotator>();
                rotator.SetAngularSpeed(h.AngularSpeedDegrees);
            }

            _activeHazards.Add(go);
        }

        private void ClearHazards()
        {
            for (int i = 0; i < _activeHazards.Count; i++)
            {
                if (_activeHazards[i] != null)
                {
                    Destroy(_activeHazards[i]);
                }
            }
            _activeHazards.Clear();
        }
    }
}
