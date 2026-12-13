using NUnit.Framework;
using UnityEngine;
using IPLLegends.Franchise;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class StadiumPresentationControllerTests
    {
        [Test]
        public void EveryCataloguedHomeAndAlternateVenueBuildsAnOfflineStadiumShell()
        {
            GameObject host = new GameObject("M125_StadiumTestHost");
            try
            {
                StadiumPresentationController controller = host.AddComponent<StadiumPresentationController>();
                foreach (StadiumRecord venue in IPLStadiumCatalog.All)
                {
                    Assert.IsTrue(controller.Configure(venue.stadiumId), venue.stadiumId);
                    Assert.AreEqual(venue.stadiumId, controller.CurrentStadiumId);
                    Transform generated = host.transform.Find("M125_GeneratedStadium");
                    Assert.IsNotNull(generated, venue.stadiumId);
                    Transform bowl = generated.Find("SeatingBowl");
                    Assert.IsNotNull(bowl, venue.stadiumId);
                    Assert.GreaterOrEqual(bowl.childCount, 4, venue.stadiumId);
                    Assert.IsNotNull(generated.Find("VenueScoreboard"), venue.stadiumId);
                    Assert.AreEqual(4, controller.GeneratedSponsorBoardCount, venue.stadiumId + " BCR GROUP sponsor boards");
                    for (int tier = 1; tier <= 4; tier++)
                    {
                        Transform tierObject = bowl.Find("Tier_" + tier);
                        Assert.IsNotNull(tierObject, venue.stadiumId + " tier " + tier);
                        Assert.IsNotNull(tierObject.GetComponent<MeshFilter>(), venue.stadiumId + " mesh " + tier);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void FranchiseSelectionAutomaticallyLoadsItsPrimaryHomeGround()
        {
            string[] franchises = { "RR", "MI", "CSK", "RCB", "SRH", "DC", "GT", "AG", "PBKS", "KKR" };
            GameObject host = new GameObject("M125_HomeGroundSelectionTestHost");
            try
            {
                StadiumPresentationController controller = host.AddComponent<StadiumPresentationController>();
                foreach (string franchise in franchises)
                {
                    Assert.IsTrue(controller.ConfigureForFranchise(franchise), franchise);
                    StadiumRecord selected = IPLStadiumCatalog.GetById(controller.CurrentStadiumId);
                    Assert.IsNotNull(selected, franchise);
                    Assert.AreEqual(franchise, selected.franchiseId);
                    Assert.IsTrue(selected.isPrimaryHomeGround, franchise + " must default to its primary home venue");
                    if (franchise == "RR")
                    {
                        Assert.AreEqual("bcr-cricket-stadium", selected.stadiumId);
                        Assert.AreEqual("Udaipur", selected.city);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void UnknownVenueDoesNotReplaceTheCurrentlyConfiguredGround()
        {
            GameObject host = new GameObject("M125_InvalidVenueTestHost");
            try
            {
                StadiumPresentationController controller = host.AddComponent<StadiumPresentationController>();
                Assert.IsTrue(controller.Configure("bcr-cricket-stadium"));
                Assert.IsFalse(controller.Configure("not-a-real-venue"));
                Assert.AreEqual("bcr-cricket-stadium", controller.CurrentStadiumId);
                Assert.IsNotNull(host.transform.Find("M125_GeneratedStadium"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}