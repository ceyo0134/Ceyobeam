# Ceyobeam (Unity 6)

BeamNG tarzı, Android için gerçek zamanlı yumuşak gövdeli araç hasarı oyunu. **Geliştirici:** ceyo0134

- `Assets/Scripts/Cekirdek`: Unity'den bağımsız fizik (nokta-yay gövde, süspansiyon, lastik, motor, hasar) ve şehir üretimi. Saniyede 2000 adım.
- `Assets/Scripts/Oyun`: görüntü, kamera, arayüz, ses, efekt ve otomatik test robotu.
- `Araclar`: araç modelini parçalara bölen ve iskeleti kuran Python betikleri.
- Derleme: GitHub Actions → **Ceyobeam Unity**. Gerekli gizli bilgiler: `UNITY_EMAIL`, `UNITY_PASSWORD`.

## Araç modeli
Oyunda yalnızca Bavara M Sport var; Kirvana City (Ceyo City) projesinden alındı.
Kaynak model: "BMW M3 (G80)", alex20010804, Sketchfab, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
Model parçalara bölündü, yeniden adlandırıldı, logoları karartılmış sürümü kullanıldı. Motor bölmesi ve iç mekan aynı projedeki karbon kitli sürümden sadeleştirildi.
