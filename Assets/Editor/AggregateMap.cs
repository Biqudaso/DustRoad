using UnityEngine;
using UnityEditor;

// Periodic gradient, height and porosity channels for the road and stone surfaces.
public static class AggregateMap
{
    public static void Generate()
    {
        const string file="Assets/Resources/Aggregate.asset";
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(file))return;
        const int n=2048;
        var height=new float[n*n];
        var data=new Color32[n*n];
        var rng=new System.Random(431);
        int Id(int x,int y)=>(x&(n-1))+n*(y&(n-1));
        for(int i=0;i<height.Length;i++)height[i]=(float)rng.NextDouble()*.19f;
        for(int i=0;i<168000;i++)
        {
            int x=rng.Next(n),y=rng.Next(n);
            int r=i<5000?rng.Next(7,18):rng.Next(2,7);
            float strength=.2f+(float)rng.NextDouble()*.64f;
            for(int v=-r;v<=r;v++)for(int u=-r;u<=r;u++)
            {
                float t=1f-(u*u+v*v*1.4f+u*v*.75f)/(r*r);
                if(t<=0)continue;
                int id=Id(x+u,y+v);
                height[id]=Mathf.Max(height[id],strength*Mathf.Sqrt(t)+height[id]*.12f);
            }
        }
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float h=height[Id(x,y)];
            float dx=height[Id(x-1,y)]-height[Id(x+1,y)];
            float dy=height[Id(x,y-1)]-height[Id(x,y+1)];
            data[Id(x,y)]=new Color(.5f+dx*.65f,.5f+dy*.65f,h,Mathf.Clamp01(.79f-h*.5f+dx*.12f));
        }
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=6};
        map.SetPixels32(data);map.Apply(true);
        EditorUtility.CompressTexture(map,TextureFormat.BC7,TextureCompressionQuality.Normal);
        map.Apply(false,true);
        AssetDatabase.CreateAsset(map,file);
    }
}
