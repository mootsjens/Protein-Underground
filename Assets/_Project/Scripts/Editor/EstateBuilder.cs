using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;
using E = ProteinUnderground.World.ModularEstate;

namespace ProteinUnderground.Editor
{
    [CustomEditor(typeof(E)), CanEditMultipleObjects]
    public sealed class EstateBuilder : UnityEditor.Editor
    {
        [MenuItem("GameObject/Protein Underground/Modular Estate",false,10)]
        [MenuItem("Protein Underground/Houses/Add Modular Estate")]
        static void Add(MenuCommand command)
        {
            var go=ObjectFactory.CreateGameObject("Modular Estate",typeof(E));
            if (command?.context is GameObject parent) GameObjectUtility.SetParentAndAlign(go,parent);
            else if (SceneView.lastActiveSceneView)
            {
                var p=SceneView.lastActiveSceneView.pivot;
                go.transform.position=new(Mathf.Round(p.x),0,Mathf.Round(p.z));
            }
            Undo.RegisterCreatedObjectUndo(go,"Add estate");
            Selection.activeGameObject=go;
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Street is local +Z. Reserve 22 metres across, 6 behind and 11.5 in front.",MessageType.Info);
            if (GUILayout.Button("Shuffle estate"))
            {
                Undo.RecordObjects(targets,"Shuffle estate");
                var random=new System.Random();
                T Pick<T>() where T : System.Enum
                {
                    var options=System.Enum.GetValues(typeof(T));
                    return (T)options.GetValue(random.Next(options.Length));
                }
                foreach(E e in targets)
                {
                    e.walls=Pick<E.Finish>();
                    e.roof=Pick<E.Crown>();
                    e.portico=Pick<E.Entrance>();
                    e.windows=Pick<E.Glass>();
                    e.garden=Pick<E.Garden>();
                    e.twinTowers=random.Next(2)==1;
                    e.balconies=random.Next(2)==1;
                    e.garage=random.Next(2)==1;
                    e.garageOnLeft=random.Next(2)==1;
                    e.Rebuild();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(e);
                    EditorUtility.SetDirty(e);
                }
            }
            DrawDefaultInspector();
        }

        internal static MeetingSpot Build(Transform root,Material lettering)
        {
            var avenue=new GameObject("Crown Park").transform;
            avenue.SetParent(root,false);
            avenue.localPosition=new(26,0,125);
            var park=avenue.gameObject.AddComponent<CrownPark>();
            park.lettering=lettering;
            park.Rebuild();
            void Lot(int number,E.Finish walls,E.Crown roof,E.Entrance porch,E.Glass windows,E.Garden garden,bool towers,int drive)
            {
                var lot=new GameObject(number+" Crown Avenue").transform;
                lot.SetParent(avenue,false);
                int side=number%2==1 ? -1 : 1;
                lot.localPosition=number==5 ? new(62,0,0) : new(number<=2?15:37,0,side*17);
                lot.localRotation=Quaternion.Euler(0,number==5?-90:side<0?0:180,0);
                var e=lot.gameObject.AddComponent<E>();
                e.villainResidence=number==5;
                e.walls=walls;
                e.roof=roof;
                e.portico=porch;
                e.windows=windows;
                e.garden=garden;
                e.twinTowers=towers;
                e.garage=drive!=0;
                e.garageOnLeft=drive<0;
                e.balconies=number!=3;
                e.Rebuild();
            }
            Lot(1,E.Finish.Peach,E.Crown.Tuscan,E.Entrance.Loggia,E.Glass.Fanlight,E.Garden.Cypress,false,1);
            Lot(2,E.Finish.Bluebell,E.Crown.Chateau,E.Entrance.Temple,E.Glass.French,E.Garden.Roses,true,0);
            Lot(3,E.Finish.Juniper,E.Crown.Terrace,E.Entrance.Royal,E.Glass.Picture,E.Garden.Urns,false,-1);
            Lot(4,E.Finish.Rose,E.Crown.Copper,E.Entrance.Loggia,E.Glass.French,E.Garden.Cypress,true,1);
            Lot(5,E.Finish.Limestone,E.Crown.Chateau,E.Entrance.Temple,E.Glass.Fanlight,E.Garden.Roses,true,0);

            var monument=new GameObject("Golden Broccoli");
            monument.transform.SetParent(avenue,false);
            monument.transform.localPosition=new(44.5f,0,0);
            var spot=monument.AddComponent<MeetingSpot>();
            spot.requiresCrownPark=true;
            var so=new SerializedObject(spot);
            so.FindProperty("m_DisplayName").stringValue="Crown Park Golden Broccoli";
            so.ApplyModifiedPropertiesWithoutUndo();
            var pin=monument.AddComponent<MapPin>();
            pin.requiresCrownPark=true;
            so=new SerializedObject(pin);
            so.FindProperty("m_Label").stringValue="CROWN PARK";
            so.FindProperty("m_Color").colorValue=new Color(1,.78f,.24f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return spot;
        }
    }
}
