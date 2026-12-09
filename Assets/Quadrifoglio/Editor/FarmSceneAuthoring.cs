using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal static class FarmSceneAuthoring
    {
        [MenuItem("Tools/Quadrifoglio/Populate Empty Farm Scene")]
        public static void Populate()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var session=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<FieldSession>(true)).Single();
            if(Application.isPlaying || session.HasSceneLayout || string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("Open a saved, empty farm scene in Edit Mode.");
            string folder=Path.ChangeExtension(scene.path,null)+" Art";
            if(AssetDatabase.IsValidFolder(folder))throw new InvalidOperationException("This scene already has an art library.");
            session.CreateSceneLayout();
            Organize(session.transform);
            GroupLandmarks(session);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder),Path.GetFileName(folder));
            foreach(var source in session.GetComponentsInChildren<AudioSource>(true))
                if(source.clip && !AssetDatabase.Contains(source.clip))source.clip=SaveAudio(source.clip,folder);
            var library=ScriptableObject.CreateInstance<FarmSceneArt>();
            var path=folder+"/Farm Art.asset";
            AssetDatabase.CreateAsset(library,path);
            FarmLandscape.Finish(session.GetComponent<Farmyard>(),folder);
            FarmLandscape.TuscanSetting(session.GetComponent<Farmyard>());
            FarmLandscape.FitLuciaEnvelope(session);
            FarmLandscape.PostalWalks(session.GetComponent<Farmyard>());
            CloverKeepsakes(session);
            session.GetComponent<Farmyard>().FinishVehicleCoachwork();
            FitHeadlamps(session);
            FarmLandscape.VillageTrades(session.GetComponent<Farmyard>());
            FarmLandscape.TuscanBarn(session.GetComponent<Farmyard>());
            FarmLandscape.TuscanHouse(session.GetComponent<Farmyard>());
            GrandsonAuthoring.Place(session);
            VillageCast.Dress(session);
            FarmCountryside.Plant(session.GetComponent<Farmyard>(),folder);
            FarmLandscape.TuscanValley(session.GetComponent<Farmyard>());
            FarmLandscape.FinishFarmStops(session.GetComponent<Farmyard>());
            FarmLandscape.ArrangeBarnShop(session.GetComponent<Farmyard>());
            FarmLandscape.PlaceCombine(session);
            FarmLandscape.PlaceVintner(session);
            FarmSolids.Apply(session.GetComponent<Farmyard>());
            PostalTrailBake.Bake();
            StoreArt(session,library);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save the farm scene.");
            FrameFarm();
        }

        internal static void FitHeadlamps(FieldSession session)
        {
            const string path="Assets/Quadrifoglio/Headlamp haze.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){
                material=new Material(Shader.Find("Quadrifoglio/Headlamp haze"));
                AssetDatabase.CreateAsset(material,path);
            }
            foreach(var lens in session.GetComponentsInChildren<MeshRenderer>(true)){
                bool tractor=lens.name=="Milk glass headlamp";
                if(!tractor && lens.name!="Lamp glass")continue;
                var vehicle=lens.transform.parent;
                bool right=lens.transform.localPosition.x>0;
                string name=right?"Right headlight":"Left headlight";
                if(vehicle.Find(name))continue;
                var lamp=new GameObject(name).AddComponent<Light>();
                lamp.transform.SetParent(vehicle,false);
                float facing=tractor?1:-1;
                lamp.transform.position=lens.bounds.center+vehicle.forward*facing*(tractor?.046f:.025f);
                lamp.transform.localRotation=Quaternion.Euler(tractor?4:5,(tractor?0:180)+(right?1:-1)*facing*4,0);
                lamp.type=LightType.Spot;lamp.lightmapBakeType=LightmapBakeType.Realtime;
                lamp.color=new Color(1f,.83f,.62f);lamp.range=tractor?19:14;
                lamp.intensity=tractor?64:38;lamp.spotAngle=tractor?34:38;lamp.innerSpotAngle=lamp.spotAngle*.60f;
                lamp.shadows=LightShadows.Soft;lamp.shadowNearPlane=.065f;lamp.enabled=false;
                var volume=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(volume.GetComponent<Collider>());
                volume.name="Light in the air";volume.transform.SetParent(lamp.transform,false);
                var beam=volume.GetComponent<MeshRenderer>();beam.sharedMaterial=material;
                beam.shadowCastingMode=ShadowCastingMode.Off;beam.receiveShadows=false;beam.enabled=false;
                lamp.gameObject.AddComponent<VehicleHeadlamp>().SetLenses(beam,lens);
            }
        }

        internal static void CloverKeepsakes(FieldSession session){
            const string art="Assets/Quadrifoglio/Story/";
            session.BuildCloverKeepsakes(AssetDatabase.LoadAssetAtPath<Texture2D>(art+"EnzosPrint.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(art+"LuciasPostcard.png"));
        }

        internal static void StoreArt(FieldSession session,FarmSceneArt library)
        {
            var assets=new HashSet<Object>();
            void Collect(Object asset){
                if(!asset || AssetDatabase.Contains(asset) || !assets.Add(asset))return;
                if(asset is Material mat){
                    foreach(string slot in mat.GetTexturePropertyNames())Collect(mat.GetTexture(slot));
                }else if(asset is VolumeProfile profile){
                    foreach(var effect in profile.components)Collect(effect);
                }
            }
            Collect(RenderSettings.skybox);
            foreach(var renderer in session.GetComponentsInChildren<Renderer>(true)){
                foreach(var material in renderer.sharedMaterials)Collect(material);
                if(renderer is SkinnedMeshRenderer skin)Collect(skin.sharedMesh);
            }
            foreach(var filter in session.GetComponentsInChildren<MeshFilter>(true))Collect(filter.sharedMesh);
            foreach(var volume in session.GetComponentsInChildren<Volume>(true))Collect(volume.sharedProfile);
            foreach(var component in session.GetComponentsInChildren<MonoBehaviour>(true)){
                if(!component || component.GetType().Assembly!=typeof(FieldSession).Assembly)continue;
                using var data=new SerializedObject(component);
                var field=data.GetIterator();
                while(field.Next(true))
                    if(field.propertyType==SerializedPropertyType.ObjectReference)Collect(field.objectReferenceValue);
            }
            foreach(var asset in assets){
                if(asset is Mesh || asset is Material || asset is Texture2D || asset is VolumeProfile || asset is VolumeComponent){
                    if((asset.hideFlags & HideFlags.DontSaveInEditor)!=0 && asset is Texture2D)continue;
                    asset.hideFlags=HideFlags.None;
                    AssetDatabase.AddObjectToAsset(asset,library);
                    EditorUtility.SetDirty(asset);
                }
            }
            EditorUtility.SetDirty(library);AssetDatabase.SaveAssetIfDirty(library);
        }

        static AudioClip SaveAudio(AudioClip clip,string folder)
        {
            string path=folder+"/"+clip.name+".wav";
            var samples=new float[clip.samples*clip.channels];
            if(!clip.GetData(samples,0))throw new IOException("Could not read "+clip.name);
            using(var writer=new BinaryWriter(File.Create(path))){
                void Chunk(string name)=>writer.Write(System.Text.Encoding.ASCII.GetBytes(name));
                Chunk("RIFF");writer.Write(36+samples.Length*2);Chunk("WAVE");Chunk("fmt ");
                writer.Write(16);writer.Write((short)1);writer.Write((short)clip.channels);
                writer.Write(clip.frequency);writer.Write(clip.frequency*clip.channels*2);
                writer.Write((short)(clip.channels*2));writer.Write((short)16);
                Chunk("data");writer.Write(samples.Length*2);
                foreach(var sample in samples)writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample,-1,1)*32767));
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static void Organize(Transform root)
        {
            var groups=new Dictionary<string,Transform>();
            foreach(var t in root.Cast<Transform>().ToArray()){
                // Story, fields, gates and NPCs already have their own working hierarchies.
                if(!t.GetComponent<Renderer>() && !t.GetComponent<Light>())continue;
                Vector3 p=t.position;
                string area=p.x>=24 && p.x<=48 && p.z< -24?"Rabbit farm":
                    p.x< -13 && p.z<1 && p.z> -13?"Petrol station":
                    p.x< -6 && p.z>=12 && p.z<30?"Equipment barn":
                    p.x>=-10 && p.x<=10 && p.z>=7 && p.z<13?"Grandpa’s hutch":
                    "Roads and countryside";
                if(!groups.TryGetValue(area,out var group)){
                    group=new GameObject(area).transform;group.SetParent(root,false);groups.Add(area,group);
                }
                t.SetParent(group,true);
            }
        }

        internal static void GroupLandmarks(FieldSession session)
        {
            var root=session.transform;
            Transform Group(Transform parent,string name){
                var existing=parent.Find(name);
                if(existing)return existing;
                var group=new GameObject(name).transform;group.SetParent(parent,false);return group;
            }
            var barn=Group(root,"Equipment barn");var station=Group(root,"Petrol station");
            var hutch=Group(root,"Grandpa’s hutch");var farm=Group(root,"Rabbit farm");
            var fields=Group(root,"Meadows");var audio=Group(root,"Harvest sounds");
            string[] landmarks={"Rabbit Fold kitchen patch","Mulberry pickers' baskets","Orchard picking ladder",
                "Miller's grinding stones","Cider Flats screw press","Shepherd's shelter","Long Meadow hay wagon"};
            var plots=session.Field.Meadows.Parcels;
            var countryside=Group(root,"Roads and countryside");
            for(int i=0;i<landmarks.Length;i++){
                string name=i==0?"Prato dei Conigli":plots[i-1].Name;
                var area=Group(fields,(i+1)+". "+name);
                var landmark=root.Find(landmarks[i]);if(landmark)landmark.SetParent(area,true);
                foreach(string part in new[]{name,"Fences - "+name,"Field gate - "+name}){
                    var t=root.Find(part) ?? countryside.Find(part);
                    if(t)t.SetParent(area,true);
                }
                if(i==3){var mill=root.Find("Mill Rise windmill");if(mill)mill.SetParent(area,true);}
            }
            session.Field.transform.SetParent(fields,true);
            foreach(var t in root.Cast<Transform>().ToArray()){
                Transform group=t.name switch {
                    "Rake" or "Scythe" or "Fodder cart" or "Brush cutter display" or "Sickle-bar mower"
                        or "Tractor and silage trailer" or "Fuel can for sale" or "Can carrier for sale"=>barn,
                    "Petrol pump" or "Pump register clicks"=>station,
                    "Grandpa" or "Grandpa's rabbit"=>hutch,
                    "Rabbit"=>farm,
                    "Clover rustle" or "Clover deliveries"=>audio,
                    _=>null};
                if(group)t.SetParent(group,true);
            }
        }

        [MenuItem("Tools/Quadrifoglio/Frame Farm")]
        public static void FrameFarm()
        {
            var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.in2DMode=false;
            view.LookAtDirect(new Vector3(9,1,13),Quaternion.Euler(36,37,0),48);
            view.Focus();view.Repaint();
        }
    }
}
