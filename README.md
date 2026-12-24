# THE LAST COUNTY

Jogo em primeira pessoa de mundo aberto, de **investigação, aventura e mistério**, em **Blackwood County**, um condado rural americano fictício. Dá para seguir a história ou só viver lá: dirigir, cavalgar, pescar, caçar, trabalhar e conhecer as pessoas.
Projeto **Unity 6 (6000.0 LTS) + URP**, para um jogador, no Mac com Apple Silicon e no Windows 64 bits.

**Estado: versão 1.0, candidata.** Não há Release pública desta versão. O que falta para vender está em [`docs/TECHNICAL/V1_RELATORIO.md`](docs/TECHNICAL/V1_RELATORIO.md).

- **História:** 3 capítulos, 18 missões, com diálogos dublados em português do Brasil.
- **Mundo:** as cidades de Blackwood e Ashford, o Vale do Cedro, floresta, lago, rio e fazendas, sem telas de carregamento.
- **Gente:** 75 pessoas com modelo próprio, rotina, trabalho e conversas; crimes, polícia, reputação e uma organização criminosa que se enfraquece ou reage.
- **Sem sobrenatural:** o Oco é uma lenda que a cidade conta. Tudo o que acontece tem explicação humana.

Créditos e licenças: [`ASSET_CREDITS.md`](ASSET_CREDITS.md).

## Baixar e jogar

As builds saem do GitHub Actions, como *artifacts* da execução (é preciso estar logado no GitHub):

| Sistema | Artifact | Workflow **Build macOS (Apple Silicon)** com |
|---|---|---|
| macOS 13 ou superior, M1 a M5 | `TheLastCounty-Mac-ARM64` | `plataforma` = `macos` |
| Windows 10/11 de 64 bits | `TheLastCounty-Windows-x64` | `plataforma` = `windows` |

**Mac:** extraia, mova `TheLastCounty.app` para **Aplicativos** e, na primeira vez, libere o app, que não é notarizado pela Apple:
```bash
xattr -dr com.apple.quarantine /Applications/TheLastCounty.app
```
**Windows:** extraia a pasta inteira e abra `TheLastCounty.exe`. O SmartScreen avisa que o editor é desconhecido: **Mais informações → Executar assim mesmo**.

## Controles

| Tecla | Ação |
|---|---|
| WASD, mouse | Mover, olhar |
| Shift / Ctrl / Espaço | Correr / agachar / pular |
| E | Interagir, avançar diálogo |
| Tab | Menu: Campanha, Atividades, Mapa, Mochila, Investigação e Dicas (1 a 6 ou setas trocam de página) |
| M | Mapa grande |
| Q | Sacar ou guardar a arma |
| 1 / 2 / 3 ou roda | Pistola, escopeta, rifle |
| Botão esquerdo / direito | Atirar / mirar |
| R / V | Recarregar / golpe |
| H / G | Usar kit médico / comer |
| F | Lanterna |
| B | Assobiar para o cavalo; montado, desmontar |
| Z | Dormir (numa cama sua ou na caminhonete parada) |
| F3 | Medidor de quadros, processador, vídeo e memória |
| Esc | Pausa: salvar, carregar, opções |

**Caminhonete** (estacionada ao lado do ponto de chegada; `E` perto dela para entrar):

| Tecla | Ação |
|---|---|
| W / S | Acelerar / frear e dar ré |
| A / D | Direção |
| Espaço | Freio de mão |
| F | Faróis (acendem sozinhos à noite) |
| V | Câmera em 3ª pessoa / 1ª pessoa |
| Mouse | Olhar em volta (a câmera volta ao centro sozinha) |
| E | Sair (abaixo de ~12 km/h) |
| R | Desvirar, se capotar |
| Z | Dormir até o amanhecer (parado, das 18:00 às 05:00) |

**Gráficos:** Baixo, Médio, Alto e Muito alto, com limite de quadros (30, 60, 120 ou a taxa da tela). Em notebook, 60 quadros gasta bem menos bateria.

**Salvamento:** automático a cada etapa de missão, ao dormir e a cada 4 minutos; também pelo menu de pausa. Cada história tem o próprio arquivo, com cópia de segurança.

---

## Build automático (GitHub Actions)

- **Build macOS (Apple Silicon)** (`build-macos.yml`): compila em Linux com a Unity 6000.0.79f1, assina o app do Mac (ad-hoc) ou compila o Windows, conforme `plataforma`.
- **Linux preview** (`linux-preview.yml`): sem opções, joga a campanha inteira e reprova com qualquer erro; com `world` = `true`, roda blocos do laboratório escolhidos em `parts` (casas, cabana, sombras, menu, trabalhos, assaltos, desempenho...).

### O que você precisa configurar (uma vez)

A Unity exige uma licença ativada também no CI. A conta gratuita (Personal) serve.

1. No seu Mac, abra o **Unity Hub** e entre na sua conta Unity.
2. Vá em **Preferences → Licenses → Add → Get a free personal license**. Clique em *Add* mesmo que já apareça uma licença: é esse passo que gera o arquivo.
3. Copie o conteúdo do arquivo de licença:
   ```bash
   cat "/Library/Application Support/Unity/Unity_lic.ulf" | pbcopy
   ```
