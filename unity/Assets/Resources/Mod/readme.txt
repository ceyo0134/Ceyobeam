# CEYOBEAM MOD

Kullanıcı sana bu zip'i ve bir 3D araba modeli verdi.
Kullanıcının istediği mod adı: **{AD}** (dosyanın adı tam olarak `{AD}.cybem` olsun).
Görevin: arabayı parçalara ayrılmış, oyunda çalışan **tam** bir `.cybem` dosyası yapmak.

## Yap

1. Model hangi uzantıda olursa olsun kabul et, GLB'ye çevir (sıkıştırmasız, dokular içinde).
2. Elle bölme, hazır aracı çalıştır:
   `python bol.py model.glb "{AD}.cybem" --motor motor.glb`
   Tekeri jantıyla birlikte ayırır; kaput, bagaj, tampon, kapı, cam, motor ve iç mekânı böler; yönü ve birimi düzeltir.
3. Çıkan `onizleme.png` resmine **kendin bak**. Her parça ayrı renktedir. Yanlışsa düzelt ve tekrar çalıştır:
   - ÖN yazısı arabanın arkasındaysa: `--on -z` (ya da `z`, `x`, `-x`; modelin kendi ekseni)
   - Bir parça yanlış yerdeyse: `--ata "modeldeki_adi=kaput"` (adları araç yazar, birden çok verilebilir)
4. `SONUC: TAMAM` yazana kadar bitirme. `HATA` varsa düzelt.
5. Teker resimde yamuk, eksik ya da garipse uğraşma, oyunun hazır tekerini tak: `--teker bavara`
6. Kullanıcı motor sesi verdiyse 16 bit PCM WAV'a çevir, `--ses motor.wav` ekle (devrini biliyorsan `--devir 3000`). Vermediyse uydurma.

## Motor (her zaman ekle)

Zip'in içinde hazır bir motor var: `motor.glb`. Her arabaya koy:

`python bol.py model.glb "{AD}.cybem" --motor motor.glb`

- Araç motoru arabanın boyuna göre ölçekler ve **öne**, kaputun altına yerleştirir.
- Motoru arkada olan arabalarda (ör. Porsche 911) ayrıca `--motor-arka` yaz.
- `onizleme.png` üzerinde bak: motor gövdeden ya da kaputtan dışarı taşmamalı.
- Motor `CC BY 4.0` lisanslı: modu paylaşan, yapanın adını (paraverun) yazmalı. `MOTOR_LISANS.txt` dosyasına bak.

## En çok yapılan hatalar

- **Teker yamuk:** Bazı modeller direksiyonu kırık çizilir. Ön tekerler düz dursun. `bol.py` düzeltir, sen sonradan elle döndürme.
- **Araba zıplıyor:** Boyu yanlış ya da tekerin ortası kaymış. Araba gerçek boyunda (metre) olsun, sağ ve sol teker aynı boyda ve karşılıklı dursun.
- **Teker gazda kopuyor:** Tekere fren, aks ya da çamurluk karışmış. Tekerde yalnız lastik ve jant olsun.
- **Araba gitmiyor:** Lastik gövdede kalmış. Lastik ve jant aynı parçada olsun.
- `bol.py` çalıştıktan sonra tekerin yerini, boyunu, eksenini (pivot) değiştirme. Dosyayı başka programla yeniden kaydetme.
- Teker için fizik ya da ağırlık yazma, oyun Bavara'nın teker fiziğini kendisi koyar.

## Yapma

- Yarım, örnek ya da "deneme" sürümü verme. Tek seferde tam dosyayı ver.
- Jantı lastikten ayırma. Teker = lastik + jant, tek parça.
- Arabayı ters çevirme: ön +Z, yukarı +Y, sol +X.
- Modeli yeniden çizme, basitleştirme, renklerini değiştirme. 150 bin üçgenden ağırsa yalnızca üçgen azalt.
- Kırılma noktası koyma, oyun kendisi kurar.

## Parça isimleri (SABİT)

`bol.py` bunları kendisi yazar. Elle düzeltirsen harfi harfine aynı kullan. Sol ve sağ, sürücüye göredir.

```
govde (şart)
teker_sol_on    teker_sag_on    teker_sol_arka    teker_sag_arka (şart)
kaput           bagaj           tampon_on         tampon_arka
kapi_sol_on     kapi_sag_on     kapi_sol_arka     kapi_sag_arka
camurluk_sol    camurluk_sag    ayna_sol          ayna_sag
cam_on          cam_arka
cam_sol_on      cam_sag_on      cam_sol_arka      cam_sag_arka
far_sol         far_sag         stop_sol          stop_sag
fren_sol_on     fren_sag_on     fren_sol_arka     fren_sag_arka
motor           ic_mekan
```

`.cybem` = uzantısı değiştirilmiş GLB. Dosyayı elle değiştirdiysen `python kontrol.py araba.cybem` çalıştır.
Doğru yapılmış örnek: `ornek_araba.cybem`. Dosya adını kullanıcı belirler; aynı isim oyunda eski arabanın üstüne yazar.

Sonunda dosyayı ver ve şunu yaz:
"Oyunda MODLAR > MOD YÜKLE'ye bas, bu dosyayı seç."
