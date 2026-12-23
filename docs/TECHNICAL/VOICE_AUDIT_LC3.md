# Auditoria de dublagem — antes do Living County 3.0

Medição feita no código do commit `5ee1613`, em 23/12/2026. **Nenhum áudio foi gerado e nenhum crédito foi gasto.**
Tabela fala por fala (texto, personagem, voz, caracteres, situação): `VOICE_AUDIT_LC3.tsv`. Para refazer: `python3 Tools/voice/audit_lines.py --tsv docs/TECHNICAL/VOICE_AUDIT_LC3.tsv`.

"Caracteres" é o texto como vai para a API: sem marcação do jogo, com cifras por extenso e com a etiqueta de direção (`[nervous]` etc.), que também é cobrada. "Clipe" é um arquivo: a mesma fala dita por 7 moradores são 7 clipes.

## 1. Situação

| | clipes | caracteres |
|---|---|---|
| Textos diferentes no jogo | 1.225 | — |
| Clipes no total | 1.791 | 114.773 |
| Já feitos com ElevenLabs | 125 | 8.823 |
| **Pendentes, com o sistema de hoje** | **1.666** | **105.950** |
| — no inventário antigo | 1.157 | 70.007 |
| — fora do inventário (o jogo não teria como dublar hoje) | 509 | 35.943 |
| **Pendentes, com 2 vozes por fala genérica** | **1.219** | **89.494** |

O inventário antigo (1.282 clipes) não via falas condicionais, gritos dos assaltos, falas das atividades, boatos, saudações por reputação, balcões e observações de provas. Outros 24 trechos (894 caracteres) são montados com variáveis (nome, lugar, valor) e só podem ser dublados depois de virarem frases fixas.

**2 vozes por fala genérica.** Hoje cada fala de rua é multiplicada por todas as vozes do grupo (7 moradores, 3 criminosos, 3 policiais). Se cada fala tiver uma voz masculina e uma feminina (ou duas do grupo), em rodízio, todas as vozes continuam falando e a conta cai 16.456 caracteres. Exige um ajuste pequeno em `Voice.cs`: sortear só entre as falas que a voz daquele personagem tem.

## 2. Por categoria

| Categoria | clipes | caracteres | feitos | car. feitos | pendentes | car. pendentes | pendentes (2 vozes) | car. (2 vozes) |
|---|---|---|---|---|---|---|---|---|
| Harper (diálogos) | 93 | 7.425 | 52 | 4.219 | 41 | 3.206 | 41 | 3.206 |
| Pensamentos do protagonista | 238 | 22.000 | 41 | 2.691 | 197 | 19.309 | 197 | 19.309 |
| Ruth | 83 | 8.136 | 3 | 322 | 80 | 7.814 | 80 | 7.814 |
| Personagens principais | 229 | 18.887 | 11 | 979 | 218 | 17.908 | 218 | 17.908 |
| Campanha (demais personagens) | 115 | 10.801 | 0 | 0 | 115 | 10.801 | 115 | 10.801 |
| Moradores | 144 | 10.677 | 0 | 0 | 144 | 10.677 | 144 | 10.677 |
| Comerciantes | 78 | 6.309 | 0 | 0 | 78 | 6.309 | 78 | 6.309 |
| Policiais | 19 | 953 | 0 | 0 | 19 | 953 | 17 | 854 |
| Criminosos | 32 | 868 | 0 | 0 | 32 | 868 | 32 | 868 |
| Facções | 3 | 131 | 0 | 0 | 3 | 131 | 3 | 131 |
| Combate | 119 | 4.014 | 13 | 394 | 106 | 3.620 | 71 | 2.403 |
| Reações | 196 | 7.245 | 1 | 32 | 195 | 7.213 | 55 | 2.038 |
| Eventos dinâmicos | 64 | 3.376 | 0 | 0 | 64 | 3.376 | 64 | 3.376 |
| Conversas ambientais | 378 | 13.951 | 4 | 186 | 374 | 13.765 | 104 | 3.800 |
| **Total** | **1.791** | **114.773** | **125** | **8.823** | **1.666** | **105.950** | **1.219** | **89.494** |

## 3. O que precisa de correção

**Textos que tratam Harper no feminino** (Harper é homem no corpo, na voz e em todo o resto do texto). Nenhum foi gravado ainda, então corrigir agora não custa crédito. São 17 falas:

