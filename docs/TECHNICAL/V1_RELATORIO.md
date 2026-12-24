# Versão 1.0, candidata — relatório

24/12/2026, branch `feature/visual-assets-overhaul`. O retrato de antes está em `V1_AUDITORIA.md`. Esta é uma **candidata**, não uma Release pública, e o jogo **ainda não pode ser vendido**: veja as pendências no fim.

## O que mudou

### Pedidos com captura de tela
| Pedido | O que era | O que foi feito |
|---|---|---|
| Sombras tremendo como TV antiga | A oclusão de ambiente sorteava um padrão novo a cada quadro; o sol girava em todo quadro; grão de filme sempre ligado | Padrão fixo, sol em passos, grão desligado. Números abaixo |
| Cabana de Silas Crane | O nivelamento da clareira vizinha era aplicado por cima do da cabana e levantava a terra dentro dela | Ordem corrigida. Além disso, um poste da varanda ficava bem na frente da porta: degraus e vão agora alinham com ela. Potes que flutuavam foram para uma prateleira; o tapete, que não aparecia, voltou |
| Menu do Tab | Três colunas de texto e uma aba de casos | Seis páginas: Campanha, Atividades, Mapa, Mochila, Investigação, Dicas. Mouse e teclado |
| Capangas em cima da loja do Petro 9 | O ponto de guarda caía dentro da parede da loja, e os telhados faziam parte da malha onde os inimigos andam: o lugar "mais próximo" podia ser o telhado | Telhados fora da malha em todas as construções; pontos e rondas ao ar livre são empurrados para fora de qualquer construção; o guarda agora fica na frente da loja |

A mesma falha de terreno da cabana do Crane existia na cabana do guarda-florestal; também corrigida. As outras 89 construções foram conferidas ponto a ponto e estão certas.

### Sombras: antes e depois
Dois quadros seguidos com a câmera parada, comparados pixel a pixel na CI. "Mudam" = 3 ou mais níveis de 255.

| Lugar | Antes | Depois |
|---|---|---|
| Delegacia | 41,1% dos pixels mudam (17,8% com força) | 0,00% |
| Mercearia | 35,1% (16,1%) | 0,00% |
| Casa | 27,4% (12,8%) | 0,00% |
| Rua | 11,1% (3,0%) | 0,00% |

Custo: a oclusão continua com o mesmo número de amostras e a mesma resolução.

### Sem sobrenatural
O Oco é só uma história que a cidade conta. Criaturas, altar, páginas de ritual e a luta saíram; os lugares viraram um ponto de contrabandistas. Personagens, missões e a história do Silas Crane ficaram iguais. As falas já gravadas foram mantidas.

### Campanha
- O marcador para Ashford apontava em linha reta para as obras da Rota 9. Agora acompanha a estrada do vale (conferido nos dois sentidos: 4,1 km e 3,9 km até o destino).
- A página Campanha mostra capítulo, objetivo, distância, lugar, etapa atual e recompensa. Dourado é a história; azul é opcional.

### Condado vivo
- **Trabalhos:** quadros de avisos em Blackwood, Ashford e no Vale do Cedro, com 11 serviços (entregas, fazenda, encomendas, vaca perdida, caça, pesca, consertos). Um por vez, sem prazo, com objetivo na tela e pagamento.
- **Ocorrências:** crimes acontecem todo dia longe do jogador, com testemunha, polícia e desfecho, contados pelo rádio e na página Atividades. As cobranças da organização diminuem quando os esconderijos caem; a sua reputação aumenta as prisões. Não acontecem onde o jogador está.
- **Polícia:** depois de um assalto, a viatura persegue o carro de fuga e o rádio conta como terminou.

### Vozes
Volume, ruído, timbre e picos nivelados com os do Harper, sem regravar nada e sem gastar créditos. É reversível, por voz. Medidas em `AUDIO_SOURCES.md`. Kokoro não é usado em nenhuma fala.

### Gráficos e energia
- Quatro níveis: Baixo, Médio, Alto, Muito alto. Quem usava "Alto" passa para "Muito alto": nada piora sozinho.
- Limite de quadros: ritmo da tela, 60 ou 30.
- `F3` mostra quadros por segundo, tempo de processador e de vídeo, e memória. Ao desligar, grava uma linha em `medicoes.txt`, na pasta de dados do jogo.

DESEMPENHO

## Testes

TESTES

O que **não** foi testado: ninguém jogou esta versão com teclado e mouse num Mac ou num PC com Windows. A CI usa um renderizador por software: serve para achar erros e comparar imagens, não para medir FPS.

## Pendências que dependem de você

| O quê | Por quê | Custo |
|---|---|---|
| **Dorothy:** 6 falas da investigação sem áudio (a saudação já tem) | Precisa de autorização para gastar créditos | 829 caracteres, cerca de 332 créditos |
| 3 pensamentos novos do Harper | Textos que substituíram os sobrenaturais | 446 caracteres, cerca de 178 créditos |
| Todas as 455 falas que faltam (comércio, rua, eventos) | Opcional: aparecem com legenda | 27.938 caracteres, cerca de 11.175 créditos |
| **Caminhonete F-150** | Licença CC BY-NC-SA: proíbe vender o jogo com ela | Trocar por um modelo livre, ou comprar um |
| Assinatura da Apple | Sem ela o macOS avisa que o app não é verificado | Conta Apple Developer, US$ 99 por ano. Pela Steam o aviso não aparece |
| Arquivos brutos de terceiros no repositório público | A licença da Asset Store e a da Akuyzer proíbem redistribuir | Tornar o repositório privado, ou eu os retiro |
| Medição real de FPS e do consumo | Só dá para medir no seu Mac (`F3`) | — |

**Créditos da ElevenLabs:** restam 1.633 no Starter. Dorothy e Harper juntos cabem (cerca de 510). Para todas as falas basta o Starter com a recarga mínima de US$ 5, que rende 62.500 caracteres. O Creator só valeria a pena para regravar o elenco inteiro.
