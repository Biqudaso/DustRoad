Shader "Road/ShopSign"
{
    Properties { _MainTex("Glyphs",2D)="white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Back
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct Sign
            {
                float4 pos:SV_POSITION;
                fixed4 color:COLOR;
                float2 uv:TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            sampler2D _MainTex;
            Sign vert(appdata_full vertex)
            {
                Sign o;
                o.pos=UnityObjectToClipPos(vertex.vertex);
                o.color=vertex.color;
                o.uv=vertex.texcoord.xy;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(Sign i):SV_Target
            {
                fixed4 color=i.color;
                color.a*=tex2D(_MainTex,i.uv).a;
                UNITY_APPLY_FOG(i.fogCoord,color);
                return color;
            }
            ENDCG
        }
    }
}
