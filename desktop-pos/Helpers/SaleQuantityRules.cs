namespace desktop_pos.Helpers;

public static class SaleQuantityRules
{
    public static bool AllowsDecimal(int customerType)
    {
        return customerType != 1;
    }

    public static decimal MinQty(bool allowDecimal)
    {
        return allowDecimal ? 0.01m : 1m;
    }

    public static decimal Round(decimal quantity, bool allowDecimal)
    {
        if (!allowDecimal)
        {
            return Math.Round(quantity, 0, MidpointRounding.AwayFromZero);
        }

        return Math.Round(quantity, 2, MidpointRounding.AwayFromZero);
    }
}
