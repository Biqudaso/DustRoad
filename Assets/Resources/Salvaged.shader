Shader "Road/Salvaged" {
Properties {
 _MainTex("Diffuse",2D)="white"{}
 _Normal("Normal GL",2D)="bump"{}
 _Rough("Roughness",2D)="white"{}
 _Color("Wash",Color)=(1,1,1,1)
 _Metal("Metal",Float)=0
 _Tile("Metres",Float)=2
 _Foot("Origin",Vector)=(0,0,0,0)
}
SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 struct Input {float2 uv_MainTex;float3 worldPos;};
 sampler2D _MainTex,_Normal,_Rough;
 half4 _Color;
 float4 _Foot;
 half _Tile,_Metal;
 float _Storm,_Night;
 void surf(Input i,inout SurfaceOutputStandard o){
    float2 uv=i.uv_MainTex/_Tile+frac(_Foot.xz*.131);
    half3 baseCol=tex2D(_MainTex,uv).rgb;
    half3 n=tex2D(_Normal,uv).rgb*2-1;
    half rough=tex2D(_Rough,uv).r;
    float3 p=i.worldPos-_Foot.xyz;
    float edge=min(3.79-abs(p.x),3.26-abs(p.z));
    float damp=1-smoothstep(.01,.44,p.y+.22*(rough-.52));
    float shelter=smoothstep(-.15,.1,edge);
    half crease=1-.38*exp(-abs(edge)*4)*shelter;
    half rain=saturate(_Storm)*(1-shelter);
    half shade=lerp(1,.79,shelter)*lerp(.68,1,smoothstep(0,.74,abs(p.y-3.18)));
    o.Albedo=baseCol*_Color.rgb*lerp(1,half3(.47,.55,.35),damp)*(1-.21*rain)*shade;
    // Diffuse skylight entering through the two front windows and doorway.
    float depth=p.z*_Foot.w+3.34;
    half aperture=exp(-.83*min(abs(p.x),abs(abs(p.x)-2.38)));
    half bounce=shelter*(1-_Night)*(1-.61*_Storm)*saturate(.22+aperture*.78)*exp(-max(0,depth)*.20);
    o.Emission=o.Albedo*half3(.49,.55,.58)*bounce;
    o.Normal=normalize(half3(n.xy*.82,max(.19,n.z)));
    o.Occlusion=crease*(1-.21*damp);
    o.Smoothness=saturate(1-rough+.16*rain);
    o.Metallic=_Metal;
 }
 ENDCG
}
Fallback "Standard"
}
