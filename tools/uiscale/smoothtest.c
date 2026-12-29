// Runs a picture through edge smoothing the way mars.exe does it, with the engine's own FXAA shader.
// smoothtest <mars.exe> <in> <width> <height> <out> [real]
// Pictures are bare RGBA, bytes or 16 bit floats going in and bytes coming out. The screen is as big as the picture. "real" gives FXAA the true size, not
// the one the engine is told. Which smoothing runs is up to uiscale.ini beside the helper. The engine's
// occlusion is drawn too, only to see that nothing leaks and everything is put back.
#define COBJMACROS
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <d3d10.h>
void *memset(void *d, int c, size_t n) { unsigned char *p = d; while (n--) *p++ = (unsigned char)c; return d; }
void *memcpy(void *d, const void *s, size_t n) { unsigned char *p = d; const unsigned char *q = s; while (n--) *p++ = *q++; return d; }
int _fltused = 0;
__declspec(dllimport) void __cdecl X3DAudioInitialize(UINT mask, float speed, BYTE *handle);
static int bad;
static void Say(const char *f, ...) { char b[1024]; DWORD n; va_list a; va_start(a, f); n = (DWORD)wvsprintfA(b, f, a); va_end(a); b[n++] = '\n'; WriteFile(GetStdHandle(STD_OUTPUT_HANDLE), b, n, &n, 0); }
static void Check(const char *what, BOOL ok) { if (!ok) bad++; Say("%s %s", ok ? "ok  " : "FAIL", what); }
static void Must(const char *what, HRESULT hr) { if (FAILED(hr)) { Say("FAIL %s %x", what, hr); ExitProcess(9); } }
static BYTE *Load(const char *p, DWORD *size)
{
	HANDLE f = CreateFileA(p, GENERIC_READ, FILE_SHARE_READ, 0, OPEN_EXISTING, 0, 0); BYTE *b; DWORD n;
	if (f == INVALID_HANDLE_VALUE) { Say("FAIL can't open %s", p); ExitProcess(9); }
	*size = GetFileSize(f, 0); b = VirtualAlloc(0, *size, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE); ReadFile(f, b, *size, &n, 0); CloseHandle(f); return b;
}
static BYTE *Shader(BYTE *exe, DWORD size, DWORD at, DWORD len)
{
	if (at + len > size || *(DWORD *)(exe + at) != 0x43425844 || *(DWORD *)(exe + at + 24) != len) { Say("FAIL not the mars.exe we know"); ExitProcess(9); }
	return exe + at;
}
static int Num(const char *s) { int n = 0; while (*s >= '0' && *s <= '9') n = n * 10 + *s++ - '0'; return n; }
static ULONG Refs(void *p) { IUnknown_AddRef((IUnknown *)p); return IUnknown_Release((IUnknown *)p); }

