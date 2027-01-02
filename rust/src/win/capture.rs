//! Takes pictures of one window, also when other windows cover it.
use super::{hwnd, say, Res};
use crate::{picture::Picture, rules::View};
use std::{thread::sleep, time::Duration};
use windows::{core::{factory, Interface, PWSTR}, Foundation::TypedEventHandler, Graphics::{Capture::*, DirectX::{Direct3D11::IDirect3DDevice, DirectXPixelFormat}, SizeInt32}};
use windows::Win32::{Foundation::{CloseHandle, BOOL, HWND, LPARAM, TRUE}, Graphics::{Direct3D::{D3D_DRIVER_TYPE, D3D_DRIVER_TYPE_HARDWARE, D3D_DRIVER_TYPE_WARP}, Direct3D11::*, Dxgi::IDXGIDevice}, System::{Threading::{OpenProcess, QueryFullProcessImageNameW, PROCESS_NAME_WIN32, PROCESS_QUERY_LIMITED_INFORMATION}, WinRT::{Direct3D11::{CreateDirect3D11DeviceFromDXGIDevice, IDirect3DDxgiInterfaceAccess}, Graphics::Capture::IGraphicsCaptureItemInterop}}, UI::WindowsAndMessaging::{EnumWindows, GetWindow, GetWindowTextLengthW, GetWindowThreadProcessId, IsIconic, IsWindow, IsWindowVisible, GW_OWNER}};

fn program(h: HWND) -> Option<String> {
    unsafe {
        let mut id = 0; GetWindowThreadProcessId(h, Some(&mut id)); let p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, id).ok()?;
        let (mut b, mut n) = ([0u16; 1024], 1024u32); let ok = QueryFullProcessImageNameW(p, PROCESS_NAME_WIN32, PWSTR(b.as_mut_ptr()), &mut n); let _ = CloseHandle(p); ok.ok()?;
        String::from_utf16_lossy(&b[..n as usize]).rsplit('\\').next().map(|s| s.trim_end_matches(".exe").to_string())
    }
}
/// Finds the window of the game. Once found it is only asked if it still exists, instead of going through all programs each time.
pub struct Finder { name: String, last: isize }
struct Search<'a> { name: &'a str, found: isize }
impl Finder {
    pub fn new(name: &str) -> Self { Finder { name: name.into(), last: 0 } }
    /// The window, or 0.
    pub fn find(&mut self) -> isize {
        unsafe extern "system" fn each(h: HWND, with: LPARAM) -> BOOL {
            let s = &mut *(with.0 as *mut Search);
            if IsWindowVisible(h).as_bool() && GetWindow(h, GW_OWNER).map_or(true, |o| o.is_invalid()) && GetWindowTextLengthW(h) > 0 && program(h).is_some_and(|p| p.eq_ignore_ascii_case(s.name)) { s.found = h.0 as isize; return BOOL(0); }
            TRUE
        }
        unsafe {
            if self.last != 0 && IsWindow(hwnd(self.last)).as_bool() && IsWindowVisible(hwnd(self.last)).as_bool() { return self.last; }
            let mut s = Search { name: &self.name, found: 0 }; let _ = EnumWindows(Some(each), LPARAM(&mut s as *mut _ as isize)); self.last = s.found; s.found
        }
    }
}

