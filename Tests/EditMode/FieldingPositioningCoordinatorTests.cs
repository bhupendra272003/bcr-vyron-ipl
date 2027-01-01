using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FieldingPositioningCoordinatorTests
    {
        [Test]
        public void AssignsNearestFielderAsPrimaryInterceptor()
        {
            GameObject ballObject = new GameObject("TestBall");
            GameObject firstObject = new GameObject("NearFielder");
            GameObject secondObject = new GameObject("FarFielder");
            GameObject coordinatorObject = new GameObject("PositioningCoordinator");
            try
            {
                Rigidbody ball = ballObject.AddComponent<Rigidbody>();
                ball.useGravity = false;
                ball.position = new Vector3(0f, 10f, 0f);
                ball.velocity = new Vector3(0f, -1f, 0f);
                FielderChaseController first = firstObject.AddComponent<FielderChaseController>();
                FielderChaseController second = secondObject.AddComponent<FielderChaseController>();
                firstObject.transform.position = new Vector3(0f, 0f, 0f);
                secondObject.transform.position = new Vector3(20f, 0f, 0f);
                FieldingPositioningCoordinator coordinator =
                    coordinatorObject.AddComponent<FieldingPositioningCoordinator>();

                coordinator.Configure(ball, new[] { first, second }, 0f);
                coordinator.SendMessage("FixedUpdate");

                Assert.IsTrue(coordinator.HasPredictedIntercept);
                Assert.AreEqual(0, coordinator.PrimaryFielderIndex);
                Assert.IsTrue(first.enabled);
                Assert.IsTrue(second.enabled);
            }
            finally
            {
                Object.DestroyImmediate(coordinatorObject);
                Object.DestroyImmediate(secondObject);
                Object.DestroyImmediate(firstObject);
                Object.DestroyImmediate(ballObject);
            }
        }
    }
}