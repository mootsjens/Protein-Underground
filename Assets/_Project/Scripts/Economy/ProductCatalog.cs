using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Every product in the game. Items refer to products by their index in this list over the network,
    /// so only append new products; never reorder or remove.
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Product Catalog", fileName = "ProductCatalog")]
    public class ProductCatalog : ScriptableObject
    {
        public List<ProductDefinition> Products = new List<ProductDefinition>();

        public int Count => Products.Count;

        public ProductDefinition Get(int index) =>
            index >= 0 && index < Products.Count ? Products[index] : null;

        public int IndexOf(ProductDefinition product) => Products.IndexOf(product);
    }
}
