// Checks the scaling helper with a hidden window set up the way mars.exe does it.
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
static void Check(const char *what, int x, int y, int ex, int ey) { int ok = x == ex && y == ey; if (!ok) bad++; Say("%s %s: %d,%d (want %d,%d)", ok ? "ok  " : "FAIL", what, x, y, ex, ey); }
static int sx, sy, mx, my;
static LRESULT CALLBACK P(HWND h, UINT m, WPARAM w, LPARAM l) { if (m == WM_SIZE) { sx = LOWORD(l); sy = HIWORD(l); } if (m == WM_MOUSEMOVE) { mx = (short)LOWORD(l); my = (short)HIWORD(l); } return DefWindowProcW(h, m, w, l); }
static ID3D10Device *d; static ID3D10Texture2D *st;
static DWORD Px(ID3D10Texture2D *t, int x, int y) { D3D10_MAPPED_TEXTURE2D m; DWORD c; ID3D10Device_CopyResource(d, (ID3D10Resource *)st, (ID3D10Resource *)t); if (FAILED(ID3D10Texture2D_Map(st, 0, D3D10_MAP_READ, 0, &m))) return 0xdead; c = *(DWORD *)((BYTE *)m.pData + y * m.RowPitch + x * 4) & 0xffffff; ID3D10Texture2D_Unmap(st, 0); return c; }
static ID3D10Blob *Comp(const char *s, const char *e, const char *p) { ID3D10Blob *b = 0, *er = 0; D3D10CompileShader(s, lstrlenA(s), 0, 0, 0, e, p, 0, &b, &er); return b; }
void __cdecl Main(void)
{
	int grow = GetCommandLineA()[lstrlenA(GetCommandLineA()) - 1] == 'w'; // "grow": start small, enlarge later
	WNDCLASSEXW c = { sizeof c }; HWND h; RECT r; POINT p; DXGI_SWAP_CHAIN_DESC s, g; IDXGISwapChain *sc; ID3D10Texture2D *bb, *a, *sm; D3D10_TEXTURE2D_DESC t, q; ID3D10RenderTargetView *va, *vb, *vs; HRESULT hr; UINT n; BYTE hd[20];
	float k[4] = { 0, 0, 0, 1 }; D3D10_VIEWPORT v = { 960, 540, 960, 540, 0, 1 }, w[16]; D3D10_RECT z = { 960, 540, 1440, 1080 }; ID3D10VertexShader *vx; ID3D10PixelShader *px; ID3D10Blob *b; D3D10_RASTERIZER_DESC rd; ID3D10RasterizerState *rs;
	const char *src = "float4 V(uint i:SV_VertexID):SV_Position{return float4(i==1?3:-1,i==2?-3:1,0,1);} float4 F(float4 p:SV_Position):SV_Target{return float4(1,0,0,1);}";
	memset(hd, 0, 20); X3DAudioInitialize(3, 343.5f, hd); Say("%s sound library passes through", hd[0] | hd[1] | hd[4] | hd[8] | hd[12] | hd[16] ? "ok  " : (bad++, "FAIL"));
	{ DPI_AWARENESS_CONTEXT x = GetThreadDpiAwarenessContext(); Check("handles display scaling per screen", GetAwarenessFromDpiAwarenessContext(x), 0, GetPrivateProfileIntW(L"UI", L"SharpScaling", 1, L".\\uiscale.ini") ? 2 : 0, 0); }
	c.lpfnWndProc = P; c.hInstance = GetModuleHandleW(0); c.lpszClassName = L"uiscaletest"; RegisterClassExW(&c);
	h = CreateWindowExW(0, L"uiscaletest", L"", WS_POPUP, 0, 0, grow ? 1280 : 2560, grow ? 720 : 1440, 0, 0, c.hInstance, 0);
	if (grow) { GetClientRect(h, &r); Check("small window left alone", r.right, r.bottom, 1280, 720); }
	else {
	SendMessageW(h, WM_SIZE, 0, MAKELPARAM(2560, 1440)); Check("size message", sx, sy, 1920, 1080);
	GetClientRect(h, &r); Check("client rect", r.right, r.bottom, 1920, 1080);
	p.x = 2559; p.y = 1439; ScreenToClient(h, &p); Check("mouse bottom right", p.x, p.y, 1919, 1079);
	p.x = 0; p.y = 0; ScreenToClient(h, &p); Check("mouse top left", p.x, p.y, 0, 0);
	p.x = -4; p.y = 720; ScreenToClient(h, &p); Check("mouse off the left edge", p.x, p.y, -3, 540);
	SendMessageW(h, WM_MOUSEMOVE, 0, MAKELPARAM(1280, 720)); Check("mouse message", mx, my, 960, 540);
	}
	memset(&s, 0, sizeof s); s.BufferDesc.Width = r.right; s.BufferDesc.Height = r.bottom; s.BufferDesc.Format = DXGI_FORMAT_R8G8B8A8_UNORM; s.SampleDesc.Count = 1; s.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; s.BufferCount = 1; s.OutputWindow = h; s.Windowed = 1; s.Flags = 2;
	hr = D3D10CreateDeviceAndSwapChain(0, D3D10_DRIVER_TYPE_HARDWARE, 0, 0, D3D10_SDK_VERSION, &s, &sc, &d); if (FAILED(hr)) { Say("FAIL device %x", hr); ExitProcess(9); }
	if (grow) { SetWindowPos(h, 0, 0, 0, 2560, 1440, SWP_NOZORDER | SWP_NOACTIVATE); Check("size after enlarging", sx, sy, 1920, 1080); GetClientRect(h, &r); Check("client rect after enlarging", r.right, r.bottom, 1920, 1080); }
	hr = IDXGISwapChain_ResizeBuffers(sc, 1, 1920, 1080, DXGI_FORMAT_R8G8B8A8_UNORM, 0); Check("resize", hr, 0, 0, 0);
	IDXGISwapChain_GetDesc(sc, &g); Check("swap chain says", g.BufferDesc.Width, g.BufferDesc.Height, 1920, 1080);
	IDXGISwapChain_GetBuffer(sc, 0, &IID_ID3D10Texture2D, (void **)&bb); ID3D10Device_CreateRenderTargetView(d, (ID3D10Resource *)bb, 0, &vb);
	memset(&t, 0, sizeof t); t.Width = 1920; t.Height = 1080; t.MipLevels = t.ArraySize = t.SampleDesc.Count = 1; t.Format = DXGI_FORMAT_R8G8B8A8_UNORM; t.BindFlags = D3D10_BIND_RENDER_TARGET | D3D10_BIND_SHADER_RESOURCE;
	hr = ID3D10Device_CreateTexture2D(d, &t, 0, &a); ID3D10Texture2D_GetDesc(a, &q); Check("big image says", q.Width, q.Height, 1920, 1080); ID3D10Device_CreateRenderTargetView(d, (ID3D10Resource *)a, 0, &va);
	ID3D10Texture2D_GetDesc(bb, &q); Check("screen image says", q.Width, q.Height, 1920, 1080);
	t.Width = t.Height = 1024; ID3D10Device_CreateTexture2D(d, &t, 0, &sm); ID3D10Texture2D_GetDesc(sm, &q); Check("small image untouched", q.Width, q.Height, 1024, 1024); ID3D10Device_CreateRenderTargetView(d, (ID3D10Resource *)sm, 0, &vs);
	t.Width = 1920; t.Height = 1080; t.BindFlags = 0; t.Usage = D3D10_USAGE_STAGING; t.CPUAccessFlags = D3D10_CPU_ACCESS_READ; ID3D10Device_CreateTexture2D(d, &t, 0, &st);
	{ D3D10_MAPPED_TEXTURE2D m; ID3D10Texture2D_Map(st, 0, D3D10_MAP_READ, 0, &m); Check("real width is full resolution", m.RowPitch >= 2560 * 4, 0, 1, 0); ID3D10Texture2D_Unmap(st, 0); }
	{ // the graphics library may swap its own functions around at these moments
		void **t0 = (void **)d->lpVtbl; void *f0 = (void *)d->lpVtbl->OMSetRenderTargets, *f1 = (void *)d->lpVtbl->RSSetViewports; ID3D10Multithread *mt = 0;
#define SEE(w) Say("     after %s: table %s, targets %s, areas %s", w, (void **)d->lpVtbl == t0 ? "same" : "MOVED", (void *)d->lpVtbl->OMSetRenderTargets == f0 ? "same" : "CHANGED", (void *)d->lpVtbl->RSSetViewports == f1 ? "same" : "CHANGED")
		ID3D10Device_ClearState(d); SEE("clear state");
		ID3D10Device_QueryInterface(d, &IID_ID3D10Multithread, (void **)&mt); SEE("multithread query");
		if (mt) { ID3D10Multithread_SetMultithreadProtected(mt, 0); SEE("protection off"); ID3D10Multithread_SetMultithreadProtected(mt, 1); SEE("protection on"); ID3D10Multithread_Release(mt); }
		IDXGISwapChain_Present(sc, 0, 0); SEE("present");
		ID3D10Device_Flush(d); SEE("flush");
	}
	{ // the engine's helper library has to accept the device too
		HMODULE x = LoadLibraryW(L"d3dx10_42.dll"); void **sp = 0, *ft = 0; ID3D10Device *same = 0;
		HRESULT (WINAPI *cs)(ID3D10Device *, UINT, void ***) = (void *)GetProcAddress(x, "D3DX10CreateSprite");
		HRESULT (WINAPI *cf)(ID3D10Device *, INT, UINT, UINT, UINT, BOOL, UINT, UINT, UINT, UINT, LPCWSTR, void **) = (void *)GetProcAddress(x, "D3DX10CreateFontW");
		hr = cs(d, 0, &sp); Check("helper library sprite", hr, 0, 0, 0);
		hr = cf(d, 20, 0, 400, 1, 0, 1, 0, 0, 0, L"Arial", &ft); Check("helper library font", hr, 0, 0, 0);
		if (sp) { void **vt = *(void ***)sp; hr = ((HRESULT (WINAPI *)(void *, UINT))vt[3])(sp, 2); Check("sprite begin", hr, 0, 0, 0); hr = ((HRESULT (WINAPI *)(void *))vt[7])(sp); Check("sprite end", hr, 0, 0, 0); }
		ID3D10Device_QueryInterface(d, &IID_ID3D10Device, (void **)&same); Check("device asked for again", same == d, 0, 1, 0); if (same) ID3D10Device_Release(same);
	}
	b = Comp(src, "V", "vs_4_0"); ID3D10Device_CreateVertexShader(d, ID3D10Blob_GetBufferPointer(b), ID3D10Blob_GetBufferSize(b), &vx);
	b = Comp(src, "F", "ps_4_0"); ID3D10Device_CreatePixelShader(d, ID3D10Blob_GetBufferPointer(b), ID3D10Blob_GetBufferSize(b), &px);
	memset(&rd, 0, sizeof rd); rd.FillMode = D3D10_FILL_SOLID; rd.CullMode = D3D10_CULL_NONE; rd.ScissorEnable = 1; rd.DepthClipEnable = 1; ID3D10Device_CreateRasterizerState(d, &rd, &rs);
	ID3D10Device_VSSetShader(d, vx); ID3D10Device_PSSetShader(d, px); ID3D10Device_RSSetState(d, rs); ID3D10Device_IASetPrimitiveTopology(d, D3D10_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	// drawing area set before the target, as the engine may do either order; a small target in between
	ID3D10Device_ClearRenderTargetView(d, va, k); ID3D10Device_ClearRenderTargetView(d, vb, k);
	ID3D10Device_RSSetViewports(d, 1, &v); ID3D10Device_RSSetScissorRects(d, 1, &z); ID3D10Device_OMSetRenderTargets(d, 1, &vs, 0); ID3D10Device_OMSetRenderTargets(d, 1, &va, 0); ID3D10Device_Draw(d, 3, 0);
	Check("before the corner is empty", Px(a, 1279, 720), Px(a, 1280, 719), 0, 0); Check("corner is filled", Px(a, 1280, 720), Px(a, 1919, 1439), 0xff, 0xff); Check("cut off is respected", Px(a, 1920, 1000), Px(a, 2559, 1439), 0, 0);
	n = 16; ID3D10Device_RSGetViewports(d, &n, w); Check("area reads back as asked", w[0].TopLeftX, w[0].Width, 960, 960); ID3D10Device_RSSetViewports(d, n, w);
	z.right = 1920; ID3D10Device_RSSetScissorRects(d, 1, &z); ID3D10Device_OMSetRenderTargets(d, 1, &vb, 0); ID3D10Device_Draw(d, 3, 0);
	Check("screen fills to the last pixel", Px(bb, 2559, 1439), Px(bb, 1279, 1439), 0xff, 0);
	Say(bad ? "%d FAILED" : "all passed", bad); ExitProcess(bad);
}
