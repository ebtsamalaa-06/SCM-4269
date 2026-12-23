namespace RentalService.Validation;

public static class RentalValidator
{
    public static bool IsValid(int quantity, int days)
    {
        return quantity > 0 && days >= 1 && days <= 4;
    }

    public static int CalculateCredits(int quantity, int days)
    {
        if (!IsValid(quantity, days))
            throw new ArgumentException("Invalid rental");

        return checked(quantity * days);
    }
}