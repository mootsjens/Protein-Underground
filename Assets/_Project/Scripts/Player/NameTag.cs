using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>Keeps a floating name tag turned towards the local camera.</summary>
    public class NameTag : MonoBehaviour
    {
        void LateUpdate()
        {
            var camera = Camera.main;
            if (camera == null)
                return;
            transform.rotation = Quaternion.LookRotation(transform.position - camera.transform.position, Vector3.up);
        }
    }
}
