using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Titan.Awakening;

namespace Titan.Editor
{
    // Bisect long faces offline. Each six-vertex cell has a pristine surface and recessed return.
    internal sealed class MasonryBake
    {
        readonly List<Vector3> pos=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Vector3> uv=new List<Vector3>();
        readonly List<Color> tint=new List<Color>();
        float threshold=.53f;
        readonly List<int> indices=new List<int>();
        struct Corner
        {
            public Vector3 p,n;
            public Vector3 tex;
            public Color pigment;
        }
        void Add(Corner a,Vector3 offset)
        {
            pos.Add(a.p+offset); normals.Add(a.n); uv.Add(a.tex); tint.Add(a.pigment);
        }
        void Cut(Corner a,Corner b,Corner c,int depth=0)
        {
            float ab=(b.p-a.p).sqrMagnitude,bc=(c.p-b.p).sqrMagnitude,ca=(a.p-c.p).sqrMagnitude;
            float longest=Mathf.Max(ab,Mathf.Max(bc,ca));
            if(longest>threshold && depth<13)
            {
                if(longest==bc) (a,b,c)=(b,c,a);
                else if(longest==ca) (a,b,c)=(c,a,b);
                var m=new Corner{p=(a.p+b.p)*.5f,n=(a.n+b.n).normalized,tex=(a.tex+b.tex)*.5f,pigment=(a.pigment+b.pigment)*.5f};
                Cut(a,m,c,depth+1);
                Cut(m,b,c,depth+1);
                return;
            }
            int k=pos.Count;
            var inward=-Vector3.Cross(b.p-a.p,c.p-a.p).normalized*Mathf.Min(.19f,.22f*Mathf.Sqrt(threshold));
            Add(a,default); Add(b,default); Add(c,default);
            Add(a,inward); Add(b,inward*.83f); Add(c,inward*1.14f);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
        }
        public Mesh Bake(Mesh source,string path,float maxEdge=.728f)
        {
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing) return existing;
            threshold=maxEdge*maxEdge;
            using var batch=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(source);
            var data=batch[0];
            using var vertices=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            using var ns=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            using var uvs=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            using var colors=new NativeArray<Color>(data.vertexCount,Allocator.Temp);
            data.GetVertices(vertices);
            if(data.HasVertexAttribute(VertexAttribute.Normal))data.GetNormals(ns);
            if(data.HasVertexAttribute(VertexAttribute.TexCoord0))data.GetUVs(0,uvs);
            if(data.HasVertexAttribute(VertexAttribute.Color))data.GetColors(colors);
            var corners=new Corner[vertices.Length];
            for(int i=0;i<vertices.Length;i++) corners[i]=new Corner{p=vertices[i],n=ns[i],tex=uvs[i],pigment=colors[i]};
            var groups=new int[data.subMeshCount][];
            for(int i=0;i<groups.Length;i++)
            {
                using var tri=new NativeArray<int>(data.GetSubMesh(i).indexCount,Allocator.Temp);
                data.GetIndices(tri,i);
                indices.Clear();
                for(int j=0;j<tri.Length;j+=3) Cut(corners[tri[j]],corners[tri[j+1]],corners[tri[j+2]]);
                groups[i]=indices.ToArray();
            }
            var mesh=new Mesh{name=source.name+" cut",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(pos); mesh.SetNormals(normals); mesh.SetColors(tint); mesh.SetUVs(0,uv);
            mesh.subMeshCount=groups.Length;
            for(int i=0;i<groups.Length;i++) mesh.SetTriangles(groups[i],i,false);
            mesh.RecalculateBounds(); mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh,path);
            return mesh;
        }
    }
}