void __cdecl Main(void)
{
	static char line[2048]; char *arg[8] = { 0 }, *s = line; int argc = 0, w, h, i, wide;
	WNDCLASSEXW c = { sizeof c }; HWND wnd; RECT r; DXGI_SWAP_CHAIN_DESC sd = { 0 }; IDXGISwapChain *sc; ID3D10Device *d;
	DWORD exeSize, picSize, n, busy = 0; BYTE *exe, *pic, hd[20];
	ID3D10VertexShader *vs; ID3D10PixelShader *ps, *ps2 = 0; ID3D10InputLayout *il; ID3D10Buffer *vb, *ib, *cb; ID3D10Texture2D *in, *out, *st; ID3D10ShaderResourceView *sv, *sv4[4] = { 0 };
	ID3D10RenderTargetView *rt, *rt2 = 0; ID3D10SamplerState *sm, *sm2 = 0; ID3D10BlendState *bs, *bs2 = 0; ID3D10RasterizerState *rs; D3D10_VIEWPORT vp = { 0 }, vp2[16]; UINT nvp = 16, mask; float f4[4]; HRESULT hr;
	const D3D10_INPUT_ELEMENT_DESC el[2] = { { "POSITION", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, 0, 0, 0 }, { "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, 16, 0, 0 } };
	const float quad[24] = { -1, 1, 0, 1, 0, 0, 1, 1, 0, 1, 1, 0, -1, -1, 0, 1, 0, 1, 1, -1, 0, 1, 1, 1 }; const WORD idx[6] = { 0, 1, 2, 2, 1, 3 };
	float step[4] = { 0 }; UINT stride = 24, zero = 0; ULONG r1, r2;

	lstrcpynA(line, GetCommandLineA(), sizeof line);
	while (*s && argc < 8) { char q = *s == '"' ? *s++ : ' '; arg[argc++] = s; while (*s && *s != q) s++; if (*s) *s++ = 0; while (*s == ' ') s++; }
	if (argc < 6) { Say("smoothtest <mars.exe> <in> <width> <height> <out> [real]"); ExitProcess(9); }
	memset(hd, 0, 20); X3DAudioInitialize(3, 343.5f, hd); // loads the helper
	exe = Load(arg[1], &exeSize); pic = Load(arg[2], &picSize); w = Num(arg[3]); h = Num(arg[4]);
	wide = (DWORD)(w * h * 8) == picSize;
	if (!wide && (DWORD)(w * h * 4) != picSize) { Say("FAIL picture isn't %dx%d", w, h); ExitProcess(9); }

	c.lpfnWndProc = DefWindowProcW; c.hInstance = GetModuleHandleW(0); c.lpszClassName = L"smoothtest"; RegisterClassExW(&c);
	wnd = CreateWindowExW(0, L"smoothtest", L"", WS_POPUP, 0, 0, w, h, 0, 0, c.hInstance, 0); GetClientRect(wnd, &r);
	Say("     screen %dx%d, engine told %dx%d", w, h, r.right, r.bottom);
	sd.BufferDesc.Width = r.right; sd.BufferDesc.Height = r.bottom; sd.BufferDesc.Format = DXGI_FORMAT_R8G8B8A8_UNORM; sd.SampleDesc.Count = 1; sd.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; sd.BufferCount = 1; sd.OutputWindow = wnd; sd.Windowed = 1;
	Must("device", D3D10CreateDeviceAndSwapChain(0, D3D10_DRIVER_TYPE_HARDWARE, 0, 0, D3D10_SDK_VERSION, &sd, &sc, &d));
	Must("vertex shader", ID3D10Device_CreateVertexShader(d, Shader(exe, exeSize, 0x39adb0, 548), 548, &vs));
	Must("layout", ID3D10Device_CreateInputLayout(d, el, 2, exe + 0x39adb0, 548, &il));
	Must("pixel shader", ID3D10Device_CreatePixelShader(d, Shader(exe, exeSize, 0x39afd8, 11180), 11180, &ps));

	{
		D3D10_TEXTURE2D_DESC t = { (UINT)r.right, (UINT)r.bottom, 1, 1, DXGI_FORMAT_R8G8B8A8_UNORM, { 1, 0 }, D3D10_USAGE_DEFAULT, D3D10_BIND_RENDER_TARGET | D3D10_BIND_SHADER_RESOURCE, 0, 0 };
		D3D10_BUFFER_DESC b = { sizeof quad, D3D10_USAGE_DEFAULT, D3D10_BIND_VERTEX_BUFFER, 0, 0 }; D3D10_SUBRESOURCE_DATA data = { quad, 0, 0 };
		D3D10_SAMPLER_DESC smd = { D3D10_FILTER_MIN_MAG_LINEAR_MIP_POINT, D3D10_TEXTURE_ADDRESS_CLAMP, D3D10_TEXTURE_ADDRESS_CLAMP, D3D10_TEXTURE_ADDRESS_CLAMP, 0, 1, D3D10_COMPARISON_NEVER, { 0 }, 0, D3D10_FLOAT32_MAX };
		D3D10_BLEND_DESC bd; D3D10_RASTERIZER_DESC rd = { D3D10_FILL_SOLID, D3D10_CULL_NONE, 0, 0, 0, 0, 1, 0, 0, 0 };
		if (wide) t.Format = DXGI_FORMAT_R16G16B16A16_FLOAT;
		Must("in", ID3D10Device_CreateTexture2D(d, &t, 0, &in)); t.Format = DXGI_FORMAT_R8G8B8A8_UNORM; Must("out", ID3D10Device_CreateTexture2D(d, &t, 0, &out));
		t.BindFlags = 0; t.Usage = D3D10_USAGE_STAGING; t.CPUAccessFlags = D3D10_CPU_ACCESS_READ; Must("copy", ID3D10Device_CreateTexture2D(d, &t, 0, &st));
		ID3D10Device_UpdateSubresource(d, (ID3D10Resource *)in, 0, 0, pic, w * (wide ? 8 : 4), 0);
		Must("view", ID3D10Device_CreateShaderResourceView(d, (ID3D10Resource *)in, 0, &sv)); Must("target", ID3D10Device_CreateRenderTargetView(d, (ID3D10Resource *)out, 0, &rt));
		Must("vb", ID3D10Device_CreateBuffer(d, &b, &data, &vb)); b.ByteWidth = sizeof idx; b.BindFlags = D3D10_BIND_INDEX_BUFFER; data.pSysMem = idx; Must("ib", ID3D10Device_CreateBuffer(d, &b, &data, &ib));
		n = argc > 6 ? 1 : 0; step[0] = 1.0f / (n ? w : r.right); step[1] = 1.0f / (n ? h : r.bottom);
		b.ByteWidth = 16; b.BindFlags = D3D10_BIND_CONSTANT_BUFFER; data.pSysMem = step; Must("cb", ID3D10Device_CreateBuffer(d, &b, &data, &cb));
		Must("sampler", ID3D10Device_CreateSamplerState(d, &smd, &sm)); Must("raster", ID3D10Device_CreateRasterizerState(d, &rd, &rs));
		memset(&bd, 0, sizeof bd); bd.SrcBlend = bd.SrcBlendAlpha = D3D10_BLEND_ONE; bd.DestBlend = bd.DestBlendAlpha = D3D10_BLEND_ZERO; bd.BlendOp = bd.BlendOpAlpha = D3D10_BLEND_OP_ADD; bd.RenderTargetWriteMask[0] = 15; Must("blend", ID3D10Device_CreateBlendState(d, &bd, &bs));
	}
	ID3D10Device_IASetInputLayout(d, il); ID3D10Device_IASetVertexBuffers(d, 0, 1, &vb, &stride, &zero); ID3D10Device_IASetIndexBuffer(d, ib, DXGI_FORMAT_R16_UINT, 0);
	ID3D10Device_VSSetShader(d, vs); ID3D10Device_PSSetConstantBuffers(d, 4, 1, &cb); ID3D10Device_PSSetSamplers(d, 0, 1, &sm); ID3D10Device_RSSetState(d, rs);
	f4[0] = f4[1] = f4[2] = f4[3] = 0.5f; ID3D10Device_OMSetBlendState(d, bs, f4, 0xffffffff);
	ID3D10Device_OMSetRenderTargets(d, 1, &rt, 0); vp.Width = r.right; vp.Height = r.bottom; vp.MaxDepth = 1; ID3D10Device_RSSetViewports(d, 1, &vp);
	ID3D10Device_PSSetShaderResources(d, 0, 1, &sv); ID3D10Device_PSSetShader(d, ps);

	// Both ways of drawing the square, then what the engine set has to be as it was.
	ID3D10Device_IASetPrimitiveTopology(d, D3D10_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP); ID3D10Device_Draw(d, 4, 0);
	ID3D10Device_IASetPrimitiveTopology(d, D3D10_PRIMITIVE_TOPOLOGY_TRIANGLELIST); ID3D10Device_DrawIndexed(d, 6, 0, 0);
	r1 = Refs(rt) + Refs(sv) + Refs(sm) + Refs(bs) + Refs(ps);
	for (i = 0; i < 100; i++) ID3D10Device_DrawIndexed(d, 6, 0, 0);
	r2 = Refs(rt) + Refs(sv) + Refs(sm) + Refs(bs) + Refs(ps); Check("nothing leaks over 100 frames", r1 == r2);
	ID3D10Device_PSGetShader(d, &ps2); ID3D10Device_PSGetShaderResources(d, 0, 4, sv4); ID3D10Device_PSGetSamplers(d, 0, 1, &sm2); ID3D10Device_OMGetBlendState(d, &bs2, f4, &mask); ID3D10Device_OMGetRenderTargets(d, 1, &rt2, 0); ID3D10Device_RSGetViewports(d, &nvp, vp2);
	Check("shader put back", ps2 == ps); Check("pictures put back", sv4[0] == sv && !sv4[1] && !sv4[2] && !sv4[3]); Check("sampler put back", sm2 == sm);
	Check("blending put back", bs2 == bs && f4[0] == 0.5f && mask == 0xffffffff); Check("target put back", rt2 == rt); Check("area put back", nvp == 1 && vp2[0].Width == vp.Width && vp2[0].Height == vp.Height);

	{ // time on the graphics card
		D3D10_QUERY_DESC q = { D3D10_QUERY_TIMESTAMP_DISJOINT, 0 }; ID3D10Query *dj, *a, *b; D3D10_QUERY_DATA_TIMESTAMP_DISJOINT j; UINT64 t0, t1; int k; DWORD best = ~0u;
		ID3D10Device_CreateQuery(d, &q, &dj); q.Query = D3D10_QUERY_TIMESTAMP; ID3D10Device_CreateQuery(d, &q, &a); ID3D10Device_CreateQuery(d, &q, &b);
		for (k = 0; k < 20; k++)
		{
			ID3D10Query_Begin(dj); ID3D10Query_End(a); for (i = 0; i < 50; i++) ID3D10Device_DrawIndexed(d, 6, 0, 0); ID3D10Query_End(b); ID3D10Query_End(dj);
			while (ID3D10Query_GetData(dj, &j, sizeof j, 0) == S_FALSE) Sleep(0); while (ID3D10Query_GetData(a, &t0, 8, 0) == S_FALSE) Sleep(0); while (ID3D10Query_GetData(b, &t1, 8, 0) == S_FALSE) Sleep(0);
			if (!j.Disjoint) { busy = (DWORD)((double)(INT64)(t1 - t0) * 1000000.0 / (double)(INT64)j.Frequency / 50); if (busy < best) best = busy; }
		}
		Say("     %u microseconds a frame", best);
	}
	{
		D3D10_MAPPED_TEXTURE2D m; HANDLE f; DWORD k;
		ID3D10Device_CopyResource(d, (ID3D10Resource *)st, (ID3D10Resource *)out); hr = ID3D10Texture2D_Map(st, 0, D3D10_MAP_READ, 0, &m); Must("read", hr);
		f = CreateFileA(arg[5], GENERIC_WRITE, 0, 0, CREATE_ALWAYS, 0, 0); if (f == INVALID_HANDLE_VALUE) { Say("FAIL can't write"); ExitProcess(9); }
		for (i = 0; i < h; i++) WriteFile(f, (BYTE *)m.pData + i * m.RowPitch, w * 4, &k, 0);
		CloseHandle(f);
	}
	{ // corners and gaps: the engine writes only the last channel, over what's there
		ID3D10PixelShader *ao, *now = 0; ID3D10BlendState *only, *after = 0; ID3D10ShaderResourceView *three[3] = { 0 }, *two[2]; ID3D10RenderTargetView *t2 = 0; D3D10_BLEND_DESC bd; ID3D10Buffer *big; D3D10_BUFFER_DESC b = { 4096, D3D10_USAGE_DEFAULT, D3D10_BIND_CONSTANT_BUFFER, 0, 0 };
		static float zeros[1024]; D3D10_SUBRESOURCE_DATA data = { zeros, 0, 0 };
		zeros[37] = 2.4f; Must("numbers", ID3D10Device_CreateBuffer(d, &b, &data, &big)); ID3D10Device_PSSetConstantBuffers(d, 1, 1, &big);
		Must("occlusion shader", ID3D10Device_CreatePixelShader(d, Shader(exe, exeSize, 0x3a0858, 2996), 2996, &ao));
		ID3D10BlendState_GetDesc(bs, &bd); bd.RenderTargetWriteMask[0] = 8; Must("blend", ID3D10Device_CreateBlendState(d, &bd, &only));
		two[0] = two[1] = sv; ID3D10Device_PSSetShaderResources(d, 0, 2, two); ID3D10Device_OMSetBlendState(d, only, f4, 0xffffffff); ID3D10Device_PSSetShader(d, ao);
		ID3D10Device_DrawIndexed(d, 6, 0, 0); r1 = Refs(rt) + Refs(sv) + Refs(only) + Refs(ao);
		for (i = 0; i < 100; i++) ID3D10Device_DrawIndexed(d, 6, 0, 0);
		r2 = Refs(rt) + Refs(sv) + Refs(only) + Refs(ao); Check("occlusion: nothing leaks over 100 frames", r1 == r2);
		ID3D10Device_PSGetShader(d, &now); ID3D10Device_PSGetShaderResources(d, 0, 3, three); ID3D10Device_OMGetBlendState(d, &after, f4, &mask); ID3D10Device_OMGetRenderTargets(d, 1, &t2, 0);
		Check("occlusion: everything put back", now == ao && three[0] == sv && three[1] == sv && !three[2] && after == only && f4[0] == 0.5f && t2 == rt);
	}
	Say(bad ? "%d FAILED" : "all passed", bad); ExitProcess(bad);
}
