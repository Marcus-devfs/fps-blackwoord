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

**O que a CI mediu** (24/12/2026, mesma posição de câmera, por quadro):

| Lugar | Nível | Chamadas de desenho | Triângulos | Objetos com sombra |
|---|---|---|---|---|
| Rua de Blackwood | Baixo | 1.842 | 3,7 mi | 225 |
| | Médio | 2.940 | 6,5 mi | 789 |
| | Alto | 3.535 | 7,8 mi | 1.348 |
| | Muito alto | 3.842 | 7,9 mi | 1.510 |
| Rua de Ashford | Baixo | 2.840 | 5,2 mi | 509 |
| | Médio | 4.138 | 8,4 mi | 1.340 |
| | Alto | 5.412 | 10,8 mi | 2.392 |
| | Muito alto | 6.314 | 11,9 mi | 2.948 |

O descarte de detalhes pequenos e a junção de plantas, que já existiam, desligados e ligados na mesma cena:

| Lugar | Chamadas sem | Chamadas com |
|---|---|---|
| Rua de Blackwood | 5.596 | 3.504 |
| Rua de Ashford | 6.867 | 4.669 |
| Lanchonete de Ashford | 7.593 | 4.945 |
| Vale do Cedro | 3.876 | 1.749 |

Scripts do jogo: de 3,2 a 3,9 ms por quadro no processador da CI; o maior é a vegetação (1,2 a 1,6 ms). Memória total nessa cena: 872 MB. Depois dessa medição, três consultas de física feitas em todo quadro (chão sob cada pessoa, mira de interação, câmera do carro) deixaram de alocar memória; o ganho não foi medido.

**FPS, tempo de GPU e consumo no MacBook Air M5: não medidos.** Não há como medi-los aqui, e o alerta de energia do macOS pode continuar aparecendo.

## Testes

| Teste automático | Resultado | Execução |
|---|---|---|
| Campanha, no mesmo código dos builds (`c35e08a`) | Percorreu todas as missões, 0 erros, 94 min; 6 idas e voltas de save no meio de missões | 51625660097 |
| App do Mac (Apple Silicon) | Compilou, `TheLastCounty-Mac-ARM64` | 51625663614 (build 100) |
| Windows 64 bits | Compilou, `TheLastCounty-Windows-x64` | 51625667177 |
| Construções, telhados e posto | 91 construções sem terreno no piso; 0 telhados pisáveis; 5 de 5 pontos do posto no chão | 51621349541 |
| Cabana, menu e serviços | Entrada livre; 0 textos cortados; 11 de 11 serviços | 51619733209 |
| Interiores e tapetes | 0 erros | 51623377074 |
| Assaltos e ocorrências | A viatura persegue o carro de fuga; 90 ocorrências em 30 dias, 53 resolvidas. A execução acusou um erro em outro teste (serviço da cerca), corrigido depois | 51615886117 |
| Desempenho | 0 erros | 51615321704 |

**Limite do teste da campanha:** ele leva o Harper até cada objetivo, elimina os inimigos por comando e avança a etapa se ela não se completar sozinha. Prova que nenhuma missão quebra e que os saves voltam ao mesmo ponto. **Não prova** que cada objetivo pode ser cumprido jogando.

O que **não** foi testado: ninguém jogou esta versão com teclado e mouse num Mac ou num PC com Windows. A CI usa um renderizador por software: serve para achar erros e comparar imagens, não para medir FPS.

Falta conferir em imagem os nomes das descobertas no mapa, que deixaram de se sobrepor.

## Pendências que dependem de você

| O quê | Por quê | Custo |
|---|---|---|
| **Dorothy:** 6 falas da investigação sem áudio (a saudação já tem) | Precisa de autorização para gastar créditos | 829 caracteres, cerca de 332 créditos |
| 3 pensamentos novos do Harper | Textos que substituíram os sobrenaturais | 446 caracteres, cerca de 178 créditos |
| Todas as 455 falas que faltam (comércio, rua, eventos) | Opcional: aparecem com legenda | 27.938 caracteres, cerca de 11.175 créditos |
| **Caminhonete F-150** | Licença CC BY-NC-SA: proíbe vender o jogo com ela | Trocar por um modelo livre, ou comprar um |
| 3 falas de rua do plano gratuito | Gravadas antes do Starter, sem licença comercial (`cf0/d2de570d`, `cf1/2548aed6`, `cm1/4142595c`) | Regravar: cerca de 60 créditos. Ou eu as retiro, sem custo |
| Assinatura da Apple | Sem ela o macOS avisa que o app não é verificado | Conta Apple Developer, US$ 99 por ano. Pela Steam o aviso não aparece |
| Arquivos brutos de terceiros no repositório público | A licença da Asset Store e a da Akuyzer proíbem redistribuir | Tornar o repositório privado, ou eu os retiro |
| Medição real de FPS e do consumo | Só dá para medir no seu Mac (`F3`) | — |

**Créditos da ElevenLabs:** restam 1.633 no Starter. Dorothy e Harper juntos cabem (cerca de 510). Para todas as falas basta o Starter com a recarga mínima de US$ 5, que rende 62.500 caracteres. O Creator só valeria a pena para regravar o elenco inteiro.
