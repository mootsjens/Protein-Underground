using System;
using ProteinUnderground.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The shop screen's pictures (0.1.29), drawn with vectors so they stay sharp at any size: one per product (by its id) and one
    /// per shopkeeper (by the shop's theme). Everything is drawn on a 100 x 100 sheet. A product without its own picture gets a jar
    /// in its colour.
    /// </summary>
    public class ShopArt : VisualElement
    {
        static readonly Color k_White = new Color(0.99f, 0.98f, 0.95f);
        static readonly Color k_Shade = new Color(0f, 0f, 0f, 0.1f);
        static readonly Color k_Leaf = new Color(0.36f, 0.62f, 0.27f);
        static readonly Color k_Brown = new Color(0.55f, 0.38f, 0.24f);
        static readonly Color k_Dark = new Color(0.2f, 0.17f, 0.16f);
        static readonly Color k_Skin = new Color(0.96f, 0.8f, 0.67f);

        readonly Action m_Draw;
        Painter2D m_P;
        Vector2 m_Origin;
        float m_Scale;

        ShopArt(Action<ShopArt> draw)
        {
            m_Draw = () => draw(this);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += OnGenerate;
        }

        public static ShopArt ForProduct(ProductDefinition product)
        {
            var id = product != null ? product.Id : string.Empty;
            var color = product != null ? product.UiColor : Color.gray;
            return new ShopArt(art => art.Product(id, color));
        }

        public static ShopArt ForKeeper(string theme) => new ShopArt(art => art.Keeper(theme));

        void OnGenerate(MeshGenerationContext context)
        {
            var rect = contentRect;
            m_Scale = Mathf.Min(rect.width, rect.height) / 100f;
            if (!(m_Scale > 0f))
                return;
            m_Origin = rect.center - Vector2.one * (50f * m_Scale);
            m_P = context.painter2D;
            m_Draw();
        }

        // ================================================================ products

        void Product(string id, Color color)
        {
            switch (id)
            {
                case "eggs":
                    Ellipse(50, 89, 42, 5, k_Shade);
                    foreach (var x in new[] { 27f, 50f, 73f })
                    {
                        Ellipse(x, 42, 12.5f, 17, x == 50f ? new Color(0.94f, 0.8f, 0.64f) : new Color(0.99f, 0.93f, 0.82f));
                        Ellipse(x - 4, 35, 3, 5, new Color(1f, 1f, 1f, 0.6f));
                    }
                    Box(9, 48, 82, 38, 9, new Color(0.62f, 0.54f, 0.46f));
                    Box(9, 48, 82, 9, 4.5f, new Color(0.72f, 0.64f, 0.55f));
                    foreach (var x in new[] { 27f, 50f, 73f })
                        Ellipse(x, 72, 9, 7, new Color(0.54f, 0.46f, 0.39f));
                    break;
                case "milk":
                    Ellipse(50, 91, 26, 4, k_Shade);
                    Box(30, 34, 40, 56, 12, k_White);
                    Box(41, 14, 18, 28, 5, k_White);
                    Box(30, 46, 40, 24, 0, new Color(0.45f, 0.7f, 0.92f));
                    Drop(50, 58, 8, k_White);
                    Box(38, 8, 24, 10, 4, new Color(0.27f, 0.52f, 0.82f));
                    Box(34, 40, 4, 44, 2, new Color(1f, 1f, 1f, 0.7f));
                    break;
                case "whey":
                    Ellipse(50, 91, 34, 5, k_Shade);
                    Box(20, 28, 60, 62, 9, new Color(0.23f, 0.25f, 0.33f));
                    Box(16, 12, 68, 18, 5, new Color(0.13f, 0.14f, 0.18f));
                    for (var x = 22f; x < 80f; x += 8f)
                        Box(x, 14, 3, 14, 1.5f, new Color(0.28f, 0.3f, 0.37f));
                    Box(20, 42, 60, 34, 0, new Color(0.98f, 0.76f, 0.2f));
                    Box(36, 57, 28, 5, 1, k_Dark);
                    foreach (var x in new[] { 31f, 64f })
                        Box(x, 49, 6, 21, 2, k_Dark);
                    foreach (var x in new[] { 26f, 70f })
                        Box(x, 53, 5, 13, 2, k_Dark);
                    break;
                case "fish":
                    Ellipse(50, 88, 36, 5, k_Shade);
                    Box(12, 66, 76, 20, 5, new Color(0.86f, 0.94f, 0.98f));
                    foreach (var x in new[] { 20f, 38f, 56f, 74f })
                        Box(x, 62, 12, 10, 3, new Color(0.95f, 0.98f, 1f));
                    Poly(new Color(0.24f, 0.45f, 0.58f), 70, 46, 92, 26, 87, 46, 92, 66);
                    Ellipse(43, 46, 32, 18, new Color(0.36f, 0.6f, 0.74f));
                    Ellipse(43, 52, 27, 11, new Color(0.8f, 0.89f, 0.92f));
                    Poly(new Color(0.24f, 0.45f, 0.58f), 34, 31, 52, 20, 60, 33);
                    Arc(28, 46, 13, -60, 60, 2f, new Color(0.24f, 0.45f, 0.58f));
                    Ellipse(23, 41, 4.5f, 4.5f, k_White);
                    Ellipse(22, 41, 2.2f, 2.2f, k_Dark);
                    break;
                case "steak":
                    Ellipse(50, 88, 36, 5, k_Shade);
                    Ellipse(50, 74, 42, 13, new Color(0.96f, 0.96f, 0.92f));
                    Ellipse(48, 54, 35, 25, new Color(0.95f, 0.86f, 0.76f));
                    Ellipse(47, 54, 30, 20, new Color(0.72f, 0.2f, 0.19f));
                    Ellipse(40, 49, 15, 8, new Color(0.83f, 0.33f, 0.29f));
                    Arc(50, 58, 14, 200, 320, 2f, new Color(0.95f, 0.86f, 0.76f));
                    Box(56, 40, 9, 26, 4, new Color(0.98f, 0.95f, 0.86f));
                    Leaf(76, 72, 8, new Color(0.45f, 0.67f, 0.32f));
                    break;
                case "pump_dust":
                    Ellipse(50, 90, 30, 4, k_Shade);
                    Box(26, 18, 48, 71, 8, new Color(1f, 0.9f, 0.96f));
                    Box(26, 18, 48, 9, 4, new Color(0.85f, 0.35f, 0.62f));
                    Poly(new Color(1f, 0.42f, 0.74f), 29, 58, 42, 50, 56, 55, 71, 46, 71, 80, 66, 86, 34, 86, 29, 80);
                    Poly(new Color(1f, 0.62f, 0.85f), 29, 66, 44, 58, 58, 63, 71, 56, 71, 66, 29, 76);
                    Star(18, 30, 9, new Color(1f, 0.5f, 0.8f));
                    Star(84, 44, 11, new Color(1f, 0.5f, 0.8f));
                    Star(50, 41, 6, new Color(1f, 0.5f, 0.8f));
                    break;
                case "silken_tofu":
                    Ellipse(50, 86, 42, 5, k_Shade);
                    Poly(new Color(1f, 0.99f, 0.94f), 22, 40, 34, 26, 86, 26, 76, 40);
                    Poly(new Color(0.88f, 0.84f, 0.72f), 76, 40, 86, 26, 86, 56, 76, 70);
                    Box(22, 40, 54, 32, 2, new Color(0.97f, 0.94f, 0.84f));
                    Poly(new Color(0.42f, 0.68f, 0.4f), 12, 60, 88, 60, 82, 84, 18, 84);
                    Box(9, 56, 82, 8, 4, new Color(0.52f, 0.77f, 0.48f));
                    Leaf(50, 72, 9, k_White);
                    break;
                case "oat_milk":
                    Ellipse(50, 91, 28, 4, k_Shade);
                    Poly(new Color(0.78f, 0.66f, 0.42f), 28, 34, 37, 17, 63, 17, 72, 34);
                    Box(36, 9, 28, 10, 2, new Color(0.92f, 0.82f, 0.6f));
                    Box(28, 34, 44, 56, 3, new Color(0.92f, 0.82f, 0.6f));
                    Box(64, 34, 8, 56, 2, new Color(0.83f, 0.71f, 0.47f));
                    Ellipse(47, 60, 14, 17, k_White);
                    Line(47, 73, 47, 50, 2f, k_Brown);
                    foreach (var y in new[] { 52f, 58f, 64f })
                    {
                        Ellipse(43, y, 3, 4, new Color(0.83f, 0.6f, 0.26f));
                        Ellipse(51, y, 3, 4, new Color(0.83f, 0.6f, 0.26f));
                    }
                    Ellipse(47, 47, 3, 4.5f, new Color(0.83f, 0.6f, 0.26f));
                    break;
                case "kale_smoothie":
                    Ellipse(50, 91, 28, 4, k_Shade);
                    Box(42, 8, 16, 11, 3, k_White);
                    Box(45, 17, 10, 9, 0, new Color(0.8f, 0.85f, 0.78f));
                    Poly(new Color(0.33f, 0.6f, 0.27f), 30, 25, 70, 25, 77, 84, 72, 90, 28, 90, 23, 84);
                    Box(30, 24, 40, 6, 2, new Color(0.24f, 0.47f, 0.2f));
                    Ellipse(50, 59, 18, 19, new Color(0.8f, 0.92f, 0.62f));
                    Leaf(50, 59, 15, new Color(0.24f, 0.5f, 0.2f));
                    break;
                case "cinnamon":
                    Ellipse(50, 86, 34, 4, k_Shade);
                    var bark = new Color(0.66f, 0.38f, 0.19f);
                    foreach (var (x, y, w) in new[] { (34f, 20f, 13f), (52f, 14f, 13f), (43f, 24f, 14f) })
                    {
                        Box(x, y, w, 62, 6, w > 13f ? new Color(0.74f, 0.45f, 0.24f) : bark);
                        Ellipse(x + w * 0.5f, y + 5, w * 0.32f, 3.5f, new Color(0.4f, 0.21f, 0.1f));
                        Line(x + w * 0.3f, y + 14, x + w * 0.3f, y + 54, 1.2f, new Color(0.5f, 0.27f, 0.13f));
                    }
                    Box(31, 50, 38, 7, 3, new Color(0.93f, 0.86f, 0.7f));
                    Ellipse(50, 53.5f, 5, 5, new Color(0.85f, 0.75f, 0.55f));
                    break;
                case "oat_fibre":
                    Ellipse(50, 90, 34, 5, k_Shade);
                    Poly(new Color(0.8f, 0.68f, 0.46f), 38, 24, 32, 10, 44, 14, 50, 9, 56, 14, 68, 10, 62, 24);
                    Ellipse(50, 60, 32, 30, new Color(0.87f, 0.77f, 0.56f));
                    Box(20, 62, 60, 28, 11, new Color(0.87f, 0.77f, 0.56f));
                    Box(36, 22, 28, 6, 3, k_Brown);
                    Box(32, 46, 36, 28, 4, k_White);
                    foreach (var (x, y) in new[] { (41f, 55f), (50f, 64f), (59f, 55f), (50f, 53f), (42f, 66f), (58f, 66f) })
                        Ellipse(x, y, 4, 2.6f, new Color(0.83f, 0.6f, 0.26f));
                    break;
                case "beetroot_powder":
                    Jar(color);
                    Ellipse(50, 66, 9, 8.5f, new Color(0.6f, 0.1f, 0.32f));
                    Line(50, 74, 50, 79, 1.6f, new Color(0.6f, 0.1f, 0.32f));
                    Leaf(46, 53, 6, k_Leaf);
                    Leaf(54, 53, 6, k_Leaf);
                    break;
                case "syringes": // two syringes, crossed
                    Ellipse(50, 91, 28, 4, k_Shade);
                    Line(24, 78, 70, 26, 9f, new Color(0.88f, 0.94f, 0.96f));
                    Line(30, 72, 58, 40, 5f, color);
                    Line(70, 26, 80, 15, 2f, k_Dark);
                    Line(20, 82, 14, 89, 5f, k_Dark);
                    Line(76, 78, 30, 26, 9f, new Color(0.88f, 0.94f, 0.96f));
                    Line(70, 72, 42, 40, 5f, color);
                    Line(30, 26, 20, 15, 2f, k_Dark);
                    Line(80, 82, 86, 89, 5f, k_Dark);
                    break;
                case "steroids": // a brown glass vial with a hand-written label
                    Ellipse(50, 91, 22, 4, k_Shade);
                    Box(34, 30, 32, 60, 8, new Color(0.45f, 0.27f, 0.12f));
                    Box(38, 20, 24, 12, 3, new Color(0.65f, 0.67f, 0.7f));
                    Box(36, 48, 28, 24, 3, k_White);
                    Line(40, 56, 60, 56, 2.2f, color);
                    Line(40, 64, 54, 64, 2.2f, color);
                    Ellipse(44, 40, 3, 6, new Color(1f, 1f, 1f, 0.35f));
                    break;
                case "lab-table": // a table with a flask and a test tube rack
                    Ellipse(50, 91, 40, 5, k_Shade);
                    Box(12, 56, 76, 8, 2, k_Brown);
                    Box(16, 62, 6, 28, 1, k_Brown);
                    Box(78, 62, 6, 28, 1, k_Brown);
                    Poly(new Color(0.8f, 0.92f, 0.95f), 26, 56, 46, 56, 40, 34, 40, 20, 32, 20, 32, 34);
                    Poly(color, 28, 54, 44, 54, 40, 44, 32, 44);
                    for (var i = 0; i < 3; i++)
                        Box(56 + i * 9, 30, 6, 26, 3, i == 1 ? color : new Color(0.8f, 0.92f, 0.95f));
                    Box(53, 44, 30, 4, 1, k_Dark);
                    break;
                default:
                    Jar(color);
                    break;
            }
        }

        void Jar(Color fill)
        {
            Ellipse(50, 91, 28, 4, k_Shade);
            Box(24, 26, 52, 64, 11, new Color(0.88f, 0.94f, 0.96f));
            Box(28, 36, 44, 50, 8, fill);
            Box(28, 36, 44, 7, 3.5f, Color.Lerp(fill, Color.white, 0.25f));
            Box(22, 12, 56, 16, 5, k_Brown);
            Box(22, 23, 56, 5, 2, new Color(0.45f, 0.3f, 0.18f));
            Box(33, 48, 34, 33, 4, k_White);
            Box(27, 32, 4, 50, 2, new Color(1f, 1f, 1f, 0.55f));
        }

        // ================================================================ shopkeepers

        void Keeper(string theme)
        {
            switch (theme)
            {
                case "coop": // Cashier Fern: bun with a leaf in it, an apron, and a smile with no opinion behind it
                    var hair = new Color(0.42f, 0.25f, 0.15f);
                    Ellipse(50, 15, 12, 11, hair);
                    Leaf(64, 12, 10, k_Leaf);
                    Ellipse(50, 41, 26, 27, hair);
                    Ellipse(50, 108, 41, 36, new Color(0.95f, 0.92f, 0.82f));
                    Box(30, 80, 40, 30, 6, new Color(0.33f, 0.6f, 0.31f));
                    Line(33, 82, 41, 72, 4f, new Color(0.33f, 0.6f, 0.31f));
                    Line(67, 82, 59, 72, 4f, new Color(0.33f, 0.6f, 0.31f));
                    Box(43, 58, 14, 18, 5, new Color(0.9f, 0.72f, 0.58f));
                    Ellipse(50, 46, 20, 22, k_Skin);
                    Poly(hair, 29, 42, 34, 24, 50, 19, 66, 24, 71, 42, 60, 32, 44, 31);
                    Eyes(46, 8, 2.3f);
                    Arc(50, 52, 8, 30, 150, 2f, new Color(0.7f, 0.35f, 0.3f));
                    Ellipse(36, 53, 3.5f, 2.2f, new Color(0.97f, 0.65f, 0.58f, 0.7f));
                    Ellipse(64, 53, 3.5f, 2.2f, new Color(0.97f, 0.65f, 0.58f, 0.7f));
                    Box(44, 87, 12, 6, 1.5f, k_White);
                    break;
                case "lab": // The Professor: wild white hair, goggles up on the forehead, a lab coat with a burn on it
                    Ellipse(50, 110, 44, 38, k_White);
                    Poly(new Color(0.4f, 0.55f, 0.35f), 42, 76, 50, 100, 58, 76);
                    Ellipse(62, 100, 5, 4, new Color(0.25f, 0.22f, 0.2f));
                    Box(42, 62, 16, 18, 5, new Color(0.88f, 0.72f, 0.6f));
                    Ellipse(30, 34, 12, 14, new Color(0.93f, 0.93f, 0.95f));
                    Ellipse(70, 34, 12, 14, new Color(0.93f, 0.93f, 0.95f));
                    Ellipse(50, 22, 16, 10, new Color(0.93f, 0.93f, 0.95f));
                    Ellipse(50, 48, 19, 22, k_Skin);
                    Box(31, 28, 38, 6, 3, k_Dark);
                    Ellipse(41, 31, 6, 5, new Color(0.55f, 0.85f, 0.45f));
                    Ellipse(59, 31, 6, 5, new Color(0.55f, 0.85f, 0.45f));
                    Eyes(46, 7.5f, 2.6f);
                    Arc(50, 56, 7, 20, 160, 2f, new Color(0.7f, 0.35f, 0.3f));
                    break;
                case "boat": // Captain Brine: a cap with an anchor, a white beard and a pipe
                    var beard = new Color(0.93f, 0.92f, 0.88f);
                    var cap = new Color(0.14f, 0.24f, 0.36f);
                    Ellipse(50, 112, 44, 38, new Color(0.2f, 0.33f, 0.47f));
                    Box(36, 72, 28, 14, 6, new Color(0.17f, 0.28f, 0.4f));
                    Ellipse(50, 60, 25, 22, beard);
                    Ellipse(50, 46, 20, 20, new Color(0.9f, 0.66f, 0.54f));
                    Box(27, 8, 46, 20, 10, k_White);
                    Box(27, 21, 46, 9, 2, cap);
                    Box(24, 29, 52, 5, 2.5f, k_Dark);
                    Star(50, 25, 4.5f, new Color(0.95f, 0.76f, 0.25f));
                    Eyes(44, 8f, 2.2f);
                    Ellipse(50, 51, 4.5f, 4.5f, new Color(0.84f, 0.5f, 0.42f));
                    Poly(beard, 50, 55, 62, 54, 70, 62, 58, 63, 50, 60, 42, 63, 30, 62, 38, 54);
                    Line(58, 66, 76, 70, 3f, new Color(0.35f, 0.2f, 0.12f));
                    Box(73, 60, 9, 13, 2.5f, new Color(0.42f, 0.24f, 0.14f));
                    break;
                case "truck": // Dmitri: ushanka, eyebrows, moustache
                    var fur = new Color(0.42f, 0.31f, 0.23f);
                    Ellipse(50, 110, 44, 38, new Color(0.24f, 0.27f, 0.33f));
                    Poly(new Color(0.75f, 0.2f, 0.18f), 38, 76, 50, 96, 62, 76, 50, 80);
                    Box(40, 62, 20, 18, 5, new Color(0.84f, 0.64f, 0.52f));
                    Box(20, 30, 13, 40, 6, fur);
                    Box(67, 30, 13, 40, 6, fur);
                    Ellipse(50, 48, 21, 23, new Color(0.93f, 0.74f, 0.61f));
                    Box(26, 8, 48, 22, 10, new Color(0.3f, 0.22f, 0.17f));
                    Box(22, 18, 56, 17, 8, fur);
                    Star(50, 26, 6, new Color(0.9f, 0.25f, 0.2f));
                    Eyes(46, 8.5f, 2.2f);
                    Line(35, 40, 46, 42, 3.4f, k_Dark);
                    Line(65, 40, 54, 42, 3.4f, k_Dark);
                    Ellipse(50, 51, 4, 4.5f, new Color(0.86f, 0.6f, 0.5f));
                    Poly(k_Dark, 50, 54, 60, 55, 69, 63, 58, 63, 50, 60, 42, 63, 31, 63, 40, 55);
                    break;
                case "thyme": // Minister Basil Thyme (0.1.30): a tall hat with a sprig in it, a thin moustache and one raised eyebrow
                    var coat = new Color(0.16f, 0.3f, 0.2f);
                    Ellipse(50, 112, 42, 38, coat);
                    Poly(k_White, 41, 78, 59, 78, 50, 100);
                    Poly(new Color(0.94f, 0.76f, 0.25f), 24, 92, 33, 84, 76, 104, 70, 112);
                    Box(43, 64, 14, 18, 5, new Color(0.88f, 0.72f, 0.6f));
                    Ellipse(50, 52, 17, 24, k_Skin);
                    Ellipse(32.5f, 53, 3.5f, 5.5f, k_Skin);
                    Ellipse(67.5f, 53, 3.5f, 5.5f, k_Skin);
                    Leaf(70, 12, 10, k_Leaf);
                    Leaf(77, 20, 7, new Color(0.45f, 0.72f, 0.34f));
                    Box(33, 4, 34, 28, 4, coat);
                    Box(33, 24, 34, 6, 1, new Color(0.94f, 0.76f, 0.25f));
                    Box(23, 30, 54, 5, 2.5f, k_Dark);
                    Eyes(48, 7.5f, 2f);
                    Line(37.5f, 43, 46, 44.5f, 2f, k_Dark);
                    Line(54, 42.5f, 62.5f, 38.5f, 2f, k_Dark);
                    Poly(new Color(0.88f, 0.68f, 0.56f), 50, 46, 55, 59, 47, 59);
                    Line(50, 63, 38, 61, 1.8f, k_Dark);
                    Line(38, 61, 35, 57, 1.8f, k_Dark);
                    Line(50, 63, 62, 61, 1.8f, k_Dark);
                    Line(62, 61, 65, 57, 1.8f, k_Dark);
                    Line(45, 69, 55, 68, 1.8f, new Color(0.7f, 0.35f, 0.3f));
                    break;
                default: // Granny Edda: grey bun, round glasses, rosy cheeks, a red shawl
                    var grey = new Color(0.85f, 0.85f, 0.87f);
                    Ellipse(50, 13, 13, 11, grey);
                    Ellipse(50, 41, 27, 27, grey);
                    Ellipse(50, 108, 42, 36, new Color(0.72f, 0.2f, 0.2f));
                    Poly(k_White, 40, 74, 60, 74, 50, 90);
                    Box(43, 58, 14, 18, 5, new Color(0.9f, 0.72f, 0.6f));
                    Ellipse(50, 47, 20, 21, k_Skin);
                    Poly(grey, 29, 42, 34, 25, 50, 19, 66, 25, 71, 42, 58, 30, 50, 34, 42, 30);
                    Eyes(46, 8.5f, 2f);
                    Arc(41.5f, 46, 6.5f, 0, 360, 1.8f, new Color(0.75f, 0.55f, 0.2f));
                    Arc(58.5f, 46, 6.5f, 0, 360, 1.8f, new Color(0.75f, 0.55f, 0.2f));
                    Line(48, 46, 52, 46, 1.8f, new Color(0.75f, 0.55f, 0.2f));
                    Ellipse(36, 55, 4, 2.6f, new Color(0.96f, 0.55f, 0.5f, 0.7f));
                    Ellipse(64, 55, 4, 2.6f, new Color(0.96f, 0.55f, 0.5f, 0.7f));
                    Arc(50, 53, 7.5f, 25, 155, 2f, new Color(0.7f, 0.35f, 0.3f));
                    break;
            }
        }

        void Eyes(float y, float apart, float radius)
        {
            Ellipse(50 - apart, y, radius, radius * 1.15f, k_Dark);
            Ellipse(50 + apart, y, radius, radius * 1.15f, k_Dark);
        }

        // ================================================================ shapes

        Vector2 At(float x, float y) => m_Origin + new Vector2(x, y) * m_Scale;

        void Box(float x, float y, float w, float h, float radius, Color color)
        {
            var r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f);
            m_P.fillColor = color;
            m_P.BeginPath();
            if (r < 0.01f)
            {
                m_P.MoveTo(At(x, y));
                m_P.LineTo(At(x + w, y));
                m_P.LineTo(At(x + w, y + h));
                m_P.LineTo(At(x, y + h));
            }
            else
            {
                m_P.MoveTo(At(x + r, y));
                m_P.LineTo(At(x + w - r, y));
                m_P.ArcTo(At(x + w, y), At(x + w, y + r), r * m_Scale);
                m_P.LineTo(At(x + w, y + h - r));
                m_P.ArcTo(At(x + w, y + h), At(x + w - r, y + h), r * m_Scale);
                m_P.LineTo(At(x + r, y + h));
                m_P.ArcTo(At(x, y + h), At(x, y + h - r), r * m_Scale);
                m_P.LineTo(At(x, y + r));
                m_P.ArcTo(At(x, y), At(x + r, y), r * m_Scale);
            }
            m_P.ClosePath();
            m_P.Fill();
        }

        void Ellipse(float x, float y, float rx, float ry, Color color)
        {
            const float k = 0.5523f;
            m_P.fillColor = color;
            m_P.BeginPath();
            m_P.MoveTo(At(x + rx, y));
            m_P.BezierCurveTo(At(x + rx, y + ry * k), At(x + rx * k, y + ry), At(x, y + ry));
            m_P.BezierCurveTo(At(x - rx * k, y + ry), At(x - rx, y + ry * k), At(x - rx, y));
            m_P.BezierCurveTo(At(x - rx, y - ry * k), At(x - rx * k, y - ry), At(x, y - ry));
            m_P.BezierCurveTo(At(x + rx * k, y - ry), At(x + rx, y - ry * k), At(x + rx, y));
            m_P.ClosePath();
            m_P.Fill();
        }

        void Poly(Color color, params float[] xy)
        {
            m_P.fillColor = color;
            m_P.BeginPath();
            m_P.MoveTo(At(xy[0], xy[1]));
            for (var i = 2; i + 1 < xy.Length; i += 2)
                m_P.LineTo(At(xy[i], xy[i + 1]));
            m_P.ClosePath();
            m_P.Fill();
        }

        void Line(float x0, float y0, float x1, float y1, float width, Color color)
        {
            m_P.strokeColor = color;
            m_P.lineWidth = width * m_Scale;
            m_P.lineCap = LineCap.Round;
            m_P.BeginPath();
            m_P.MoveTo(At(x0, y0));
            m_P.LineTo(At(x1, y1));
            m_P.Stroke();
        }

        void Arc(float x, float y, float radius, float from, float to, float width, Color color)
        {
            m_P.strokeColor = color;
            m_P.lineWidth = width * m_Scale;
            m_P.lineCap = LineCap.Round;
            m_P.BeginPath();
            m_P.Arc(At(x, y), radius * m_Scale, from, to);
            m_P.Stroke();
        }

        void Star(float x, float y, float size, Color color)
        {
            var s = size * 0.28f;
            Poly(color, x, y - size, x + s, y - s, x + size, y, x + s, y + s, x, y + size, x - s, y + s, x - size, y, x - s, y - s);
        }

        void Leaf(float x, float y, float size, Color color)
        {
            m_P.fillColor = color;
            m_P.BeginPath();
            m_P.MoveTo(At(x, y - size));
            m_P.BezierCurveTo(At(x + size * 0.9f, y - size * 0.4f), At(x + size * 0.7f, y + size * 0.7f), At(x, y + size));
            m_P.BezierCurveTo(At(x - size * 0.7f, y + size * 0.7f), At(x - size * 0.9f, y - size * 0.4f), At(x, y - size));
            m_P.ClosePath();
            m_P.Fill();
            Line(x, y - size * 0.6f, x, y + size * 0.9f, size * 0.09f, new Color(1f, 1f, 1f, 0.45f));
        }

        void Drop(float x, float y, float size, Color color)
        {
            m_P.fillColor = color;
            m_P.BeginPath();
            m_P.MoveTo(At(x, y - size));
            m_P.BezierCurveTo(At(x + size * 0.5f, y - size * 0.2f), At(x + size, y + size), At(x, y + size));
            m_P.BezierCurveTo(At(x - size, y + size), At(x - size * 0.5f, y - size * 0.2f), At(x, y - size));
            m_P.ClosePath();
            m_P.Fill();
        }
    }
}
