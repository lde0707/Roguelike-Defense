Shader "Rushitadel/PressureCliffBlend"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _Width("World width",Float)=10.8 }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { Tags {"LightMode"="Universal2D"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);float4 _MainTex_TexelSize;float _Width;
 struct A {float3 p:POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
 V vert(A a){V o;o.p=TransformObjectToHClip(a.p);o.uv=a.uv;o.c=a.c;return o;}
 half4 frag(V i):SV_Target
 {
   // Mirror the middle repeat: matching edge pixels at both joins, at the same animation frame.
   float repeat=i.uv.x*3;
   float u=1-abs(frac(repeat*.5)*2-1);
   // Exclude the painted side outline so it cannot become a vertical internal seam.
   u=lerp(_MainTex_TexelSize.x*4.5,1-_MainTex_TexelSize.x*4.5,u);
   float edge=min(i.uv.x,1-i.uv.x)*_Width;
   // Fixed local pixel steps keep the end caps attached to the strip as the camera advances.
   float pixelEdge=floor(max(0,edge)*64)/64;
   float cap=.16+.84*smoothstep(0,.55,pixelEdge);
   float v=i.uv.y/cap;
   float2 uv=clamp(float2(u,v),_MainTex_TexelSize.xy*.5,1-_MainTex_TexelSize.xy*.5);
   half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv)*i.c;
   c.a*=step(v,1)*smoothstep(0,.065,pixelEdge);
   return c;
 }
 ENDHLSL
 } }
}
