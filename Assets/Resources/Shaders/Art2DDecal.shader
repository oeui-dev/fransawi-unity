// Marks on a wall: pasted paper, sprayed tag, painted word. Unlit with an ambient term so
// paint sits in the wall's light instead of glowing at dusk, and clipped so a texture with
// no alpha at all cannot show its transparent pixels as a black box.
Shader "Art2D/Decal"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.03
        _AmbientFloor ("Ambient floor", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        LOD 100
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wn : TEXCOORD1; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Cutoff;
            float _AmbientFloor;
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                clip(c.a - _Cutoff);
                fixed3 amb = ShadeSH9(float4(normalize(i.wn), 1.0));
                c.rgb *= lerp(_AmbientFloor, 1.0, saturate(dot(amb, fixed3(0.33,0.33,0.34)) * 1.6));
                return c;
            }
            ENDCG
        }
    }
    Fallback "Unlit/Transparent"
}
