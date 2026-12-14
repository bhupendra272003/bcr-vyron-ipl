using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

public sealed class FranchiseKitStyleCatalogTests
{
    [Test]
    public void RajputanaHomeKitUsesRoyalBlackGoldAndSilver()
    {
        var kit = FranchiseKitStyleCatalog.Get("RR");
        Assert.That(kit.Primary.r, Is.LessThan(0.1f));
        Assert.That(kit.Primary.g, Is.LessThan(0.1f));
        Assert.That(kit.Primary.b, Is.LessThan(0.1f));
        Assert.That(kit.Secondary.r, Is.GreaterThan(0.8f));
        Assert.That(kit.Secondary.g, Is.GreaterThan(0.6f));
        Assert.That(kit.Trim.r, Is.GreaterThan(0.8f));
        Assert.That(kit.Trim.g, Is.GreaterThan(0.8f));
    }

    [Test]
    public void AssamHomeKitUsesDarkBaseAndGoldAccent()
    {
        var kit = FranchiseKitStyleCatalog.Get("AG");
        Assert.That(kit.Primary.r, Is.LessThan(0.1f));
        Assert.That(kit.Primary.g, Is.LessThan(0.15f));
        Assert.That(kit.Secondary.g, Is.GreaterThan(0.2f));
        Assert.That(kit.Secondary.g, Is.GreaterThan(kit.Secondary.r));
        Assert.That(kit.Trim.r, Is.GreaterThan(0.8f));
    }

    [Test]
    public void EveryFranchiseHasDistinctHomePalette()
    {
        string[] codes = { "RR", "MI", "CSK", "RCB", "SRH", "DC", "GT", "AG", "PBKS", "KKR" };
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (string code in codes)
        {
            var kit = FranchiseKitStyleCatalog.Get(code);
            string key = ColorUtility.ToHtmlStringRGB(kit.Primary);
            Assert.That(seen.Add(key), Is.True, "Duplicate primary kit color for " + code);
        }
    }

    [Test]
    public void EveryFranchiseGetsItsOwnerBrandPatchLabel()
    {
        string[] codes = { "RR", "MI", "CSK", "RCB", "SRH", "DC", "GT", "AG", "PBKS", "KKR" };
        foreach (string code in codes)
            Assert.IsNotEmpty(BCRGroupSponsorBranding.GetOwnerBrandLabel(code), code);
        Assert.AreEqual("C&R GROUP", BCRGroupSponsorBranding.GetOwnerBrandLabel("RR"));
        Assert.AreEqual("ADANI GROUP", BCRGroupSponsorBranding.GetOwnerBrandLabel("AG"));
    }

    [Test]
    public void RajputanaUsesTheExistingOwnerLogoResource()
    {
        Assert.AreEqual("OwnerLogo_RR", BCRGroupSponsorBranding.GetOwnerLogoResourceKey("RR"));
        Assert.IsNotNull(Resources.Load<Texture2D>("OwnerLogo_RR"));
    }

    [Test]
    public void AwayKitIsLighterThanHomeKit()
    {
        var home = FranchiseKitStyleCatalog.Get("RR");
        var away = FranchiseKitStyleCatalog.Get("RR", true);
        Assert.That(away.Primary.grayscale, Is.GreaterThan(home.Primary.grayscale));
    }
}