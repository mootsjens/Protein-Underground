using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        // Lying down, any part of the body can be the lowest, and which one changes with muscle, clothes and hair.
        // Measure what is drawn instead of guessing a height.
        readonly List<Renderer> m_Parts = new();
        readonly List<Vector3> m_PartVertices = new();
        readonly List<(float floor, Renderer part)> m_PartFloors = new();
        Mesh m_PartPose;

        /// <summary>Call as somebody goes down. Clothes and arms can be rebuilt between falls.</summary>
        void FindParts()
        {
            m_Rig.GetComponentsInChildren(false, m_Parts);
            // What they carry isn't part of them.
            m_Parts.RemoveAll(part => part.GetComponentInParent<HandProp>() || part is not (MeshRenderer or SkinnedMeshRenderer));
        }

        /// <summary>World height of the lowest point of the body in its current pose.</summary>
        internal float LowestPoint()
        {
            float lowest = float.PositiveInfinity;
            // Lowest box first. Then most parts can be skipped: their whole box is higher than a vertex already found.
            m_PartFloors.Clear();
            foreach (var part in m_Parts)
                if (part && part.enabled && part.gameObject.activeInHierarchy)
                    m_PartFloors.Add((part.bounds.min.y, part));
            m_PartFloors.Sort((a, b) => a.floor.CompareTo(b.floor));
            foreach (var (floor, part) in m_PartFloors)
            {
                if (floor >= lowest) break;
                Mesh mesh;
                if (part is SkinnedMeshRenderer skin)
                {
                    if (!m_PartPose) m_Meshes.Add(m_PartPose = new Mesh { name = "Pose" });
                    skin.BakeMesh(m_PartPose, true);
                    mesh = m_PartPose;
                }
                else mesh = part.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (!mesh || !mesh.isReadable) continue;
                mesh.GetVertices(m_PartVertices);
                // Only the height matters: one row of the matrix.
                var row = part.transform.localToWorldMatrix.GetRow(1);
                // The biggest arms have thousands of vertices, millimetres apart. A sample is close enough.
                int stride = 1 + m_PartVertices.Count / 900;
                for (int i = 0; i < m_PartVertices.Count; i += stride)
                {
                    var vertex = m_PartVertices[i];
                    lowest = Mathf.Min(lowest, row.x * vertex.x + row.y * vertex.y + row.z * vertex.z + row.w);
                }
            }
            return lowest;
        }

        /// <summary>Lets the finished pose down (or lifts it) until the lowest part of it touches the road.</summary>
        void RestOnRoad(float weight, Vector3 towards)
        {
            if (weight <= 0) return;
            float lowest = LowestPoint();
            if (float.IsInfinity(lowest)) return;
            // The body lies ahead of the feet. Beside a kerb the higher side carries it.
            float road = Mathf.Max(RoadHeight(transform.position), RoadHeight(transform.position + towards * .8f));
            m_Rig.position += Vector3.up * ((road - lowest) * weight);
        }

        float RoadHeight(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * .32f, Vector3.down, out var hit, .7f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : transform.position.y - m_Sink * transform.lossyScale.y;
    }
}
