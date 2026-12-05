Shader "Yonkers/VertexColor"
{
    Properties
    {
        _FogOn ("Fog", Float) = 0
        _FogMap ("Fog Map", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 100
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _FogMap;
            float _FogOn;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float ndl = saturate(dot(n, _WorldSpaceLightPos0.xyz));
                float wrap = ndl * 0.72 + 0.28;
                float3 light = UNITY_LIGHTMODEL_AMBIENT.xyz + _LightColor0.rgb * wrap;
                float speckle = frac(sin(dot(i.worldPos.xz, float2(12.9898, 78.233))) * 43758.5453);
                float3 albedo = i.color.rgb * (0.9 + speckle * 0.18);
                float up = saturate(n.y);
                albedo *= light;
                albedo += float3(0.16, 0.07, 0.02) * up * i.color.r;
                if (_FogOn > 0.5)
                {
                    float2 uv = i.worldPos.xz / float2(56.0, 68.0);
                    float shade = tex2D(_FogMap, uv).r;
                    if (shade < 0.12)
                        albedo = float3(0.015, 0.01, 0.025);
                    else
                        albedo = lerp(albedo * float3(0.42, 0.36, 0.32), albedo, smoothstep(0.35, 0.92, shade));
                }
                fixed4 col = fixed4(albedo, 1);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
