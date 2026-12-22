#!/usr/bin/env python3
"""Ceyobeam mod denetimi:  python kontrol.py araba.cybem
Basit isim hatalarini duzeltir ve dosyayi yeniden yazar. HATA yazarsa oyun dosyayi acmaz."""
import json, os, re, struct, sys

ES = [('ayna', 'ayna aynasi mirror'), ('ic_mekan', 'icmekan interior'), ('far', 'far fari headlight'), ('stop', 'stop stopu taillight'), ('cam', 'cam cami glass window windshield'),
      ('kaput', 'kaput kaputu hood bonnet'), ('bagaj', 'bagaj bagaji trunk'), ('tampon', 'tampon tamponu bumper'), ('kapi', 'kapi kapisi door'), ('camurluk', 'camurluk camurlugu fender'),
      ('teker', 'teker tekerlek tekeri wheel lastik tire tyre jant'), ('fren', 'fren freni kaliper brake caliper'), ('motor', 'motor motoru engine'), ('govde', 'govde govdesi body kasa sasi chassis')]
ES = [(a, b.split()) for a, b in ES]
TEKER = ['teker_sol_on', 'teker_sag_on', 'teker_sol_arka', 'teker_sag_arka']
TR = str.maketrans('ıİIşŞçÇğĞüÜöÖâîû', 'iiissccgguuooaiu')
hata, uyari, duzelt = [], [], []


def sade(s):
    s = re.sub(r'(?<=[a-zçğıöşü0-9])(?=[A-ZÇĞİÖŞÜ])', '_', s or '').replace('\u0307', '')
    return '_'.join(re.findall(r'[a-z0-9]+', s.translate(TR).lower()))


def coz(ad):
    """Bilinen parca adini dondurur; taninmiyorsa None, eksikse (None, neden)."""
    tur = 99; yan = yer = ''
    for t in sade(ad).replace('ic_mekan', 'icmekan').split('_'):
        t = t.rstrip('0123456789')
        if t in ('sol', 'left'): yan = 'sol'
        elif t in ('sag', 'right'): yan = 'sag'
        elif t in ('on', 'front'): yer = 'on'
        elif t in ('arka', 'rear', 'back'): yer = 'arka'
        elif t:
            for i, (_, l) in enumerate(ES):
                if t in l:
                    tur = min(tur, i)
                    if t == 'windshield' and not yer: yer = 'on'
    if tur == 99: return None
    k = ES[tur][0]
    if k in ('ic_mekan', 'kaput', 'bagaj', 'motor', 'govde'): return k
    if k in ('far', 'stop'): return k + '_' + yan if yan else k
    if k == 'ayna': return 'ayna_' + yan if yan else None
    if k == 'tampon': return 'tampon_' + yer if yer else None
    if k == 'camurluk': return 'govde' if yer == 'arka' else 'camurluk_' + yan if yan else None
    if k == 'cam': return '_'.join(['cam', yan, yer or 'on']) if yan else 'cam_' + yer if yer else 'cam'
    if k == 'kapi': return 'kapi_%s_%s' % (yan, yer or 'on') if yan else None
    return '%s_%s_%s' % (k, yan, yer) if yan and yer else None


def carp(a, b): return [sum(a[k * 4 + r] * b[s * 4 + k] for k in range(4)) for s in range(4) for r in range(4)]


def matris(n):
    if 'matrix' in n: return n['matrix']
    t = n.get('translation', [0, 0, 0]); x, y, z, w = n.get('rotation', [0, 0, 0, 1]); s = n.get('scale', [1, 1, 1])
    return [(1 - 2 * (y * y + z * z)) * s[0], 2 * (x * y + z * w) * s[0], 2 * (x * z - y * w) * s[0], 0, 2 * (x * y - z * w) * s[1], (1 - 2 * (x * x + z * z)) * s[1], 2 * (y * z + x * w) * s[1], 0,
            2 * (x * z + y * w) * s[2], 2 * (y * z - x * w) * s[2], (1 - 2 * (x * x + y * y)) * s[2], 0, t[0], t[1], t[2], 1]


