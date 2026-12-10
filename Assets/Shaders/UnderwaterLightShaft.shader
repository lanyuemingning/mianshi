Shader "SixSquare/Underwater Light Shaft"
{
    Properties
    {
        _Color ("Shaft Color", Color) = (0.35, 0.96, 0.85, 0.22)
        _EdgeSoftness ("Horizontal Softness", Range(0.5, 6)) = 2.4
        _VerticalFade ("Vertical Fade", Range(0.5, 6)) = 1.6
        _PulseSpeed ("Pulse Speed", Float) = 0.65
        _PulseAmount ("Pulse Amount", Range(0, 0.4)) = 0.12
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _EdgeSoftness;
            float _VerticalFade;
            float _PulseSpeed;
            float _PulseAmount;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                float worldZ : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(_WorldSpaceCameraPos - worldPos.xyz);
                o.worldZ = worldPos.z;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float horiz = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                horiz = pow(saturate(horiz), _EdgeSoftness);

                // Stronger near top of shaft (water surface), fading cleanly toward bottom and top edge.
                float bottomFade = pow(saturate(i.uv.y), _VerticalFade);
                float topFade = smoothstep(1.0, 0.84, i.uv.y);
                float vertical = bottomFade * topFade;

                float ndotv = abs(dot(normalize(i.worldNormal), normalize(i.viewDir)));
                float angleFade = smoothstep(0.05, 0.55, ndotv);

                float shimmer = 1.0 + sin(_Time.y * _PulseSpeed + i.worldZ * 0.08) * _PulseAmount;
                float alpha = _Color.a * horiz * vertical * angleFade * shimmer;
                return fixed4(_Color.rgb * shimmer, saturate(alpha));
            }
            ENDCG
        }
    }
    FallBack Off
}
