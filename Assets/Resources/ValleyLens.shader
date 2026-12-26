Shader "Hidden/ValleyLens"
{
 Properties { _MainTex ("Camera colour",2D)="white"{} }
 SubShader
 {
  Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
   float4 _MainTex_TexelSize,_Sun;
   float4 _WoundPulse;
   float _Quality,_Storm,_Night,_Dusk;
   float depth(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));}
   float shelter(float2 p,float z,float2 dir)
   {
       float a=z-depth(p+dir), b=z-depth(p-dir);
       float h=.18+min(z,10)*.043;
       float edge=min(abs(a),abs(b));
       float pair=saturate((a+b)*7/h-.05);
       return pair*saturate(1-max(abs(a),abs(b))/(h*1.45))*saturate(1-edge/(h*.67));
   }
   float4 frag(v2f_img i):SV_Target
   {
       float2 uv=i.uv,p=uv;
       #if UNITY_UV_STARTS_AT_TOP
       if(_MainTex_TexelSize.y<0)p.y=1-p.y;
       #endif
       float z=depth(p);
       float3 c=max(0,tex2D(_MainTex,uv).rgb);
       float2 dx=abs(_MainTex_TexelSize.xy);
       if(_WoundPulse.z>.01)
       {
          float2 offset=uv-.5;
          float strain=smoothstep(.12,.51,length(offset))*_WoundPulse.z;
          float2 delta=offset*dx*strain*12;
          c=lerp(c,(tex2D(_MainTex,uv+delta).rgb+tex2D(_MainTex,uv-delta).rgb)*.5,strain*.72);
       }
       if(_Quality>.5 && z<52)
       {
          float2 r=dx*clamp(64/(z+1),2,15);
          float ao=shelter(p,z,r*float2(1,0))+shelter(p,z,r*float2(0,1))+
                   shelter(p,z,r*float2(.37,.37))+shelter(p,z,r*float2(-.37,.37));
          c*=1-.088*ao*(1-smoothstep(25,52,z));
       }
       float day=1-_Night;
       float sky=1-smoothstep(1750,2550,z);
       float2 offset=(p-_Sun.xy)*float2(_Sun.w,1);
       float glow=exp(-dot(offset,offset)*4)*_Sun.z*day*(1-_Storm);
       float fog=(1-exp(-z*.0036))*sky;
       float3 air=lerp(float3(.105,.135,.18),lerp(float3(.56,.635,.626),float3(.76,.57,.41),_Dusk),day);
       c=lerp(c,air,fog*(.38+.16*_Storm));
       if(_Quality>.5 && glow>.02)
       {
          float shaft=0;
          [unroll]for(int j=1;j<=12;j++)shaft+=smoothstep(90,350,depth(lerp(p,_Sun.xy,j*.026)));
          c+=glow*shaft*.006*float3(1,.84,.56)*smoothstep(1,16,z);
       }
       // Soft shoulder preserves bright windows and wet asphalt, while keeping night blacks legible.
       float l=dot(c,float3(.2126,.7152,.0722));
       float ochre=saturate((c.r-c.b)*2.6)*saturate((c.g-c.b)*4);
       c=lerp(l.xxx,c,.85-.22*ochre);
       c*=lerp(float3(.93,1.015,1.025),float3(1.03,1.012,.945),smoothstep(.12,.78,l));
       c=c*(1.04+.07*day)+.008;
       c-=.035*day*(1-smoothstep(.12,.48,l))*smoothstep(.01,.15,l);
       float3 hi=max(c-.66,0);
       c=min(c,.66)+.35*hi/(hi+.35);
       float2 lens=uv-.5;
       c*=1-.22*dot(lens,lens);
       float rim=smoothstep(.049,.296,dot(lens,lens));
       float pulse=rim*_WoundPulse.x*(.51+.46*lens.x*_WoundPulse.y);
       c=lerp(c,float3(.35,.012,.008),pulse);
       return float4(c,1);
   }
   ENDCG
  }
 }
}
