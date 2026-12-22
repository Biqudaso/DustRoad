Shader "Road/Water"
{
    Properties { _LakeReflection("Shore reflection",2D)="gray"{} }
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _LakeReflection;
            float _Rain,_Night;
            float4 _SunDir;
            struct V {float4 uv:TEXCOORD2; float4 pos:SV_POSITION; float3 world:TEXCOORD0; UNITY_FOG_COORDS(1)};
            V vert(float4 v:POSITION)
            {
                V o;
                o.pos=UnityObjectToClipPos(v);
                o.uv=ComputeScreenPos(o.pos);
                o.world=mul(unity_ObjectToWorld,v).xyz;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(V i):SV_Target
            {
                float3 dir=normalize(_WorldSpaceCameraPos-i.world);
                float2 uv=i.world.xz;
                float t=_Time.y;
                float swell=sin(dot(uv,float2(1.21,1.93))+t*.6)+sin(uv.y*3.7-t);
                float ripple=(sin(uv.y*9+sin(uv.x*2)+t*2+swell)+sin(dot(uv,float2(2,15))-t+swell*2))*(.009+_Rain*.012);
                float3 n=normalize(float3(ripple,1,ripple*.58));
                float f=pow(1-saturate(dot(n,dir)),3);
                float sun=pow(saturate(dot(reflect(-dir,n),normalize(_SunDir.xyz))),180);
                float2 screen=i.uv.xy/i.uv.w;
                float3 shore=tex2D(_LakeReflection,saturate(screen+float2(swell*.002,ripple*.44))).rgb;
                float4 col=float4(lerp(float3(.067,.247,.225),shore,.28+.65*f)+sun*.32+ripple,1);
                col.rgb*=lerp(float3(1,1,1),float3(.25,.33,.43),_Night);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
}

