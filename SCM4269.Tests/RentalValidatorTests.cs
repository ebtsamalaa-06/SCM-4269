using RentalService.Validation;
using Xunit;

namespace SCM4269.Tests;

public class RentalValidatorTests
{
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(2, 4, true)]
    [InlineData(1, 0, false)]
    [InlineData(1, 5, false)]
    [InlineData(0, 2, false)]
    [InlineData(-1, 2, false)]
    public void ValidateRental(
        int quantity, int days, bool expected)
    {
        Assert.Equal(
            expected,
            RentalValidator.IsValid(quantity, days));
    }

    [Theory]
    [InlineData(2, 3, 6)]
    [InlineData(5, 4, 20)]
    [InlineData(1, 1, 1)]
    public void CalculateCreditsCorrectly(
        int quantity, int days, int expected)
    {
        Assert.Equal(
            expected,
            RentalValidator.CalculateCredits(quantity, days));
    }

    [Fact]
    public void RejectInvalidRental()
    {
        Assert.Throws<ArgumentException>(() =>
            RentalValidator.CalculateCredits(2, 5));
    }
}