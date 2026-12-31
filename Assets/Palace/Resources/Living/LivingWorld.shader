// A world's picture, brought to life: gas swirls, water ripples, lights breathe, and near things shift more than far ones when the view turns.
// Pictures and their maps are drawn in Blender (Art-Source/Blender/worldkit.py).
Shader "Palace/Living World"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _Map ("Drift (RG), nearness (B), glow (A)", 2D) = "linearGrey" {}

        _Clock ("Time; how far the drift has got; head start", Vector) = (0,0,0,0)
        _View ("View: turned x, turned y, leaning in, stirred up", Vector) = (0,0,0,0)
        _Pulse ("Glow: strength, speed, waves across, waves up", Vector) = (0,0,0,0)
        _Water ("Water: surface, strength, ripples, speed", Vector) = (0,0,0,0)
        _Haze ("Hot air or deep water: amount, scale, speed, only below this", Vector) = (0,0,0,2)
        _Swim ("A wave running along it: how far, waves (0: side to side; minus: for something upright), speed, where the head is", Vector) = (0,0,0,0)
        _Adds ("Adds its light to what's behind", Float) = 0
        _Solid ("Nothing shows through", Float) = 0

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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 mask : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex, _Map;
            fixed4 _Color;
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY, _Adds, _Solid;
            int _UIVertexColorAlwaysGammaSpace;
            float4 _Clock, _View, _Pulse, _Water, _Haze, _Swim;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                float2 pixel = o.vertex.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                o.mask = float4(v.vertex.xy * 2 - rect.xy - rect.zw, 0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixel)));
                o.uv = v.uv;
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace()) v.color.rgb = UIGammaToLinear(v.color.rgb);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Clock.x;
                float2 p = i.uv;
                if (_Swim.x != 0) // the head hardly moves, the tail swings
                {
                    float from = abs((_Swim.y < 0 ? p.y : p.x) - _Swim.w);
                    float bend = _Swim.x * from * (0.25 + from) * sin(from * abs(_Swim.y) * 6.2832 - (t + _Clock.z) * _Swim.z);
                    p += _Swim.y > 0 ? float2(0, bend) : float2(bend, 0);
                }

                // near things slide and grow more than far ones; anything a quarter of the way in stays put
                p += (_View.xy + (0.5 - p) * _View.z) * (tex2D(_Map, p).b - 0.25);
                float4 map = tex2D(_Map, p);

                float2 drift = (map.rg * 255 - 128) / 127;
                float moving = dot(drift, drift);
                drift *= smoothstep(0.0006, 0.004, moving) * float2(0.03, 0.05333);

                float deep = _Water.x - p.y;
                if (_Water.y > 0 && deep > 0) // ripples lie flat, so they crowd together towards the far shore
                {
                    float s = _Water.z / (deep + 0.04);
                    float wave = sin(s + t * _Water.w) + 0.6 * sin(s * 1.73 + p.x * 21 - t * _Water.w * 0.7) + 0.4 * sin(s * 2.9 - p.x * 34 + t * _Water.w * 1.3);
                    p.x += wave * (deep + 0.01) * _Water.y * saturate(moving * 40);
                }
                if (_Haze.x > 0)
                {
                    float2 q = p * float2(1.7778, 1) * _Haze.y;
                    float2 bend = float2(sin(q.y + t * _Haze.z) + 0.5 * sin(q.y * 2.3 + q.x - t * _Haze.z * 1.4), 0.7 * cos(q.x + t * _Haze.z * 0.8) + 0.4 * sin(q.x * 2.1 - q.y + t * _Haze.z));
                    p += bend * _Haze.x * saturate((_Haze.w - p.y) * 8) * (1 - map.b);
                }

                // two copies of the drifting picture, each fading out before it has to jump back
                float a = frac(_Clock.y + 0.3 * sin(p.x * 8 + p.y * 5)), b = frac(a + 0.5);
                fixed4 c = lerp(tex2D(_MainTex, p - drift * (a - 0.5)), tex2D(_MainTex, p - drift * (b - 0.5)), abs(a * 2 - 1));

                float beat = sin(t * _Pulse.y - (p.x - 0.5) * _Pulse.z - (p.y - 0.5) * _Pulse.w) * 0.75 + 0.25 * sin(t * _Pulse.y * 2.3 + p.x * 19 + p.y * 13);
                c.rgb *= 1 + map.a * (beat * _Pulse.x + _View.w);

                c.a = max(c.a, _Solid); // packed black can come out see-through on a PC
                c *= i.color;
                c.rgb *= c.a;
                c.a *= 1 - _Adds;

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
