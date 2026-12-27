# CEYOBEAM MOD

Kullanıcı sana bu zip'i ve bir 3D araba modeli verdi.
Kullanıcının istediği mod adı: **{AD}** (dosyanın adı tam olarak `{AD}.cybem` olsun).
Görevin: arabayı parçalara ayrılmış, **kendi motoru, şaftı ve radyatörü olan**, oyunda çalışan **tam** bir `.cybem` dosyası yapmak.

| Dosya | Ne işe yarar |
|---|---|
| `bol.py` | Arabayı parçalara böler, `.cybem` yazar |
| `motor.py` | Motoru üretir, denetler, arabaya takar |
| `MOTOR_REHBERI.md` | **Yapay zekâ için** motor, şaft ve radyatörün ayrıntılı şeması |
| `INSAN_REHBERI.md` | Blender'la elle yapanlar için rehber (yapay zekâ okumasa da olur) |
| `kontrol.py` | Bitmiş dosyayı denetler |
| `ornek_araba.cybem`, `ornek_motor.glb`, `ornek_tir.cybem` | Doğru yapılmış örnekler |

## Yap

1. Model hangi uzantıda olursa olsun kabul et, GLB'ye çevir (sıkıştırmasız, dokular içinde).
2. Elle bölme, hazır aracı çalıştır:
   `python bol.py model.glb "{AD}.cybem"`
   Tekeri jantıyla birlikte ayırır; kaput, bagaj, tampon, kapı, cam ve iç mekânı böler; yönü ve birimi düzeltir.
3. Çıkan `onizleme.png` resmine **kendin bak**. Her parça ayrı renktedir. Yanlışsa düzelt ve tekrar çalıştır:
   - ÖN yazısı arabanın arkasındaysa: `--on -z` (ya da `z`, `x`, `-x`; modelin kendi ekseni)
   - Bir parça yanlış yerdeyse: `--ata "modeldeki_adi=kaput"` (adları araç yazar, birden çok verilebilir)
4. `SONUC: TAMAM` yazana kadar bitirme. `HATA` varsa düzelt.
5. Teker resimde yamuk, eksik ya da garipse uğraşma, oyunun hazır tekerini tak: `--teker bavara`
6. Kullanıcı motor sesi verdiyse 16 bit PCM WAV'a çevir, `--ses motor.wav` ekle (devrini biliyorsan `--devir 3000`). Vermediyse uydurma.
7. **Araba bittikten sonra** motoru yap ve tak (aşağıda). Sıra önemli: `bol.py` yeniden çalışırsa motor silinir, tekrar takılır.

## Motor, şaft, radyatör

Oyunda motor gerçekten çalışır: piston basıncı hesaplanır, arabayı pistonlar iter, çarpınca ezilir, zorlanınca patlar.
Önce **`MOTOR_REHBERI.md` dosyasını oku**, sonra:

```
python motor.py olc "{AD}.cybem"
python motor.py yap motorum.glb --araba "{AD}.cybem" --yer on --silindir 4 --cekis arka --renk 1040A0
python motor.py tak "{AD}.cybem" motorum.glb
```

- `--yer`: gerçek arabada motor neredeyse orası. `on`, `orta` (R8, i8), `arka` (911).
- `yap` sana **çalışan bir iskelet** verir. Onu olduğu gibi bırakma: `motor.py` içindeki `uret` bölümünde kapağı, boruları, rengi bu arabanın motoruna benzet ya da kendi parçalarını aynı isimle yaz.
- `motor_onizleme.png` resmini **aç ve bak**. Motor kaputtan taşmasın, pistonlar biyele bağlı olsun.
- Motor takmazsan oyun kendi hazır motorunu koyar. Araba yine çalışır ama herkesle aynı motor olur.

## Tır, kamyon ve otobüs

**Dorse çekiciye yapışık olmasın.** Oyunda dorse ayrı bir araçtır: çekici dönünce bağlantı yerinden kırılır, bırakılıp yeniden bağlanabilir.

