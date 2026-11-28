# Coverage of the knowledge base against a scanned item list (same lookup rules as ZBGuide.exe).
import glob, re, sys, collections
def norm(s): return re.sub(r'\s+','',s.lower())
keys=set()
for f in glob.glob('kb/*.txt'):
    for l in open(f,encoding='utf-8'):
        if l.strip().startswith('=='):
            for k in l.strip()[2:].split(';'):
                if norm(k): keys.add(norm(k))
def find(p):
    n=norm(p); parts=n.split(':')
    if n in keys: return 'exact'
    if len(parts)>=3 and parts[0]+':'+parts[-1] in keys: return 'exact'
    last=parts[-1]; d=last.find('.')
    if 0<d<=2 and ':'.join(parts[:-1])+':'+last[d+1:] in keys: return 'exact'
    for k in range(len(parts)-1,0,-1):
        if ':'.join(parts[:k])+':*' in keys: return 'wild'
    return 'none'
items=[l.strip() for l in open(sys.argv[1],encoding="utf-8") if l.strip() and not l.startswith("#")]
items=[i for i in items if ':' in i and not i.startswith(('ZBGProbe',)) and 'ZBGProbe' not in i]
c=collections.Counter(); miss=collections.Counter(); byp=collections.defaultdict(collections.Counter)
for i in items:
    r=find(i); c[r]+=1; byp[i.split(':')[0]][r]+=1
    if r=='none': miss[i.split(':')[0]]+=1
print(len(items), dict(c))
for p,v in sorted(byp.items(), key=lambda x:-sum(x[1].values()))[:30]: print(' ',p,dict(v))
