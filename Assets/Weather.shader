Shader "Road/Overcast"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct sky { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            float _Night, _Dusk, _Storm;
            float4 _SunDir;
            sky vert(float4 v:POSITION)
            {
                sky o;
                o.pos=UnityObjectToClipPos(v);
                o.ray=v.xyz;
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(47.31,35.13)))*4135.73); }
            float noise(float2 p)
            {
                float2 c=floor(p);
                float2 d=smoothstep(0,1,frac(p));
                return lerp(lerp(hash(c),hash(c+float2(1,0)),d.x),
                            lerp(hash(c+float2(0,1)),hash(c+1),d.x),d.y);
            }
            float4 frag(sky i):SV_Target
            {
                float3 d=normalize(i.ray);
                float t=_Time.y;
                // Slow cloud drift: two layers sliding at different rates.
                float2 drift=float2(t*.0032,t*.0011);
                float2 p=d.xz/(max(0,d.y)+.09)*1.7+drift;
                float clouds=noise(p)*.46+noise(p*2+.3)*.29+noise(p*4-.7)*.16+noise(p*8+.5)*.09;
                clouds+=.058*(noise(p*17.6)-.5)+.025*(noise(p*37.7)-.5);
                float cover=smoothstep(.32,.71,clouds+.14*_Storm);
                float day=1-_Night;
                float3 sun=normalize(_SunDir.xyz);
                float sd=saturate(dot(d,sun));
                // Day sky
                float3 fog=float3(.595,.646,.635);
                float edge=clouds-noise(p+.093*sun.xz)*.46-noise(p*2+.3+.14*sun.xz)*.29-noise(p*4-.7)*.16-noise(p*8+.5)*.09;
                float3 vapor=float3(.67,.7,.715)+clamp(edge*1.24,-.1,.1)-.25*clouds+.31*pow(sd,4);
                float3 skyDay=lerp(fog,lerp(float3(.25,.393,.478),vapor,cover),saturate(d.y*3.3));
                float light=saturate(dot(d,float3(.38,.27,.28)));
                skyDay+=float3(.44,.281,.125)*pow(sd,22)*(1.24-clouds)*(1-_Dusk*.35);
                float3 warm=float3(.95,.43,.2);
                skyDay=lerp(skyDay,lerp(skyDay,warm*.82+skyDay*.25,saturate(1-sd)),_Dusk*saturate(1.15-d.y*1.4)*.85);
                float disc=smoothstep(.99980,.99992,sd);
                float3 sunDisc=(disc*3.4+pow(sd,60)*.9)*lerp(float3(1,.78,.5),float3(1,.42,.15),_Dusk);
                skyDay+=sunDisc*(1-clouds*.82)*day;
                // Night sky with stars, moon and drifting cloud silhouettes
                float2 q=d.xz/(max(d.y,0)+.3)*70+drift*6;
                float2 cell=floor(q);
                float2 f=frac(q)-.5;
                float h=hash(cell);
                float star=step(.985,h)*smoothstep(.42,.03,length(f))*saturate(d.y*5+ .15);
                star*=.65+.35*sin(t*2.3+h*90);
                float moonD=saturate(dot(d,-sun));
                float moonDisc=smoothstep(.9990,.99965,moonD);
                float3 nightSky=lerp(float3(.05,.072,.11),float3(.015,.026,.055),saturate(d.y*1.7));
                nightSky+=clouds*.05*float3(.45,.55,.75);
                nightSky+=(moonDisc*5.5+pow(moonD,180)*.5)*float3(.72,.82,1)*(1-clouds*.45);
                nightSky+=star*float3(.85,.9,1)*1.5*(1-clouds*.7);
                float3 color=lerp(skyDay*(1-.38*_Storm),nightSky,_Night);
                // Dusk horizon ember line
                color+=float3(.55,.21,.07)*_Dusk*.55*pow(saturate(1-abs(d.y)*2.4),3)*(.34+clouds);
                return float4(color,1);
            }
            ENDCG
        }
    }
}

