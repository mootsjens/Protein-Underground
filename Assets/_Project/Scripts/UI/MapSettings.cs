using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>The area the phone map shows and how it is drawn (0.1.6).</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Map Settings", fileName = "MapSettings")]
    public class MapSettings : ScriptableObject
    {
        [Tooltip("World x/z of the map's centre.")]
        public Vector2 Center = new Vector2(0f, -52f);
        [Tooltip("World width (x) and height (z) the map covers, in metres.")]
        public Vector2 Size = new Vector2(150f, 250f);
        [Tooltip("Height of the map texture in pixels (the width follows the aspect).")]
        [Min(128)] public int TextureHeight = 1024;
        public Color Background = new Color(0.16f, 0.2f, 0.15f);
    }
}