4. No GitHub, vá em **repositório → Settings → Secrets and variables → Actions → New repository secret** e crie três secrets:

   | Secret | Valor |
   |---|---|
   | `UNITY_LICENSE` | conteúdo do `Unity_lic.ulf` (o que foi copiado acima) |
   | `UNITY_EMAIL` | e-mail da conta Unity |
   | `UNITY_PASSWORD` | senha da conta Unity |

   - O GameCI recomenda uma senha sem caracteres especiais.
   - Com licença Plus/Pro, crie `UNITY_SERIAL` no lugar de `UNITY_LICENSE`.
5. Depois de copiar o `.ulf`, saia da conta no Unity Hub. Isso libera a vaga da licença Personal para o CI.
6. Em **Actions**, rode o workflow **Build macOS (Apple Silicon)**. Ele também roda sozinho no próximo push.
   - O primeiro build leva cerca de 30 a 60 minutos: o runner baixa a imagem da Unity (cerca de 6 GB) e importa o projeto.
   - Com o cache da pasta `Library`, os builds seguintes ficam mais rápidos.

Sem os secrets, o primeiro passo do workflow para com a mensagem "Faltam secrets do repositório", e nada é compilado.

O repositório é público, então os minutos de Actions (Linux e macOS) são gratuitos.


## Como abrir o projeto no Unity (opcional, para editar)

1. Clone o repositório:
   ```bash
   git clone https://github.com/marcus-devfs/fps-blackwoord.git
   ```
2. No Unity Hub, clique em **Add → Add project from disk** e selecione a pasta `fps-blackwoord`.
3. Abra o projeto com o Unity 6000.0.x. Se o Hub avisar que a versão é diferente, escolha a sua 6000.0 instalada e confirme.
4. Na primeira abertura, o Unity importa os pacotes: URP, Input System e uGUI.
   - Se aparecer a pergunta sobre ativar o **novo Input System** e reiniciar, as duas respostas funcionam, porque o jogo aceita os dois sistemas de input.
5. Ao terminar de importar, o script `ProjectSetup` roda sozinho e:
   - cria o URP Asset (Forward+, sombras suaves, HDR) e o atribui ao projeto;
   - cria os materiais-base em `Resources/Generated`, para que os shaders entrem no build;
   - configura o Player (Linear, nome, bundle id) e coloca a cena na lista de build;
   - abre a cena `Assets/TheLastCounty/Scenes/TheLastCounty.unity`.

   Esse passo pode ser repetido a qualquer momento pelo menu **The Last County → Configurar Projeto**.
6. Aperte **Play**. O mundo é gerado durante a tela de carregamento (alguns segundos) e depois aparece o menu principal.

## Como gerar o app localmente no seu Mac (alternativa ao CI)

**Opção A, pelo Editor:** menu **The Last County → Build macOS (Apple Silicon)**.

**Opção B, pelo Terminal, sem abrir o Editor:**
```bash
./build_mac.sh
```
- O script procura o Unity 6 instalado pelo Hub. Se não encontrar, aponte o caminho manualmente:
  ```bash
  UNITY=/Applications/Unity/Hub/Editor/6000.0.XX/Unity.app/Contents/MacOS/Unity ./build_mac.sh
  ```
- O log do processo fica em `build.log`, e o script também gera `Builds/macOS/TheLastCounty-Mac.zip`.
- Para rodar também o smoke test automático (executa o jogo e percorre a história):
  ```bash
  SMOKE=1 ./build_mac.sh
  ```

Nas duas opções:
- O app é gerado em `Builds/macOS/TheLastCounty.app`, com arquitetura ARM64.
- O build recebe uma assinatura ad-hoc automática.

---

## Estrutura

```
Assets/TheLastCounty/
  Scenes/TheLastCounty.unity     cena única (objeto GameBootstrap); o mundo é montado por código
  Editor/                        configuração do projeto e builds
  Resources/                     vozes, sons, fauna, texturas e modelos carregados pelo jogo
  Scripts/
    Core/         inicialização, estado do jogo, save, qualidade gráfica, laboratório de testes
    Player/       jogador, inventário, fome, lojas
    Weapons/      armas e efeitos          Enemies/   inimigos
    Missions/     capítulos, casos, textos  Life/      rotinas, crimes, polícia, trabalhos, pesca, cavalo, fazendas
    World/        terreno, cidades, interiores, trânsito, clima
    Audio/        vozes, sons e música     UI/        HUD, menus e mapa
Tools/                           geração de vozes, vegetação, fauna e trailer
docs/TECHNICAL/                  continuidade, auditoria e relatório da 1.0, vozes, personagens
```

- **Continuar o desenvolvimento:** comece por [`docs/TECHNICAL/CONTINUIDADE-SESSAO.md`](docs/TECHNICAL/CONTINUIDADE-SESSAO.md).
- **Tudo rosa no editor:** rode **The Last County → Configurar Projeto**.
