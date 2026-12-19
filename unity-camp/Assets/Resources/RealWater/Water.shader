Shader "FarHorizon/Water"
{
    Properties
    {
        _Color ("Water tint", Color) = (0.12,0.26,0.27,1)
        _Ripple ("Water ripple normal", 2D) = "bump" {}
        _RippleStrength ("Ripple strength", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _Ripple;
        fixed4 _Color;
        half _RippleStrength;
        struct Input { float2 uv_Ripple; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_Ripple;
            half3 a = UnpackNormal(tex2D(_Ripple, uv + float2(0, _Time.y * 0.018)));
            half3 b = UnpackNormal(tex2D(_Ripple, uv * 1.7 + float2(_Time.y * 0.008, -_Time.y * 0.011)));
            o.Normal = normalize(half3((a.xy + b.xy) * _RippleStrength, 2));
            o.Albedo = _Color.rgb;
            o.Metallic = 0;
            o.Smoothness = 0.82;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
