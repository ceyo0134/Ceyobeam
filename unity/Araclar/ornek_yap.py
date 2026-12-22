"""parts.npz -> ornek_araba.cybem : mod paketindeki, isimleri dogru, ornek araba (GLB)."""
import sys, json, struct, numpy as np
D = np.load(sys.argv[1]); P, N, U, M, A, S = [D[k] for k in 'PNUMAS']; dokuK = sys.argv[2]; OUT = sys.argv[3]
AD = ['govde', 'kaput', 'tampon_on', 'tampon_arka', 'bagaj', 'kapi_sol_on', 'kapi_sag_on', 'kapi_sol_arka', 'kapi_sag_arka', 'ayna_sol', 'ayna_sag', 'camurluk_sol', 'camurluk_sag',
      'teker_sol_on', 'teker_sag_on', 'teker_sol_arka', 'teker_sag_arka', 'fren_sol_on', 'fren_sag_on', 'fren_sol_arka', 'fren_sag_arka']
DU = [None, 'cam_on', 'cam_arka', 'cam_sol_on', 'cam_sag_on', 'cam_sol_arka', 'cam_sag_arka', 'far_sol', 'far_sag', 'stop_sol', 'stop_sag']
MAT = [('boya', (.05, .20, .74), .3, .14, None), ('siyah_parlak', (.018, .018, .02), .2, .18, None), ('siyah_mat', (.02, .02, .022), 0, .86, None), ('jant', (.6, .6, .62), .55, .38, None), ('ayna', (.8, .82, .85), .95, .05, None),
       ('metal', (.66, .66, .68), .6, .34, None), ('cam', (.02, .025, .03), 0, .05, None), ('far', (1, 1, 1), .1, .1, 0), ('lastik', (1, 1, 1), 0, .82, 1), ('fren', (1, 1, 1), .3, .6, 2), ('ic_mekan', (.17, .16, .155), 0, .7, None), ('motor', (.22, .22, .23), .4, .58, None), ('stop', (1, 1, 1), .1, .1, 0)]
bin_ = bytearray(); views = []; accs = []
def view(b, t=None):
    while len(bin_) % 4: bin_.append(0)
    v = dict(buffer=0, byteOffset=len(bin_), byteLength=len(b)); bin_.extend(b)
    if t: v['target'] = t
    views.append(v); return len(views) - 1
def acc(a, tip, ct, t, mm=False):
    d = dict(bufferView=view(a.tobytes(), t), componentType=ct, count=len(a), type=tip)
    if mm: d['min'] = a.min(0).tolist(); d['max'] = a.max(0).tolist()
    accs.append(d); return len(accs) - 1
def ad(a, s, m):
    if s and s < len(DU): return DU[s]
    if m == 11: return 'motor'
    if m == 10 and a == 0: return 'ic_mekan'
    return AD[a]
isim = np.array([ad(a, s, m) for a, s, m in zip(A, S, M)]); nodes = []; meshes = []
for k in AD[:1] + AD[1:] + DU[1:] + ['motor', 'ic_mekan']:
    pr = []
    for m in range(13):
        q = (isim == k) & (M == m)
        if not q.any(): continue
        f = np.concatenate([P[q].reshape(-1, 3), N[q].reshape(-1, 3), U[q].reshape(-1, 2)], 1).astype('f4'); f = np.round(f, 4)
        f[:, 0] *= -1; f[:, 3] *= -1; f[:, 7] = 1 - f[:, 7]                     # glTF: +X sol taraf, doku ustten
        v, i = np.unique(f, axis=0, return_inverse=True); i = i.reshape(-1, 3)[:, [0, 2, 1]]
        n = v[:, 3:6].copy(); n /= np.maximum(np.linalg.norm(n, axis=1), 1e-6)[:, None]
        big = len(v) > 65535; i = i.ravel().astype('<u4' if big else '<u2')
        at = dict(POSITION=acc(v[:, :3].astype('<f4').copy(), 'VEC3', 5126, 34962, True), NORMAL=acc(n.astype('<f4'), 'VEC3', 5126, 34962))
        if MAT[m][4] is not None: at['TEXCOORD_0'] = acc(v[:, 6:8].astype('<f4').copy(), 'VEC2', 5126, 34962)
        pr.append(dict(attributes=at, indices=acc(i, 'SCALAR', 5125 if big else 5123, 34963), material=m))
    if pr: meshes.append(dict(name=k, primitives=pr)); nodes.append(dict(name=k, mesh=len(meshes) - 1))
imgs = [dict(mimeType='image/png', bufferView=view(open(dokuK + '/' + f + '.png', 'rb').read())) for f in ('far', 'lastik', 'fren')]
mats = []
for n, c, me, ro, t in MAT:
    p = dict(baseColorFactor=[*c, .7 if n == 'cam' else 1], metallicFactor=me, roughnessFactor=ro)
    if t is not None: p['baseColorTexture'] = dict(index=t)
    m = dict(name=n, pbrMetallicRoughness=p); 
    if n == 'cam': m['alphaMode'] = 'BLEND'
    mats.append(m)
while len(bin_) % 4: bin_.append(0)
g = dict(asset=dict(version='2.0', generator='Ceyobeam ornek', copyright='BMW M3 (G80), alex20010804, Sketchfab, CC BY 4.0 (parcalara bolundu)', extras=dict(ceyobeam=dict(hiz=320, guc=510, agirlik=1650, tutus=1, suspansiyon=1, fren=1, saglamlik=1, cekis='arka'))),
         scene=0, scenes=[dict(nodes=list(range(len(nodes))))], nodes=nodes, meshes=meshes, materials=mats, textures=[dict(source=i) for i in range(3)], images=imgs, accessors=accs, bufferViews=views, buffers=[dict(byteLength=len(bin_))])
j = json.dumps(g, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4)
with open(OUT, 'wb') as f: f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(bin_)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(bin_), b'BIN\0') + bin_)
print('ornek', 28 + len(j) + len(bin_), 'bayt', [n['name'] for n in nodes])
