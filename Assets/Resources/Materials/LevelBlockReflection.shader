Shader "SixSquare/Level Block Reflection"
{
    Properties
    {
        _Color ("Block Color", Color) = (1, 1, 1, 1)
        _Reflectivity ("Specular Reflectivity", Range(0, 1)) = 0.16
        _Roughness ("Reflection Roughness", Range(0, 1)) = 0.24
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular fullforwardshadows addshadow

        struct Input
        {
            float3 viewDir;
        };

        fixed4 _Color;
        half _Reflectivity;
        half _Roughness;

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            o.Albedo = _Color.rgb;
            // Neutral specular keeps the sky visible on black blocks as well.
            o.Specular = _Reflectivity.xxx;
            o.Smoothness = 1.0h - _Roughness;
            o.Occlusion = 1.0h;
            o.Alpha = 1.0h;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
