Shader "Road/Understory" {
Properties { _MainTex("Speckle",2D)="gray"{} }
SubShader {
Tags { "RenderType"="Opaque" }
Cull Off
CGPROGRAM
#pragma surface surf Lambert vertex:wind
#pragma target 3.0
#pragma multi_compile_instancing
#pragma instancing_options assumeuniformscaling
sampler2D _MainTex;
float _Rain;
struct Input { float4 color:COLOR; float3 worldPos; };
void wind(inout appdata_full v){
    float3 o=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
    float phase=_Time.y*2.1+o.x*.75+o.z*.38;
    if(v.texcoord.x>0){
        float beat=_Time.y*19+o.x*.17+o.z*.042;
        float lift=sin(beat)*smoothstep(-.22,.57,cos(beat*.19))+.13;
        v.vertex.y+=lift*v.texcoord.x;
    } else {
        float breeze=sin(phase)+.28*sin(phase*2.23+v.vertex.z);
        v.vertex.x+=v.texcoord.y*(.048+.055*_Rain)*breeze;
        v.vertex.z+=v.texcoord.y*.015*cos(phase);
        float lod=1-smoothstep(38,56,distance(o,_WorldSpaceCameraPos.xyz));
        v.vertex.xyz*=lod;
    }
}
void surf(Input i,inout SurfaceOutput o){
    float2 uv=i.worldPos.xz*.97+i.worldPos.y*float2(.41,.35);
    half grain=tex2D(_MainTex,uv).r;
    o.Albedo=i.color.rgb*(.8+.38*grain)*(1-.21*_Rain);
    o.Emission=o.Albedo*.085;
}
ENDCG
}
Fallback "Diffuse"
}
