package com.ceyo.ceyobeam;

import android.app.Activity;
import android.app.Fragment;
import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.provider.MediaStore;
import android.provider.OpenableColumns;
import com.unity3d.player.UnityPlayer;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;

/** Sistem dosya secicisi ve Indirilenler klasorune yazma. Depolama izni istemez. */
@SuppressWarnings("deprecation")
public class CeyobeamDosya extends Fragment {
    private static final int SEC = 4711, KAYDET = 4712;
    private static final long ENCOK = 101L * 1024 * 1024;
    private static String nesne = "Oyun", yazilacak, ad;
    private static int is;
    private boolean acildi;

    private static void yolla(String metot, String s) { UnityPlayer.UnitySendMessage(nesne, metot, s); }

    private static void ac(final Activity a, final int tur) {
        a.runOnUiThread(new Runnable() { public void run() {
            try { is = tur; a.getFragmentManager().beginTransaction().add(new CeyobeamDosya(), "ceyobeam_dosya").commitAllowingStateLoss(); }
            catch (Throwable t) { yolla(tur == SEC ? "DosyaGeldi" : "PaketYazildi", "HATA|" + t); }
        } });
    }

    /** Oyuncu bir dosya secer; kopyasi onbellege alinip "OK|ad|yol" olarak bildirilir. */
    public static void sec(Activity a, String oyunNesnesi) { nesne = oyunNesnesi; ac(a, SEC); }

    /** kaynak dosyayi Indirilenler/Ceyobeam icine koyar. */
    public static void kaydet(final Activity a, String oyunNesnesi, final String kaynak, final String dosyaAdi) {
        nesne = oyunNesnesi; yazilacak = kaynak; ad = dosyaAdi;
        if (Build.VERSION.SDK_INT < 29) { ac(a, KAYDET); return; }
        new Thread(new Runnable() { public void run() {
            Uri u = null; ContentResolver c = a.getContentResolver();
            try {
                ContentValues v = new ContentValues(); v.put(MediaStore.MediaColumns.DISPLAY_NAME, dosyaAdi); v.put(MediaStore.MediaColumns.MIME_TYPE, "application/zip");
                v.put(MediaStore.MediaColumns.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/Ceyobeam"); v.put(MediaStore.MediaColumns.IS_PENDING, 1);
                u = c.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, v); if (u == null) throw new Exception("yer acilamadi");
                kopyala(new FileInputStream(kaynak), c.openOutputStream(u)); v.clear(); v.put(MediaStore.MediaColumns.IS_PENDING, 0); c.update(u, v, null, null);
                yolla("PaketYazildi", "OK|" + dosyaAdi);
            } catch (Throwable t) { if (u != null) try { c.delete(u, null, null); } catch (Throwable x) { } yolla("PaketYazildi", "HATA|" + t.getMessage()); }
        } }).start();
    }

    private static void kopyala(InputStream i, OutputStream o) throws Exception {
        try { byte[] b = new byte[65536]; int n; long top = 0; while ((n = i.read(b)) > 0) { top += n; if (top > ENCOK) throw new Exception("dosya 100 MB sinirini geciyor"); o.write(b, 0, n); } o.flush(); }
        finally { try { i.close(); } catch (Throwable x) { } try { o.close(); } catch (Throwable x) { } }
    }

    @Override public void onCreate(Bundle b) {
        super.onCreate(b); setRetainInstance(true); if (acildi) return; acildi = true;
        try {
            Intent i;
            if (is == SEC) { i = new Intent(Intent.ACTION_OPEN_DOCUMENT); i.setType("*/*"); }
            else { i = new Intent(Intent.ACTION_CREATE_DOCUMENT); i.setType("application/zip"); i.putExtra(Intent.EXTRA_TITLE, ad); }
            i.addCategory(Intent.CATEGORY_OPENABLE); startActivityForResult(i, is);
        } catch (Throwable t) { yolla(is == SEC ? "DosyaGeldi" : "PaketYazildi", "HATA|" + t.getMessage()); kapan(); }
    }
    private void kapan() { try { getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss(); } catch (Throwable t) { } }

    @Override public void onActivityResult(final int kod, int sonuc, Intent veri) {
        final Activity a = getActivity(); final Uri u = veri == null ? null : veri.getData(); kapan();
        if (sonuc != Activity.RESULT_OK || u == null || a == null) { yolla(kod == SEC ? "DosyaGeldi" : "PaketYazildi", "IPTAL"); return; }
        final ContentResolver c = a.getContentResolver(); final File hedef = new File(a.getCacheDir(), "gelen.cybem");
        new Thread(new Runnable() { public void run() {
            try {
                if (kod == KAYDET) { kopyala(new FileInputStream(yazilacak), c.openOutputStream(u)); yolla("PaketYazildi", "OK|" + ad); return; }
                String isim = null; Cursor q = c.query(u, new String[] { OpenableColumns.DISPLAY_NAME }, null, null, null);
                if (q != null) { try { if (q.moveToFirst()) isim = q.getString(0); } finally { q.close(); } }
                if (isim == null) isim = u.getLastPathSegment(); kopyala(c.openInputStream(u), new FileOutputStream(hedef));
                yolla("DosyaGeldi", "OK|" + isim.replace('|', '_') + "|" + hedef.getAbsolutePath());
            } catch (Throwable t) { yolla(kod == SEC ? "DosyaGeldi" : "PaketYazildi", "HATA|" + t.getMessage()); }
        } }).start();
    }
}
