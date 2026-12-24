#!/usr/bin/env python3
"""Monta o trailer: corta as cenas no compasso (roteiro.py), dá cor de cinema, faixas 2.39:1, letreiros, e junta o som (som.py).
Uso: montar.py pasta_das_cenas saida.mp4 [--crf 19] [--previa]     (precisa de ffmpeg, Pillow, numpy e scipy)
As cenas são os vídeos que as partes trailer_* do laboratório do mundo filmam dentro do jogo; --previa monta em 960x540."""
import os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import roteiro as R

AQUI = os.path.dirname(os.path.abspath(__file__)); W, H, FPS = 1920, 1080, 30; FAIXA = (H - round(W / 2.39 / 2) * 2) // 2
# de leve: sombras frias, luzes quentes, contraste em S; a noite pede menos peso no preto
COR = "curves=master='0/0 0.25/0.215 0.5/0.505 0.75/0.79 1/1':red='0/0 0.3/0.285 0.7/0.72 1/1':blue='0/0.02 0.3/0.315 0.7/0.675 1/0.965',eq=saturation=1.08"
COR_NOITE = "curves=master='0/0 0.12/0.13 0.3/0.33 0.6/0.65 1/1':blue='0/0.02 0.3/0.32 1/0.98',eq=saturation=1.02"
NOITE = ('noite_', 'lanterna', 'olhos_igreja', 'bloqueio', 'incendio', 'hank', 'rosa', 'eli')

# correção cena a cena (gama), antes da cor: umas foram filmadas contra a luz
GAMA = {'perseguicao': 1.32, 'cavalo_frente': 1.4, 'cavalo_lado': 1.25, 'cavalo_empina': 1.15, 'ashford': 1.15, 'tiros_costas': 1.1, 'tiros_frente': 1.12, 'olhos_tiros': 1.18, 'assalto_arma': 1.12,
        'pesca': 1.1, 'ruth_volte': 1.14, 'lanterna_frente': 1.35, 'lanterna_costas': 1.12, 'incendio': .92, 'bloqueio': 1.15, 'voss_cidade': .94, 'voss_melhor': .92}
APROXIMA = {'bloqueio': (1.3, .42, .40)}   # quanto fecha o quadro, e em volta de que ponto


def fonte(peso, tam): return ImageFont.truetype(os.path.join(AQUI, 'fontes', f'oswald-latin-{peso}-normal.woff'), tam)


def linha(texto, f, esp, cor):   # texto com espaço entre letras, num quadro só dele
    d = ImageDraw.Draw(Image.new('L', (8, 8))); w = int(sum(d.textlength(c, font=f) + esp for c in texto) - esp) + 8; a, b = f.getmetrics(); im = Image.new('RGBA', (w, a + b + 8), (0, 0, 0, 0)); d = ImageDraw.Draw(im); x = 4
    for c in texto: d.text((x, 4), c, font=f, fill=cor); x += d.textlength(c, font=f) + esp
    return im


def cola(base, im, cx, cy, op=1.0, escala=1.0, brilho=0):
    if escala != 1: im = im.resize((max(1, round(im.width * escala)), max(1, round(im.height * escala))), Image.LANCZOS)
    if op < 1: im = im.copy(); im.putalpha(im.getchannel('A').point(lambda v: int(v * max(0, op))))
    pos = (round(cx - im.width / 2), round(cy - im.height / 2))
    if brilho:
        cam = Image.new('RGBA', base.size, (0, 0, 0, 0)); cam.paste(im, pos, im); base.alpha_composite(cam.filter(ImageFilter.GaussianBlur(brilho)))
    cam = Image.new('RGBA', base.size, (0, 0, 0, 0)); cam.paste(im, pos, im); base.alpha_composite(cam)


def quadros(tipo, texto, dur, pasta):
    """Letreiros animados: palavra que bate na tela e avança; título que surge com brilho."""
    n = round(dur * FPS); claro, ouro = (242, 237, 226, 255), (214, 172, 98, 255); os.makedirs(pasta, exist_ok=True)
    if tipo == '#': p = linha(texto, fonte(600, 168), 34, claro)
    else: p, sub = linha('THE LAST COUNTY', fonte(600, 176), 30, claro), linha('TODO SEGREDO TEM UM DONO', fonte(400, 40), 13, ouro)
    for i in range(n):
        t = i / FPS; b = Image.new('RGBA', (W, H), (4, 4, 5, 255))
        if tipo == '#': bate = max(0, 1 - t / .1); cola(b, p, W / 2, H / 2, 1, 1 + .035 * t / dur + .10 * bate ** 2, 26 if t < .2 else 14)
        else:
            sai = min(1, max(0, (dur - t) / .7)); bate = max(0, 1 - t / .14); cola(b, p, W / 2, H / 2 - 30, sai, 1 + .012 * t + .12 * bate ** 2, 34 if t < .5 else 18); q = min(1, max(0, (t - 1.2) / .8))
            if q > 0:
                k = int(330 * q); d = ImageDraw.Draw(b); d.rectangle((W / 2 - k, H / 2 + 92, W / 2 + k, H / 2 + 94), fill=(214, 172, 98, int(255 * sai * q))); cola(b, sub, W / 2, H / 2 + 138, q * sai)
            if t < .16: v = Image.new('RGBA', (W, H), (255, 246, 228, int(190 * (1 - t / .16)))); b.alpha_composite(v)
        b.convert('RGB').save(f'{pasta}/{i:04d}.jpg', quality=95)


