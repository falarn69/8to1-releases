"""Build EightBit.ttf with Python 3 and the hand-drawn grids in letters.txt.
The source outlines and serialization use the Python standard library only.
Each # is a square. Coordinates are in eighths of an em. The optional
second field is the distance from the baseline to the top of the grid.
"""
import struct
from pathlib import Path
from collections import defaultdict

HERE = Path(__file__).resolve().parent
def pack(fmt, *items):
    return struct.pack('>' + fmt, *items)

def align(data):
    return data + bytes(-len(data) % 4)

def checksum(data):
    return sum(i for (i,) in struct.iter_unpack('>I', align(data))) % 2**32

def contours(pixels):
    """Combine the squares into closed clockwise contours with real counters."""
    edges = defaultdict(set)
    for x, y in sorted(pixels):
        corners = [(x,y), (x,y+1), (x+1,y+1), (x+1,y)]
        for a,b in zip(corners, corners[1:]+corners[:1]):
            if a in edges.get(b, ()):
                edges[b].remove(a)
                if not edges[b]:
                    del edges[b]
            else:
                edges[a].add(b)
    while edges:
        start = a = min(edges)
        path = [a]
        while True:
            if len(path)==1:
                b = min(edges[a])
            else:
                # If two filled cells touch at a corner, turn right.
                u, v = a[0]-path[-2][0], a[1]-path[-2][1]
                b = min(edges[a], key=lambda q:u*(q[1]-a[1])-v*(q[0]-a[0]))
            edges[a].remove(b)
            if not edges[a]:
                del edges[a]
            if b==start:
                break
            a=b
            path.append(a)
        path=[a for prev,a,nxt in zip(path[-1:]+path[:-1],path,path[1:]+path[:1])
              if prev[0]!=nxt[0] and prev[1]!=nxt[1]]
        yield [(128*x,128*y) for x,y in path]

def encode(pixels):
    paths=list(contours(pixels))
    if not paths:
        return b'', (0,0,0,0),0,0
    points = sum(paths,[])
    xs,ys=zip(*points)
    bbox=(min(xs),min(ys),max(xs),max(ys))
    record=pack('5h',len(paths),*bbox)
    end=-1
    for path in paths:
        end+=len(path)
        record+=pack('H',end)
    record+=pack('H',0) + bytes([1])*len(points)
    for values in (xs,ys):
        last=0
        for v in values:
            record+=pack('h',v-last)
            last=v
    return align(record),bbox,len(points),len(paths)

def load():
    chars = {}
    source = (HERE / 'letters.txt').read_text(encoding='utf-8-sig').strip().replace('\r','')
    for block in source.split('\n\n'):
        title,*rows=block.splitlines()
        names,*values=title.split()
        assert len(set(map(len,rows)))==1, title
        assert set(''.join(rows)).issubset({'#','.'}), title
        height=int(values[0]) if values else len(rows)
        cells={(x,height-y-1) for y,row in enumerate(rows)
               for x,val in enumerate(row) if val=='#'}
        for c in names:
            assert ord(c) not in chars,c
            chars[ord(c)]=(cells,len(rows[0])*128+128)
    for code in (32,160,0x202F):
        chars[code]=(set(),384)
    required=set(map(ord,'Ёё№'))|set(range(32,127))|set(range(0x410,0x450))
    assert not required-chars.keys(), ''.join(map(chr, sorted(required-chars.keys())))
    return chars

def build():
    family='EightBit'
    chars=load()
    tables={}
    keys=[0]+sorted(chars)
    chars[0]=chars[ord('□')]
    n=len(keys)
    tables['glyf']=tables['loca']=tables['hmtx']=b''
    points=paths=0
    for k in keys:
        pixels,width=chars[k]
        desc,bbox,mp,mc=encode(pixels)
        points=max(points,mp)
        paths=max(paths,mc)
        tables['loca']+=pack('I',len(tables['glyf']))
        tables['glyf']+=desc
        tables['hmtx']+=pack('Hh',width,bbox[0])
    tables['loca']+=pack('I',len(tables['glyf']))
    xmax=max(w for _,w in chars.values())
    ymax=max(y+1 for cells,_ in chars.values() for _,y in cells)*128
    ymin=min(y for cells,_ in chars.values() for _,y in cells)*128
    tables['maxp']=pack('I14H',0x10000,n,points,paths,0,0,1,0,0,0,0,0,0,0,0)
    tables['head']=pack('IIIIHHqqhhhhHHhhh',0x10000,0x10000,0,0x5F0F3CF5,3,
                        1024,3830000000,3830000000,0,ymin,xmax-128,ymax,0,8,2,1,0)
    tables['hhea']=pack('IhhhH11hH',0x10000,1152,-256,0,xmax,
                        0,128,xmax-128,1,0,0,0,0,0,0,0,n)
    tables['post']=pack('Iihh5I',0x30000,0,-128,128,0,0,0,0,0)
    tables['gasp']=pack('4H',1,1,65535,10)
    # Windows Unicode BMP format 4, compressed into contiguous ranges.
    ranges=[]
    for gid,k in enumerate(keys[1:],1):
        if ranges and ranges[-1][1]+1==k:
            ranges[-1][1]=k
        else:
            ranges.append([k,k,(gid-k)%65536])
    ranges.append([65535,65535,1])
    count=len(ranges)
    power=count.bit_length()-1
    cmap=pack('7H',4,16+8*count,0,2*count,2<<power,power,2*count-(2<<power))
    for field in (1,0,2):
        cmap+=b''.join(pack('H',r[field]) for r in ranges)
        if field==1:
            cmap+=bytes(2)
    cmap+=bytes(2*count)
    tables['cmap']=pack('HHHHIHHI',0,2,0,3,20,3,1,20)+cmap
    names={0:'Copyright 8to1 Launcher contributors.',1:family,2:'Regular',
           3:'8TO1:EightBit:1.00',4:family,5:'Version 1.00',6:family+'-Regular',
           9:'8to1 Launcher',10:'Upright single-weight, eighth-em lettering for 8to1.'}
    records=pack('HHH',0,len(names),6+12*len(names))
    strings=b''
    for nid,name in names.items():
        enc=name.encode('utf-16-be')
        records+=pack('6H',3,1,1033,nid,len(enc),len(strings))
        strings+=enc
    tables['name']=records+strings
    avg=round(sum(w for _,w in chars.values())/len(chars))
    tables['OS/2']=(pack('HhHHH11h',4,avg,400,5,0,650,630,0,120,650,630,0,330,64,250,0)
                    +bytes(10)+pack('4I',0x80000203,0xE06A,0,0)+b'8TO1'
                    +pack('HHHhhhHHIIhhHHH',0xC0,32,max(keys),1152,-256,0,
                         1152,256,5,0,640,896,0,32,1))
    t=len(tables)
    power=t.bit_length()-1
    directory=pack('I4H',65536,t,16<<power,power,t*16-(16<<power))
    data=b''
    for tag,table in sorted(tables.items()):
        offset=12+t*16+len(data)
        if tag=='head':
            adjustment=offset+8
        directory+=tag.encode('ascii')+pack('III',checksum(table),offset,len(table))
        data+=align(table)
    out=bytearray(directory+data)
    out[adjustment:adjustment+4]=pack('I',(0xB1B0AFBA-checksum(out))%2**32)
    assert checksum(out)==0xB1B0AFBA
    (HERE/'EightBit.ttf').write_bytes(out)
    print(n, 'glyphs,',len(out),'bytes')

if __name__=='__main__':
    build()




