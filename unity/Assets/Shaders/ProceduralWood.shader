Shader "Formify/Procedural Wood"
{
    Properties
    {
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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _LightWood;
            fixed4 _DarkWood;
            float _GrainScale;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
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
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 grainUv = i.uv * float2(_GrainScale, _GrainScale * 0.22);
                float warp = noise2d(grainUv * 2.0) * 0.16;
                float bands = sin((grainUv.x + warp + noise2d(grainUv * 0.55) * 0.09) * 52.0);
                bands = smoothstep(-0.15, 0.82, bands + noise2d(grainUv * 4.0) * 0.3);
                float pores = noise2d(grainUv * 22.0) * 0.08;
                float grain = saturate(bands + pores);
                return lerp(_DarkWood, _LightWood, grain);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
