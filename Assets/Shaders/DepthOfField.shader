Shader "Hidden/SixSquare/DepthOfField"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _CameraDepthTexture;
            float4 _MainTex_TexelSize;
            float _FocusDistance;
            float _FocusRange;
            float _BlurStrength;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv));
                float coc = saturate(abs(depth - _FocusDistance) / max(0.1, _FocusRange));
                float radius = coc * _BlurStrength;
                float2 stepUv = _MainTex_TexelSize.xy * radius;
                fixed4 color = tex2D(_MainTex, i.uv) * 0.25;
                color += tex2D(_MainTex, i.uv + float2(stepUv.x, 0)) * 0.125;
                color += tex2D(_MainTex, i.uv - float2(stepUv.x, 0)) * 0.125;
                color += tex2D(_MainTex, i.uv + float2(0, stepUv.y)) * 0.125;
                color += tex2D(_MainTex, i.uv - float2(0, stepUv.y)) * 0.125;
                color += tex2D(_MainTex, i.uv + stepUv) * 0.0625;
                color += tex2D(_MainTex, i.uv - stepUv) * 0.0625;
                return lerp(tex2D(_MainTex, i.uv), color, coc);
            }
            ENDCG
        }
    }
}
