using System.Collections.Generic;

namespace RollABallCloud
{
    // An enum that lists the product types that the server recognises
    internal enum ProductType
    {
        Magnet,
        ExtraLife
    }

    // Describes a single product - its cost and type
    internal class ProductDefinition
    {
        public int Cost { get; }
        public ProductType Type { get; }

        // Initialises a product definition's cost and type
        public ProductDefinition(int cost, ProductType type)
        {
            Cost = cost;
            Type = type;
        }
    }

    internal static class ProductCatalogue
    {
        // Creates a read only dictionary that will be used as a lookup - a list of available items for purchase
        public static readonly IReadOnlyDictionary<int, ProductDefinition> Products =
            // Create a new dictionary of items that have an ID integer value and a Product object
            new Dictionary<int, ProductDefinition>
            {
                // This ID = This Product(cost, type)
                [1] = new ProductDefinition(150, ProductType.Magnet),
                [2] = new ProductDefinition(200, ProductType.ExtraLife)
            };
    }
}
