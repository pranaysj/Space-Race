using System.Collections.Generic;
using SpaceRace.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace SpaceRace.Gameplay
{
    public sealed class CorridorPoolController : MonoBehaviour
    {
        [SerializeField] private float segmentLength = 8f;
        [SerializeField] private float spawnAheadDistance = 32f;
        [SerializeField] private float despawnBehindDistance = 16f;

        private ObjectPool<CorridorSegmentView> _pool;
        private readonly Queue<CorridorSegmentView> _activeSegments = new();
        private ProceduralCorridorPlanner _planner;
        private CorridorVisualConfig _visualConfig;
        private bool _initialized;

        public void Initialize(ProceduralCorridorPlanner planner, CorridorVisualConfig visualConfig)
        {
            _planner = planner;
            _visualConfig = visualConfig;

            if (_initialized) return;
            _initialized = true;

            _pool = new ObjectPool<CorridorSegmentView>(
                createFunc: CreateSegment,
                actionOnGet: seg => seg.OnSpawned(),
                actionOnRelease: seg => seg.OnDespawned(),
                actionOnDestroy: seg => { if (seg != null) Destroy(seg.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 24);
        }

        public void ResetCorridor(GameMode mode, LevelDefinition level, int seed, float shipX)
        {
            ReleaseAll();
            _planner.Reset(mode, level, seed, initialStartX: -6f);
            EnsureAhead(shipX);
        }

        public void Tick(float shipX)
        {
            if (!_initialized) return;
            EnsureAhead(shipX);
            RecycleBehind(shipX);
        }

        public void ReleaseAll()
        {
            while (_activeSegments.Count > 0)
            {
                CorridorSegmentView seg = _activeSegments.Dequeue();
                if (seg != null)
                {
                    _pool.Release(seg);
                }
            }
        }

        private void EnsureAhead(float shipX)
        {
            float targetEndX = shipX + spawnAheadDistance;
            float furthestEndX = -6f;

            foreach (CorridorSegmentView seg in _activeSegments)
            {
                if (seg.EndX > furthestEndX) furthestEndX = seg.EndX;
            }

            while (furthestEndX < targetEndX && _planner.HasMoreSegments)
            {
                CorridorSegmentData data = _planner.NextSegment(segmentLength);
                CorridorSegmentView view = _pool.Get();
                view.Configure(data);
                _activeSegments.Enqueue(view);
                furthestEndX = view.EndX;
            }
        }

        private void RecycleBehind(float shipX)
        {
            float cutoffX = shipX - despawnBehindDistance;
            while (_activeSegments.Count > 0)
            {
                CorridorSegmentView oldest = _activeSegments.Peek();
                if (oldest.EndX >= cutoffX) break;
                _activeSegments.Dequeue();
                _pool.Release(oldest);
            }
        }

        private CorridorSegmentView CreateSegment()
        {
            var go = new GameObject("CorridorSegment");
            go.transform.SetParent(transform, false);
            var view = go.AddComponent<CorridorSegmentView>();
            view.InitializeVisuals(_visualConfig);
            return view;
        }
    }
}