"Desce do carro, investigadora!" · "É ela!" · "É ela! A investigadora!" · "É a investigadora! Fogo!" · "Ela tá armada!" · "Atira nela!" · "Ela vai furar! Atira!" · "Ela vai passar por cima! Atira!" · "Arma! Ela apontou a arma!" · "Ela está fugindo!" · "Está liberada. Não quero te ver de novo…" · "Arma de fogo?! Tá louca?…" · "Temos uma vencedora!" · "Olha quem voltou! A investigadora que espantou os assaltantes…" · "Vozes atrás de mim, no mato: 'Ela levou o dinheiro!…'" · "…Melhor não ser vista… ou chegar abaixada…" · e, só em texto, a abordagem policial ("Você está presa por…"), as opções do Wes ("Você é a investigadora da cidade") e o painel de reputação e de procurado ("Respeitada", "Procurada").

**Voz errada ou dividida.** O bandido "Capanga" usa a voz de morador `cm0`, a mesma de Caleb, Dutch, Earl e Frank Doyle; os policiais Tanner e Ruiz usam vozes de morador; Mercer, juiz Pike, Joe Whitaker, os Tan e Brandt dividem a `cm2`. São 109 falas únicas sem personagem definido ("motorista", "morador", "vítima"), que hoje cairiam todas na mesma voz masculina, mesmo quando quem fala é mulher.

**Vozes ainda não escolhidas:** `cm2`, `cf2`, `po1`, `cr1` e `radio`.

**24 clipes do piloto (1.707 caracteres)** usam vozes prontas ("Default") do ElevenLabs. A documentação oficial avisa que **todas as vozes Default expiram em 31/12/2026**. Os arquivos prontos continuam no jogo, mas depois dessa data não dá para gravar mais nada com aquelas vozes: Ruth, Eli, Voss, Okafor, Hank, Vernon, Wes, Reyes e Crane ficariam com 1 a 3 falas numa voz e o resto noutra. Harper não é afetado: a voz dele foi criada na conta (101 clipes).

**Licença.** Os 125 clipes foram feitos no plano Free, sem licença comercial, e assinar depois não muda isso: conteúdo criado fora do período pago segue não comercial e com crédito obrigatório. Regravar os 101 do Harper com a mesma voz custa 7.116 caracteres. Só é preciso se o jogo for vendido.

## 4. Previsão para o Living County 3.0

Estimativa minha, com o tamanho médio real de cada categoria. O roteiro ainda não existe.

| Categoria | falas novas | clipes | caracteres |
|---|---|---|---|
| Harper (diálogos) | 40 | 40 | 3.200 |
| Pensamentos do protagonista | 40 | 40 | 3.680 |
| Ruth | 20 | 20 | 1.960 |
| Personagens principais | 40 | 40 | 3.280 |
| **Subtotal: personagens principais** | **140** | **140** | **12.120** |
| Campanha (demais personagens) | 20 | 20 | 1.880 |
| Moradores | 80 | 80 | 5.920 |
| Comerciantes | 35 | 35 | 2.835 |
| Policiais (2 vozes) | 40 | 80 | 4.000 |
| Criminosos (2 vozes) | 60 | 120 | 3.600 |
| Facções (2 vozes) | 60 | 120 | 6.000 |
| Combate (2 vozes) | 40 | 80 | 2.720 |
| Reações (2 vozes) | 60 | 120 | 4.440 |
| Eventos dinâmicos | 70 | 70 | 3.710 |
| Conversas ambientais (2 vozes) | 50 | 100 | 3.700 |
| **Total** | **655** | **965** | **50.925** |

## 5. Planos (páginas oficiais lidas em 23/12/2026)

| | Starter | Creator |
|---|---|---|
| Preço | US$ 1 no 1º mês, depois US$ 6 | US$ 11 no 1º mês, depois US$ 22 |
| Em reais (R$ 5,50) | R$ 5,50, depois R$ 33 | R$ 60,50, depois R$ 121 |
| **Caracteres por mês na ElevenAPI (v4, v3, Multilingual v2)** | **75.000** | **275.000** |
| Idem, modelos Turbo e Flash | 150.000 | 550.000 |
| Créditos mostrados na conta | 30.000 | 121.000 |
| Pedidos ao mesmo tempo | 3 (6 no Flash) | 5 (10 no Flash) |
| Vozes próprias (Voice Design ou clone) | 10 | 30 |
| Voice Library pela API | sim | sim |
| Clone instantâneo / profissional | sim / não | sim / 1 |
| Licença comercial | sim | sim |

