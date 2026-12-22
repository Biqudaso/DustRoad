Shader "Road/ReclaimedProp"{
Properties{
_MainTex("Albedo",2D)="white"{}
_ARM("Occlusion, Roughness, Metal",2D)="white"{}
_Normal("Normal",2D)="bump"{}
_Mask("Leaf silhouette",2D)="white"{}
_Cull("Sides",Float)=2
}
SubShader{
Tags{"RenderType"="Opaque"}
Cull [_Cull]
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
#pragma multi_compile_instancing
#pragma multi_compile_local __ FROND
sampler2D _Mask;
sampler2D _MainTex,_ARM,_Normal;
half _Wet;
struct Input {float2 uv_MainTex;};
void surf(Input i,inout SurfaceOutputStandard o){
 #ifdef FROND
 clip(tex2D(_Mask,i.uv_MainTex).r-.42);
 #endif
 half3 arm=tex2D(_ARM,i.uv_MainTex).rgb;
 half3 detail=tex2D(_Normal,i.uv_MainTex).xyz*2-1;
 o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb*(1-.17*_Wet)*(.8+.2*arm.r);
 o.Normal=normalize(detail);
 o.Occlusion=arm.r;
 o.Smoothness=saturate(1-arm.g+.28*_Wet);
 o.Metallic=arm.b;
}
ENDCG
}
Fallback "Standard"
}
