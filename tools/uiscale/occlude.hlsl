// Darkens corners and gaps where less light gets in. The engine's own version looks at the same 64
// spots around every pixel, close by only, and draws hard dark lines beside every edge.
// Occlude looks at a tight ring for creases and a wide one for gaps between parts, turned a bit
// differently in each pixel of a 4x4 block. Soften then averages each block, without crossing edges.
Texture2D Normals : register(t0);
Texture2D Positions : register(t1);
Texture2D<float> Rough : register(t2);
cbuffer Scene : register(b1) { float4 S[34]; };

// How far the two rings reach, in the game's units (a cruiser is about 100 across), and how dark they
// get. Picked so that ships stay about as bright as in the original.
static const float Near = 2.5, Far = 20, DarkNear = 7, DarkFar = 8;
static const float Pi = 3.14159265;

float Ring(float2 pixel, float3 p, float3 n, float away, float reach, float scale, float turn, float start, int count, int2 size)
{
	// The look-around never gets smaller than a pixel or bigger than a twentieth of the
	// picture, which would be slow with a ship filling the screen.
	float wide = min(reach * scale / away, size.y * 0.05);
	if (wide < 1) return 0;
	reach = wide * away / scale;
	// Positions are half floats: this far away, anything closer is only rounding.
	float grain = away / 2048;
	float sum = 0;
	[loop] for (int i = 0; i < count; i++)
	{
		float r = (i + start) / count, a = turn + i * 2.39996323, s, c; sincos(a, s, c);
		float2 at = pixel + float2(c, s) * max(sqrt(r) * wide, 1);
		float3 v = Positions.Load(int3(clamp(int2(at), 0, size - 1), 0)).xyz - p;
		float d2 = dot(v, v), up = dot(v, n);
		float fade = saturate(1 - d2 / (reach * reach));
		sum += fade * saturate((up - grain - 0.02 * reach) / sqrt(d2 + 1e-4));
	}
	return sum / count * saturate(wide - 1); // fades out instead of popping off
}

float Occlude(float4 pos : SV_Position) : SV_Target
{
	float3 p = Positions.Load(int3(pos.xy, 0)).xyz;
	if (p.z > 60000) return 1;
	float3 n = Normals.Load(int3(pos.xy, 0)).xyz;
	float w, h; Positions.GetDimensions(w, h);
	float away = length(p), scale = S[9].y * h * 0.5; // pixels that one unit covers, one unit away
	uint2 cell = uint2(pos.xy) & 3;
	uint order = ((cell.x ^ cell.y) & 1) * 8 + (cell.y & 1) * 4 + (((cell.x ^ cell.y) >> 1) & 1) * 2 + (cell.y >> 1);
	float turn = order * (2 * Pi / 16), start = (order * 7 % 16 + 0.5) / 16;
	float close = Ring(pos.xy, p, n, away, Near, scale, turn, start, 8, int2(w, h));
	float wide = Ring(pos.xy, p, n, away, Far, scale, turn + 1, start, 8, int2(w, h));
	return saturate(1 - DarkNear * close) * saturate(1 - DarkFar * wide);
}

float4 Soften(float4 pos : SV_Position) : SV_Target
{
	int2 at = int2(pos.xy);
	float3 p = Positions.Load(int3(at, 0)).xyz;
	if (p.z > 60000) return 1;
	float3 n = Normals.Load(int3(at, 0)).xyz;
	float w, h; Positions.GetDimensions(w, h);
	float away = length(p), pixel = away / (S[9].y * h * 0.5);
	float sum = 0, all = 0;
	[loop] for (int y = -2; y <= 2; y++) [loop] for (int x = -2; x <= 2; x++)
	{
		int3 o = int3(clamp(at + int2(x, y), 0, int2(w, h) - 1), 0);
		// Every one of the 16 turns counts once: the outer rows of the 5x5 count half.
		float k = (abs(x) == 2 ? 0.5 : 1) * (abs(y) == 2 ? 0.5 : 1);
		float off = abs(dot(Positions.Load(o).xyz - p, n));
		k *= saturate(1 - off / (3 * pixel + away / 512)) + 1e-4;
		k *= saturate(dot(Normals.Load(o).xyz, n)) + 1e-4;
		sum += k * Rough.Load(o); all += k;
	}
	return sum / all;
}
