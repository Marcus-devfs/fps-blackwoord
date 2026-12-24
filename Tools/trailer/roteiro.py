"""Roteiro do trailer de lançamento: a música manda, e cada corte cai num compasso, meio compasso ou batida.
Tempo em segundos do trailer. C = um compasso de "Black Drought" (1,644 s)."""
C = 1.644; M = C / 2; Q = C / 4
# trechos da música: (começo na faixa original, compassos). Emenda sempre no início de um compasso.
F0 = 118.78
MUSICA = [(F0 - 22 * C, 38), (F0 + 62 * C, 9), (F0 + 71 * C, 3.6)]
QUEDA1, VAZIO, QUEDA2, FINAL, TITULO = 22 * C, 26 * C, 30 * C, 38 * C, 47 * C
FIM = TITULO + 12.4

# (cena, ponto dentro dela, duração). A boca começa a falar 0,6 s depois do início de uma cena de rosto.
def _seq(t, itens):
    r = []
    for cena, ini, dur in itens: r.append((t, cena, ini, dur)); t += dur
    return r

PRETO = None
CENAS = (
    _seq(0, [('noite_estrada', .8, 2 * C), ('hank_estrada', .6 + 2 * C - .9, 2 * C - .35), ('harper_costas', .4, 2 * C + .35 - M), ('harper_rosto', .8, C + M),
             ('ruth_sumico', .65, 2 * C + M), ('noite_igreja', .6, C - M + .1), ('eli_some', .5, 2 * C + M + .55), (PRETO, 0, M - .65), ('voss_cidade', .35, 3 * C),
             ('rosa_morro', .35, 2 * C + .5), ('okafor_deve', 2.25, 2 * C - .5), ('lanterna_costas', .8, 2 * C - M), (PRETO, 0, M)])
    + _seq(QUEDA1, [('assalto', .6, M), ('assalto_arma', .5, M), ('tiros_frente', .3, M), ('olhos_tiros', .3, M), ('perseguicao', .6, C), ('cavalo_frente', .8, M), ('bloqueio', 1.4, M)])
    + _seq(VAZIO, [('noite_cidade', .5, C), ('ruth_volte', .6 + C - .5, 2 * C - M), ('harper_costas', 2.6, C), (PRETO, 0, M)])
    + _seq(QUEDA2, [('#INVESTIGUE', 0, M), ('lanterna_frente', 1, M), ('olhos_igreja', .8, C), ('#INTERROGUE', 0, M), ('voss_melhor', .6 + 1.75, C + M), ('#EXPLORE', 0, M),
                    ('vale_amanhecer', 1.5, C), ('cavalo_lado', 1, C), ('pesca', 1, M), ('ashford', 1.2, C)])
    + _seq(FINAL, [('#SOBREVIVA', 0, M), ('bloqueio', .4, C), ('assalto', 2.3, M), ('tiros_frente', 2.7, M), ('assalto_arma', 1, M), ('tiros_costas', .3, M), ('olhos_tiros', 1.3, C), ('perseguicao', 1.8, C), ('cavalo_empina', .4, M), ('tiros_frente', 1.1, M),
                   ('eli_some', 4.2, Q), ('fazenda', 1, Q), ('ruth_volte', 3.2, Q), ('lanterna_frente', 2.2, Q), ('rosa_morro', 1.4, Q), ('tiros_frente', 2, Q), ('incendio', 1, C)])
    + _seq(TITULO, [('@', 0, 5.4), (PRETO, 0, .5), ('hank_conta', .3, 4.7), (PRETO, 0, 1.8)]))

# (segundo do trailer, arquivo em Resources/Voice, de, até, volume em dB, narração fora de cena)
FALAS = [(.9, 'hank/c5505090', 0, 4.95, 0, False), (CENAS[4][0] - .05, 'ruth/200de52d', 0, 4.3, 1, False), (CENAS[6][0] + .1, 'eli/7c399e67', 2.75, 7.05, 2, False),
         (CENAS[8][0] + .25, 'voss/555ce34a', 0, 4.1, 1, False), (CENAS[9][0] + .25, 'rosa/1492ddf1', 0, 3.7, 1, False), (CENAS[10][0] + .3, 'okafor/4998851a', 1.95, 4.9, 1, False),
         (CENAS[11][0] + .1, 'harper/4e25e7ae', 0, 2.65, 2, True), (VAZIO + .5, 'ruth/de3450f8', 0, 4.6, 1, False), (QUEDA2 + 2.5 * C - .02, 'voss/953195a5', 1.75, 4.0, 5.5, False),
         (FINAL + 1.5 * C + .1, 'wes/ac874b61', 0, 1.05, 6, False), (TITULO + 6.2, 'hank/f08b7d02', 0, 3.76, 1, False)]