- **Divergência na própria ElevenLabs.** A tabela da ElevenAPI dá 75.000 caracteres ao Starter; uma pergunta frequente da página do ElevenCreative diz que v3 e v4 pela API custam 1 crédito por caractere, o que daria 30.000. A tabela da API é a específica para o nosso uso e a conta fecha (US$ 6 ÷ US$ 0,08 por mil = 75.000), mas só a primeira geração paga confirma.
- **Recarga avulsa (pay-as-you-go):** disponível no Starter, mínimo de US$ 5, US$ 0,08 por mil caracteres (62.500 por US$ 5), vale 12 meses. A licença comercial vem do plano pago, não da recarga.
- **Promoção:** uma vez por conta. A API da conta confirma `is_eligible_for_starter_promo: true`. O anúncio do primeiro mês por US$ 1 no site diz "Ends December 29".
- **Cancelar:** pode ser feito a qualquer momento e só vale no fim do ciclo; até lá plano e créditos continuam. Depois a conta volta ao Free e o crédito do plano que sobrar se perde. O que foi gerado no período pago mantém a licença.
- **Sobra de um mês** passa para o seguinte por até dois meses, enquanto o plano estiver ativo.
- **Português:** v4, v3, Multilingual v2, Turbo e Flash v2.5 falam português do Brasil. A Voice Library lista 8.474 vozes brasileiras; elas não ocupam vaga de voz própria.
- Os preços não incluem impostos nem IOF do cartão. Cartão pré-pago não é aceito diretamente.

## 6. Cenários

Margem de 15% para regerações (no piloto gastamos 9.869 créditos para 8.823 caracteres aprovados: 12%). Todos incluem 2 vozes por fala genérica e 3.707 caracteres para trocar as 24 falas de vozes que vão expirar e testar o elenco.

| | A — Econômico | B — Intermediário | C — Completo |
|---|---|---|---|
| Falas antigas pendentes | 89.494 | 89.494 | 89.494 |
| Falas novas | 0 | 12.120 | 50.925 |
| Margem de 15% | 13.424 | 15.242 | 21.063 |
| Troca e teste de vozes | 3.707 | 3.707 | 3.707 |
| **Total de caracteres** | **106.625** | **120.563** | **165.189** |
| Cabe só no Starter de US$ 1 (75.000)? | não, faltam 31.625 | não, faltam 45.563 | não, faltam 90.189 |
| Starter + recarga | US$ 1 + 5 = **US$ 6 (R$ 33)** | US$ 1 + 5 = **US$ 6 (R$ 33)** | US$ 1 + 7,50 = **US$ 8,50 (R$ 46,75)** |
| Starter em dois meses (150.000) | US$ 7 (R$ 38,50) | US$ 7 (R$ 38,50) | não cabe |
| Creator, 1º mês (275.000) | US$ 11 (R$ 60,50) | US$ 11 (R$ 60,50) | US$ 11 (R$ 60,50) |
| Creator, se a API cobrar 1 crédito por caractere (121.000) | cabe | cabe, no limite | não cabe |

**Se a primeira geração mostrar 1 crédito por caractere**, as contas do Starter deixam de valer: ele daria só 30.000 caracteres e a recarga também poderia sair mais cara. Nesse caso paramos na hora. O Creator passaria a ser a escolha para A e B. Risco: a documentação diz que cupons só funcionam para quem está no Free, então quem já assinou o Starter pode não receber o primeiro mês do Creator por US$ 11.

**O que cabe só no US$ 1:** Harper, pensamentos, Ruth, personagens principais, demais personagens da campanha, combate, criminosos, policiais e facções somam 63.294 caracteres; com a margem e a troca dos 24 clipes, 74.495 de 75.000. Fica no limite.

## 7. Recomendação

**Starter de US$ 1, não o Creator.** Ele cobre a campanha e o combate; o resto do cenário B entra com uma recarga de US$ 5, sem mudar de plano. Mesmo no cenário C o Creator sai mais caro que Starter + recarga. Tudo isso vale para a tabela da ElevenAPI (75.000 caracteres), que o passo 2 confirma.

Dividir em meses não prejudica a consistência, desde que nenhuma voz seja Default: vozes da biblioteca e do Voice Design mantêm o mesmo identificador.

Ordem proposta:

1. Antes de assinar, sem custo: corrigir os 17 textos, dar personagem às falas anônimas, incluir as 509 no inventário, fazer o rodízio de vozes e escolher o elenco pelas amostras gratuitas da biblioteca.
2. Assinar o Starter e gerar **uma** fala curta para medir o custo real (75.000 ou 30.000).
3. Gerar o bloco da campanha e do combate, conferir e só então decidir a recarga.
4. Escrever as falas do Living County 3.0 e gravá-las ainda no período pago, para terem licença comercial.
5. Cancelar a renovação antes do fim do ciclo.

## 8. Fontes

[Preços](https://elevenlabs.io/pricing) · [Preços da ElevenAPI](https://elevenlabs.io/pricing/api) · [Modelos e concorrência](https://elevenlabs.io/docs/overview/models) · [Vozes, com o aviso das Default](https://elevenlabs.io/docs/overview/capabilities/voices) · [Cobrança e cancelamento](https://elevenlabs.io/docs/overview/administration/billing) · [Recarga avulsa](https://elevenlabs.io/docs/overview/administration/pay-as-you-go) · [Licença de publicação](https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform)