1. Modeli çekici ve dorse **bağlı dururken** ver, `bol.py` dorseyi kendisi ayırır:
   - Dorse ayrı nesneyse: `python bol.py tir.glb "{AD}.cybem" --dorse "trailer" --eksik-tamam` (nesnenin adından bir parça, birden çok verilebilir)
   - Ayrı değilse: `python bol.py tir.glb "{AD}.cybem" --dorse-bol 0.38 --on z --eksik-tamam` (aracın önünden başlayıp boyunun %38'inden geride kalan her nesne dorse olur; `--on` kabinin baktığı yön)
2. `onizleme.png` resminde dorse **koyu mavi** olur. Çekicinin arka tekerleri mavi olmasın, dorsenin tekerleri mavi olsun.
3. Çekici ile dorse tek parça örülmüşse (aynı nesne, birbirine değiyor) önce ikisini ayır.
4. **Çok teker:** kaç aks olursa olsun hepsi döner. Fazla tekerleri `teker_sol_arka_2`, `teker_sag_arka_2` diye adlandır ya da `teker_sol_arka` içinde bırak, oyun ayırır. Yan yana çift lastik tek teker sayılır.
5. Elle ad verirsen dorsenin **bütün** parçaları `d_` ile başlar:

| Ad | Nedir |
|---|---|
| `d_govde` | Kasa, şasi, kapaklar |
| `d_teker_sol_1`, `d_teker_sag_1`, `d_teker_sol_2` ... | Dorse tekerleri, önden arkaya |
| `d_ayak` | Destek ayakları |
| `d_pim` | Merkezi (pivot) bağlantı noktasında olan küçük parça. Yoksa oyun çekicinin arka aksının üstünü alır |

Kamyon ve otobüste dorse yoktur, `--dorse` yazma. `ayarlar.json` içinde `agirlik` 6000, `hiz` 140, `guc` 500 iyi başlangıçtır.

## En çok yapılan hatalar

- **Teker yamuk:** Bazı modeller direksiyonu kırık çizilir. Ön tekerler düz dursun. `bol.py` düzeltir, sen sonradan elle döndürme.
- **Araba zıplıyor:** Boyu yanlış ya da tekerin ortası kaymış. Araba gerçek boyunda (metre) olsun, sağ ve sol teker aynı boyda ve karşılıklı dursun.
- **Teker gazda kopuyor:** Tekere fren, aks ya da çamurluk karışmış. Tekerde yalnız lastik ve jant olsun.
- **Araba gitmiyor:** Lastik gövdede kalmış. Lastik ve jant aynı parçada olsun.
- **Motor takılmadı, hazır motor geldi:** Parçanın merkezi (pivot) yanlış ya da piston sayısı 3, 4, 6 değil. `python motor.py bak motorum.glb` nedenini yazar.
- `bol.py` çalıştıktan sonra tekerin yerini, boyunu, eksenini (pivot) değiştirme. Dosyayı başka programla yeniden kaydetme.
- Teker için fizik ya da ağırlık yazma, oyun Bavara'nın teker fiziğini kendisi koyar.

## Yapma

- Yarım, örnek ya da "deneme" sürümü verme. Tek seferde tam dosyayı ver.
- Jantı lastikten ayırma. Teker = lastik + jant, tek parça.
- Arabayı ters çevirme: ön +Z, yukarı +Y, sol +X.
- Modeli yeniden çizme, basitleştirme, renklerini değiştirme. 150 bin üçgenden ağırsa yalnızca üçgen azalt.
- Kırılma noktası ya da animasyon koyma, oyun kendisi yapar.
- İnternetten lisansını bilmediğin motor modeli koyma. Kendin üret.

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
ic_mekan
teker_sol_arka_2 ...   (çok akslı araçta fazla tekerler)
d_...           (dorse parçaları)
m_...           (motor parçaları, MOTOR_REHBERI.md)
```

`.cybem` = uzantısı değiştirilmiş GLB. En sonda `python kontrol.py "{AD}.cybem"` çalıştır.
Dosya adını kullanıcı belirler; aynı isim oyunda eski arabanın üstüne yazar.

Sonunda dosyayı ver ve şunu yaz:
"Oyunda MODLAR > MOD YÜKLE'ye bas, bu dosyayı seç. Motoru görmek için oyunda MOTOR tuşuna bas."
