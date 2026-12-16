using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using ProteinUnderground.World;
using System.Linq;

namespace ProteinUnderground.Editor
{
    [InitializeOnLoad]
    static class BlockCheck
    {
        static BlockCheck()
        {
            EditorApplication.playModeStateChanged+=s=>{
                if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("TownSmoke",false)){
                    SessionState.SetBool("TownSmoke",false);tick=0;EditorApplication.update+=Check;
                }
            };
        }
        [MenuItem("Tools/Temporary Town Check %#&F8")]
        static void Begin()
        {
            if(EditorApplication.isPlaying || UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty)return;
            SessionState.SetBool("TownSmoke",true);EditorApplication.EnterPlaymode();
        }
        static int tick;
        static void Check()
        {
            if(++tick<20)return;
            try{
                var group=GameObject.Find("Greybox/Blocks");
                var blocks=group.GetComponentsInChildren<ModularBuilding>();
                Debug.Log("BLOCKCHECK play lots "+blocks.Length+" valid "+blocks.Count(b=>b.GetComponentsInChildren<BoxCollider>().Length==2 && b.GetComponentsInChildren<MeshRenderer>().Length==5)+" trim "+Object.FindObjectsByType<TownExterior>(FindObjectsSortMode.None).Length);
                foreach(var target in new[]{new Vector3(-32.5f,0,-45),new Vector3(-32.5f,0,0),new Vector3(32.5f,0,45),new Vector3(4.5f,0,35.5f),new Vector3(-2,0,22),new Vector3(7,0,-15)}){
                    var path=new NavMeshPath();
                    bool found=NavMesh.SamplePosition(target,out var hit,2,NavMesh.AllAreas) &&
                        NavMesh.CalculatePath(new Vector3(0,0,-25),hit.position,NavMesh.AllAreas,path);
                    Debug.Log("BLOCKCHECK route "+target+" "+found+" "+path.status);
                }
                Debug.Log("BLOCKCHECK counter "+GameObject.Find("CashierFern").GetComponent<Law.CoopCounter>());
            } finally {EditorApplication.update-=Check;EditorApplication.ExitPlaymode();}
        }
    }
}
