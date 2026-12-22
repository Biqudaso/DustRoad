Shader "Road/Workwear" {
Properties { _MainTex("Wear",2D)="white"{} _Color("Dye",Color)=(1,1,1,1) _Glossiness("Finish",Range(0,1))=.21 _Metallic("Metal",Range(0,1))=0 }
SubShader {
Tags { "RenderType"="Opaque" }
CGPROGRAM
#pragma surface surf Standard vertex:vert
#pragma target 3.0
struct Input { float3 cloth; float3 axes; };
void vert(inout appdata_full v,out Input o){
 UNITY_INITIALIZE_OUTPUT(Input,o);
 o.cloth=v.vertex.xyz;
 o.axes=abs(v.normal);
}
sampler2D _MainTex;
half4 _Color;
half _Glossiness,_Metallic;
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.cloth*6;
 float3 w=pow(abs(i.axes),4);
 w/=max(.001,w.x+w.y+w.z);
 float3 n=tex2D(_MainTex,p.yz).rgb*w.x+tex2D(_MainTex,p.zx).rgb*w.y+tex2D(_MainTex,p.xy).rgb*w.z;
 float2 uv=float2(p.x+p.y*.7,p.z+.3*p.y)*390;
 float weave=sin(uv.x)*sin(uv.y)*saturate(1-length(fwidth(uv))*.24);
 o.Albedo=_Color.rgb*clamp(.45+n.r*.93+n.g*.3+weave*.22,.39,1.53);
 o.Metallic=_Metallic*saturate(1.25-n.r*.55);
 o.Smoothness=_Glossiness*(.6+n.b);
 o.Normal=normalize(float3((n.rg-.5)*.35+weave*.1,1));
}
ENDCG
}
Fallback "Standard"
}
