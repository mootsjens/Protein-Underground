using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    // A sliding grid of one-metre columns. Only probe the new edges as the player
    // walks. The shader animates the streaks, surface sheen and impact rings together.
    internal sealed class RainField
    {
        const int Size = 33, Quads = 5, Count = Size*Size*Quads;
        readonly Vector3[] vertices = new Vector3[Count*4];
        readonly Vector2Int[] locations = new Vector2Int[Size*Size];
        readonly RaycastHit[] hits = new RaycastHit[16];
        // Rain and puddles share one draw call. Keep only the closest street lights
        // for the broken vertical reflections on the road.
        readonly Vector4[] reflections = new Vector4[6];
        readonly Light[] lights;
        readonly Vector4[] impacts = new Vector4[4];
        int nextImpact;
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer renderer;
        Vector2Int centre;
        bool ready;

        public RainField(Transform owner,Light[] streetLamps)
        {
            var shader = Resources.Load<Shader>("BurrowsRain");
            if (!shader || !shader.isSupported) return;
            var sources = new System.Collections.Generic.List<Light>();
            if (streetLamps != null) sources.AddRange(streetLamps);
            foreach (var light in Object.FindObjectsByType<Light>())
                if (light.name == "Streetlight") sources.Add(light);
            lights = sources.ToArray();
            var go = new GameObject("Local rainfall", typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(owner,true);
            renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            material = new Material(shader);
            renderer.sharedMaterial = material;
            mesh = new Mesh { name = "Rain columns" };
            mesh.MarkDynamic();
            var uv = new Vector3[vertices.Length];
            var triangles = new int[Count*6];
            for (int i=0;i<Count;i++)
            {
                int v = 4*i, t = 6*i;
                for (int j=0;j<4;j++) uv[v+j] = new Vector3(j%2,j/2,i%Quads);
                triangles[t] = v;
                triangles[t+1] = triangles[t+4] = v+1;
                triangles[t+2] = triangles[t+3] = v+2;
                triangles[t+5] = v+3;
            }
            mesh.vertices = vertices;
            mesh.SetUVs(0,uv);
            mesh.triangles = triangles;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Splash(Vector3 p, float strength)
        {
            if (!material) return;
            impacts[nextImpact] = new Vector4(p.x,p.z,Time.time,strength);
            nextImpact = (nextImpact+1)%impacts.Length;
            material.SetVectorArray("_Impacts",impacts);
        }

        public void Hide()
        {
            if (renderer) renderer.enabled = false;
            ready = false;
        }

        public void Dispose()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            if (mesh) Object.Destroy(mesh);
            if (material) Object.Destroy(material);
        }

        float Surface(Vector3 point)
        {
            int n = Physics.RaycastNonAlloc(point+Vector3.up*24, Vector3.down,hits,30,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float top = -6;
            for (int i=0;i<n;i++)
            {
                var hit = hits[i];
                if (hit.point.y <= top || hit.rigidbody || hit.collider is CharacterController ||
                    hit.collider.GetComponentInParent<UnityEngine.AI.NavMeshAgent>()) continue;
                top = hit.point.y;
            }
            return top;
        }

        void Move(Vector2Int next)
        {
            for (int z=next.y-Size/2; z<=next.y+Size/2; z++)
            for (int x=next.x-Size/2; x<=next.x+Size/2; x++)
            {
                int id = (x%Size+Size)%Size + Size*((z%Size+Size)%Size);
                var tile = new Vector2Int(x,z);
                if (ready && locations[id] == tile) continue;
                locations[id] = tile;
                var point = new Vector3(x+.5f,0,z+.5f);
                point.y = Surface(point);
                for (int k=0;k<4*Quads;k++) vertices[id*4*Quads+k] = point;
            }
            int count = 0;
            var origin = new Vector3(next.x,0,next.y);
            foreach (var light in lights)
            {
                if (!light) continue;
                Vector3 pos = light.transform.position;
                if (pos.y < 2 || pos.y > 8) continue;
                float distance = (pos-origin).sqrMagnitude;
                if (distance > 28*28) continue;
                int j = count;
                while (j > 0 && reflections[j-1].w > distance)
                {
                    if (j < reflections.Length) reflections[j] = reflections[j-1];
                    j--;
                }
                if (j == reflections.Length) continue;
                reflections[j] = new Vector4(pos.x,pos.y,pos.z,distance);
                count = Mathf.Min(count+1,reflections.Length);
            }
            material.SetVectorArray("_Lamps",reflections);
            material.SetInt("_LampCount",count);
            ready = true;
            centre = next;
            mesh.vertices = vertices;
            mesh.bounds = new Bounds(new Vector3(next.x,12,next.y), new Vector3(Size+4,40,Size+4));
        }

        public void Draw(Vector3 p, Weather weather, float day, float flash, bool lampsOn)
        {
            if (!renderer) return;
            renderer.enabled = true;
            var next = new Vector2Int(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.z));
            if (!ready || next != centre) Move(next);
            material.SetVector("_Weather",new Vector4(weather.Rain,weather.Wet,weather.Wind,day));
            material.SetFloat("_Flash",flash);
            material.SetFloat("_Lit",lampsOn ? 1 : 0);
        }
    }
}
