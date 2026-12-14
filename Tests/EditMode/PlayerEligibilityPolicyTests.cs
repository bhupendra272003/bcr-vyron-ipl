using NUnit.Framework;
using IPLLegends.Players;

public class PlayerEligibilityPolicyTests
{
    [TestCase("PAK")]
    [TestCase("pak")]
    [TestCase("BAN")]
    public void CustomBlockedCountriesAreIneligible(string code)
    {
        Assert.IsTrue(PlayerEligibilityPolicy.IsBlocked(code));
        Assert.IsFalse(PlayerEligibilityPolicy.IsEligible(code));
    }

    [TestCase("IRL")]
    [TestCase("SCO")]
    [TestCase("NEP")]
    [TestCase("NED")]
    [TestCase("NAM")]
    [TestCase("OMA")]
    [TestCase("UAE")]
    [TestCase("USA")]
    [TestCase("CAN")]
    [TestCase("UGA")]
    [TestCase("PNG")]
    public void AssociateCountriesAreSupported(string code)
    {
        Assert.IsTrue(PlayerEligibilityPolicy.IsAssociateCountry(code));
        Assert.IsTrue(PlayerEligibilityPolicy.IsEligible(code));
    }

    [Test]
    public void ZimbabweIsEligibleButIsNotAnAssociateCountry()
    {
        Assert.IsFalse(PlayerEligibilityPolicy.IsAssociateCountry("ZWE"));
        Assert.IsTrue(PlayerEligibilityPolicy.IsEligible("ZWE"));
    }

    [Test]
    public void AssociateCountryLookupIsCaseInsensitive()
    {
        Assert.IsTrue(PlayerEligibilityPolicy.IsAssociateCountry("nep"));
    }

    [Test]
    public void EmptyCountryCodesAreNotEligible()
    {
        Assert.IsFalse(PlayerEligibilityPolicy.IsEligible(""));
        Assert.IsFalse(PlayerEligibilityPolicy.IsEligible(null));
        Assert.IsFalse(PlayerEligibilityPolicy.IsAssociateCountry(" "));
    }

    [Test]
    public void OverseasCountingUsesDomesticCountryCode()
    {
        Assert.IsFalse(PlayerEligibilityPolicy.CountsAsOverseas("IND"));
        Assert.IsTrue(PlayerEligibilityPolicy.CountsAsOverseas("IRL"));
        Assert.IsFalse(PlayerEligibilityPolicy.CountsAsOverseas("ABC", "ABC"));
    }
}
