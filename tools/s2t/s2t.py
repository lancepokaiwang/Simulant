import sys,os,re
from opencc import OpenCC
cc=OpenCC('s2twp')
HAN=re.compile(r'[一-鿿]')
def conv(t): return cc.convert(t) if HAN.search(t) else t
def convert_source(s):
    out=[]; i=0; n=len(s); changed=0
    def emit_text(t):
        nonlocal changed
        c=conv(t)
        if c!=t: changed+=1
        out.append(c)
    def code(i,in_hole):
        # parse code until end, or until matching '}' when in_hole
        depth=0
        while i<n:
            c=s[i]; d=s[i:i+2]
            if d=='//':
                j=s.find('\n',i); j=n if j<0 else j; out.append(s[i:j]); i=j; continue
            if d=='/*':
                j=s.find('*/',i); j=n if j<0 else j+2; out.append(s[i:j]); i=j; continue
            if c=="'":
                j=i+1
                while j<n and s[j]!="'":
                    j+=2 if s[j]=='\\' else 1
                out.append(s[i:j+1]); i=j+1; continue
            m=re.match(r'(\$@|@\$|\$|@)?"',s[i:i+3])
            if m and (c=='"' or c in '$@'):
                pre=m.group(1) or ''; interp='$' in pre; verb='@' in pre
                out.append(pre+'"'); i+=len(pre)+1; buf=[]
                while i<n:
                    ch=s[i]
                    if verb:
                        if ch=='"':
                            if s[i+1:i+2]=='"': buf.append('""'); i+=2; continue
                            break
                    else:
                        if ch=='\\': buf.append(s[i:i+2]); i+=2; continue
                        if ch=='"': break
                    if interp and ch=='{':
                        if s[i+1:i+2]=='{': buf.append('{{'); i+=2; continue
                        emit_text(''.join(buf)); buf=[]; out.append('{'); i=code(i+1,True); out.append('}'); i+=1; continue
                    if interp and ch=='}' and s[i+1:i+2]=='}': buf.append('}}'); i+=2; continue
                    buf.append(ch); i+=1
                emit_text(''.join(buf)); out.append('"'); i+=1; continue
            if in_hole:
                if c in '({[': depth+=1
                elif c in ')]': depth-=1
                elif c=='}':
                    if depth==0: return i
                    depth-=1
                # format specifier / alignment inside hole: copy raw until '}' at depth0
                elif c==':' and depth==0 and s[i+1:i+2]!=':' and s[i-1:i]!=':' and '?' not in s[max(0,i-200):i].split('{')[-1]:
                    j=i
                    while j<n and s[j]!='}': j+=1
                    out.append(s[i:j]); return j
            out.append(c); i+=1
        return i
    code(0,False)
    return ''.join(out),changed
def skeleton(s):
    # code with string contents blanked: used to verify only literal text changed
    r,_=convert_source_blank(s); return r
def convert_source_blank(s):
    global conv
    old=conv; marks=[]
    conv=lambda t:'\x00'*0
    try: r=convert_source(s)
    finally: conv=old
    return r
if __name__=='__main__':
    root=sys.argv[1]; apply=len(sys.argv)>2 and sys.argv[2]=='--apply'; tot=0; files=0; bad=[]
    for dp,_,fs in os.walk(root):
        if any(x in dp for x in ('/bin','/obj','/Costura64')): continue
        for f in fs:
            if not f.endswith('.cs'): continue
            p=os.path.join(dp,f); raw=open(p,'rb').read(); bom=raw[:3]==b'\xef\xbb\xbf'; s=raw.decode('utf-8-sig')
            new,ch=convert_source(s)
            if ch==0: continue
            if skeleton(s)!=skeleton(new): bad.append(p); continue
            tot+=ch; files+=1
            if apply: open(p,'wb').write((b'\xef\xbb\xbf' if bom else b'')+new.encode())
    print('files',files,'literal segments changed',tot,'skeleton-mismatch',bad)
