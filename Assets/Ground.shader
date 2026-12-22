Shader "Road/Weathered"
{
    Properties
    {
        _Color("Color", Color)=(.25,.25,.25,1)
        _Road("Asphalt",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        struct Input { float3 worldPos; float2 roadCoord; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input,o);
            o.roadCoord=v.texcoord.xy;
        }
        fixed4 _Color;
        sampler2D _ReliefMap;
        UNITY_DECLARE_TEX2D(_TarDiffuse);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_TarNormal);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_TarRough);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_LimeDiffuse);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_LimeNormal);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_LimeRough);
        sampler2D _ForestBase,_ForestNormal,_ForestARM,_ScreeBase,_ScreeNormal,_ScreeARM;
        float _Road,_Rain,_Wet;
        float hash(float2 p)
        {
            float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float noise(float2 pos)
        {
            float2 i=floor(pos);
            float2 f=smoothstep(0,1,frac(pos));
            return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
        }
        void surf(Input input,inout SurfaceOutputStandard o)
        {
            float2 uv=input.worldPos.xz;
            if(_Road<-.5) uv+=input.worldPos.y*float2(.37,.83);
            float4 aggregate=tex2D(_ReliefMap,uv*.197);
            float rough=noise(uv*9)*.15+noise(uv*33)*.105+noise(uv*3)*.12;
            float stains=noise(uv*.4)*.4+noise(uv*.16)*.24;
            float wet=.15*smoothstep(.46,.56,stains+.19*rough);
            float lod=1-smoothstep(8,50,distance(input.worldPos,_WorldSpaceCameraPos));
            float2 grit=float2(noise(uv*52),noise(uv*63+7))-.5;
            float soak=max(_Rain,_Wet*.9);
            wet=saturate(wet+.83*soak*smoothstep(.16,.43,stains));
            float3 col=_Color.rgb*(.48+rough+stains);
            half3 soilN=half3(0,0,1);
            half soilDetail=0,soilGloss=.14;
            if(_Road>.5)
            {
                uv=input.roadCoord;
                float2 tarUV=uv*.216;
                half3 chipTone=UNITY_SAMPLE_TEX2D_SAMPLER(_TarDiffuse,_TarDiffuse,tarUV).rgb;
                soilDetail=1-smoothstep(24,118,distance(input.worldPos,_WorldSpaceCameraPos));
                soilN=UNITY_SAMPLE_TEX2D_SAMPLER(_TarNormal,_TarDiffuse,tarUV).rgb*2-1;
                soilGloss=clamp(1-UNITY_SAMPLE_TEX2D_SAMPLER(_TarRough,_TarDiffuse,tarUV).r,.05,.38);
                col=lerp(col,chipTone*(.69+stains*.78),soilDetail*.63);
                float lane=abs(uv.y);
                float ruts=abs(abs(lane-2)-.83);
                float paths=(1-smoothstep(.02,.48,ruts+rough*.31));
                col*=1-.24*paths;
                float patch=noise(uv*float2(.063,.27)+grit*.024);
                float tar=smoothstep(.62,.636,patch+.062*rough);
                col=lerp(col,col.bgr*float3(.6,.638,.685),tar*.74);
                float bands=abs(noise(float2(uv.x*.038,uv.y*2.52))-.47);
                col*=.93+.105*noise(uv*float2(.22,4.5))-.19*paths*smoothstep(.17,.35,bands);
                wet=saturate(wet+soak*(.4*paths+.22*tar));
                float seam=abs(frac((uv.x+noise(uv*2)*.32+noise(uv*12)*.09)*.121)-.5);
                col*=.61+.39*smoothstep(.001,.007,seam);
                float edge=lane+stains*.5+rough*.27;
                col=lerp(col,float3(.30,.277,.213),smoothstep(4.15,4.64,edge));
                // Fine fractures branch across the older aggregate and hold rain.
                float2 split=uv+float2(noise(uv*2.8),noise(uv.yx*3.6))*.16;
                float fault=abs(noise(split*float2(.52,1.21))-.49);
                float fissure=(1-smoothstep(.001,.013+fwidth(fault)*.34,fault))*smoothstep(.33,.5,stains)*lod;
                float erosion=smoothstep(3.43,4.85,edge+.21*grit.x);
                float chips=smoothstep(.46,.61,grit.y+.26*rough)*erosion*lod;
                col=lerp(col,float3(.49,.43,.34),chips*.68);
                col*=1-fissure*.64;
                wet=saturate(wet+soak*fissure*.38);
                float stripe=max(1-smoothstep(.052,.07,abs(lane-3.98)),
                    (1-smoothstep(.057,.075,lane))*step(.37,frac(uv.x/6)));
                float3 paint=lane>1 ? float3(.57,.56,.49):float3(.75,.53,.24);
                float flake=smoothstep(.24,.54,rough*1.75+stains*.57+grit.x*.22);
                col=lerp(col,paint,stripe*flake*(1-fissure)*(1-chips*.85)*(.6+.35*patch));
                float bank=smoothstep(3.06,4.71,lane+noise(uv*1.51)*.61+rough*.58);
                col=lerp(col,float3(.22,.21,.15)*(.61+rough+stains),bank*(.33+.61*stains));
            }
            if(_Road<-.5)
            {
                float2 wall=float2(input.worldPos.x+input.worldPos.z,input.worldPos.y);
                float runoff=noise(wall*float2(3,.21))*.32+noise(wall*float2(13,.42))*.17;
                float flakes=smoothstep(.48,.54,stains+rough*.53);
                col*=.9+rough+flakes*.27-runoff;
                col*=lerp(float3(.48,.51,.38),float3(1,1,1),smoothstep(0,1.35,wall.y+rough));
                float3 N=abs(normalize(cross(ddx(input.worldPos),ddy(input.worldPos))));
                float2 limeUV=(N.y>.71?input.worldPos.xz:(N.z>N.x?input.worldPos.xy:input.worldPos.zy))*.307;
                half3 lime=UNITY_SAMPLE_TEX2D_SAMPLER(_LimeDiffuse,_TarDiffuse,limeUV).rgb;
                soilDetail=1-smoothstep(19,98,distance(input.worldPos,_WorldSpaceCameraPos));
                col*=lerp(1,clamp(lime*1.72,.44,1.33),soilDetail);
                soilN=UNITY_SAMPLE_TEX2D_SAMPLER(_LimeNormal,_TarDiffuse,limeUV).rgb*2-1;
                soilGloss=clamp(1-UNITY_SAMPLE_TEX2D_SAMPLER(_LimeRough,_TarDiffuse,limeUV).r,.04,.3);
                wet*=.42;
            }
            else if(_Road<.5)
            {
                float moss=noise(uv*.068)*.7+noise(uv*1.76)*.3;
                float stone=smoothstep(.69,.87,noise(uv*6+rough*.24))*lod;
                col=lerp(col,float3(.35,.33,.27),stone*.72);
                col*=lerp(float3(.51,.63,.51),float3(1.08,.99,.83),moss);
                float clump=noise(uv*.87+rough*.5)*.36+noise(uv*.12)*.42+rough*.59;
                float verdant=1-smoothstep(605,820,input.worldPos.x);
                col=lerp(col,float3(.124,.156,.096)*(.64+rough*2+stains),verdant*smoothstep(.33,.69,clump)*.74);
                float2 floorUV=uv*.256;
                float2 gravelUV=float2(uv.x*.83+uv.y*.55,uv.x*-.55+uv.y*.83)*.271;
                half dry=smoothstep(.43,.81,.68*(1-verdant)+.48*stains+.42*(1-moss)+.08*rough);
                half3 bark=tex2D(_ForestBase,floorUV).rgb;
                half3 sand=tex2D(_ScreeBase,gravelUV).rgb;
                half3 arm=lerp(tex2D(_ForestARM,floorUV).rgb,tex2D(_ScreeARM,gravelUV).rgb,dry);
                soilN=lerp(tex2D(_ForestNormal,floorUV).xyz,tex2D(_ScreeNormal,gravelUV).xyz,dry)*2-1;
                half3 floorTone=lerp(bark,sand,dry)*(.71+.46*stains+.31*rough);
                soilDetail=1-smoothstep(15,89,distance(input.worldPos,_WorldSpaceCameraPos));
                col=lerp(col,floorTone,.34+.54*soilDetail);
                soilGloss=1-arm.g;
                o.Occlusion=lerp(1,arm.r,soilDetail*.87);
                col=lerp(col,float3(.73,.79,.81),smoothstep(190,245,input.worldPos.y+rough*86)*.88);
            }
            float detail=lod*(1-wet*.78);
            col*=1+(aggregate.b-.28)*detail*.49;
            o.Normal=normalize(float3((grit*.18+(aggregate.rg-.5)*1.06)*detail*(1-soilDetail*.84)+soilN.xy*.76*soilDetail,1));
            o.Albedo=col*(1-wet*.38);
            o.Smoothness=saturate(lerp(.14,soilGloss,soilDetail)+(.47+.25*soak)*wet+(.68-aggregate.a)*.39*detail);
        }
        ENDCG
    }
    Fallback "Diffuse"
}



