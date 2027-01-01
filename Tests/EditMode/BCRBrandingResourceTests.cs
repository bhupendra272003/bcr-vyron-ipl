using NUnit.Framework;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class BCRBrandingResourceTests
    {
        [Test]
        public void OfficialBcrGroupLogoIsAvailableThroughResources()
        {
            Texture2D logo = Resources.Load<Texture2D>("BCRGroupLogo");
            Assert.IsNotNull(logo, "Expected the official BCR logo at Assets/Resources/BCRGroupLogo.png.");
            Assert.Greater(logo.width, 0);
            Assert.Greater(logo.height, 0);
        }
    }
}
