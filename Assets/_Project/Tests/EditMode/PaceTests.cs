using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Heist;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>
    /// How long the ranks take a careful solo player: nine on-time, well-packed orders a day from the customers who can be reached at
    /// that rank, two street sales, and most of the crates that are to be had. It plays the real rules and data, once with
    /// reputation for the size of an order and for crates, and once with the flat reputation from before.
    /// </summary>
    public class PaceTests
    {
        const int k_Orders = 9, k_Street = 2, k_Games = 200;

        ProgressSettings m_New, m_Flat;
        SalesSettings m_Sales;
        ProductCatalog m_Catalog;
        CustomerRoster m_Roster;

        [SetUp]
        public void SetUp()
        {
            const string data = "Assets/_Project/Data/";
            m_New = AssetDatabase.LoadAssetAtPath<ProgressSettings>(data + "Progress/ProgressSettings.asset");
            m_Sales = AssetDatabase.LoadAssetAtPath<SalesSettings>(data + "SalesSettings.asset");
            m_Catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>(data + "ProductCatalog.asset");
            m_Roster = AssetDatabase.LoadAssetAtPath<CustomerRoster>(data + "CustomerRoster.asset");
            m_Flat = Object.Instantiate(m_New);
            m_Flat.MostSizeReputation = m_Flat.MostStreetSizeReputation = m_Flat.CrateHomeReputation = 0;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Flat);

        static int OpensAt(TownArea area) => area switch
        {
            TownArea.Burrows => 0, TownArea.MapleHeights => ProgressRules.MapleHeightsRank, TownArea.Harbour => ProgressRules.HarbourRank,
            TownArea.CrownPark => ProgressRules.CrownParkRank, _ => ProgressRules.MinistryRank,
        };

        /// <summary>What a careful player has for sale at a rank: no steroids, and the blender from Supplier.</summary>
        bool Sells(ProductDefinition product, int rank) => product.Id switch
        {
            "eggs" or "milk" => true,
            "fish" => rank >= ProgressRules.HarbourRank,
            "steak" or "steroids" => false,
            _ => product == m_New.Whey ? rank >= m_New.WheyRank : rank >= 2,
        };

        /// <summary>Orders and days until each rank (the average of many games).</summary>
        (float[] orders, float[] days) Play(ProgressSettings s)
        {
            var orders = new float[s.Ranks.Count];
            var days = new float[s.Ranks.Count];
            for (var game = 0; game < k_Games; game++)
            {
                var random = new System.Random(1000 + game);
                float Roll() => (float)random.NextDouble();
                int reputation = 0, done = 0, rank = 0, boat = 0, heist = 0;
                void Add(int gain, float day)
                {
                    reputation = ProgressRules.AddReputation(reputation, gain);
                    for (; rank < ProgressRules.RankFor(reputation, s.Ranks); rank++)
                    {
                        orders[rank + 1] += done / (float)k_Games;
                        days[rank + 1] += day / k_Games;
                    }
                }
                for (var day = 1; rank < s.Ranks.Count - 1 && day < 500; day++)
                {
                    if (day == s.LoanDueDay - 1)
                        Add(s.LoanPaidReputation, day - 1);
                    var customers = m_Roster.Customers.FindAll(c => c != null && OpensAt(c.Area) <= rank);
                    for (var i = 0; i < k_Orders; i++)
                    {
                        Order order;
                        CustomerDefinition who;
                        do
                            who = customers[random.Next(customers.Count)];
                        while (!SalesRules.TryCreateOrder(1, 0, who, m_Catalog, day, 0, m_Sales, Roll(), Roll(), Roll(), Roll(), out order, p => Sells(p, rank)));
                        var vials = rank < s.PeptidesRank ? 0
                            : PeptideRules.VialsWanted(m_Catalog.Get(order.ProductIndex), who.BudgetPerOrder, 50, s.Peptides.BaseSellPrice, 1f, m_Sales, Roll());
                        done++;
                        Add(ProgressRules.DealReputation(false, 95, m_Sales.LoyaltyOnTimeDeal, order.Price + vials * s.Peptides.BaseSellPrice, rank, s),
                            day - 1 + (i + 1f) / k_Orders);
                    }
                    for (var i = 0; i < k_Street; i++)
                        Add(ProgressRules.StreetReputation(rank == 0 ? 30 : 40, s), day);
                    // Two of the boat's crates and one out of the Evidence Room is a good night alone.
                    if (rank >= ProgressRules.HarbourRank && day >= boat)
                    {
                        boat = HarbourRules.NextDay(day, Roll());
                        Add(2 * s.CrateHomeReputation, day);
                    }
                    if (rank >= 2 && day >= heist)
                    {
                        heist = HeistRules.NextDay(day, Roll());
                        Add(s.CrateHomeReputation, day);
                    }
                }
            }
            return (orders, days);
        }

        [Test]
        public void KingpinToLiberator_IsAboutHalfAsLong_AndTheEarlyRanksStayTheSameGame()
        {
            var (ordersBefore, daysBefore) = Play(m_Flat);
            var (ordersNow, daysNow) = Play(m_New);
            for (var rank = 1; rank < ordersNow.Length; rank++)
                TestContext.WriteLine($"{m_New.Ranks[rank].Name}: order {ordersBefore[rank]:0} (day {daysBefore[rank]:0.0}) before, order {ordersNow[rank]:0} (day {daysNow[rank]:0.0}) now");

            float Share(float[] now, float[] before, int from, int to) => (now[to] - now[from]) / (before[to] - before[from]);
            TestContext.WriteLine($"Kingpin to Liberator: {ordersBefore[5] - ordersBefore[4]:0} orders before, {ordersNow[5] - ordersNow[4]:0} now");
            Assert.That(Share(ordersNow, ordersBefore, 4, 5), Is.InRange(.45f, .6f));
            Assert.That(Share(ordersNow, ordersBefore, 0, 3), Is.GreaterThan(.75f), "Scrawny to Distributor");
        }
    }
}
