using NUnit.Framework;
using SpaceRace.Core;

namespace SpaceRace.Tests.EditMode
{
    public sealed class ScoreAndPlannerTests
    {
        [Test]
        public void ScoreService_TracksBestEndlessScoreAcrossRuns()
        {
            var save = new InMemorySaveRepository();
            var service = new ScoreService(save);

            service.ResetRun(GameMode.Endless, null);
            service.UpdateDistance(25.5f);
            service.FinalizeRun(false);

            Assert.AreEqual(255, service.CurrentScore);
            Assert.AreEqual(255, service.BestEndlessScore);
            Assert.IsTrue(service.IsNewBest);

            service.ResetRun(GameMode.Endless, null);
            service.UpdateDistance(10f);
            service.FinalizeRun(false);

            Assert.AreEqual(255, service.BestEndlessScore);
            Assert.IsFalse(service.IsNewBest);
        }

        [Test]
        public void ScoreService_LevelMode_TracksProgressAndBestPercent()
        {
            var save = new InMemorySaveRepository();
            var service = new ScoreService(save);
            var level = new LevelDefinition("test_lvl", "Test", 123, 100f, 10f, 12f, 2.5f, 2.0f);

            service.ResetRun(GameMode.Level, level);
            service.UpdateDistance(50f);
            Assert.That(service.Progress01, Is.EqualTo(0.5f).Within(0.001f));
            service.FinalizeRun(false);
            Assert.AreEqual(50, service.GetLevelBestPercent("test_lvl"));

            service.ResetRun(GameMode.Level, level);
            service.UpdateDistance(100f);
            service.FinalizeRun(true);
            Assert.AreEqual(100, service.GetLevelBestPercent("test_lvl"));
        }

        [Test]
        public void CorridorPlanner_LevelMode_EmitsWarmupAndFinishGateDeterministically()
        {
            var strategies = new ISegmentPatternStrategy[]
            {
                new StraightCorridorStrategy(),
                new ZigzagTunnelStrategy(),
                new SpikeTeethStrategy()
            };
            var difficulty = new LinearDifficultyStrategy();
            var planner = new ProceduralCorridorPlanner(strategies, difficulty);
            var level = new LevelDefinition("lvl_1", "Sector 1", 777, 32f, 10f, 12f, 2.5f, 2.0f);

            planner.Reset(GameMode.Level, level, level.Seed, 0f);

            CorridorSegmentData seg0 = planner.NextSegment(8f);
            CorridorSegmentData seg1 = planner.NextSegment(8f);
            Assert.AreEqual(0, seg0.Hazards.Length);
            Assert.AreEqual(0, seg1.Hazards.Length);

            CorridorSegmentData finish = null;
            int safety = 0;
            while (planner.HasMoreSegments && safety++ < 20)
            {
                finish = planner.NextSegment(8f);
            }

            Assert.IsNotNull(finish);
            Assert.IsTrue(finish.IsFinishSegment);
            Assert.IsFalse(planner.HasMoreSegments);
        }
    }
}

