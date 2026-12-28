using MvcProjem.Models;

namespace MvcProjem.Services;

public static class ProductOrdering
{
    public static IOrderedEnumerable<Product> ForStorefront(IEnumerable<Product> products) =>
        products
            .OrderBy(product => product.Category.Equals("Hazır Sistem", StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
            .ThenBy(product => product.Category, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase);
}
