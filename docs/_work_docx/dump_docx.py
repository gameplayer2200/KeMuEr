import sys, zipfile, re
from xml.etree import ElementTree as ET

NS = {'w': 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}

def para_text(p):
    out = []
    for node in p.iter():
        tag = node.tag.split('}')[-1]
        if tag == 't' and node.text:
            out.append(node.text)
        elif tag == 'tab':
            out.append('\t')
        elif tag in ('br', 'cr'):
            out.append('\n')
    return ''.join(out)

def style(p):
    pPr = p.find('w:pPr', NS)
    if pPr is None:
        return ''
    ps = pPr.find('w:pStyle', NS)
    return ps.get('{%s}val' % NS['w']) if ps is not None else ''

def dump(path):
    with zipfile.ZipFile(path) as z:
        root = ET.fromstring(z.read('word/document.xml'))
    body = root.find('w:body', NS)
    print('=====', path)
    for i, el in enumerate(body):
        tag = el.tag.split('}')[-1]
        if tag == 'p':
            txt = para_text(el).strip()
            if txt:
                st = style(el)
                print(f'[P{i}]' + (f' <{st}>' if st else '') + ' ' + txt)
        elif tag == 'tbl':
            print(f'[TABLE {i}]')
            for ri, tr in enumerate(el.findall('w:tr', NS)):
                cells = []
                for tc in tr.findall('w:tc', NS):
                    cells.append(' '.join(para_text(p).strip() for p in tc.findall('w:p', NS)).strip())
                print(f'  R{ri}: ' + ' | '.join(cells))

for path in sys.argv[1:]:
    dump(path)
