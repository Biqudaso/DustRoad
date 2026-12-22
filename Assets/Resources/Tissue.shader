Shader "Road/Tissue"
{
 Properties{
  _Color("Pigment",Color)=(.5,.4,.32,1)
  _MainTex("Tissue",2D)="white"{}
  _Gloss("Glaze",Range(0,1))=.52
  _Keratin("Keratin",Float)=0
  _Eye("Eye",Float)=0
 }
 SubShader{
 Tags{"RenderType"="Opaque" "DisableBatching"="True"}
 CGPROGRAM
 #pragma target 3.0
 #pragma surface surf Standard fullforwardshadows vertex:vert
 sampler2D _MainTex;
 half _Gloss,_Keratin,_Eye,_Wet;
 fixed4 _Color;
 struct Input{float3 local;float3 axis;};
 void vert(inout appdata_full v,out Input o){
  UNITY_INITIALIZE_OUTPUT(Input,o);
  o.local=v.vertex.xyz;
  o.axis=v.normal;
  float3 a=abs(v.normal.y)>.91?float3(1,0,0):float3(0,1,0);
  v.tangent=float4(normalize(cross(a,v.normal)),1);
 }
 void surf(Input i,inout SurfaceOutputStandard o){
  float3 w=abs(i.axis);w*=w;w*=w;w/=max(.001,w.x+w.y+w.z);
  float3 p=i.local*2.86;
  half4 n=tex2D(_MainTex,p.xy)*w.z+tex2D(_MainTex,p.yz)*w.x+tex2D(_MainTex,p.xz)*w.y;
  half stain=smoothstep(.27,.64,n.r);
  half capillary=smoothstep(.06,.8,n.g)*(1-_Keratin);
  half3 tint=lerp(half3(.42,.32,.36),half3(1.08,1.015,.93),stain);
  half3 skin=lerp(_Color.rgb*tint,_Color.rgb*half3(.43,.086,.071),capillary*.93);
  o.Albedo=lerp(skin,_Color.rgb,_Eye);
  o.Occlusion=.64+.36*stain;
  o.Smoothness=saturate(_Gloss+.12*_Wet+.16*n.g-.22*stain);
  o.Normal=normalize(half3((n.ba-.5)*(.37-.24*_Keratin)*(1-_Eye),1));
  o.Emission=_Color.rgb*(_Eye*.61);
 }
 ENDCG
 }
 Fallback "Standard"
}
