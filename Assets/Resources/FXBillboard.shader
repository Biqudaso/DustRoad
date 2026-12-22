Shader "Road/Effects"{
Properties{
_MainTex("Sprite",2D)="white"{}
[Enum(UnityEngine.Rendering.BlendMode)]_Target("Blend",Float)=1
}
SubShader{
Tags{"Queue"="Transparent+12" "RenderType"="Transparent"}
Blend SrcAlpha [_Target]
Cull Off ZWrite Off
Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
struct v {float4 pos:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
struct f {float4 pos:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
f vert(v i){f o;o.pos=UnityObjectToClipPos(i.pos);o.color=i.color;o.uv=i.uv;return o;}
float4 frag(f i):SV_Target{
 float lum=tex2D(_MainTex,i.uv).r;
 return float4(i.color.rgb,i.color.a*lum);
}
ENDCG
}
}
}
