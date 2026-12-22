Shader "Road/Masonry" {
Properties {
 _Color("Pigment",Color)=(1,1,1,1)
 _MainTex("Finish",2D)="white"{}
 _Scale("Size",Float)=2
}
SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 ZWrite On
 Blend Off
 CGPROGRAM
 #pragma target 3.0
 #pragma surface surf Standard fullforwardshadows addshadow
 sampler2D _MainTex;
 half4 _Color;
 float _Scale;
 half _Wet;
 struct Input {float3 worldPos;float3 worldNormal;};
 void surf(Input i,inout SurfaceOutputStandard o){
   float3 p=i.worldPos,n=abs(i.worldNormal);
   float2 uv=n.y>.71?p.xz:float2(n.x>n.z?p.z:p.x,p.y);
   half3 grain=tex2D(_MainTex,uv/_Scale).rgb;
   half dirt=1-smoothstep(0,1.45,p.y+.3*grain.r);
   o.Albedo=_Color.rgb*clamp(.34+grain*1.17,.35,1.39)*lerp(half3(1,1,1),half3(.61,.69,.49),dirt);
   o.Occlusion=.92;
   o.Smoothness=.16+_Wet*.13;
   o.Alpha=1;
 }
 ENDCG
}
Fallback "Diffuse"
}
