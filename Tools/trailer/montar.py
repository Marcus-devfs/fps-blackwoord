#!/usr/bin/env python3
"""Monta o trailer de abertura: corta as cenas no compasso da música, escreve os letreiros e junta o som.
Uso: montar.py pasta_das_cenas saida.mp4 [--crf 20]   (precisa de ffmpeg, Pillow, numpy e scipy)
As cenas são os vídeos nn_nome.mp4 que a parte "trailer" do laboratório do mundo filma dentro do jogo."""
import os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw, ImageFont, ImageFilter

AQUI = os.path.dirname(os.path.abspath(__file__)); W, H, FPS = 1920, 1080, 30
# cena, começo dentro dela (s), duração (s), verbo, frase, lado
CENAS = [
    (None, 0, 2.5, '', 'Gente está sumindo em Blackwood.', 'c'),
    ('01_abertura', 1.5, 5, '', 'E quem mora aqui sabe mais do que diz.', 'e'),
    ('02_rua', 0, 5, '', 'Blackwood. Tudo parece calmo até alguém abrir a boca.', 'e'),
    ('03_harper', 0, 5, '', 'Você é Harper, investigador do estado.', 'e'),
    ('04_xerife', .3, 5, 'INTERROGUE', 'Quem mente pra polícia sempre esquece um detalhe.', 'e'),
    ('05_lanterna', 0, 5, 'INVESTIGUE', 'Siga as pistas até o fim.', 'e'),
    ('06_ashford', .5, 5, 'EXPLORE', 'Duas cidades, um vale e as estradas entre eles.', 'e'),
    ('07_assalto', 0, 5, 'INTERVENHA', 'O crime acontece com ou sem você.', 'e'),
    ('08_confronto', 0, 5, 'ENFRENTE', 'Quando a conversa acaba.', 'e'),
    ('09_cavalo', 1.5, 5, 'CAVALGUE', 'O condado inteiro é seu para percorrer.', 'e'),
    ('10_pesca', 0, 5, 'PESQUE', 'Nem todo dia precisa terminar em tiro.', 'e'),
    ('11_fazenda', .5, 2.5, '', '', 'e'),
    ('12_noite', 0, 5, '', 'Essa cidade muda depois que o sol se põe.', 'e'),
    (None, 0, 7.5, 'THE LAST COUNTY', 'Todo segredo tem um dono.', 't'),
]

# o Harper diz três destes letreiros: gravações que já estão no jogo (segundo do trailer, arquivo em Resources/Voice/harper)
VOZ = [(8.1, '029e18cc'), (18.1, '4e25e7ae'), (55.9, '1deba624')]
FALAS = os.path.join(AQUI, '../../Assets/TheLastCounty/Resources/Voice/harper')


def fonte(peso, tam): return ImageFont.truetype(os.path.join(AQUI, 'fontes', f'oswald-latin-{peso}-normal.woff'), tam)


def espacado(d, xy, texto, f, cor, esp):
    x, y = xy
    for ch in texto: d.text((x, y), ch, font=f, fill=cor); x += d.textlength(ch, font=f) + esp


def largura(d, texto, f, esp): return sum(d.textlength(c, font=f) + esp for c in texto) - esp


def letreiro(verbo, frase, lado, arq):
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0)); sombra = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d, s = ImageDraw.Draw(img), ImageDraw.Draw(sombra)
    claro, ouro = (240, 235, 222, 255), (220, 184, 115, 255); itens = []
    if lado == 't': itens = [(verbo, fonte(600, 150), claro, 22, 400), (frase, fonte(400, 40), ouro, 4, 630)]
    elif lado == 'c': itens = [(frase, fonte(400, 58), claro, 3, 500)]
    else:
        if verbo: itens.append((verbo, fonte(600, 104), claro, 10, 780))
        if frase: itens.append((frase, fonte(400, 44), ouro if verbo else claro, 1.5, 922 if verbo else 905))
    for texto, f, cor, esp, y in itens:
        x = (W - largura(d, texto, f, esp)) / 2 if lado in 'tc' else 120
        espacado(s, (x, y + 3), texto, f, (0, 0, 0, 255), esp); espacado(d, (x, y), texto, f, cor, esp)
    if verbo and lado == 'e': d.rectangle((92, 800, 98, 972), fill=ouro)
    fundo = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    if lado == 'e' and (verbo or frase):   # escurece de leve o pé da imagem, para a letra ler sobre qualquer cena
        g = Image.new('L', (1, H), 0); [g.putpixel((0, y), int(150 * max(0, (y - 640) / (H - 640)) ** 1.3)) for y in range(H)]; fundo.putalpha(g.resize((W, H)))
    borrada = sombra.filter(ImageFilter.GaussianBlur(9)); saida = Image.alpha_composite(fundo, borrada); saida = Image.alpha_composite(saida, borrada); Image.alpha_composite(saida, img).save(arq)


