# CEYOBEAM MOD

Kullanıcı sana bu zip'i ve bir 3D araba modeli verdi.
Arabayı parçalara böl, tek bir `.cybem` dosyası ver.

- Model hangi uzantıda olursa olsun kabul et, GLB'ye çevir.
- `.cybem` = uzantısı değiştirilmiş GLB. Dokular PNG/JPG olarak içinde olsun, sıkıştırma (Draco, meshopt) kullanma.
- Dosya adını kullanıcı belirler.
- Birim metre, arabanın önü +Z, yukarısı +Y, solu +X, tekerlerin altı 0.
- Bölemediğin parçayı `govde` içinde bırak, görünüşü değiştirme.
- Kırılma noktası koyma, oyun isimlere göre kendisi kurar.
- 150 bin üçgeni geçme.
- `ayarlar.json` içeriğini `asset.extras.ceyobeam` alanına yaz.
- Kullanıcı motor sesi de verdiyse 16 bit PCM WAV'a çevir ve dosyaya göm: `python kontrol.py araba.cybem motor.wav`
  Sesteki motor devrini biliyorsan sonuna ekle (`motor.wav 3000`). Ses verilmediyse uydurma, oyun kendi sesini çalar.
- Bitince `python kontrol.py araba.cybem` çalıştır. Basit isim hatalarını kendisi düzeltir, HATA yazarsa sen düzelt.
- Doğru yapılmış örnek: `ornek_araba.cybem`.

## Parça isimleri (SABİT, harfi harfine aynı yaz)

Sol ve sağ, sürücünün öne bakışına göredir. Her isim ayrı bir node olsun.

Şart:

```
govde
teker_sol_on    teker_sag_on    teker_sol_arka    teker_sag_arka
```

Modelde varsa:

```
kaput           bagaj           tampon_on         tampon_arka
kapi_sol_on     kapi_sag_on     kapi_sol_arka     kapi_sag_arka
camurluk_sol    camurluk_sag    ayna_sol          ayna_sag
cam_on          cam_arka
cam_sol_on      cam_sag_on      cam_sol_arka      cam_sag_arka
far_sol         far_sag         stop_sol          stop_sag
fren_sol_on     fren_sag_on     fren_sol_arka     fren_sag_arka
motor           ic_mekan
```

Tekere yalnızca lastik ve jantı koy (dönen kısım). Dönmeyen kaliper `fren_...` olur.
Camlar ayrı parça olsun, kapıya ya da gövdeye yapışık kalmasın.

Sonunda dosyayı ver ve şunu yaz:
"Oyunda MODLAR > MOD YÜKLE'ye bas, bu dosyayı seç."
