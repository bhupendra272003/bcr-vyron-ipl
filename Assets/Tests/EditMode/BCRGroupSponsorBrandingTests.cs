using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class BCRGroupSponsorBrandingTests
    {
        [Test]
        public void JerseyDisplaysTheOfficialRepositoryLogoAndCompanyName()
        {
            Assert.IsTrue(BCRGroupSponsorBranding.HasLogoAsset,
                "The official BCRGroupLogo resource must be available offline.");
            GameObject host = new GameObject("M127_JerseySponsorTest");
            try
            {
                GameObject sponsor = BCRGroupSponsorBranding.CreateJerseySponsor(host.transform);
                Assert.IsNotNull(sponsor);
                Transform logo = sponsor.transform.Find("BCR_GROUP_Logo");
                Assert.IsNotNull(logo);
                Assert.AreSame(Resources.Load<Texture2D>("BCRGroupLogo"),
                    logo.GetComponent<Renderer>().sharedMaterial.mainTexture);
                TextMesh label = sponsor.GetComponentInChildren<TextMesh>();
                Assert.IsNotNull(label);
                Assert.AreEqual("BCR GROUP", label.text);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void RajputanaJerseyUsesTheExistingOwnerLogoResource()
        {
            Assert.AreEqual("OwnerLogo_RR", BCRGroupSponsorBranding.GetOwnerLogoResourceKey("RR"));
            Texture2D ownerLogo = Resources.Load<Texture2D>("OwnerLogo_RR");
            Assert.IsNotNull(ownerLogo, "The repository's Rajputana Royals owner logo must load offline.");

            GameObject host = new GameObject("M148_RajputanaOwnerLogoTest");
            try
            {
                GameObject patch = BCRGroupSponsorBranding.CreateOwnerSponsorPatch(host.transform, "RR");
                Assert.IsNotNull(patch);
                Transform logo = patch.transform.Find("Owner_Sponsor_Logo");
                Assert.IsNotNull(logo, "Rajputana's jersey must display the owner image, not only a text fallback.");
                Assert.AreSame(ownerLogo, logo.GetComponent<Renderer>().sharedMaterial.mainTexture);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void StadiumCreatesFourOfficialBCRGroupSponsorBoards()
        {
            GameObject host = new GameObject("M127_StadiumSponsorTest");
            try
            {
                int count = BCRGroupSponsorBranding.CreateStadiumSponsorBoards(host.transform);
                Assert.AreEqual(4, count);
                Assert.AreEqual(4, host.transform.childCount);
                foreach (Transform board in host.transform)
                {
                    Assert.IsTrue(board.name.StartsWith("BCR_GROUP_Stadium_Sponsor_Board_"));
                    Assert.IsNotNull(board.Find("BCR_GROUP_Sponsor_Logo"));
                    TextMesh label = board.GetComponentInChildren<TextMesh>();
                    Assert.IsNotNull(label);
                    Assert.AreEqual("BCR GROUP  |  OFFICIAL SPONSOR", label.text);
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}