# todas as partes na mesma escala de cor (16-235): misturar com a dos JPG deixa o preto cinza
FAIXA_COR = 'scale=out_range=tv,format=yuv420p,setparams=range=tv:colorspace=bt709:color_primaries=bt709:color_trc=bt709'


def roda(*a): subprocess.run(['ffmpeg', '-v', 'error', '-y', *map(str, a)], check=True)


def main():
    cenas, saida = sys.argv[1], sys.argv[2]; previa = '--previa' in sys.argv; crf = sys.argv[sys.argv.index('--crf') + 1] if '--crf' in sys.argv else '19'
    w, h = (960, 540) if previa else (W, H); fx = round(FAIXA * h / H / 2) * 2
    faltam = sorted({c for _, c, _, _ in R.CENAS if c and c[0] not in '#@' and not os.path.exists(os.path.join(cenas, c + '.mp4'))})
    if faltam: print('faltam cenas:', ' '.join(faltam)); 
    if faltam and not previa: raise SystemExit(1)
    # cada corte começa num quadro inteiro, contado do início do filme: nada escorrega em relação ao som
    q0 = [round(t * FPS) for t, _, _, _ in R.CENAS] + [round(R.FIM * FPS)]
    with tempfile.TemporaryDirectory() as tmp:
        def corta(i):
            t, cena, ini, _ = R.CENAS[i]; n = q0[i + 1] - q0[i]; dur = n / FPS; parte = os.path.join(tmp, f'{i:02d}.mp4'); fim = ['-frames:v', n, '-r', FPS, '-an', '-c:v', 'libx264', '-preset', 'veryfast' if previa else 'fast', '-crf', 18 if previa else 10, '-pix_fmt', 'yuv420p', parte]
            if cena is None or cena in faltam: roda('-f', 'lavfi', '-i', f'color=c={"0x040405" if cena is None else "0x402020"}:s={w}x{h}:r={FPS}', '-vf', FAIXA_COR, *fim); return parte
            if cena[0] in '#@':
                p = os.path.join(tmp, f'q{i}'); quadros(cena[0], cena[1:], dur, p); roda('-framerate', FPS, '-i', f'{p}/%04d.jpg', '-vf', f'scale={w}:{h},{FAIXA_COR},setsar=1', *fim); return parte
            noite = cena.startswith(NOITE); z, zx, zy = APROXIMA.get(cena, (1, .5, .5)); v = f'trim=start_frame={round(ini * FPS)},setpts=PTS-STARTPTS,tpad=stop_mode=clone:stop_duration=2,crop=iw/{z}:ih/{z}:(iw-ow)*{zx}:(ih-oh)*{zy},scale={w}:{h},eq=gamma={GAMA.get(cena, 1)},{COR_NOITE if noite else COR},vignette=PI/7'
            if not previa: v += ',unsharp=5:5:0.35,noise=alls=5:allf=t'
            if i == 0: v += ',fade=t=in:st=0:d=1.4'
            v += f',{FAIXA_COR},drawbox=0:0:{w}:{fx}:black:fill,drawbox=0:{h - fx}:{w}:{fx}:black:fill,setsar=1'; roda('-i', os.path.join(cenas, cena + '.mp4'), '-vf', v, *fim); return parte

        with ThreadPoolExecutor(4) as ex: som = ex.submit(subprocess.run, [sys.executable, os.path.join(AQUI, 'som.py'), os.path.join(tmp, 'som.wav')], check=True); lista = list(ex.map(corta, range(len(R.CENAS)))); som.result()
        txt = os.path.join(tmp, 'l.txt'); open(txt, 'w').write(''.join(f"file '{p}'\n" for p in lista))
        roda('-f', 'concat', '-safe', 0, '-i', txt, '-i', os.path.join(tmp, 'som.wav'), '-map', '0:v', '-map', '1:a', '-c:v', 'libx264', '-profile:v', 'high', '-level', '4.1', '-preset', 'veryfast' if previa else 'slow', '-crf', 26 if previa else crf,
             '-maxrate', '6M', '-bufsize', '12M', '-pix_fmt', 'yuv420p', '-color_range', 'tv', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-c:a', 'aac', '-b:a', '224k', '-t', R.FIM, '-movflags', '+faststart', saida)
    print('ok', saida, os.path.getsize(saida) // 1024, 'KB')


if __name__ == '__main__': main()