struct Open { window: isize, size: SizeInt32, pool: Direct3D11CaptureFramePool, session: GraphicsCaptureSession }
impl Drop for Open { fn drop(&mut self) { let _ = self.session.Close(); let _ = self.pool.Close(); } }
pub struct Camera { finder: Finder, device: Option<(ID3D11Device, ID3D11DeviceContext, IDirect3DDevice)>, open: Option<Open> }
impl Camera {
    pub fn new(name: &str) -> Self { Camera { finder: Finder::new(name), device: None, open: None } }
    pub fn window(&mut self) -> isize { self.finder.find() }
    /// A new picture, or why there is none.
    pub fn take(&mut self) -> Res<Result<Picture, View>> {
        let h = self.window();
        if h == 0 { self.open = None; return Ok(Err(View::Closed)); }
        if unsafe { IsIconic(hwnd(h)) }.as_bool() { self.open = None; return Ok(Err(View::Minimized)); }
        // After a mistake everything is made anew: the graphics device stops working when the driver restarts.
        self.shoot(h).inspect_err(|_| { self.open = None; self.device = None; }).map_err(say).map(|p| p.ok_or(View::NoGain))
    }
    fn shoot(&mut self, h: isize) -> windows::core::Result<Option<Picture>> {
        if self.device.is_none() { self.device = Some(make(D3D_DRIVER_TYPE_HARDWARE).or_else(|_| make(D3D_DRIVER_TYPE_WARP))?); }
        let (d3d, context, device) = self.device.as_ref().expect("made above");
        if self.open.as_ref().is_none_or(|o| o.window != h) {
            self.open = None; let item: GraphicsCaptureItem = unsafe { factory::<GraphicsCaptureItem, IGraphicsCaptureItemInterop>()?.CreateForWindow(hwnd(h))? }; let size = item.Size()?;
            let pool = Direct3D11CaptureFramePool::CreateFreeThreaded(device, DirectXPixelFormat::B8G8R8A8UIntNormalized, 1, size)?; let session = pool.CreateCaptureSession(&item)?;
            let _ = item.Closed(&TypedEventHandler::new(|_, _| Ok(())));
            // Without the mouse, and without the yellow frame around the game where Windows allows it.
            let _ = session.SetIsCursorCaptureEnabled(false); let _ = session.SetIsBorderRequired(false); session.StartCapture()?; self.open = Some(Open { window: h, size, pool, session });
        }
        let o = self.open.as_mut().expect("opened above");
        // What waited here is from the last look.
        while let Ok(f) = o.pool.TryGetNextFrame() { f.Close()?; }
        let mut frame = None; for _ in 0..100 { if let Ok(f) = o.pool.TryGetNextFrame() { frame = Some(f); break; } sleep(Duration::from_millis(20)); }
        let Some(frame) = frame else { self.open = None; return Ok(None); };
        let p = copy(d3d, context, &frame)?; let size = frame.ContentSize()?; frame.Close()?;
        if size != o.size { o.size = size; o.pool.Recreate(device, DirectXPixelFormat::B8G8R8A8UIntNormalized, 1, size)?; }
        Ok(Some(p))
    }
}
fn make(how: D3D_DRIVER_TYPE) -> windows::core::Result<(ID3D11Device, ID3D11DeviceContext, IDirect3DDevice)> {
    unsafe {
        let (mut d, mut c) = (None, None); D3D11CreateDevice(None, how, None, D3D11_CREATE_DEVICE_BGRA_SUPPORT, None, D3D11_SDK_VERSION, Some(&mut d), None, Some(&mut c))?;
        let d: ID3D11Device = d.expect("no error, so it is there"); let rt = CreateDirect3D11DeviceFromDXGIDevice(&d.cast::<IDXGIDevice>()?)?.cast()?; Ok((d, c.expect("no error, so it is there"), rt))
    }
}
fn copy(d: &ID3D11Device, c: &ID3D11DeviceContext, frame: &Direct3D11CaptureFrame) -> windows::core::Result<Picture> {
    unsafe {
        let from: ID3D11Texture2D = frame.Surface()?.cast::<IDirect3DDxgiInterfaceAccess>()?.GetInterface()?; let mut t = D3D11_TEXTURE2D_DESC::default(); from.GetDesc(&mut t);
        t.Usage = D3D11_USAGE_STAGING; t.BindFlags = 0; t.CPUAccessFlags = D3D11_CPU_ACCESS_READ.0 as u32; t.MiscFlags = 0;
        let mut to = None; d.CreateTexture2D(&t, None, Some(&mut to))?; let to = to.expect("no error, so it is there"); c.CopyResource(&to, &from);
        let mut m = D3D11_MAPPED_SUBRESOURCE::default(); c.Map(&to, 0, D3D11_MAP_READ, 0, Some(&mut m))?; let line = 4 * t.Width as usize; let mut data = Vec::with_capacity(line * t.Height as usize);
        for y in 0..t.Height as usize { data.extend_from_slice(std::slice::from_raw_parts((m.pData as *const u8).add(y * m.RowPitch as usize), line)); }
        c.Unmap(&to, 0); Ok(Picture { w: t.Width as i32, h: t.Height as i32, data })
    }
}