def roda(*a): subprocess.run(['ffmpeg', '-v', 'error', '-y', *map(str, a)], check=True)


def main():
    cenas, saida = sys.argv[1], sys.argv[2]; rapido = '--rapido' in sys.argv; crf = sys.argv[sys.argv.index('--crf') + 1] if '--crf' in sys.argv else '20'
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, 'musica.wav'); subprocess.run([sys.executable, os.path.join(AQUI, 'musica.py'), wav], check=True); som = os.path.join(tmp, 'som.wav')
        # a voz por cima, e a música baixa enquanto ele fala
        fv = ''.join(f'[{i + 1}:a]aresample=48000,volume=5dB,adelay={int(t * 1000)}:all=1,apad=whole_dur=68[f{i}];' for i, (t, _) in enumerate(VOZ))
        roda('-i', wav, *sum((['-i', os.path.join(FALAS, n + '.ogg')] for _, n in VOZ), []), '-filter_complex', fv + ''.join(f'[f{i}]' for i in range(len(VOZ))) + f'amix={len(VOZ)}:normalize=0,aformat=channel_layouts=stereo,asplit[a][b];[0:a]aresample=48000,aformat=channel_layouts=stereo[m];[m][a]sidechaincompress=threshold=0.02:ratio=5:attack=60:release=700[d];[d][b]amix=2:normalize=0,alimiter=limit=0.89:level=disabled[o]', '-map', '[o]', '-t', '67.5', som)

        def corta(i):
            nome, ini, dur, verbo, frase, lado = CENAS[i]
            png, parte = os.path.join(tmp, f'{i}.png'), os.path.join(tmp, f'{i:02d}.mp4'); letreiro(verbo, frase, lado, png)
            src = ['-f', 'lavfi', '-i', f'color=c=0x050506:s={W}x{H}:r={FPS}:d={dur}'] if nome is None else ['-ss', ini, '-i', os.path.join(cenas, nome + '.mp4')]
            if nome and not os.path.exists(src[3]): raise SystemExit('falta a cena ' + nome)
            cor = f'scale={W}:{H},eq=contrast=1.06:saturation=1.06,vignette=PI/5.5,' if nome else ''
            antes, depois = i > 0 and CENAS[i - 1][0] is None, i + 1 < len(CENAS) and CENAS[i + 1][0] is None
            fade = ('fade=t=in:st=0:d=0.8,' if nome and antes else '') + (f'fade=t=out:st={dur - .7}:d=0.7,' if nome and depois else '')
            entra, some = (.1, 1.6) if lado == 't' else (.35, .5)
            fc = f'[0:v]{cor}{fade}setsar=1,tpad=stop_mode=clone:stop_duration=1[v];[1:v]format=rgba,fade=t=in:st={entra}:d={.6 if lado != "t" else .25}:alpha=1,fade=t=out:st={dur - some - .1}:d={some}:alpha=1[l];[v][l]overlay=0:0,format=yuv420p[o]'
            roda(*src, '-loop', 1, '-framerate', FPS, '-t', dur, '-i', png, '-filter_complex', fc, '-map', '[o]', '-t', dur, '-r', FPS, '-c:v', 'libx264', '-preset', 'fast', '-crf', 12, parte); return parte

        with ThreadPoolExecutor(3) as ex: lista = list(ex.map(corta, range(len(CENAS))))
        txt = os.path.join(tmp, 'l.txt'); open(txt, 'w').write(''.join(f"file '{p}'\n" for p in lista))
        roda('-f', 'concat', '-safe', 0, '-i', txt, '-i', som, '-map', '0:v', '-map', '1:a', '-c:v', 'libx264', '-profile:v', 'high', '-level', '4.1', '-preset', 'veryfast' if rapido else 'slow', '-crf', crf, '-maxrate', '8M', '-bufsize', '16M', '-pix_fmt', 'yuv420p',
             '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', '-shortest', saida)
    print('ok', saida, os.path.getsize(saida) // 1024, 'KB')


if __name__ == '__main__': main()
