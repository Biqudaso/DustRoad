Shader "Road/Burn"{
Properties{_Noise("Noise",2D)="white"{} _Fade("Fade",Float)=1 _Mode("Mode",Float)=0}
SubShader{
Tags{"Queue"="Transparent+18" "RenderType"="Transparent"}
Cull Off ZWrite Off Blend One One
Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct In{float4 vertex:POSITION;float2 uv:TEXCOORD0;};
struct Out{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
Out vert(In i){Out o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;return o;}
sampler2D _Noise;
float _Fade,_Mode;
float4 frag(Out i):SV_Target{
float2 p=i.uv*2-1;
float t=_Time.y;
if(_Mode<.5){
 float a=atan2(p.y,p.x)+t*37;
 float r=length(p);
 float n=tex2D(_Noise,p*.56+t).r;
 float ray=pow(abs(sin(3*a+sin(a*7)*.37)),10)*(.68+.32*sin(a*11));
 float flame=saturate(1-r*(3.8-2.63*ray)+n*.55);
 float3 col=lerp(float3(1,.21,.018),float3(1,.94,.73),flame*flame)*flame*1.49;
 return float4((col+float3(1,.45,.05)*.24*exp(-4*r))*_Fade*(1-smoothstep(.7,1,r)),1);
}
float x=i.uv.x;
float2 coord=float2(x*2-t*3.6,p.y*.43);
float4 noise=tex2D(_Noise,coord);
float v=tex2D(_Noise,coord*float2(2.4,1.8)+float2(.42,t*.42)).r;
float width=abs(p.y+(.28*sin(19*x-22*t)+noise.b-.5)*x);
float a=saturate(1.08-width*1.58+(noise.r+v-.9)*(.66+x)-x*.41);
a*=1-smoothstep(.82,1,x);
float3 col=lerp(float3(.94,.066,.01),float3(1,.56,.033),saturate(a*1.36));
col=lerp(col,float3(1,.94,.62),smoothstep(.72,1.04,a+.28*(1-x)));
return float4(col*pow(a,1.34)*_Fade*1.35,1);
}
ENDCG
}
}
}
