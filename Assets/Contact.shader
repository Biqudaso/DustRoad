Shader "Road/Contact"
{
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Shade { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Shade vert(appdata_base v)
            {
                Shade o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=abs(v.texcoord.xy)*2-1;
                return o;
            }
            fixed4 frag(Shade i):SV_Target
            {
                float2 d=i.uv*i.uv;
                float a=1-smoothstep(.055,1,dot(d,d));
                return fixed4(.025,.031,.039,a*.54);
            }
            ENDCG
        }
    }
}
