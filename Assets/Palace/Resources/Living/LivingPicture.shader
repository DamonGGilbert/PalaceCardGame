// A picture that moves by itself: light passes over its raised parts, its glowing parts breathe, round parts turn and little things drift by.
// Pictures are drawn in Blender (Art-Source/Blender) and what each one does is listed in LivingLooks.cs.
Shader "Palace/Living Picture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _Relief ("Facing (RG), shine (B), height (A)", 2D) = "linearGrey" {}
        [NoScaleOffset] _Light ("Light given off", 2D) = "black" {}
        [NoScaleOffset] _Bits ("Drifting bits (4 x 4)", 2D) = "black" {}

        _Shape ("Width / height", Float) = 1
        _Window ("Border left still: x, y, corner; bits go behind things this high", Vector) = (0,0,0,2)
        _Sheen ("Sheen: strength, passes a second, sharpness, round a ring", Vector) = (0,0,1,0)
        _SheenColour ("Sheen colour", Color) = (1,1,1,1)
        _Glow ("Glow: strength, speed, kind, ripples", Vector) = (0,0,0,0)
        _Warp ("Warp: amount, scale, flow x, flow y", Vector) = (0,0,0,0)
        _WarpWhere ("Warp: from height, to height, only what glows", Vector) = (0,0,0,0)
        _SpinA ("Turning part: x, y, radius, turns a second", Vector) = (0,0,0,0)
        _SpinB ("Turning part 2", Vector) = (0,0,0,0)
        _SpinC ("Turning part 3", Vector) = (0,0,0,0)
        _BitsA ("Bits: which, across, size, how many", Vector) = (0,0,0,0)
        _BitsFlow ("Bits: drift x, drift y, sway, spin", Vector) = (0,0,0,0)
        _BitsColour ("Bits colour (alpha: twinkle)", Color) = (1,1,1,0)
        _BitsColourB ("Bits second colour (alpha: gives off light)", Color) = (1,1,1,0)
        _Sway ("How far raised parts lean", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 more : TEXCOORD1; // x: this picture's own place in the loop
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float3 uv : TEXCOORD0;
                float4 mask : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex, _Relief, _Light, _Bits;
            fixed4 _Color, _TextureSampleAdd;
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;
            float _Shape, _Sway, _LivingMoves;
            float4 _Window, _Sheen, _Glow, _Warp, _WarpWhere, _SpinA, _SpinB, _SpinC, _BitsA, _BitsFlow;
            float4 _SheenColour, _BitsColour, _BitsColourB;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                float2 pixel = o.vertex.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                o.mask = float4(v.vertex.xy * 2 - rect.xy - rect.zw, 0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixel)));
                o.uv = float3(v.uv, v.more.x);
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace()) v.color.rgb = UIGammaToLinear(v.color.rgb);
                o.color = v.color * _Color;
                return o;
            }

            float2 Turn(float2 p, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            float3 Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            // Turns whatever is inside one round part.
            float2 Spin(float2 p, float4 part, float t, inout float turned)
            {
                float2 q = p - part.xy;
                float a = dot(q, q) < part.z * part.z ? t * part.w * 6.2831853 : 0;
                turned += a;
                return part.xy + Turn(q, a);
            }

            // Patches that each keep their own time and melt into their neighbours.
            float Patches(float2 p, float s)
            {
                float2 id = floor(p), f = p - id;
                f = f * f * (3 - 2 * f);
                float4 a = sin(s + 6.2831853 * float4(Hash(id).x, Hash(id + float2(1, 0)).x, Hash(id + float2(0, 1)).x, Hash(id + 1).x));
                return lerp(lerp(a.x, a.y, f.x), lerp(a.z, a.w, f.x), f.y);
            }

            // How bright the glowing parts are just now, round about -1 to 1.
            float Beat(float2 p, float t)
            {
                float s = t * _Glow.y;
                if (_Glow.z < 0.5) return 0.6 * sin(s);                                                    // breathes
                if (_Glow.z < 1.5) return 0.45 * sin(s * 2.3) * sin(s * 1.3 + 1) + 0.35 * sin(s * 5.1 + 2); // flickers
                if (_Glow.z < 2.5) return 0.7 * sin(length(p) * _Glow.w - s);                              // spreads outwards
                if (_Glow.z < 3.5) return 0.7 * sin(p.y * _Glow.w - s + 0.8 * sin(p.x * 5));               // climbs
                if (_Glow.z < 4.5)                                                                         // lightning
                {
                    float f = frac(s);
                    return max(exp(-f * 34), 0.8 * exp(-abs(f - 0.13) * 40)) * 1.9 - 0.45;
                }
                return 0.9 * Patches(p * _Glow.w, s);                                                       // each on its own
            }

            fixed4 Bits(float2 p, float t, float layer)
            {
                float2 g = p * _BitsA.y * (1 + 0.55 * layer) - _BitsFlow.xy * t * (1 - 0.3 * layer) + layer * 17.37;
                float2 id = floor(g);
                float3 r = Hash(id + layer * 31.7 + 100);
                float3 r2 = Hash(id.yx + 57.3 - layer * 9.1);
                float size = _BitsA.z * (0.62 + 0.38 * r.x), room = 0.5 - size * 0.5;
                float2 f = g - id - 0.5 - (r.yz * 2 - 1) * room * 0.55;
                f.x -= sin(t * (0.9 + r.x) + r.y * 6.28) * min(_BitsFlow.z, room * 0.45);
                if (_BitsFlow.w > 0) f = Turn(f, r2.x * 6.28 + t * _BitsFlow.w * (r2.y * 2 - 1));
                float2 q = f / size + 0.5;
                float on = step(r2.z, _BitsA.w) * step(abs(q.x - 0.5), 0.49) * step(abs(q.y - 0.5), 0.49);
                float2 cell = float2(fmod(_BitsA.x, 4), 3 - floor(_BitsA.x / 4 + 0.01));
                float4 s = tex2Dlod(_Bits, float4((cell + saturate(q)) * 0.25, 0, 0));
                float twinkle = 0.5 + 0.5 * sin(t * (1.4 + 2 * r.x) + r.z * 6.28);
                s.rgb *= lerp(_BitsColour.rgb, _BitsColourB.rgb, r2.y);
                s.a *= on * lerp(1, twinkle * twinkle, _BitsColour.a) * (1 - 0.3 * layer);
                return s;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = (_Time.y + i.uv.z * 40) * _LivingMoves;
                float2 shape = float2(_Shape, 1);
                float2 p = (i.uv.xy - 0.5) * shape; // from the middle, in picture heights

                float2 edge = abs(p) - shape * 0.5 + _Window.xy + _Window.z;
                float inside = saturate((_Window.z - length(max(edge, 0)) - min(max(edge.x, edge.y), 0)) * 60);

                float4 map = tex2D(_Relief, i.uv.xy);
                p += (map.a - 0.4) * _Sway * float2(sin(t * 0.9), cos(t * 0.7)) * inside;

                if (_Warp.x > 0)
                {
                    float3 lit = tex2D(_Light, i.uv.xy).rgb;
                    float where = lerp(smoothstep(_WarpWhere.x, _WarpWhere.y, map.a), saturate(max(lit.r, max(lit.g, lit.b)) * 1.6), _WarpWhere.z) * inside;
                    float2 q = p * _Warp.y, flow = _Warp.zw * t;
                    p.x += (sin(q.y - flow.y) + 0.5 * sin(2.1 * q.y + 1.3 * q.x - 1.7 * flow.y + 1.3)) * _Warp.x * where;
                    p.y += (0.6 * cos(q.x - flow.x) + 0.4 * sin(1.9 * q.x + 1.1 * q.y - 1.4 * flow.x)) * _Warp.x * where;
                }

                float turned = 0;
                p = Spin(p, _SpinA, t, turned);
                p = Spin(p, _SpinB, t, turned);
                p = Spin(p, _SpinC, t, turned);

                float2 uv = p / shape + 0.5;
                float2 dx = ddx(i.uv.xy) * 0.75, dy = ddy(i.uv.xy) * 0.75; // taken before anything moves, or turning parts would show a seam
                fixed4 col = tex2Dgrad(_MainTex, uv, dx, dy) + _TextureSampleAdd;
                map = tex2Dgrad(_Relief, uv, dx, dy);
                float4 light = tex2Dgrad(_Light, uv, dx, dy);

                // A strip of light passing over: raised parts catch it early or late, so it breaks up like a real reflection
                float2 n = Turn(map.rg * 2 - 1, -turned);
                float2 o = (i.uv.xy - 0.5) * shape;
                float at = frac(t * _Sheen.y), d;
                if (_Sheen.w > 0.5)
                {
                    float2 out_ = normalize(o + 1e-5);
                    d = frac(atan2(o.x, o.y) / 6.2831853 + dot(n, float2(out_.y, -out_.x)) * 0.10 - at + 0.5) - 0.5;
                    d = min(abs(d), abs(abs(d) - 0.5) + 0.12);
                }
                else d = dot(o, float2(0.80, 0.60)) + dot(n, float2(0.80, 0.60)) * 0.42 - (at * 2.4 - 1.2) * (0.5 + 0.4 * _Shape);
                float band = exp(-d * d * _Sheen.z) + 0.35 * exp(-d * d * _Sheen.z * 0.12);
                float shine = band * _Sheen.x * (0.10 + 0.90 * map.b);
                col.rgb += (col.rgb * 1.5 + 0.10) * _SheenColour.rgb * shine;

                float3 rgb = col.rgb * col.a;
                rgb = max(0, rgb + light.rgb * light.a * Beat(o, t) * _Glow.x);

                if (_BitsA.w > 0)
                {
                    float under = inside * (1 - smoothstep(_Window.w - 0.05, _Window.w + 0.05, map.a));
                    for (int k = 1; k >= 0; k--)
                    {
                        fixed4 b = Bits(o, t, k);
                        b.a *= under;
                        rgb = rgb * (1 - b.a * (1 - _BitsColourB.a)) + b.rgb * b.a;
                    }
                }

                fixed4 c = fixed4(rgb * i.color.rgb, col.a) * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(i.mask.xy)) * i.mask.zw);
                c *= m.x * m.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
