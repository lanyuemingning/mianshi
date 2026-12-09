Shader "Hidden/SixSquare/RunnerDepthOfField"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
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
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            // Eye-space focus distance, sharp half-width, inverse falloff, pixel radius.
            float4 _FocusParams;

            float EyeDepth(float2 colorUV)
            {
                float2 uv = colorUV;
                #if UNITY_UV_STARTS_AT_TOP
                    if (_MainTex_TexelSize.y < 0) uv.y = 1.0 - uv.y;
                #endif
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv);
                if (unity_OrthoParams.w < 0.5) return LinearEyeDepth(raw);
                #if defined(UNITY_REVERSED_Z)
                    raw = 1.0 - raw;
                #endif
                return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
            }

            half4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                half4 center = tex2D(_MainTex, uv);
                float depth = EyeDepth(uv);
                float defocus = saturate((abs(depth - _FocusParams.x) - _FocusParams.y) * _FocusParams.z);
                float radius = defocus * _FocusParams.w;
                UNITY_BRANCH if (radius < 0.15) return center;

                // Two interleaved rings sample a small disk in a single pass.
                static const float2 disk[8] = {
                    float2(0.46, 0.19), float2(-0.19, 0.46), float2(-0.46, -0.19), float2(0.19, -0.46),
                    float2(0.38, 0.92), float2(-0.92, 0.38), float2(-0.38, -0.92), float2(0.92, -0.38)
                };
                float2 texel = abs(_MainTex_TexelSize.xy);
                float2 stepUV = radius * texel;
                half3 sum = center.rgb;
                half weights = 1.0h;
                float tolerance = max(0.18, depth * 0.035);
                [unroll] for (int n = 0; n < 8; n++)
                {
                    float2 tap = clamp(uv + disk[n] * stepUV, texel * 0.5, 1.0 - texel * 0.5);
                    float difference = abs(EyeDepth(tap) - depth);
                    half weight = 1.0 - smoothstep(tolerance, 2.0 * tolerance, difference);
                    sum += tex2D(_MainTex, tap).rgb * weight;
                    weights += weight;
                }
                return half4(sum / weights, center.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
