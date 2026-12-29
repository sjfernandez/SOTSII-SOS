// The glow around bright things, and the last step that turns light into colors on the screen.
Texture2D Picture : register(t0);
Texture2D Positions : register(t1);
SamplerState Smooth : register(s0);
cbuffer Always : register(b0) { float4 Disc[64]; };
cbuffer Scene : register(b1) { float4 S[34]; };
cbuffer Shader : register(b4) { float4 Pixel; };

// Where easing starts, how much of a bright light's color is kept rather than its brightness, and how much
// of its color its glow gets.
static const float Ease = 0.8, Keep = 0.2, Hue = 0.3;

// Picks out what glows. The engine takes the limit off red, green and blue one by one, so
// what's left of an orange light is red. This keeps the color, and the strongest part is the same.
float4 Bright(float4 pos : SV_Position, float2 uv : TEXCOORD0) : SV_Target
{
	float3 c = 0;
	[loop] for (float y = -1.5; y <= 1.5; y++) [loop] for (float x = -1.5; x <= 1.5; x++) c += Picture.Sample(Smooth, uv + float2(x, y) * Pixel.xy).xyz;
	c /= 16;
	float most = max(max(c.x, c.y), max(c.z, 0.0001));
	float3 cut = max(c - S[32].w, 0), kept = max(c, 0) * (max(most - S[32].w, 0) / most);
	return float4(lerp(cut, kept, Hue) * S[32].xyz, 1);
}

float Far(float3 p) { return saturate((length(p) - S[12].w) / S[12].w * 0.5 + 0.5); }

// The engine lets anything brighter than white run into the limit, and an orange light ends up
// yellow. This leaves darker colors alone and eases the bright ones in below white.
float4 Final(float4 pos : SV_Position) : SV_Target
{
	float3 c;
	[branch] if (S[13].x != 0)
	{
		// The far and near blur, just like the original.
		float away = length(Positions.Load(int3(pos.xy, 0)).xyz);
		float blur = abs(saturate((away - S[12].w) / S[12].w * 0.5 + 0.5) * 5 - 2.5) * S[13].x, all = 0;
		c = 0;
		[loop] for (int i = 0; i < 32; i++)
		{
			int3 at = int3(pos.xy + Disc[i].xy * blur, 0);
			float f = Far(Positions.Load(at).xyz), k = f >= away ? 1 : abs(f * 2 - 1);
			c += Picture.Load(at).xyz * k; all += k;
		}
		c /= all;
	}
	else c = Picture.Load(int3(pos.xy, 0)).xyz;
	c *= S[13].y;
	c = clamp(c, 0, 60000);
	float most = max(c.x, max(c.y, c.z));
	if (most > Ease)
	{
		float room = 1 - Ease;
		float3 own = c > Ease ? Ease + room * (c - Ease) / (c - Ease + room) : c;
		float to = Ease + room * (most - Ease) / (most - Ease + room);
		c = lerp(own, c * (to / most), Keep);
	}
	if (S[13].z != 0) c = sqrt(c);
	// Less than one step of the screen's 256, so that soft glows don't show rings.
	c += (frac(52.9829189 * frac(dot(floor(pos.xy), float2(0.06711056, 0.00583715)))) - 0.5) / 255;
	return float4(c, 1);
}
