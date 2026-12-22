Shader "Road/Dapple" {
Properties {
_MainTex("Leaf",2D)="white"{}
_Bark("Bark",2D)="gray"{}
_Color("Hue",Color)=(1,1,1,1)
_Cutoff("Threshold",Range(0,1))=.32
}
SubShader {
Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
Cull Off
CGPROGRAM
#pragma target 3.0
#pragma surface surf Lambert alphatest:_Cutoff addshadow vertex:vert
sampler2D _MainTex,_Bark;
half _Wet;
fixed4 _Color;
struct Input{float2 uv_MainTex;float4 color:COLOR;float3 worldPos;float3 worldNormal;};
void vert(inout appdata_full v){
float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
v.vertex.x+=.032*v.color.a*v.texcoord.y*(sin(_Time.y*1.9+p.x*1.41+p.z)+.42*sin(4*_Time.y+p.y*2));
}
void surf(Input i,inout SurfaceOutput o){
if(i.color.a<.5){
 float3 pt=i.worldPos;
 float2 uv=float2(abs(i.worldNormal.x)>.68?pt.z:pt.x,pt.y);
 half3 stain=tex2D(_Bark,uv*.38).rgb;
 uv.x+=.039*stain.g;
 half3 ridge=tex2D(_Bark,uv*float2(2.7,.43)).rgb;
 half grain=tex2D(_Bark,uv*float2(7.6,1.8)).r;
 half moss=smoothstep(.38,.83,stain.g*.76+ridge.g*.27+.27*i.worldNormal.y);
 half3 bark=lerp(half3(.113,.087,.063),half3(.49,.408,.321),smoothstep(.24,.8,ridge.r*.73+grain*.35));
 o.Albedo=lerp(bark,half3(.208,.234,.113)*(.49+grain),moss)*(.81+.32*stain.r-.17*_Wet);
 o.Alpha=1;
 o.Emission=o.Albedo*.058;
 return;
}
fixed4 t=tex2D(_MainTex,i.uv_MainTex);
float2 p=i.worldPos.xz;
float warm=.5+.5*sin(p.x*.86+p.y*.28+1.7*cos(p.y*1.67));
float fade=.5+.5*sin(p.x*.61+p.y*1.19);
o.Alpha=t.a;
half3 tone=lerp(half3(.66,.78,.86),half3(.94,.79,.61),warm);
half l=dot(t.rgb,half3(.26,.64,.10));
o.Albedo=lerp(t.rgb,l.xxx,.18)*tone*i.color.rgb*(.82+.24*fade);
o.Emission=o.Albedo*(.095+.15*i.uv_MainTex.y);
}
ENDCG
}
}