def denetle(yol):
    d = open(yol, 'rb').read()
    if d[:2] == b'PK': return hata.append('Bu bir zip. Icindeki .cybem dosyasini ver.')
    if d[:4] != b'glTF' or struct.unpack_from('<I', d, 4)[0] != 2: return hata.append('Dosyanin ici GLB (glTF 2.0) degil. GLB olarak kaydet, uzantisini .cybem yap.')
    o, js, bn = 12, None, b''
    while o + 8 <= len(d):
        n, t = struct.unpack_from('<I4s', d, o); o += 8
        if o + n > len(d): return hata.append('Dosya yarim kalmis.')
        if t == b'JSON': js = d[o:o + n]
        elif t == b'BIN\0' and not bn: bn = d[o:o + n]
        o += n
    if js is None or not bn: return hata.append('Model verisi yok (butun veriler GLB icinde olmali).')
    g = json.loads(js.decode('utf8')); degisti = False
    ek = ' '.join(g.get('extensionsRequired', []))
    if 'draco' in ek or 'meshopt' in ek: hata.append('Sikistirilmis (%s). Sikistirmasiz kaydet.' % ek)
    if 'basisu' in ek or 'webp' in ek or 'avif' in ek: hata.append('Dokular PNG ya da JPG olmali (%s).' % ek)
    if any('uri' in b for b in g.get('buffers', [])): hata.append('Model verisi baska dosyada. Hepsi tek GLB icinde olsun.')
    if any('bufferView' not in i and not i.get('uri', '').startswith('data:') for i in g.get('images', [])): hata.append('Doku dosyanin icinde degil. Dokulari GLB icine gom.')
    nodes, meshes, acc = g.get('nodes', []), g.get('meshes', []), g.get('accessors', [])
    kutu, ucgen, gorulen, tanimsiz = {}, 0, set(), []

    def gez(i, ust, parca):
        nonlocal ucgen, degisti
        n = nodes[i]; m = carp(ust, matris(n)); ad = n.get('name', '')
        k = None if parca in TEKER else coz(ad)
        if k is None and 'mesh' in n and parca is None: k = coz(meshes[n['mesh']].get('name', ''))
        if k:
            parca = k
            if ad != k: duzelt.append('%r -> %s' % (ad, k)); n['name'] = k; degisti = True
        if 'mesh' in n:
            if parca is None: tanimsiz.append(ad or '(adsiz)')
            p = parca or 'govde'; gorulen.add(p); b = kutu.setdefault(p, [[1e18] * 3, [-1e18] * 3])
            for pr in meshes[n['mesh']].get('primitives', []):
                a = acc[pr['attributes']['POSITION']]; ucgen += (acc[pr['indices']]['count'] if 'indices' in pr else a['count']) // 3
                if 'KHR_draco_mesh_compression' in pr.get('extensions', {}): hata.append('Sikistirilmis model (Draco). Sikistirmasiz kaydet.')
                lo, hi = a.get('min'), a.get('max')
                if not lo or not hi: continue
                for c in range(8):
                    q = [(hi if c >> j & 1 else lo)[j] for j in range(3)]
                    for j in range(3):
                        v = m[j] * q[0] + m[4 + j] * q[1] + m[8 + j] * q[2] + m[12 + j]; b[0][j] = min(b[0][j], v); b[1][j] = max(b[1][j], v)
        for c in n.get('children', []): gez(c, m, parca)

    sc = g.get('scenes', []); kok = sc[min(g.get('scene', 0), len(sc) - 1)].get('nodes', []) if sc else []
    if not kok: kok = sorted(set(range(len(nodes))) - {c for n in nodes for c in n.get('children', [])})
    for i in kok: gez(i, [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1], None)
    for p in ['govde'] + TEKER:
        if p not in gorulen: hata.append('Eksik parca: ' + p)
    if tanimsiz: uyari.append('Taninmayan %d parca govdeye sayilacak: %s' % (len(tanimsiz), ', '.join(tanimsiz[:6])))
    if ucgen > 400000: hata.append('%d ucgen: cok agir, 150 binin altina dusur.' % ucgen)
    elif ucgen > 150000: uyari.append('%d ucgen: agir, telefonda yavaslatabilir. Hedef 150 bin.' % ucgen)
    if len(d) > 100 << 20: hata.append('Dosya 100 MB sinirini geciyor.')
    if all(t in kutu for t in TEKER):
        m = {t: [(a + b) / 2 for a, b in zip(*kutu[t])] for t in TEKER}; b = {t: [h - l for l, h in zip(*kutu[t])] for t in TEKER}
        on = [(m[TEKER[0]][j] + m[TEKER[1]][j]) / 2 for j in range(3)]; ar = [(m[TEKER[2]][j] + m[TEKER[3]][j]) / 2 for j in range(3)]; f = [on[j] - ar[j] for j in range(3)]
        if abs(f[1]) > max(abs(f[0]), abs(f[2])): hata.append('Model dik duruyor: yukarisi +Y, onu +Z olmali.')
        elif f[2] < abs(f[0]): uyari.append('Arabanin onu +Z degil (oyun cevirir ama sen duzeltsen daha iyi).')
        ding = max(abs(x) for x in f)
        if not 1.6 < ding < 7: uyari.append('Dingil arasi %.2f: birim metre gorunmuyor (oyun olceklendirir).' % ding)
        ileri = max(range(3), key=lambda j: abs(f[j]))
        for t in TEKER:
            y, z, x = b[t][1], b[t][ileri], b[t][0 if ileri == 2 else 2]
            if max(y, z) > min(y, z) * 1.45 or x > max(y, z) * 1.6: hata.append(t + ' yuvarlak degil: icinde tekerden baska parca var ya da iki teker birlesik.')
        # surucunun solu: yukari x ileri
        k = (f[2] > 0) - (f[2] < 0) if ileri == 2 else (f[0] < 0) - (f[0] > 0); e = 2 - ileri
        if ileri != 1:
            s = [(m[TEKER[i]][e] - m[TEKER[i + 1]][e]) * k for i in (0, 2)]
            if s[0] * s[1] <= 0: hata.append('Teker isimleri karismis: sol ve sag tekerler dogru yerde degil.')
            elif s[0] < 0: uyari.append('Sol ve sag ters gorunuyor (oyun duzeltir).')
    ex = g.setdefault('asset', {}).setdefault('extras', {})
    if 'ceyobeam' not in ex:
        ay = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ayarlar.json')
        if os.path.exists(ay): ex['ceyobeam'] = json.load(open(ay, encoding='utf8')); degisti = True; duzelt.append('ayarlar.json dosyaya yazildi')
        else: uyari.append('Ayarlar yok (asset.extras.ceyobeam).')
    print('Parcalar: ' + ', '.join(sorted(gorulen))); print('Ucgen: %d' % ucgen)
    cik = yol if yol.lower().endswith('.cybem') else os.path.splitext(yol)[0] + '.cybem'
    if degisti or cik != yol:
        j = json.dumps(g, ensure_ascii=False, separators=(',', ':')).encode('utf8'); j += b' ' * (-len(j) % 4); bn += b'\0' * (-len(bn) % 4)
        with open(cik, 'wb') as fo: fo.write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(bn)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(bn), b'BIN\0') + bn)
        print('Yazildi: ' + cik)


if __name__ == '__main__':
    if len(sys.argv) < 2: sys.exit('kullanim: python kontrol.py araba.cybem')
    try: denetle(sys.argv[1])
    except (KeyError, IndexError, ValueError, struct.error) as e: hata.append('Dosya bozuk: %r' % e)
    for x in duzelt: print('DUZELTILDI: ' + x)
    for x in uyari: print('UYARI: ' + x)
    for x in hata: print('HATA: ' + x)
    print('SONUC: ' + ('HATA VAR, duzelt ve tekrar calistir' if hata else 'TAMAM')); sys.exit(1 if hata else 0)
