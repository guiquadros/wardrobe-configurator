Shader "Formify/Procedural Wood"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _LightWood ("Light grain", Color) = (0.78, 0.59, 0.39, 1)
        _DarkWood ("Dark grain", Color) = (0.36, 0.24, 0.15, 1)
        _GrainScale ("Grain scale", Range(2, 20)) = 8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            fixed4 _LightWood;
            fixed4 _DarkWood;
            float _GrainScale;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPosition : TEXCOORD2;
                float4 vertex : SV_POSITION;
            };

            float hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float noise2d(float2 p)
            {
                float2 cell = floor(p);
                float2 local = frac(p);
                local = local * local * (3.0 - 2.0 * local);
                float bottom = lerp(hash21(cell), hash21(cell + float2(1.0, 0.0)), local.x);
                float top = lerp(hash21(cell + float2(0.0, 1.0)), hash21(cell + float2(1.0, 1.0)), local.x);
                return lerp(bottom, top, local.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 grainUv = i.uv * float2(_GrainScale, _GrainScale * 0.22);
                float warp = noise2d(grainUv * 2.0) * 0.16;
                float bandSignal = sin((grainUv.x + warp + noise2d(grainUv * 0.55) * 0.09) * 15.0);
                // A restrained colour shift reads as timber at product-view distance;
                // a hard threshold produces a distracting zebra pattern.
                float pores = noise2d(grainUv * 22.0) - 0.5;
                float grain = saturate(0.66 + bandSignal * 0.14 + pores * 0.08);
                float3 wood = lerp(_DarkWood.rgb, _LightWood.rgb, grain) * _Color.rgb;
                float3 normal = normalize(i.worldNormal);
                float3 lightDirection = normalize(UnityWorldSpaceLightDir(i.worldPosition));
                float direct = saturate(dot(normal, lightDirection));
                // SH harmonics can return a negative lobe for side-facing normals.
                // Clamp it before applying the timber colour so a lit side never turns black.
                float3 ambient = max(ShadeSH9(float4(normal, 1.0)), 0.0);
                float3 lighting = ambient + _LightColor0.rgb * (0.16 + direct * 0.84);
                return fixed4(wood * lighting, 1.0);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
