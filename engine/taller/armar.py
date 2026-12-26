# junta la pagina con el modelo y los dibujos del juego: python armar.py <astronauta.png> <salida.html>
import base64, pathlib, sys
here = pathlib.Path(__file__).parent; b = lambda p: base64.b64encode(pathlib.Path(p).read_bytes()).decode()
s = (here / 'pagina.html').read_text(encoding='utf-8').replace('/*ACARO*/', (here / 'acaro.js').read_text(encoding='utf-8')).replace('/*HERO*/', b(sys.argv[1])).replace('/*OLD*/', b(here.parent / 'art/actors/acaro.png'))
pathlib.Path(sys.argv[2]).write_text(s, encoding='utf-8', newline='\n')
