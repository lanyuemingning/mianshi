Shader "SixSquare/MirrorGround"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.04,0.12,0.16,1)
        _ReflectionTex ("Reflection", 2D) = "black" {}
        _ReflectionStrength ("Reflection Strength", Range(0,1)) = 0.55
        _FresnelPower ("Fresnel Power", Range(0.5,5)) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct v2f
            {
                float4 pos:SV_POSITION;
                float3 worldNormal:TEXCOORD0;
                float3 viewDir:TEXCOORD1;
                float4 reflectionPos:TEXCOORD2;
            };

            sampler2D _ReflectionTex;
            float4x4 _ReflectionVP;
            fixed4 _BaseColor;
            half _ReflectionStrength;
            half _FresnelPower;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - worldPos;
                o.reflectionPos = mul(_ReflectionVP, float4(worldPos, 1));
                return o;
            }

            fixed4 frag(v2f i):SV_Target
            {
                float fresnel = pow(1 - saturate(dot(normalize(i.worldNormal), normalize(i.viewDir))), _FresnelPower);
                fixed3 reflection = tex2Dproj(_ReflectionTex, UNITY_PROJ_COORD(i.reflectionPos)).rgb;
                fixed3 base = _BaseColor.rgb;
                // 反射纹理无效或尚未生成时保留底色，避免整块地面变黑/灰。
                fixed3 color = base + reflection * (_ReflectionStrength * (0.25 + fresnel * 0.75));
                color = max(color, base * 0.55);
                return fixed4(saturate(color), 1);
            }
            ENDCG
        }
    }
}
