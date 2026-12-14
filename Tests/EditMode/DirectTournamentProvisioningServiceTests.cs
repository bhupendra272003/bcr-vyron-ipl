using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class DirectTournamentProvisioningServiceTests
    {
        private string directory;
        private CareerSaveService saves;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_DIRECT_TOURNAMENT_" + Guid.NewGuid().ToString("N"));
            saves = new CareerSaveService(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void FreshTournamentRefusesToInventPlayerNamesOrCreatePartialCareers()
        {
            var service = new DirectTournamentProvisioningService(saves);

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => service.CreateOrLoad("NO-ROSTER-SEASON"));

            StringAssert.Contains("source-verified player roster", error.Message);
            StringAssert.Contains("will not generate fictional player names", error.Message);
            Assert.IsEmpty(saves.ListCareers(),
                "A failed roster preflight must not leave partially created franchise saves.");
        }

        [Test]
        public void RepeatedFreshProvisioningKeepsFailingUntilVerifiedRosterExists()
        {
            var service = new DirectTournamentProvisioningService(saves);

            Assert.Throws<InvalidOperationException>(() => service.CreateOrLoad("RETRY-SEASON"));
            Assert.Throws<InvalidOperationException>(() => service.CreateOrLoad("RETRY-SEASON"));
            Assert.IsEmpty(saves.ListCareers());
        }

        [Test]
        public void RejectsInvalidTeamCountAndBlankTournamentKey()
        {
            var service = new DirectTournamentProvisioningService(saves);
            Assert.Throws<ArgumentException>(() => service.CreateOrLoad(" "));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.CreateOrLoad("BAD-COUNT", 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.CreateOrLoad("BAD-COUNT", 11));
        }
    }
}
