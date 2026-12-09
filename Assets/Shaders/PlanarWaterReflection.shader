Shader "Custom/PlanarWaterReflection"
{
    Properties
    {
        _WaterColor ("Water Tint", Color) = (0.10,0.26,0.32,1)
        _ReflectionStrength ("Reflection Strength", Range(0,1)) = 0.82
        _Clarity ("Reflection Clarity", Range(0,1)) = 0.95
        _RippleStrength ("Ripple UV Amplitude", Range(0,0.02)) = 0.0015
        _RippleScale ("Ripple Frequency", Float) = 1.5
        _RippleSpeed ("Ripple Speed", Float) = 0.8
        [HideInInspector][PerRendererData] _ReflectionTex ("Planar Reflection", 2D) = "black" {}
        [HideInInspector][PerRendererData] _ReflectionReady ("Reflection Ready", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _ReflectionTex;
            half4 _WaterColor;
            float _ReflectionStrength, _Clarity, _RippleStrength, _RippleScale, _RippleSpeed, _ReflectionReady;
            struct v2f { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; float2 plane : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                o.plane = v.vertex.xz * float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m02_m12_m22));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.plane * _RippleScale;
                float t = _Time.y * _RippleSpeed;
                float2 wave = sin(float2(dot(p,float2(0.8,0.6))+t, dot(p,float2(-0.4,1.1))-t*0.7));
                float2 uv = saturate(i.screen.xy / i.screen.w + wave * _RippleStrength);
                half3 reflection = tex2Dlod(_ReflectionTex, float4(uv,0,(1-saturate(_Clarity))*5)).rgb;
                return half4(lerp(_WaterColor.rgb, reflection, saturate(_ReflectionStrength * _ReflectionReady)),1);
            }
            ENDCG
        }
    }
    FallBack Off
}
