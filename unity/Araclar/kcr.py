import struct, numpy as np
def load(p):
    b=open(p,'rb').read(); o=4
    def i():
        nonlocal o; v=struct.unpack_from('<i',b,o)[0]; o+=4; return v
    def f(n):
        nonlocal o; v=struct.unpack_from('<%df'%n,b,o); o+=4*n; return v
    def s():
        nonlocal o; n=i(); v=b[o:o+n].decode('utf8','replace'); o+=n; return v
    assert b[:4]==b'KCR2'
    mats=[]
    for k in range(i()):
        mats.append(dict(name=s(),color=f(4),metal=f(1)[0],smooth=f(1)[0],emis=f(3),alpha=i(),tex=s()))
    parts=[]
    for k in range(i()):
        p_=dict(name=s(),pivot=f(3),subs=[])
        for q in range(i()):
            mi=i(); nv=i()
            def arr(c):
                nonlocal o; a=np.frombuffer(b,'<f4',nv*c,o).reshape(nv,c).copy(); o+=4*nv*c; return a
            V=arr(3);N=arr(3);U=arr(2); ni=i(); I=np.frombuffer(b,'<i4',ni,o).reshape(-1,3).copy(); o+=4*ni
            p_['subs'].append(dict(m=mi,V=V,N=N,U=U,I=I))
        parts.append(p_)
    return mats,parts
