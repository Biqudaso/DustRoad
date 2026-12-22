Shader "Road/Glass"
{
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        ZWrite Off
        Cull Back
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            float4x4 _PaneSpace;
            float4 _PaneState; // damage, rain, phase, active
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct glass { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 dir:TEXCOORD1; float3 pane:TEXCOORD2; };
            glass vert(appdata_base v)
            {
                glass o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.dir=WorldSpaceViewDir(v.vertex);
                o.pane=mul(_PaneSpace,mul(unity_ObjectToWorld,v.vertex)).xyz;
                return o;
            }
            fixed4 frag(glass i):SV_Target
            {
                float3 n=normalize(i.normal),v=normalize(i.dir);
                float rim=pow(1-saturate(dot(n,v)),3);
                float3 env=DecodeHDR(UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,reflect(-v,n)),unity_SpecCube0_HDR);
                float4 color=float4(env*.64+float3(.13,.24,.3),.085+.39*rim);
                if(abs(i.pane.z)>.18 || i.pane.y<-.06)return color;
                float2 p=i.pane.xy;
                float wear=_PaneState.x;
                float2 impact=p-float2(.73,.39);
                float r=length(impact);
                float a=atan2(impact.y,impact.x+.00001);
                float spoke=a*5+.6*sin(3*a)+.13*sin(r*56+4*a)+.06*sin(r*135);
                float lines=abs(sin(spoke))*r;
                float rings=abs(frac(r*23+.18*sin(a*8)+.1*sin(13*a))-.5);
                float crack=(1-smoothstep(.0006,.0035,lines))*(1-smoothstep(.03,.45*wear+.04,r));
                crack=max(crack,(1-smoothstep(.01,.066,rings))*(1-smoothstep(.01,.115,r)));
                crack*=saturate(wear*5);
                float2 grid=p*float2(61,47);
                float2 cell=floor(grid);
                float seed=frac(sin(dot(cell,float2(23.75,87.41)))*4375.32);
                float2 offset=frac(grid)-.5+.51*(frac(seed*float2(13,57))-.5);
                float droplet=1-smoothstep(.08,.22,length(offset));
                float2 arm=p-float2(p.x<.06?-.914:.172,0);
                float angle=degrees(atan2(-arm.x,arm.y+.00001));
                float swept=step(length(arm),.71)*step(-85,angle)*step(angle,11);
                float crossing=acos(clamp(1-2*(angle+85)/96,-1,1));
                float elapsed=fmod(_PaneState.z-crossing+6.284,6.283);
                elapsed=min(elapsed,fmod(_PaneState.z+crossing+6.284,6.283));
                float wet=lerp(1,smoothstep(.05,3.4,elapsed),swept*_PaneState.w);
                float water=droplet*step(seed,wet*_PaneState.y*.68)*saturate(_PaneState.y*6);
                color.rgb+=float3(.68,.78,.86)*(crack+water*.72);
                color.a=saturate(color.a+crack*.52+water*.31);
                return color;
            }
            ENDCG
        }
    }
}