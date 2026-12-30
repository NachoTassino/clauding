# junta la pagina con las criaturas: python armar.py <salida.html> [archivos: acaro ciempies ...]; sin decir cuales, todas
import base64, json, pathlib, sys
here = pathlib.Path(__file__).parent; r = lambda p: (here / p).read_text(encoding='utf-8'); b = lambda p: base64.b64encode((here / p).read_bytes()).decode()
TOOLS = {'comun', 'lamina', 'lamina-jugador', 'calco'}; who = sys.argv[2:] or sorted(p.stem for p in here.glob('*.js') if p.stem not in TOOLS)
olds = {k: {'s': s, 'p': b('antes/' + k + '.png')} for k, s in json.loads(r('antes/antes.json')).items()}
# (a file may go on from another: its first line says `// with <file> until <words>`, and all there is of that one before those words comes first)
def whole(w):
    t = r(w + '.js'); first = t.split('\n', 1)[0].strip()
    if not first.startswith('// with '): return t
    base, till = first[8:].split(' until ', 1); return whole(base).split(till, 1)[0] + '\n' + t
# (each in a function of its own: they all call their paints MATS)
s = r('pagina.html').replace('/*COMUN*/', r('comun.js')).replace('/*HERO*/', b('astronauta.png')).replace('/*OLDS*/', json.dumps(olds)).replace('/*CREATURES*/', '\n'.join(f"REG['{w}'] = () => {{\n{whole(w)}\nreturn IT; }};" for w in who))
pathlib.Path(sys.argv[1]).write_text(s, encoding='utf-8', newline='\n')
