Shader "Road/Coachwork"
{
    Properties
    {
        _Color ("Finish",Color)=(1,1,1,1)
        _Coat ("Clear coat",Range(0,1))=0
        _Metallic ("Metallic",Range(0,1))=0
        _Glossiness ("Smoothness",Range(0,1))=.6
        _Light ("Lamp",Range(0,2))=0
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "DisableBatching"="True"}
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        fixed4 _Color;
        half _Metallic, _Glossiness, _Coat, _Light;
        float _Dust, _Damage, _Rain, _Wet;
        float4x4 _BindTruck, _BindNormal;
        sampler2D _CoachPatina;
        struct Input {float3 panel; half3 planeN; half3 planeT;};
        void vert(inout appdata_full v,out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.panel=mul(_BindTruck,v.vertex).xyz;
            // Procedural mesh parts may have no UVs or tangent data.
            float3 axis=abs(v.normal.y)<.92 ? float3(0,1,0):float3(1,0,0);
            v.tangent=float4(normalize(cross(axis,v.normal)),1);
            o.planeN=mul((float3x3)_BindNormal,v.normal);
            o.planeT=mul((float3x3)_BindTruck,v.tangent.xyz);
        }
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            o.Albedo=_Color.rgb;
            o.Smoothness=_Glossiness;
            o.Metallic=_Metallic;
            o.Emission=_Color.rgb*_Light;
            o.Normal=half3(0,0,1);
            if(_Light>0 || _Glossiness>.9 || dot(i.planeN,i.planeN)<1e-10)return;
            float3 p=i.panel;
            float3 n=normalize(i.planeN);
            float3 t=normalize(i.planeT);
            float3 b=cross(n,t);
            half3 w=n*n;
            w*=w;
            w/=max(.001,w.x+w.y+w.z);
            float3 q=p/2.4;
            half4 side=tex2D(_CoachPatina,q.zy+float2(.21,.09)*p.x);
            half4 roof=tex2D(_CoachPatina,q.xz+float2(.07,.16)*p.y);
            half4 face=tex2D(_CoachPatina,q.xy+float2(.12,.07)*p.z);
            half4 m=side*w.x+roof*w.y+face*w.z;
            half3 slope=w.x*half3(0,side.a-.5,side.b-.5)
                       +w.y*half3(roof.b-.5,0,roof.a-.5)
                       +w.z*half3(face.b-.5,face.a-.5,0);
            half low=1-smoothstep(.39,1.96,p.y);
            half outer=smoothstep(.92,1.26,abs(p.x));
            half tire=outer*(1-smoothstep(.24,1.08,abs(abs(p.z)-2.51)));
            half wet=saturate(max(_Wet,_Rain));
            half metal=step(.6,_Metallic);
            half hard=max(metal,_Coat);
            half body=saturate(outer+smoothstep(3.4,3.85,abs(p.z))+.24);
            half roughness=abs(m.b-.5)+abs(m.a-.5);
            half wear=m.r+.08*low+.055*tire+.035*metal+.12*_Damage;
            half oxide=smoothstep(.655,.731,wear)*hard*body;
            half abrasion=(1-smoothstep(.06,.19,m.g))*hard*body*(.46+.54*_Damage);
            half chip=hard*body*smoothstep(.715,.77,wear+.10*roughness);
            half exposed=saturate(abrasion+chip*(1-smoothstep(.76,.805,wear)));
            half3 rust=lerp(half3(.19,.076,.04),half3(.69,.31,.115),saturate(m.g*1.65+roughness-.22));
            half3 paint=_Color.rgb*(.91+.19*m.r+.095*(m.g-.32));
            paint=lerp(paint,rust,oxide);
            paint=lerp(paint,half3(.53,.54,.53),exposed);
            half dirt=saturate(_Dust+.06);
            half splash=smoothstep(.46,.71,m.g+.09*m.r);
            half caked=smoothstep(.57,.75,.48*m.r+.27*m.g+low*.16+dirt*.32+.07*tire);
            half mud=saturate((splash*(.25+.75*low)+caked)*(.39+dirt)+dirt*(.09+.27*low));
            half3 earth=lerp(half3(.16,.107,.061),half3(.51,.39,.246),saturate(.15+.93*m.r+.23*roughness));
            o.Albedo=lerp(paint,earth*(1-.37*wet),mud);
            o.Metallic=lerp(metal*.94*(1-oxide),.98,exposed)*(1-mud);
            half gloss=lerp(_Glossiness-.093*_Coat,.19,oxide);
            gloss=lerp(gloss,.49,exposed);
            gloss=lerp(gloss,.14,mud);
            o.Smoothness=saturate(lerp(gloss,.87,wet*.72)+.26*(.42-m.r)-.15*roughness);
            half relief=.11+.66*oxide+.47*mud+.29*abrasion;
            o.Normal=normalize(half3(-dot(slope,t)*relief,-dot(slope,b)*relief,1));
            o.Occlusion=1-.21*oxide-.1*mud;
        }
        ENDCG
    }
    Fallback "Standard"
}
