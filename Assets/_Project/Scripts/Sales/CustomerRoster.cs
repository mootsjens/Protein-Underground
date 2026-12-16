using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Every customer in the game. Orders refer to customers by their index in this list over the
    /// network, so only append; never reorder or remove.
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Customer Roster", fileName = "CustomerRoster")]
    public class CustomerRoster : ScriptableObject
    {
        public List<CustomerDefinition> Customers = new List<CustomerDefinition>();

        public int Count => Customers.Count;

        public CustomerDefinition Get(int index) => index >= 0 && index < Customers.Count ? Customers[index] : null;

        public int IndexOf(CustomerDefinition customer) => Customers.IndexOf(customer);
    }
}
