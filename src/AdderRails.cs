namespace AdderMounts {
using UnityEngine;
// Local +Y points from the store toward the aircraft. The two tip racks
// therefore use opposite rolls. The radar pod is already modelled in place.
internal static class AdderRails
{
    static readonly System.Collections.Generic.Dictionary<int, Mesh> cache = new System.Collections.Generic.Dictionary<int, Mesh>();
    // The exported wings combine the sway hardware with the skin. Only remove
    // the steel braces, cable plugs and rubber loops in the two mount zones, at every LOD.
    static readonly System.Collections.Generic.Dictionary<Mesh,Mesh> wings = new System.Collections.Generic.Dictionary<Mesh,Mesh>();
    internal static int CleanWings(System.Collections.Generic.IEnumerable<MeshFilter> filters)
    {
        int changed=0;
        foreach(var f in filters){
            if(!f || !(f.name.StartsWith("K_wing_") || f.name.StartsWith("K1_wing_") || f.name.StartsWith("K2_wing_")))continue;
            var src=f.sharedMesh;
            if(!src || !src.isReadable || src.name.EndsWith("_cleanRails"))continue;
            if(!wings.TryGetValue(src,out var clean) || !clean){
                var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
                int sub=System.Array.FindIndex(materials,m=>m && m.name.StartsWith("adder_parts"));
                if(sub<0 || sub>=src.subMeshCount)continue;
                var pos=src.vertices;var uv=src.uv;var ix=src.GetTriangles(sub);
                if(uv.Length!=pos.Length)continue;
                var keep=new System.Collections.Generic.List<int>(ix.Length);
                int inner=0,outer=0;
                for(int j=0;j<ix.Length;j+=3){
                    var c=(pos[ix[j]]+pos[ix[j+1]]+pos[ix[j+2]])/3f;
                    var tex=uv[ix[j]];
                    int cell=Mathf.FloorToInt(tex.x*8)+8*Mathf.FloorToInt((1-tex.y)*8);
                    float x=Mathf.Abs(c.x);
                    bool a=Mathf.Abs(x-1.36f)<.15f,b=Mathf.Abs(x-1.95f)<.15f;
                    float offset=x-(a?1.36f:1.95f);
                    bool plug=cell==1 && offset>.020f && offset<.061f &&
                        ((Mathf.Abs(c.z+.42f)<.022f && Mathf.Abs(c.y+.455f)<.019f) ||
                         (Mathf.Abs(c.z+.34f)<.017f && Mathf.Abs(c.y+.475f)<.017f));
                    if((a||b)&&c.y<-.42f&&c.y>-.65f&&c.z>-.46f&&c.z<.27f&&(cell==2||cell==3||plug)){
                        if(a)inner++;else outer++;continue;
                    }
                    keep.Add(ix[j]);keep.Add(ix[j+1]);keep.Add(ix[j+2]);
                }
                if(inner<300 || outer<300 || inner>800 || outer>800)continue;
                clean=Object.Instantiate(src);clean.name=src.name+"_cleanRails";
                clean.SetTriangles(keep,sub,false);wings[src]=clean;
            }
            f.sharedMesh=clean;changed++;
        }
        return changed;
    }
    internal static int Depth(string key)
    {
        switch(key) {
            case "RocketPod1_single": return 38;
            case "Gunpod12.7mm": return 22;
            case "AAM3_single": case "AGM_scanner1_double_compact": return 15;
            default: return 9;
        }
    }
    internal static Quaternion TipRoll(string point)=>Quaternion.Euler(0,0,point.EndsWith("_R")?90:-90);
    internal static void Fit(Transform point, GameObject store, string key, Material metal)
    {
        if (!point || !store || !point.name.StartsWith("pylon_") || key=="SAH10A_RadarPod" || store.transform.Find("Adder rail")) return;
        bool tip=point.name.StartsWith("pylon_tip_"), twin=key=="IRMS1_double";
        // from 0.0.23 on the station itself is rolled, like the stock wing tips; older packages leave it to us
        if(tip) store.transform.localRotation=Quaternion.Angle(point.localRotation,Quaternion.identity)>45?Quaternion.identity:TipRoll(point.name);

        if(!metal)return;
        int mm=Depth(key), code=mm+(tip?100:0)+(twin?200:0);
        if(!cache.TryGetValue(code,out var mesh)||!mesh)cache[code]=mesh=Build(tip,twin,mm*.001f);
        var g=new GameObject("Adder rail"){layer=point.gameObject.layer};
        g.transform.SetParent(store.transform,false);g.transform.localPosition=Vector3.zero;
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial=metal;
    }
    static Mesh Build(bool tip,bool twin,float bottom)
    {
        var v=new System.Collections.Generic.List<Vector3>();
        var u=new System.Collections.Generic.List<Vector2>();
        var t=new System.Collections.Generic.List<int>();
        // Chamfered metal beam with a dark lower shoe and two locking bands.
        void Beam(float width,float low,float high,float z,float length,int cell)
        {
            float a=width*.5f,b=Mathf.Min(.008f,(high-low)*.28f);
            var p=new[]{new Vector2(-a+b,low),new Vector2(a-b,low),new Vector2(a,low+b),new Vector2(a,high-b),new Vector2(a-b,high),new Vector2(-a+b,high),new Vector2(-a,high-b),new Vector2(-a,low+b)};
            Vector3 V(int i,float s)=>new Vector3(p[i%8].x,p[i%8].y,z+s*length*.5f);
            void Tri(Vector3 x,Vector3 y,Vector3 w){
                foreach(var q in new[]{x,y,w}){t.Add(v.Count);v.Add(q);u.Add(new Vector2((cell+.5f+q.x*2)/8f,.9375f+q.z*.13f+q.y*.025f));}
            }
            for(int i=0;i<8;i++){
                Tri(V(i,-1),V(i+1,-1),V(i+1,1));Tri(V(i,-1),V(i+1,1),V(i,1));
                if(i>0&&i<7){Tri(V(0,1),V(i,1),V(i+1,1));Tri(V(0,-1),V(i+1,-1),V(i,-1));}
            }
        }
        float top=tip?.133f:.065f;
        Beam(tip?.064f:.085f,.006f,top,0,.49f,1);
        Beam(twin?.181f:.082f,-bottom,.019f,0,.53f,0);
        foreach(float z in new[]{-.164f,.164f})Beam(tip?.078f:.104f,.014f,top-.004f,z,.052f,2);
        var mesh=new Mesh{name="Adder mount adapter"};
        mesh.SetVertices(v);mesh.SetUVs(0,u);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
    }
}

}
