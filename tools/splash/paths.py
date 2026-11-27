import numpy as np
from scipy.interpolate import splprep, splev
LAP = [(170,842),(213,838),(289,812),(350,759),(396,691),(436,619),(475,549),(522,483),(582,431)]
INF = [(650,366),(725,350),(800,372),(855,428),(872,500),(852,578),(795,635),(715,662),(640,650),(576,600),(508,505),
       (440,410),(381,375),(312,371),(250,400),(205,453),(192,524),(220,590),(282,634),(360,640),(429,602),(508,505),(587,408),(650,366)]
def build(n=6000):
    pts = np.array(LAP + INF, float)
    tck, _ = splprep([pts[:,0], pts[:,1]], k=3, s=len(pts)*6)
    u = np.linspace(0, 1, n*4)
    x, y = splev(u, tck)
    P = np.stack([x, y], 1)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    S = np.linspace(0, d[-1], n)
    Q = np.stack([np.interp(S, d, P[:,0]), np.interp(S, d, P[:,1])], 1)
    return Q, S
def nearest_s(Q, S, p):
    i = int(np.argmin(np.linalg.norm(Q - np.array(p), axis=1))); return S[i]
def nearest_s_after(Q, S, p, s_min):
    m = S >= s_min
    i = int(np.argmin(np.where(m, np.linalg.norm(Q - np.array(p), axis=1), 1e9))); return S[i]
