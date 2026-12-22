Shader "Road/Spalled" {
Properties {
_MainTex("Masonry",2D)="white"{}
_Color("Color",Color)=(1,1,1,1)
}
SubShader {
Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma target 3.0
#pragma surface surf Standard fullforwardshadows
sampler2D _MainTex;
fixed4 _Color;
half _Wet;
struct Input { float3 worldPos; float3 worldNormal; };
void surf(Input i,inout SurfaceOutputStandard o) {
float3 p=i.worldPos;
float3 n=abs(i.worldNormal);
float2 uv=n.y>.74?p.xz:float2(n.x>n.z?p.z:p.x,p.y);
half3 coat=tex2D(_MainTex,uv/4.9).rgb;
half3 detail=tex2D(_MainTex,uv/1.18).rgb;
half3 macro=tex2D(_MainTex,uv/12.5).rgb;
half drip=smoothstep(.06,.47,macro.r+.27*coat.g-.13);
half root=1-smoothstep(.0,1.4,abs(p.y));
half moss=smoothstep(.53,.9,coat.r*.58+macro.r*.32+.13*detail.r+.16*root+.065*n.y);
half3 grime=lerp(half3(.12,.145,.078),half3(.24,.29,.13),detail.r);
half3 paint=lerp(_Color.rgb,half3(.38,.347,.31),smoothstep(.42,.78,coat.r+detail.b*.21)*.47);
half traces=tex2D(_MainTex,uv*float2(1.8,.115)).g;
o.Albedo=lerp(paint,grime,moss*.76)*(.62+.17*drip+.19*coat.b+.14*detail.b+.13*traces)*(1-.22*_Wet);
o.Metallic=0;
o.Smoothness=.13+.12*detail.b+.32*_Wet;
o.Occlusion=.81+.19*drip;
}
ENDCG
}
}
