using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndBrandingIdentityTests
    {
        [Test]
        public void UsesExactOfficialGameTitleCompanyAndTagline()
        {
            Assert.AreEqual("BCR\u0027s IPL", FrontEndBrandingIdentity.GameTitle);
            Assert.AreEqual("BCR GROUP", FrontEndBrandingIdentity.CompanyName);
            Assert.AreEqual("Designed by BCR Group", FrontEndBrandingIdentity.Tagline);
        }

        [Test]
        public void LoadsTheOriginalBcrLogoFromResources()
        {
            Texture2D logo = FrontEndBrandingIdentity.LoadOfficialLogo();

            Assert.IsNotNull(logo, "The official BCR GROUP logo must load from Resources.");
            Assert.AreEqual("BCRGroupLogo", logo.name);
        }
    }
}