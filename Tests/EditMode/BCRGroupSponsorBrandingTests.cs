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
        public void OwnerSponsorPatchIsCreatedAlongsideTheSharedBcrJerseySponsor()
        {
            GameObject host = new GameObject("M145_OwnerSponsorTest");
            try
            {
                GameObject ownerPatch = BCRGroupSponsorBranding.CreateOwnerSponsorPatch(host.transform, "AG");
                Assert.IsNotNull(ownerPatch);
                Assert.IsNotNull(ownerPatch.transform.Find("Owner_Sponsor_Patch"));
                TextMesh wordmark = ownerPatch.GetComponentInChildren<TextMesh>();
                Assert.IsNotNull(wordmark);
                Assert.AreEqual("ADANI", wordmark.text);
            }
            finally { Object.DestroyImmediate(host); }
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