Shader "Rushitadel/HitSilhouette"
{
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   sampler2D _MainTex;float _CoreDisc,_CompactTurret;
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   fixed4 frag(v2f i):SV_Target{if(_CompactTurret>.5){i.uv=(floor(i.uv*18)+.5)/18;if(i.uv.y>.45)i.uv.y=.45+(i.uv.y-.45)/.75;if(i.uv.y>=1)return 0;}fixed a=_CoreDisc>.5?(length((floor(i.uv*24)+.5)/24-.5)<=.5?1:0):tex2D(_MainTex,i.uv).a;return fixed4(i.color.rgb,a*i.color.a);}
   ENDCG
  }
 }
}
