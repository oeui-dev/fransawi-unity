// Paints a t-shirt, trousers and a cap onto the CC0 base body without touching its texture.
// Bands are set at runtime from the skinned mesh bounds, in object space, so they follow the skin.
Shader "L7it/CharCloth"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _ClothColor ("Shirt colour", Color) = (0.07, 0.075, 0.09, 1)
        _PantsColor ("Trousers colour", Color) = (0.16, 0.17, 0.21, 1)
        _CapColor ("Cap colour", Color) = (0.40, 0.06, 0.06, 1)
        _SkinTint ("Skin tint", Color) = (1,1,1,1)
        _CapAmount ("Painted cap", Range(0,1)) = 1
        _PantsY ("Pants top Y", Float) = 0.92
        _CollarY ("Collar Y", Float) = 1.46
        _CapY ("Cap Y", Float) = 1.70
        _Radius ("Torso radius", Float) = 0.24
        _Glossiness ("Smoothness", Range(0,1)) = 0.18
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _Wear ("Cloth grain", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _ClothColor;
        fixed4 _PantsColor;
        fixed4 _CapColor;
        fixed4 _SkinTint;
        float _CapAmount;
        float _PantsY, _CollarY, _CapY, _Radius, _Glossiness, _Metallic, _Wear;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
            float3 lp = mul(unity_WorldToObject, float4(IN.worldPos, 1.0)).xyz;
            float r = length(lp.xz);

            float grain = 0.85 + 0.3 * saturate(dot(c.rgb, float3(0.33, 0.33, 0.33)));

            // shirt: between the trousers line and the collar, inside the torso radius
            float shirtBand = smoothstep(_PantsY - 0.04, _PantsY + 0.03, lp.y) * (1.0 - smoothstep(_CollarY - 0.05, _CollarY + 0.04, lp.y));
            float torso = 1.0 - smoothstep(_Radius * 0.82, _Radius * 1.12, r);
            float shirt = saturate(shirtBand * torso);

            // trousers
            float pants = 1.0 - smoothstep(_PantsY - 0.04, _PantsY + 0.02, lp.y);

            // cap over the top of the head
            float cap = smoothstep(_CapY - 0.03, _CapY + 0.02, lp.y);

            float3 col = c.rgb * _SkinTint.rgb;
            col = lerp(col, _PantsColor.rgb * grain, pants * 0.96);
            col = lerp(col, _ClothColor.rgb * grain, shirt * 0.96);
            col = lerp(col, _CapColor.rgb * grain, cap * 0.97 * _CapAmount);

            o.Albedo = col;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    Fallback "Standard"
}
