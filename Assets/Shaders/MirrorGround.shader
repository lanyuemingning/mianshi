Shader "SixSquare/MirrorGround"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.04,0.12,0.16,1)
        _ReflectionStrength ("Reflection Strength", Range(0,1)) = 0.35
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
            struct v2f { float4 pos:SV_POSITION; float3 worldNormal:TEXCOORD0; float3 viewDir:TEXCOORD1; };
            fixed4 _BaseColor; half _ReflectionStrength; half _FresnelPower;
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); float3 w=mul(unity_ObjectToWorld,v.vertex).xyz; o.worldNormal=UnityObjectToWorldNormal(v.normal); o.viewDir=_WorldSpaceCameraPos-w; return o; }
            fixed4 frag(v2f i):SV_Target { float fres=pow(1-saturate(dot(normalize(i.worldNormal),normalize(i.viewDir))),_FresnelPower); fixed3 col=_BaseColor.rgb + fres*_ReflectionStrength*fixed3(.18,.65,.75); return fixed4(col,1); }
            ENDCG
        }
    }
}
