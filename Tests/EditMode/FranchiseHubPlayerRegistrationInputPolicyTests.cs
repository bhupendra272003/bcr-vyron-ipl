using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FranchiseHubPlayerRegistrationInputPolicyTests
    {
        [Test]
        public void ParsesPositiveContractValues()
        {
            int age;
            long salary;
            int seasons;
            string error;

            Assert.IsTrue(FranchiseHubPlayerRegistrationInputPolicy.TryParse(
                "24", "5000000", "2", out age, out salary, out seasons, out error));
            Assert.AreEqual(24, age);
            Assert.AreEqual(5000000L, salary);
            Assert.AreEqual(2, seasons);
            Assert.IsEmpty(error);
        }

        [TestCase("", "5000000", "2")]
        [TestCase("0", "5000000", "2")]
        [TestCase("twenty", "5000000", "2")]
        public void RejectsInvalidAge(string ageText, string salaryText, string seasonsText)
        {
            AssertInvalid(ageText, salaryText, seasonsText, "age");
        }

        [TestCase("24", "", "2")]
        [TestCase("24", "0", "2")]
        [TestCase("24", "five-million", "2")]
        public void RejectsInvalidSalary(string ageText, string salaryText, string seasonsText)
        {
            AssertInvalid(ageText, salaryText, seasonsText, "salary");
        }

        [TestCase("24", "5000000", "")]
        [TestCase("24", "5000000", "0")]
        [TestCase("24", "5000000", "two")]
        public void RejectsInvalidContractDuration(string ageText, string salaryText, string seasonsText)
        {
            AssertInvalid(ageText, salaryText, seasonsText, "duration");
        }

        private static void AssertInvalid(string ageText, string salaryText, string seasonsText, string expected)
        {
            int age;
            long salary;
            int seasons;
            string error;
            Assert.IsFalse(FranchiseHubPlayerRegistrationInputPolicy.TryParse(
                ageText, salaryText, seasonsText, out age, out salary, out seasons, out error));
            StringAssert.Contains(expected, error);
        }
    }
}
