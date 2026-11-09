using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    public static partial class HubSceneBuilder
    {
        static Material signMaterial;

        static void PrepareSigns()
        {
            Folder(HubRoot+"/Fonts");
            const string source="Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Fonts/Roboto-Medium.ttf";
            string path=HubRoot+"/Fonts/HubSigns_RobotoMedium.ttf";
            if(!AssetDatabase.LoadAssetAtPath<Font>(path))
            {
                if(!AssetDatabase.CopyAsset(source,path))throw new InvalidOperationException("Existing project font could not be reused.");
                var importer=(TrueTypeFontImporter)AssetImporter.GetAtPath(path);
                importer.fontSize=96;importer.fontTextureCase=FontTextureCase.CustomSet;
                importer.customCharacters=new string(Enumerable.Range(32,95).Select(i=>(char)i)
                    .Concat(Enumerable.Range(0x410,64).Select(i=>(char)i)).Concat("Ёё—•→₽").Distinct().ToArray());
                importer.fontRenderingMode=FontRenderingMode.Smooth;importer.includeFontData=false;importer.SaveAndReimport();
            }
            signFont=AssetDatabase.LoadAssetAtPath<Font>(path);
            string materialPath=HubRoot+"/Fonts/HubSigns_Depth.mat";
            signMaterial=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!signMaterial)
            {
                var shader=Shader.Find("SoloLeveling/Hub/Depth Tested Sign Text");
                if(!shader)throw new InvalidOperationException("Import the HubSignText shader before authoring signs.");
                signMaterial=new Material(shader){name="HubSigns_Depth",mainTexture=signFont.material.mainTexture};
                AssetDatabase.CreateAsset(signMaterial,materialPath);
            }
            else {signMaterial.mainTexture=signFont.material.mainTexture;EditorUtility.SetDirty(signMaterial);}
        }
    }
}
