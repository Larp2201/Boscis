import sys, numpy as np, math, bpy
from mathutils.bvhtree import BVHTree
from mathutils import Vector
H=sys.argv[1]; group=sys.argv[2].split(','); probe=sys.argv[3].split(',')
T=np.concatenate([np.fromfile(f'{H}/{g}.bin',np.float32).reshape(-1,3,3) for g in group]); own=np.concatenate([np.full(len(np.fromfile(f'{H}/{g}.bin',np.float32))//9,i) for i,g in enumerate(group)])
n=len(T); t=BVHTree.FromPolygons(T.reshape(-1,3).tolist(), np.arange(n*3).reshape(-1,3).tolist())
N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0])
D=[]; K=48
for i in range(K):
    y=1-2*(i+.5)/K; r=math.sqrt(1-y*y); a=i*2.39996; D.append(Vector((r*math.cos(a),y,r*math.sin(a))))
rng=np.random.default_rng(1)
for g in probe:
    P=np.loadtxt(f'{H}/{g}.txt'); 
    if len(P)>9000: P=P[rng.choice(len(P),9000,False)]
    bad=[]
    for p in P:
        o=Vector(p)
        for d in D:
            loc,no,i,dist=t.ray_cast(o,d)
            if i is None: bad.append((*p,*d,999,-1)); continue
            if np.dot(N[i],d)>1e-9: bad.append((*loc,*d,dist,own[i]))
    bad=np.array(bad) if bad else np.zeros((0,8)); miss=bad[bad[:,6]==999]; back=bad[bad[:,6]<999]
    print(g,'points',len(P),'miss',len(miss),'back',len(back))
    def cl(Q,name):
        c={}
        for q in Q: k=tuple(np.floor(q[:3]/4).astype(int)); c.setdefault(k,[]).append(q)
        for k,v in sorted(c.items(),key=lambda x:-len(x[1]))[:14]: v=np.array(v); print('  ',name,len(v),v[:,:3].mean(0).round(1),'dir',v[:,3:6].mean(0).round(2),'mesh',set(v[:,7].astype(int)))
    cl(miss,'miss from'); cl(back,'back at')
