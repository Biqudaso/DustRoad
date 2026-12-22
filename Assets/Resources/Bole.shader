Shader "Road/Bole"{
Properties{_MainTex("Fissures",2D)="white"{}}
SubShader{
Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
#pragma multi_compile_instancing
sampler2D _MainTex;
half _Wet;
struct Input{float3 worldPos;float3 worldNormal;};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.worldPos;
 float2 uv=float2(abs(i.worldNormal.x)>.68?p.z:p.x,p.y);
 half3 stain=tex2D(_MainTex,uv*.38).rgb;
 uv.x+=.039*stain.g;
 half3 ridge=tex2D(_MainTex,uv*float2(2.7,.43)).rgb;
 half grain=tex2D(_MainTex,uv*float2(7.6,1.8)).r;
 half moss=smoothstep(.38,.83,stain.g*.76+ridge.g*.27+.27*i.worldNormal.y);
 half3 bark=lerp(half3(.107,.079,.055),half3(.46,.395,.305),smoothstep(.24,.8,ridge.r*.73+grain*.35));
 o.Albedo=lerp(bark,half3(.208,.234,.113)*(.49+grain),moss)*(.8+.32*stain.r-.17*_Wet);
 o.Smoothness=.088+.15*_Wet;
 o.Occlusion=.61+.39*ridge.r;
}
ENDCG
}
}
