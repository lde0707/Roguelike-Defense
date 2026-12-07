Shader "Rushitadel/HostileOutline"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} }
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
   float4 _SpriteRect;
   struct A{float3 p:POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
   struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
   V vert(A a){V o;o.p=TransformObjectToHClip(a.p);o.uv=a.uv;o.c=a.c;return o;}
   float alphaAt(float2 uv){float inside=step(_SpriteRect.x,uv.x)*step(_SpriteRect.y,uv.y)*step(uv.x,_SpriteRect.z)*step(uv.y,_SpriteRect.w);return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,clamp(uv,_SpriteRect.xy,_SpriteRect.zw)).a*inside;}
   half4 frag(V i):SV_Target {
    float a=alphaAt(i.uv);
    // ~1.3 screen pixels, constant across differently sized/rotated projectiles.
    float2 dx=ddx(i.uv)*1.3,dy=ddy(i.uv)*1.3;
    float near=min(min(alphaAt(i.uv+dx),alphaAt(i.uv-dx)),min(alphaAt(i.uv+dy),alphaAt(i.uv-dy)));
    near=min(near,min(min(alphaAt(i.uv+(dx+dy)*.707),alphaAt(i.uv-(dx+dy)*.707)),min(alphaAt(i.uv+(dx-dy)*.707),alphaAt(i.uv-(dx-dy)*.707))));
    float rim=saturate((a-near)*2);
    return half4(.96,.91,.72,rim*a*i.c.a);
   }
   ENDHLSL
  }
 }
}
