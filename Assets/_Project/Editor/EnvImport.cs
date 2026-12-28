using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace Titan.Editor
{
    internal static class EnvImport
    {
        public const string Root="Assets/_Project/Art/ENV01/";
        public static void Prepare()
        {
            foreach(var path in Directory.GetFiles(Root,"*.png").Select(p=>p.Replace('\\','/')))
            {
                var t=(TextureImporter)AssetImporter.GetAtPath(path);
                t.textureType=path.EndsWith("Normal.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
                t.sRGBTexture=path.EndsWith("BaseColor.png");
                t.alphaSource=TextureImporterAlphaSource.FromInput;
                t.alphaIsTransparency=false;
                t.wrapMode=TextureWrapMode.Repeat;
                t.mipmapEnabled=true;
                t.anisoLevel=4;
                t.maxTextureSize=path.Contains("SunfallQ")?2048:1024;
                var android=t.GetPlatformTextureSettings("Android");
                android.overridden=true;
                android.maxTextureSize=t.maxTextureSize;
                android.format=TextureImporterFormat.ASTC_6x6;
                t.SetPlatformTextureSettings(android);
                t.SaveAndReimport();
            }
            foreach(var path in Directory.GetFiles(Root,"*.fbx").Select(p=>p.Replace('\\','/')))
            {
                var m=(ModelImporter)AssetImporter.GetAtPath(path);
                m.importAnimation=false;
                m.generateSecondaryUV=false;
                m.importCameras=m.importLights=false;
                m.bakeAxisConversion=true;
                m.SaveAndReimport();
                var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var r=root.GetComponentInChildren<MeshRenderer>();
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                Debug.Log($"[TITAN-005] {root.name} {mesh.triangles.Length/3} uv2={mesh.uv2.Length} {r.bounds} rot={r.transform.rotation.eulerAngles} scale={r.transform.lossyScale} slots={string.Join(",",r.sharedMaterials.Select(a=>a?a.name:"empty"))}");
            }
        }
    }
}
