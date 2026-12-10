Shader "SixSquare/Level Block Reflection"
{
    Properties
    {
        _Color ("Block Color", Color) = (1, 1, 1, 1)
        _Reflectivity ("Specular Reflectivity", Range(0, 1)) = 0.16
        _Roughness ("Reflection Roughness", Range(0, 1)) = 0.24
        _RainbowMode ("Rainbow Color", Range(0, 1)) = 0
        _ShatterProgress ("Shatter Progress", Range(0, 1)) = 0
        _ShatterSeed ("Shatter Seed", Float) = 0
        _CrackColor ("Crack Color", Color) = (0.035, 0.045, 0.07, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        Cull Back

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:vert

        struct Input
        {
            float3 viewDir;
            float3 worldPos;
            float3 localPos;
        };

        fixed4 _Color, _CrackColor;
        half _Reflectivity, _Roughness, _RainbowMode, _ShatterProgress, _ShatterSeed;

        float hash31(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float voronoiEdge(float3 p)
        {
            float3 cell = floor(p);
            float3 local = frac(p) - 0.5;
            float3 id = cell + floor(local * 4.0);
            float edge = min(min(abs(frac(p.x * 4.0) - 0.5), abs(frac(p.y * 4.0) - 0.5)), abs(frac(p.z * 4.0) - 0.5));
            float crackVariation = hash31(id + _ShatterSeed);
            return edge + crackVariation * 0.008;
        }

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.localPos = v.vertex.xyz;
            float3 cell = floor(v.vertex.xyz * 5.0 + _ShatterSeed);
            float3 direction = normalize(float3(hash31(cell), hash31(cell + 7.1), hash31(cell + 13.7)) - 0.5);
            float t = saturate(_ShatterProgress);
            v.vertex.xyz += direction * t * t * 0.85;
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            float rainbow = saturate(_RainbowMode);
            float phase = frac(IN.worldPos.z * 0.16 + IN.worldPos.x * 0.035 + IN.worldPos.y * 0.035);
            float3 spectrum = 0.5 + 0.5 * cos(6.2831853 * (phase + float3(0.0, 0.3333, 0.6667)));
            float3 base = lerp(_Color.rgb, spectrum * 0.8 + 0.2, rainbow);

            float crack = voronoiEdge(IN.localPos * 5.0 + _ShatterSeed);
            float crackMask = 1.0 - smoothstep(0.018, 0.045, crack);
            float dissolveNoise = hash31(floor(IN.localPos * 5.0 + _ShatterSeed));
            float dissolve = saturate(_ShatterProgress * 1.6 - dissolveNoise * 0.65);
            clip(0.5 - dissolve);

            base = lerp(base, _CrackColor.rgb, crackMask * smoothstep(0.01, 0.18, _ShatterProgress));
            o.Albedo = base;
            o.Specular = _Reflectivity.xxx;
            o.Smoothness = 1.0h - _Roughness;
            o.Occlusion = 1.0h;
            o.Alpha = 1.0h;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
