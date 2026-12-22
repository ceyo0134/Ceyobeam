"""parts.npz -> bavara_teker.glb : tek teker (sol taraf, merkezi 0, dis yuzu +X). Mod paketinde ve oyunda yedek teker."""
import sys, json, struct, numpy as np
D = np.load(sys.argv[1]); q = D['A'] == 13; P, N, U, M = [D[k][q] for k in 'PNUM']; dk = sys.argv[2]
lo, hi = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0); P = (P - (lo + hi) / 2) * [-1, 1, 1]; N = N * [-1, 1, 1]; U = U * [1, -1] + [0, 1]     # oyunda sol = -x, glTF'te sol = +x
MAT = {3: ('jant', [.6, .6, .62, 1], .55, .38, None), 8: ('lastik', [1, 1, 1, 1], 0, .82, 'lastik'), 9: ('fren_disk', [1, 1, 1, 1], .3, .6, 'fren'), 1: ('siyah', [.018, .018, .02, 1], .2, .18, None), 2: ('siyah_mat', [.02, .02, .022, 1], 0, .86, None), 5: ('metal', [.66, .66, .68, 1], .6, .34, None)}
b = bytearray(); vw = []; ac = []; pr = []; mats = []; imgs = []
def vi(d, t=None):
    while len(b) % 4: b.append(0)
    vw.append(dict(buffer=0, byteOffset=len(b), byteLength=len(d), **({'target': t} if t else {}))); b.extend(d); return len(vw) - 1
def acc(a, tip, ct, t, mm=False):
    d = dict(bufferView=vi(a.tobytes(), t), componentType=ct, count=len(a), type=tip)
    if mm: d.update(min=a.min(0).tolist(), max=a.max(0).tolist())
    ac.append(d); return len(ac) - 1
for m in np.unique(M):
    s = M == m; f = np.concatenate([P[s], N[s], U[s]], 2).reshape(-1, 8).astype('<f4').round(4); v, i = np.unique(f, axis=0, return_inverse=True); i = i.reshape(-1, 3)[:, [0, 2, 1]].ravel()
    n = v[:, 3:6] / np.maximum(np.linalg.norm(v[:, 3:6], axis=1), 1e-6)[:, None]; ad, c, me, ro, t = MAT[int(m)]; p = dict(baseColorFactor=c, metallicFactor=me, roughnessFactor=ro)
    if t: imgs.append(dict(mimeType='image/png', bufferView=vi(open('%s/%s.png' % (dk, t), 'rb').read()))); p['baseColorTexture'] = dict(index=len(imgs) - 1)
    mats.append(dict(name='bavara_' + ad, pbrMetallicRoughness=p)); pr.append(dict(attributes=dict(POSITION=acc(v[:, :3].copy(), 'VEC3', 5126, 34962, True), NORMAL=acc(n.astype('<f4'), 'VEC3', 5126, 34962), TEXCOORD_0=acc(v[:, 6:].copy(), 'VEC2', 5126, 34962)), indices=acc(i.astype('<u2'), 'SCALAR', 5123, 34963), material=len(mats) - 1))
while len(b) % 4: b.append(0)
g = dict(asset=dict(version='2.0', copyright='BMW M3 (G80) tekeri, alex20010804, Sketchfab, CC BY 4.0'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name='bavara_teker', mesh=0)], meshes=[dict(name='bavara_teker', primitives=pr)], materials=mats, textures=[dict(source=i) for i in range(len(imgs))], images=imgs, accessors=ac, bufferViews=vw, buffers=[dict(byteLength=len(b))])
j = json.dumps(g, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4); open(sys.argv[3], 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(j) + len(b)) + struct.pack('<I4s', len(j), b'JSON') + j + struct.pack('<I4s', len(b), b'BIN\0') + b)
print(sum(ac[p['indices']]['count'] for p in pr) // 3, 'ucgen', len(b), 'bayt', (hi - lo).round(3), [m['name'] for m in mats])
