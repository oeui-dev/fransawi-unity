// Role 02 - contact occlusion. The street is boxes on a flat road, and without this nothing sits on
// anything: no dark line where a wall meets the pavement, no weight under a crate, no crease in a
// doorway. Depth only, half resolution, six samples, and a tangent-plane test so a road seen at a
// grazing angle does not go bandy.
Shader "L7it/CineAO"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _CameraDepthTexture_TexelSize;

            float _Radius;       // metres
            float _ContactRadius; // metres, tight: the dark line where a thing meets the ground
            float _Contact;
            float _Bias;         // metres
            float _Strength;
            float _TanHalfFov;
            float _Aspect;
            float _FadeStart;
            float _FadeEnd;

            float3 ViewPos(float2 uv)
            {
                float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                float2 ndc = uv * 2.0 - 1.0;
                return float3(ndc.x * _TanHalfFov * _Aspect * d, ndc.y * _TanHalfFov * d, d);
            }

            half4 frag (v2f_img i) : SV_Target
            {
                float3 p = ViewPos(i.uv);
                float fade = saturate(1.0 - (p.z - _FadeStart) / max(1.0, _FadeEnd - _FadeStart));
                if (fade <= 0.0) return half4(1, 1, 1, 1);

                // the surface's own plane, from the depth buffer
                float3 n = normalize(cross(ddx(p), ddy(p)));
                if (dot(n, normalize(-p)) < 0.0) n = -n;

                // a metre, in screen units at this depth
                float rad = _Radius / max(0.4, p.z);
                float radNear = _ContactRadius / max(0.4, p.z);
                float occ = 0.0;
                float occNear = 0.0;

                [unroll]
                for (int k = 0; k < 6; k++)
                {
                    float a = (float)k * 1.0471976;
                    float2 dir = float2(cos(a), sin(a));
                    float3 sp = ViewPos(i.uv + dir * rad);
                    float3 d = sp - p;
                    float dist = length(d);
                    float range = saturate(1.0 - dist / max(0.1, _Radius * 4.0));
                    float plane = dot(d, n);                       // negative: behind the surface
                    occ += saturate((-plane - _Bias) / max(0.001, _Bias * 4.0)) * range * step(0.02, dist);

                    float3 sp2 = ViewPos(i.uv + dir * radNear);
                    float3 d2 = sp2 - p;
                    float dist2 = length(d2);
                    float plane2 = dot(d2, n);
                    occNear += saturate((-plane2 - _Bias) / max(0.001, _Bias * 4.0)) * saturate(1.0 - dist2 / max(0.1, _ContactRadius * 4.0)) * step(0.02, dist2);
                }

                float ao = saturate(1.0 - (occ / 6.0) * _Strength) * saturate(1.0 - (occNear / 6.0) * _Contact);
                ao = lerp(1.0, ao, fade);
                return half4(ao, ao, ao, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
