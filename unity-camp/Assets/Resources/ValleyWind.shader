Shader "DalnyRubezh/ValleyWind" {
 Properties {
    _MainTex("Valley",2D)="white"{}
    _Regions("Regions",2D)="black"{}
    _Noise("Noise",2D)="gray"{}
 }
 SubShader {
  Pass {
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex, _Regions, _Noise;
   float _Seconds;
   float grain(float2 p){return tex2D(_Noise,p/256).r;}
   fixed4 frag(v2f_img i):SV_Target {
      float2 uv=i.uv;
      float4 mask=tex2D(_Regions,uv);
      float2 p=float2(uv.x,1-uv.y)*1920-float2(0,420);
      float t=_Seconds;
      float3 col=tex2D(_MainTex,uv).rgb;
      if(mask.a>0){
          float2 m=p*float2(.007,.021)-float2(.147,.017)*t;
          float cloud=.55*grain(m)+.29*grain(m*2.7+float2(.22*t,0))+.16*grain(m*6);
          float fog=mask.a*smoothstep(.22,.83,cloud)*.16;
          col=lerp(col,float3(.96,.922,.87),fog);
      }
      return fixed4(col,1);
   }
   ENDCG
  }
 }
}