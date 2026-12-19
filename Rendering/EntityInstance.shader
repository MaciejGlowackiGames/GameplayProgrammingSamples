Shader "Entity/EntityInstance"
{
    Properties
    {
        _MainTex ("Atlas Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:setup

            #include "UnityCG.cginc"
            
            StructuredBuffer<uint> _InstanceConfig;
            StructuredBuffer<uint2> _InstanceData;
            
            void setup() { }

            sampler2D _MainTex;
            int _MaxTextureIndex;
            float4 _AtlasSize;           // xy = tile size (UV), zw = atlas grid count
            float4 _Palette[32];

            float _ScaleMin;
            float _ScaleMax;
            float _VerticalAnimScale;
            float _SpringAnimScale;
                
            struct appdata {
                float3 positionOS : POSITION;
                float2 uv          : TEXCOORD0;
                uint instanceID    : SV_InstanceID;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
                float4 color : COLOR0;
            };
            // All components are in the range [0…1], including hue.
            float3 rgb2hsv(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));

                float d = q.x - min(q.w, q.y);
                float e = 1.0e-10;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }
            // All components are in the range [0…1], including hue.
            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
            }

            float3 ApplyRotation(float3 p, float rotNorm) {
                float a = rotNorm * 6.2831853;
                float s = sin(a);
                float c = cos(a);
                return float3(
                    p.x * c + p.z * s,
                    p.y,
                    -p.x * s + p.z * c);
            }
            // Bayer matrix 4x4 for dithered transparency
            static const float4x4 _Bayer4 =
            {
                0.0/16.0,  8.0/16.0,  2.0/16.0, 10.0/16.0,
                12.0/16.0, 4.0/16.0, 14.0/16.0, 6.0/16.0,
                3.0/16.0, 11.0/16.0, 1.0/16.0, 9.0/16.0,
                15.0/16.0, 7.0/16.0, 13.0/16.0, 5.0/16.0
            };
            // Takes alpha 0–1 and clips using a Bayer pattern
            void AlphaDither(float alpha, float2 screenPos)
            {
                // Convert to pixel coordinates
                float2 pixel = floor(screenPos);
                int x = fmod(pixel.x, 4);
                int y = fmod(pixel.y, 4);

                float threshold = _Bayer4[y][x];
                clip(alpha - threshold);
            }
            v2f vert(appdata v)
            {
                v2f o;

                uint c = _InstanceConfig[v.instanceID];
                
                uint colIndex  = c & 0xFF;
                float scale    = lerp(_ScaleMin, _ScaleMax, ((c >> 8) & 0xFF) / 255.0) * 2;//scale is passed as radius
                uint texIndex  = (c >> 16) & 0xFFFF;
                texIndex = min(texIndex, (uint)_MaxTextureIndex);

                uint2 d = _InstanceData[v.instanceID];
                
                // unpack
                float posX = (d.x & 0xFFFF) * 0.01;
                float posY = ((d.x >> 16) & 0xFFFF) * 0.01;

                float rot      = (d.y & 0xFF) / 255.0;
                float health   = ((d.y >> 8) & 0xFF) / 255.0;
                float vAnim    = ((d.y >> 16) & 0xFF) / 255.0;
                float sAnim    = ((d.y >> 24) & 0xFF) / 255.0;
                
                // transform vertex
                float3 p = v.positionOS;

                //scale
                p *= scale;

                // spring scale (damage animation)
                p.xz *= 1.0 + sAnim * _SpringAnimScale;;
                
                // vertical offset (attack animation)
                p.z += vAnim * _VerticalAnimScale;

                // rotation
                p = ApplyRotation(p, rot);

                // world add
                p.x += posX;
                p.z += posY;

                p.y = 0.4;

                o.pos = UnityWorldToClipPos(p);

                // UV atlas selection
                float2 tileSize = _AtlasSize.xy;
                uint tileX = texIndex % (uint)_AtlasSize.z;
                uint tileY = ((uint)_AtlasSize.w - 1) - (texIndex / (uint)_AtlasSize.z);
                float2 tileOffset = float2(tileX, tileY) * tileSize;

                o.uv = v.uv * tileSize + tileOffset;
                
                // instance color
                float scalarA = lerp(0.8, 1., health);
                float scalarB = lerp(0.5, 1., health);
                float3 hsvColor = rgb2hsv(_Palette[colIndex].rgb);
                hsvColor.y *= scalarA;
                hsvColor.z *= scalarB;

                o.color = float4(hsv2rgb(hsvColor).rgb, scalarB);
                
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                clip(tex.a - 0.1);
                // Dither transparency
                AlphaDither(i.color.a, i.pos.xy);
                return tex * i.color;
            }
            ENDHLSL
        }
    }
}
