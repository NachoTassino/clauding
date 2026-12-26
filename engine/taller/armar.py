# junta la pagina con el modelo y los dibujos del juego: python armar.py <criatura> <salida.html>, con criatura acaro o ciempies
import base64, pathlib, re, sys
here = pathlib.Path(__file__).parent; b = lambda p: base64.b64encode((here / p).read_bytes()).decode(); r = lambda p: (here / p).read_text(encoding='utf-8'); who = sys.argv[1]; model = r(who + '.js')
s = r('pagina.html').replace('/*CREATURE*/', r('comun.js') + model).replace('/*NAME*/', re.search(r"name: '([^']+)', make", model)[1]).replace('/*HERO*/', b('astronauta.png')).replace('/*OLD*/', b('antes-' + who + '.png') if (here / ('antes-' + who + '.png')).exists() else '')
pathlib.Path(sys.argv[2]).write_text(s, encoding='utf-8', newline='\n')
