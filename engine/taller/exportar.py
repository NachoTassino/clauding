# sirve la pagina y recibe las hojas que el juego lee: python exportar.py <carpeta de la pagina> <art/actors> [puerto]. En la pagina: await taller.saves(['acaro', ...])
import http.server, json, pathlib, struct, sys, zlib
page, actors = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
def png(w, h, px):
    piece = lambda k, d: struct.pack('>I', len(d)) + k + d + struct.pack('>I', zlib.crc32(k + d))
    return b'\x89PNG\r\n\x1a\n' + piece(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)) + piece(b'IDAT', zlib.compress(b''.join(b'\0' + px[y * w * 4:(y + 1) * w * 4] for y in range(h)), 9)) + piece(b'IEND', b'')
class Hands(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a): super().__init__(*a, directory=str(page))
    def log_message(self, *a): pass
    def do_POST(self):
        m = json.loads(self.headers['x-sheet']); name = m['name']; assert name.replace('_', '').replace('-', '').isalnum(); px = self.rfile.read(int(self.headers['content-length'])); assert len(px) == m['W'] * m['H'] * 4
        (actors / (name + '.png')).write_bytes(png(m['W'], m['H'], px)); f = actors / 'actors.txt'; l = [x for x in f.read_text().splitlines() if x and x.split()[0] != name] + [f"{name} {m['w']} {m['h']} {m['ax']} {m['ay']}"]; f.write_text('\n'.join(sorted(l)) + '\n'); self.send_response(200); self.end_headers(); self.wfile.write(b'ok')
http.server.ThreadingHTTPServer(('127.0.0.1', int(sys.argv[3]) if len(sys.argv) > 3 else 8793), Hands).serve_forever()
