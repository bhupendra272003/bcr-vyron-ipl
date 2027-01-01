using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FieldingTrajectoryPredictorTests
    {
        [Test]
        public void PredictsGroundIntersectionForLevelBall()
        {
            bool found = FieldingTrajectoryPredictor.TryPredictGroundIntercept(
                new Vector3(0f, 10f, 0f), new Vector3(4f, 0f, 0f), 0f, -10f, 3f, out Vector3 point);
            Assert.IsTrue(found);
            Assert.AreEqual(4f * Mathf.Sqrt(2f), point.x, 0.02f);
            Assert.AreEqual(0f, point.y, 0.0001f);
        }

        [Test]
        public void RejectsLandingBeyondPredictionHorizon()
        {
            bool found = FieldingTrajectoryPredictor.TryPredictGroundIntercept(
                new Vector3(0f, 20f, 0f), Vector3.zero, 0f, -9.81f, 1f, out _);
            Assert.IsFalse(found);
        }

        [Test]
        public void AlreadyGroundedBallReturnsCurrentGroundPoint()
        {
            bool found = FieldingTrajectoryPredictor.TryPredictGroundIntercept(
                new Vector3(3f, -0.1f, 7f), new Vector3(2f, 0f, 0f), 0f, -9.81f, 2f, out Vector3 point);
            Assert.IsTrue(found);
            Assert.AreEqual(3f, point.x, 0.0001f);
            Assert.AreEqual(0f, point.y, 0.0001f);
            Assert.AreEqual(7f, point.z, 0.0001f);
        }

        [Test]
        public void RejectsBallMovingUpWhenGravityCannotBringItDown()
        {
            bool found = FieldingTrajectoryPredictor.TryPredictGroundIntercept(
                new Vector3(0f, 5f, 0f), Vector3.up * 4f, 0f, 0f, 3f, out _);
            Assert.IsFalse(found);
        }
    }
}