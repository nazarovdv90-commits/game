// Простой шейдер: цвет вершины * _Color, освещение от "солнца/луны" и дымка по расстоянию.
// Работает в Built-in и URP (проход без LightMode выполняется как SRPDefaultUnlit).
Shader "DalnyRubezh/VertexColorLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glow ("Glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Glow;
            float4 _DR_SunDir;
            fixed4 _DR_SunColor;
            fixed4 _DR_Ambient;
            fixed4 _DR_FogColor;
            float4 _DR_FogRange;

            struct appdata { float2 uv:TEXCOORD1; float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR0; float3 wp:TEXCOORD0; float2 grain:TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = UnityObjectToWorldNormal(v.normal);
                float ndl = saturate(dot(n, normalize(_DR_SunDir.xyz)));
                fixed3 light = _DR_Ambient.rgb + _DR_SunColor.rgb * ndl;
                fixed3 bc = v.color.rgb * _Color.rgb;
                fixed3 c = bc * light + bc * _Glow * 1.5;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.grain=v.uv;o.wp=wp;float d = distance(wp, _WorldSpaceCameraPos);
                float f = saturate((d - _DR_FogRange.x) / max(1.0, _DR_FogRange.y - _DR_FogRange.x));
                c = lerp(c, _DR_FogColor.rgb, f * 0.85);
                o.col = fixed4(c, v.color.a);
                return o;
            }

            float4 _Camp;
            float hash2(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
            float noise2(float2 p){
                float2 b=floor(p),u=frac(p);u=u*u*(3-2*u);
                return lerp(lerp(hash2(b),hash2(b+float2(1,0)),u.x),lerp(hash2(b+float2(0,1)),hash2(b+1),u.x),u.y);
            }
            fixed4 frag (v2f i) : SV_Target {
                if(dot(i.grain,i.grain)>0){
                    float grain=.68*noise2(i.grain*47)+.32*noise2(i.grain*123);
                    return float4(i.col.rgb*(.76+grain*.48),1);
                }
                float2 p=i.wp.xz;
                float farFade=smoothstep(85,680,distance(i.wp,_WorldSpaceCameraPos));
                float n=lerp(.42*noise2(p*.39)+.32*noise2(p*1.6)+.26*noise2(p*7),.32+.36*noise2(p*.043),farFade);
                float edge=i.col.a+(n-.5)*.135;
                if(edge<.5){
                    float wave=noise2(p*float2(.37,1.22)+_Time.y*float2(.29,.51));
                    float3 water=lerp(i.col.rgb,float3(.10,.43,.50),.28);
                    float shallows=smoothstep(.12,.5,edge);
                    water*=1+shallows*.16;
                    water+=float3(.14,.17,.14)*smoothstep(.445,.50,edge)*(.4+.6*wave);
                    return float4(water*(.94+.14*wave)+(.22*pow(wave,6))*(1-farFade),1);
                }
                float r=distance(_Camp.xz,p);
                float soil=saturate(1.3-r*.115+(n-.5)*2)*saturate((i.col.g-i.col.b)*12);
                float3 tint=lerp(float3(1,1,1),float3(1.42,.84,.9),soil);
                return float4(i.col.rgb*tint*(.48+n*1.13),1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
