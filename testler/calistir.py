# Bütün testleri derler ve görünmeyen ayrı bir masaüstünde çalıştırır: py -3 testler/calistir.py [ad...]
# Senin listene, ekranına ve farene dokunmaz.
import ctypes, os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from ctypes import wintypes as w
from pathlib import Path

KOK = Path(__file__).resolve().parent.parent
CIKTI = Path(tempfile.mkdtemp(prefix="tiktik-test-"))
FW = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319"
ISLER = [("firlatma", "HareketTesti"), ("sevme", "HareketTesti"), ("yilbasi", "HareketTesti"), ("cekme", "HareketTesti"), ("secim", "HareketTesti"),
         ("liste", "ListeTesti"), ("renk", "RenkTesti"), ("gardirop", "GardiropTesti"), ("ekran", "EkranTesti"), ("odak", "OdakTesti"), ("hizli", "HizliTesti"), ("bahce", "BahceTesti"), ("sulama", "SulamaTesti"), ("hafta", "HaftaTesti"), ("pomodoro", "PomodoroTesti"), ("rutin", "RutinTesti"), ("saat", "SaatTesti"), ("kostum", "KostumTesti"), ("isim", "IsimTesti")]
SURE = 90  # saniye
AYNI_ANDA = 5  # fazlası zamanlama testlerini bozuyor

user32 = ctypes.WinDLL("user32", use_last_error=True)
kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
user32.CreateDesktopW.restype = w.HANDLE
user32.CreateDesktopW.argtypes = [w.LPCWSTR, w.LPCWSTR, ctypes.c_void_p, w.DWORD, w.DWORD, ctypes.c_void_p]
kernel32.WaitForSingleObject.argtypes = [w.HANDLE, w.DWORD]
kernel32.CloseHandle.argtypes = [w.HANDLE]


class Baslangic(ctypes.Structure):  # STARTUPINFOW
    _fields_ = [("cb", w.DWORD), ("r1", w.LPWSTR), ("masaustu", w.LPWSTR), ("baslik", w.LPWSTR)] \
        + [(f"d{i}", w.DWORD) for i in range(8)] + [("goster", w.WORD), ("r2", w.WORD), ("r3", ctypes.c_void_p)] \
        + [(f"h{i}", w.HANDLE) for i in range(3)]


class Surec(ctypes.Structure):  # PROCESS_INFORMATION
    _fields_ = [("surec", w.HANDLE), ("is_", w.HANDLE), ("pid", w.DWORD), ("tid", w.DWORD)]


def derle(ad):
    kaynak = KOK / "kaynak"
    komut = [str(FW / "csc.exe"), "/nologo", "/target:exe", f"/main:{ad}", "/platform:x86", "/optimize+", "/codepage:65001",
             f"/out:{CIKTI / ad}.exe", f"/lib:{FW},{FW / 'WPF'}"]
    komut += [f"/r:{r}.dll" for r in ("PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml", "System.Web.Extensions",
                                      "UIAutomationTypes", "UIAutomationProvider", "Microsoft.CSharp")]
    komut += [f"/resource:{x},{x.name}" for x in kaynak.glob("*.xaml")]
    komut += [str(x) for x in kaynak.glob("*.cs")] + [str(KOK / "testler" / f"{ad}.cs")]
    r = subprocess.run(komut, capture_output=True, text=True, encoding="oem", errors="replace")
    if r.returncode:
        sys.exit(f"{ad} derlenmedi:\n{r.stdout}")


def calistir(is_):
    ad, program = is_
    metin = CIKTI / f"{ad}.txt"
    komut = subprocess.list2cmdline([str(CIKTI / f"{program}.exe"), str(CIKTI / ad), ad])
    b, s = Baslangic(), Surec()
    b.cb, b.masaustu = ctypes.sizeof(b), "winsta0\\TiktikDeneme"
    satir = ctypes.create_unicode_buffer(f'cmd /c "{komut} > "{metin}" 2>&1"')
    if not kernel32.CreateProcessW(None, satir, None, None, False, 0x08000000, None, None, ctypes.byref(b), ctypes.byref(s)):
        return ad, ["KALDI  başlamadı"]
    asildi = kernel32.WaitForSingleObject(s.surec, SURE * 1000) != 0
    if asildi:
        subprocess.run(["taskkill", "/T", "/F", "/PID", str(s.pid)], capture_output=True)
    kernel32.CloseHandle(s.surec), kernel32.CloseHandle(s.is_)
    satirlar = metin.read_text(encoding="oem", errors="replace").splitlines()
    return ad, satirlar + (["KALDI  süre doldu"] if asildi else [])


def main():
    isler = [i for i in ISLER if len(sys.argv) < 2 or i[0] in sys.argv[1:]]
    with ThreadPoolExecutor(3) as h:
        list(h.map(derle, sorted({p for _, p in isler})))
    masaustu = user32.CreateDesktopW("TiktikDeneme", None, None, 0, 0x10000000, None)
    if not masaustu:
        sys.exit("Ayrı masaüstü açılamadı.")
    kotu = 0
    with ThreadPoolExecutor(AYNI_ANDA) as h:
        for ad, satirlar in h.map(calistir, isler):
            gecti = sum(s.startswith("gecti") for s in satirlar)
            kalan = [s for s in satirlar if s.startswith("KALDI")]
            if not kalan and not gecti:
                kalan = ["KALDI  çıktı yok"] + satirlar[-5:]
            kotu += len(kalan)
            print(f"{'GEÇTİ' if not kalan else 'KALDI'}  {ad}: {gecti} kontrol")
            print(*("       " + s for s in kalan), sep="\n", end="\n" if kalan else "")
    print("Hepsi geçti." if not kotu else f"{kotu} sorun var.", "Çıktılar:", CIKTI)
    sys.exit(1 if kotu else 0)


main()
