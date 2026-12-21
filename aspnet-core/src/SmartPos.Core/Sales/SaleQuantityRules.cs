using System;
using Abp.UI;
using SmartPos.Customers;

namespace SmartPos.Sales
{
    public static class SaleQuantityRules
    {
        /// <summary>
        /// Retail sales allow decimal quantities (0.5, 1.5). Wholesale sales require whole numbers.
        /// </summary>
        public static decimal Normalize(decimal quantity, int customerType)
        {
            var qty = Math.Round(quantity, 2, MidpointRounding.AwayFromZero);
            if (qty <= 0)
            {
                throw new UserFriendlyException("Quantity must be greater than zero.");
            }

            if (CustomerTypes.IsWholesaler(customerType) && qty != decimal.Truncate(qty))
            {
                throw new UserFriendlyException("Wholesale sales require a whole-number quantity.");
            }

            return qty;
        }
    }
}
