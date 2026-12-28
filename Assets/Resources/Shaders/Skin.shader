// Skin for the cast: wrap diffuse with a red bleed, pores, and oil where the face shines.
//
// The built-in pipeline has no physically correct subsurface scattering, so this is the cheap
// approximation that reads correctly at game distance: light wraps past the terminator instead
// of stopping dead, the thin parts (ears, nose, lips) pass a red-shifted glow, and the
// specular is tight and broken up by a pore normal so the surface never looks like plastic.
Shader "L7it/Skin"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _PoreMap ("Pores", 2D) = "bump" {}
        _PoreScale ("Pore tiling", Float) = 48
        _PoreStrength ("Pore strength", Range(0,2)) = 0.55
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Base smoothness", Range(0,1)) = 0.32
        _OilGloss ("Oil smoothness", Range(0,1)) = 0.78
        _OilHeight ("Oil band centre (object Y, metres)", Float) = 1.62
        _OilBand ("Oil band width", Float) = 0.10
        _Wrap ("Light wrap", Range(0,1)) = 0.45
        _SSSColor ("Subsurface colour", Color) = (0.95,0.34,0.22,1)
        _SSSStrength ("Subsurface strength", Range(0,2)) = 0.55
        _Thickness ("Thin-ness (ears, nose, lips)", Range(0,1)) = 0.55
        _RimStrength ("Rim", Range(0,1)) = 0.12
        // Floor, not a finish: if the garment geometry ever fails to draw, these bands paint a
        // shirt and trousers onto the body so the cast is never naked in a frame. They are off
        // whenever the real clothes are on screen.
        _ClothColor ("Painted shirt", Color) = (0.10,0.11,0.13,1)
        _PantsColor ("Painted trousers", Color) = (0.13,0.15,0.20,1)
        _PaintAmount ("Painted clothes", Range(0,1)) = 0
        _BodyMinY ("Body min Y", Float) = 0
        _BodySpan ("Body height", Float) = 1.8
        _PantsT ("Pants top (0..1)", Float) = 0.50
        _CollarT ("Collar (0..1)", Float) = 0.79
        _Radius ("Torso radius (normalised)", Float) = 0.09
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 320

        CGPROGRAM
        #pragma surface surf L7itSkin fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _PoreMap;
        fixed4 _Color;
        fixed4 _SSSColor;
        float _PoreScale, _PoreStrength, _Glossiness, _OilGloss;
        float _OilHeight, _OilBand, _Wrap, _SSSStrength, _Thickness, _RimStrength;
        fixed4 _ClothColor, _PantsColor;
        float _PaintAmount, _BodyMinY, _BodySpan, _PantsT, _CollarT, _Radius;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 albedo = tex2D(_MainTex, IN.uv_MainTex) * _Color;

            // Pores: a tiling detail normal over the whole body, strongest on the face. It is
            // what stops a smooth vertex-normal surface reading as vinyl.
            float2 poreUV = IN.worldPos.xz * _PoreScale * 0.01 + IN.worldPos.y * _PoreScale * 0.006;
            fixed3 pores = UnpackNormal(tex2D(_PoreMap, poreUV));
            fixed3 baseN = UnpackNormal(tex2D(_BumpMap, IN.uv_BumpMap));
            // A missing or wrong normal map unpacks to a normal pointing into the surface, and the
            // whole character renders black. The z term is floored so that can never happen.
            float3 n = normalize(float3(baseN.xy + pores.xy * _PoreStrength, max(0.30, baseN.z)));
            o.Normal = n;

            // Oil: the forehead, the bridge of the nose and the lips catch the light. The band is
            // an object-space height window around the head, so it costs no texture.
            float3 local = mul(unity_WorldToObject, float4(IN.worldPos, 1.0)).xyz;

            if (_PaintAmount > 0.001)
            {
                float t = saturate((local.y - _BodyMinY) / max(0.001, _BodySpan));
                float r = length(local.xz) / max(0.001, _BodySpan);
                float grain = 0.86 + 0.28 * saturate(dot(albedo.rgb, float3(0.33, 0.33, 0.33)));
                float shirtBand = smoothstep(_PantsT - 0.02, _PantsT + 0.02, t)
                                * (1.0 - smoothstep(_CollarT - 0.03, _CollarT + 0.02, t));
                float torso = 1.0 - smoothstep(_Radius * 0.82, _Radius * 1.12, r);
                float shirt = saturate(shirtBand * torso);
                float pants = 1.0 - smoothstep(_PantsT - 0.02, _PantsT + 0.01, t);
                albedo.rgb = lerp(albedo.rgb, _PantsColor.rgb * grain, pants * 0.96 * _PaintAmount);
                albedo.rgb = lerp(albedo.rgb, _ClothColor.rgb * grain, shirt * 0.96 * _PaintAmount);
            }
            o.Albedo = albedo.rgb;
            float band = saturate(1.0 - abs(local.y - _OilHeight) / max(0.01, _OilBand));
            float front = saturate(dot(WorldNormalVector(IN, o.Normal), float3(0, 0, 1)));
            o.Gloss = 0.06;
            o.Specular = lerp(_Glossiness, _OilGloss, band * front);
        }

        half4 LightingL7itSkin (SurfaceOutput s, half3 viewDir, UnityGI gi)
        {
            half3 L = gi.light.dir;
            half NdotL = dot(s.Normal, L);

            // wrap diffuse: light bleeds past the terminator the way it does through skin
            half wrap = saturate((NdotL + _Wrap) / (1.0 + _Wrap));
            half3 diffuse = s.Albedo * gi.light.color * wrap;

            // transmission: the thin parts glow red when the light is behind them
            half back = saturate(dot(-s.Normal, L));
            half trans = pow(back, 2.0) * _Thickness;
            diffuse += s.Albedo * _SSSColor.rgb * trans * _SSSStrength * gi.light.color;

            // specular, tight, and broken by the pore normal
            half3 h = normalize(L + viewDir);
            half spec = pow(saturate(dot(s.Normal, h)), exp2(s.Specular * 8.0 + 2.0));
            half3 specular = gi.light.color * spec * s.Gloss;

            half rim = pow(1.0 - saturate(dot(s.Normal, viewDir)), 3.0) * _RimStrength;

            half4 c;
            c.rgb = diffuse + specular + s.Albedo * rim + s.Albedo * gi.indirect.diffuse;
            c.a = 1.0;
            return c;
        }

        inline void LightingL7itSkin_GI (SurfaceOutput s, UnityGIInput data, inout UnityGI gi)
        {
            gi = UnityGlobalIllumination(data, 1.0, s.Normal);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
