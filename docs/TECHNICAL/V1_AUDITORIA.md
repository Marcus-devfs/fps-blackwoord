# Versão 1.0 — auditoria inicial

Data: 24/12/2026. Branch `feature/visual-assets-overhaul`, ponto de partida: build #97 (trailer e dublagem dos blocos 1 a 4). Fontes: código da branch, histórico, `CONTINUIDADE-SESSAO.md`, `VISUAL_WORLD_OVERHAUL_ETAPA2.md`, `VOICE_STATUS.md`, `VOICE_AUDIT_LC3.md`, `ASSET_CREDITS.md`, última campanha completa na CI e as três capturas enviadas pelo dono do projeto.

Esta é a fotografia de **antes** do trabalho. O que mudou está em `V1_RELATORIO.md`.

Classes: **1** concluído e validado · **2** implementado em parte · **3** pendente · **4** com problema.
"Validado" quer dizer: passou no teste automático da CI, ou foi aprovado por quem jogou.

| Área | Classe | O que existe | O que falta ou está errado |
|---|---|---|---|
| Campanha e missões | 1 | 3 capítulos, 18 missões, 96 etapas; toda etapa tem marcador. Campanha inteira percorrida na CI sem erros | Marcador de `c3_arrive` aponta em linha reta para as obras da Rota 9 (classe 4) |
| Progressão e reputação | 2 | Reputação, dinheiro, fases da organização | O jogador não vê onde está na história; rótulos de reputação no feminino para um Harper homem |
| Menu TAB e interface | 4 | Três colunas de texto (missões, inventário, documentos) e uma aba de casos | Principal e opcional misturados, sem mapa, sem dicas, sem atividades, comida sem efeito nem botão, só mouse |
| Inventário e alimentação | 2 | Sacola, 20 e poucos itens, fome em três modos, comer com G | Sem tela própria: quantidade, efeito e consumo rápido não aparecem |
| NPCs e rotinas | 1 | 75 pessoas Rocketbox, rotinas por horário, comércio com turnos, bar, conversas, trabalho | — |
| Facções e criminalidade | 2 | Assaltos com linha do tempo própria, emboscadas, 4 esconderijos, organização em fases | Nada acontece longe do jogador; organização sem atividade própria |
| Polícia e investigação | 2 | Procurado, abordagem, multa, prisão; investigação com casos, provas e contradições | A viatura vai ao local do assalto e para ali: não persegue, e ninguém conta como terminou |
| Eventos dinâmicos | 1 | Rua, estrada, noite, pedidos de ajuda | — |
| Trabalhos secundários | 3 | Só atividades soltas (pesca, caça, ovos) | Entregas, serviços de fazenda, encomendas, animal perdido: não existiam |
| Cavalo | 1 | Compra, montaria, assobio, salto. Aprovado por quem jogou | — |
| Pesca | 1 | 8 pesqueiros ou mais, 6 peixes, iscas. Aprovada por quem jogou | — |
| Caça e fauna | 1 | Cervos, lobos, corvos, vacas, galinhas; carne e couro | — |
| Comércio e economia | 1 | 6 balcões de comida, armeiro, oficinas, casas à venda. Aprovado por quem jogou | — |
| Veículos e trânsito | 1 | Trânsito das cidades e do vale, combustível, dano, reboque | — |
| Construções e interiores | 4 | Cidades e interiores refeitos na Etapa 2 | **Cabana de Silas Crane**: o alisamento da clareira vizinha era aplicado depois do terreno da cabana e levantava a terra por dentro do piso |
| Sobrenatural | 4 | — | Criaturas do Oco, altar de ossos, páginas de ritual, sons e uma luta reais. Decisão: só lenda |
| Dublagem | 2 | 889 clipes pagos (licença comercial). História e combate completos | 455 clipes: comerciantes, eventos, conversas e moradores. **Dorothy**: só a saudação foi gravada; as 6 falas da investigação nunca foram, não é erro de integração. 3 clipes ainda são do plano gratuito |
| Áudio das vozes | 2 | Volume médio próximo (−18 LUFS), nenhum corte | 16 clipes com pico acima de −1 dB; ruído audível entre as palavras em várias vozes; vozes abafadas ao lado do Harper; som 3D sem efeito de parede ou distância além do volume |
| Animações e personagens | 1 | Marcha, trabalho, fala com visemas | — |
| Iluminação e sombras | 4 | URP com 4 cascatas, SSAO | Tremor de "TV antiga", ver abaixo |
| Desempenho | 2 | Dois níveis gráficos | Sem níveis Baixo e Muito alto, sem limite de quadros, menu e pausa gastando como o jogo |
| Salvamento | 1 | Formato 4, várias histórias, cópia de segurança; testes na CI | — |
| macOS Apple Silicon | 1 | Build assinado (ad-hoc) pela CI | Sem notarização da Apple: exige conta paga de desenvolvedor |
| Windows | 3 | — | Não havia build nem fluxo |

## Causas técnicas dos defeitos relatados

**Sombras.** Três fontes somadas, todas lidas no código:
1. A oclusão de ambiente (SSAO) usava ruído azul, que troca de padrão a cada quadro. É o chiado em cantos, prateleiras, interiores e embaixo de vegetação.
2. O sol girava um pouquinho em todo quadro. Cada giro redesenha a borda das sombras em outra posição do mapa.
3. O efeito de grão de filme ficava ligado o tempo todo e piorava tudo em áreas escuras.

**Cabana.** O relevo é uma lista de zonas aplicadas em ordem. A da clareira vinha depois da cabana e, onde se sobrepõem, refazia a subida por cima do terreno já nivelado: até 2 m de terra dentro da casa e degraus enterrados.

**Dorothy.** `Tools/voice/dub_plan.tsv`, bloco 5: das 7 falas, 6 sem áudio, 829 caracteres, cerca de 332 créditos.

## Licenças

- **Caminhonete F-150 do jogador: CC BY-NC-SA 4.0.** Proíbe uso comercial. Impede a venda enquanto estiver no jogo.
- 3 clipes de voz do plano gratuito da ElevenLabs: sem licença comercial (`cf0/d2de570d`, `cm1/4142595c`, `cf1/2548aed6`).
- Bubba The Handyman, Free Scavenger, Modern Female Character B e o sampler da Akuyzer não entram no jogo, só em cenas de teste do editor, mas os arquivos brutos estão num repositório público, o que as licenças não permitem.
- Modelos CC BY 4.0 e a música CC BY 3.0 podem ser vendidos com crédito. Os créditos já aparecem no menu principal; precisam ir também para a página da loja.
