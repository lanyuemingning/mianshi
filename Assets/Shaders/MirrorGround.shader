Shader "SixSquare/MirrorGround"
{
    Properties
    {
        _BaseColor ("Water Base Color", Color) = (0.018,0.095,0.14,1)
        _ReflectionTint ("Reflection Tint", Color) = (0.55,0.9,1,1)
        _ReflectionStrength ("Reflection Strength", Range(0,1)) = 0.86
        _FresnelPower ("Fresnel Power", Range(0.5,6)) = 2.1
        _WaveStrength ("Water Distortion", Range(0,0.08)) = 0.014
        _WaveSpeed ("Water Wave Speed", Range(0,2)) = 0.32
        _Gloss ("Water Gloss", Range(0,1)) = 0.8
        _Opacity ("Water Opacity", Range(0.5,1)) = 0.94
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_WaterBackground" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _ReflectionTex;
            sampler2D _WaterBackground;
            fixed4 _BaseColor;
            fixed4 _ReflectionTint;
            half _ReflectionStrength;
            half _FresnelPower;
            half _WaveStrength;
            half _WaveSpeed;
            half _Gloss;
            half _Opacity;
            float4x4 _ReflectionVP;

            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct v2f
            {
                float4 pos:SV_POSITION;
                float4 screenPos:TEXCOORD0;
                float4 reflectionPos:TEXCOORD1;
                float3 worldNormal:TEXCOORD2;
                float3 viewDir:TEXCOORD3;
                float2 uv:TEXCOORD4;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.screenPos = ComputeScreenPos(o.pos);
                o.reflectionPos = mul(_ReflectionVP, float4(worldPos, 1));
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - worldPos;
                o.uv = v.uv * 7.0;
                return o;
            }

            fixed4 frag(v2f i):SV_Target
            {
                float time = _Time.y * _WaveSpeed;
                float2 waveA = float2(sin(i.uv.x * 3.1 + time), cos(i.uv.y * 2.2 - time * 0.8));
                float2 waveB = float2(cos(i.uv.y * 4.2 + time * 1.15), sin(i.uv.x * 2.7 - time * 0.65));
                float2 distortion = (waveA + waveB) * (_WaveStrength * 0.5);

                float2 screenUv = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                fixed3 background = tex2D(_WaterBackground, screenUv + distortion).rgb;
                fixed3 reflection = tex2Dproj(_ReflectionTex, UNITY_PROJ_COORD(i.reflectionPos)).rgb;

                float3 normal = normalize(i.worldNormal);
                float3 viewDir = normalize(i.viewDir);
                float fresnel = pow(1.0 - saturate(dot(normal, viewDir)), _FresnelPower);
                float reflectionAmount = saturate(0.32 + fresnel * 0.68) * _ReflectionStrength;

                fixed3 water = lerp(_BaseColor.rgb, background, 0.18);
                water = lerp(water, reflection * _ReflectionTint.rgb, reflectionAmount);
                water += _ReflectionTint.rgb * pow(fresnel, 3.0) * _Gloss * 0.18;
                return fixed4(saturate(water), _Opacity);
            }
            ENDCG
        }
    }
}
