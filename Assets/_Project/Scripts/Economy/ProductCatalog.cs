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

        /// <summary>Which products are contraband, by index (for the search and eating rules).</summary>
        public bool[] ContrabandMask()
        {
            var mask = new bool[Products.Count];
            for (var i = 0; i < mask.Length; i++)
                mask[i] = Products[i] == null || Products[i].IsContraband;
            return mask;
        }

        /// <summary>Which products can take someone past the muscle maximum (steroids).</summary>
        public bool[] BreaksCapMask()
        {
            var mask = new bool[Products.Count];
            for (var i = 0; i < mask.Length; i++)
                mask[i] = Products[i] != null && Products[i].BreaksMuscleCap;
            return mask;
        }
    }
}
