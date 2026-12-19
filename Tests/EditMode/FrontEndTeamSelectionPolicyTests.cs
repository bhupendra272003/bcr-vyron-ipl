using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndTeamSelectionPolicyTests
    {
        [Test]
        public void MissingCareerCannotContinueToMatchSetup()
        {
            Assert.IsFalse(FrontEndTeamSelectionPolicy.CanContinueToMatchSetup(null));
        }

        [Test]
        public void MissingCareerReturnsActionableValidationError()
        {
            var result = FrontEndTeamSelectionPolicy.ValidateForMatchSetup(null);
            Assert.IsFalse(result.IsValid);
            Assert.IsNotEmpty(result.Errors);
            StringAssert.Contains("saved franchise career", result.Errors[0]);
        }
    }
}
