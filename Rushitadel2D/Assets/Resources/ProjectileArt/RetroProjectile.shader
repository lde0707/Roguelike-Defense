Shader "Rushitadel/RetroProjectile"
{
 Properties {
  [PerRendererData] _MainTex("Sprite",2D)="white"{}
  _Dark("Outline",Color)=(.16,.12,.2,1)
  _Middle("Body",Color)=(.8,.4,.5,1)
  _Core("Core",Color)=(1,.9,.65,1)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   Tags {"LightMode"="Universal2D"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   float4 _Dark,_Middle,_Core;float _VisualTime;
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
   struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
   V vert(A a){V o;o.p=TransformObjectToHClip(a.p);o.uv=a.uv;o.c=a.c;return o;}
   half4 frag(V i):SV_Target {
    half4 source=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    float value=dot(source.rgb,float3(.2126,.7152,.0722));
    float3 color=value<.025?_Dark.rgb:value<.20?_Middle.rgb:_Core.rgb;
    color=lerp(color,_Core.rgb,smoothstep(.4,.85,value)*(.04+.04*sin(_VisualTime*4)));
    return half4(color*i.c.rgb,source.a*i.c.a);
   }
   ENDHLSL
  }
 }
}
