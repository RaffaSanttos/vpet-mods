# CLAUDE.md — VPet + mod VPetGeminiCompanion ("ADA")

Contexto para o Claude Code. Esta pasta é a instalação Steam do **VPet-Simulator** (`steamapps/common/VPet`).
O trabalho do Rafael aqui é um **mod/plugin próprio em C#**: `VPetGeminiCompanion`. Ele transforma a pet em
"ADA", uma companheira com IA (Google Gemini) que conversa, reage a eventos do jogo e do PC, lembra fatos e
executa ações no computador.

> **Repositório git** desde 2026-12-18: privado na conta **pessoal** do Rafael, `https://github.com/RaffaSanttos/vpet-mods`
> (branch `main`). ⚠️ `rafaelMillenio` é a conta **corporativa** (não usar para este projeto); o `gh` tem as duas
> logadas e a **ativa é a corporativa** (deixar assim: outros projetos de trabalho dependem dela). Este repo tem um
> credential helper **local** (`.git/config`) que entrega ao git o token de `gh auth token -u RaffaSanttos`, então
> `git push` já vai pela conta pessoal sem trocar a conta ativa. Para `gh repo …` neste repo, prefixar
> `GH_TOKEN=$(gh auth token -u RaffaSanttos)`.
> Repositório
> com a raiz na própria pasta do VPet. O `.gitignore` é uma **lista de permissão**: entra só `src/`, os mods próprios
> (`mod/VPetGeminiCompanion`, `mod/VPetBaseOptimizer`, `mod/VPetGirlfriendMod`), `CLAUDE.md`, `README.md`.
> Ficam de fora de propósito: o jogo, os mods oficiais, `config.json` (chave), `memories.json`, `chat_history.json`,
> `chat_archive/`, `ada/`, `logs/`, `quota_usage.json`, `plugin/` e `bin/obj`. Arquivo novo fora dessas pastas →
> liberar no `.gitignore`. Commitar/enviar só quando o Rafael pedir. Este arquivo continua sendo a memória do projeto.
> Responda/escreva em **português do Brasil** (código, comentários, UI e prompts do mod são em pt-BR).

---

## 1. Onde fica cada coisa

| Caminho | O que é |
|---|---|
| `src/VPetGeminiCompanion/` | **Código-fonte do mod** (único código nosso). ~9k linhas, 21 `.cs` + `.csproj`. |
| `mod/VPetGeminiCompanion/` | Pasta do mod que o VPet carrega. |
| `mod/VPetGeminiCompanion/info.lps` | Manifesto do mod (formato LinePutScript: `vupmod#…`, `gamever#11000`, `ver#100`, textos en/pt-BR). |
| `mod/VPetGeminiCompanion/plugin/` | **Saída do build** (`VPetGeminiCompanion.dll`, `.pdb`, `deps.json`, `System.Speech.dll`). |
| `mod/VPetGeminiCompanion/config.json` | Config em runtime. Chaves (Gemini/Azure) ficam cifradas com DPAPI em `*Protected` — mesmo assim, não exibir/compartilhar. |
| `mod/VPetGeminiCompanion/MELHORIAS.md` | **Única lista de melhorias do mod** (consertar/otimizar/adicionar, com prioridade 🔴🟡🟢 e seção "Feito"). Separada da lista pessoal do Rafael (`ada/tarefas.md`) — não misturar e não criar outro TODO. Marcar `[x]` ao concluir itens. |
| `mod/VPetGeminiCompanion/ada/` | **Cantinho da ADA** (criado no `LoadPlugin`): `tarefas.md` (lista **pessoal** de tarefas do Rafael, mantida pela tool `manage_tasks` e pela janela 📝), `lembretes.json` (lembretes com horário) + arquivos que ela salvar com `ada_files`. Pode editar à mão (`- [ ]`/`- [x]`), mas a ADA regrava o arquivo inteiro no formato dela (texto fora das tarefas some). |
| `mod/VPetGeminiCompanion/logs/ada.log` | **Log do mod** (`AdaLog`): tudo que o código manda ao `Console.WriteLine` + `AdaLog.Info/Warn/Error`, com data/hora e nível. Rotação 1 MB × 3 (`ada.1.log`, `ada.2.log`). **Primeiro lugar para olhar ao investigar um problema.** |
| `mod/VPetGeminiCompanion/quota_usage.json` | Uso da API por dia e por modelo + limites diários aprendidos (`QuotaTracker`). Pode apagar: recomeça a contagem. |
| `mod/VPetGeminiCompanion/chat_archive/` | Mensagens antigas do histórico (além das 500 ativas), um JSON por mês. |
| `mod/VPetGeminiCompanion/memories.json` | Memórias de longo prazo da ADA (~30 itens). |
| `mod/VPetGeminiCompanion/chat_history.json` | Histórico de chat persistido (limite de 500 mensagens, já está cheio). |
| `mod/0000_core`, `mod/1001_DLC_PCat` | Mods oficiais do jogo (não mexer). |
| `workspace/` | Diretório de trabalho do tool `run_terminal_command` da ADA (criado automaticamente). |
| `spotify_debug.log` | Log do fluxo de Spotify (`ComputerTools.LogSpotify`). |
| `nota_ada.txt` | Arquivo escrito pela própria ADA via tool `write_file` (caminho relativo → raiz do VPet). |
| `winsetting.cs`, `out.txt`, `err.txt` | Vazios; restos de testes. Podem ser ignorados. |
| `Setting.lps` / `Setting.bkp` | Config do jogo. Linha `CGPT:|type#DIY:|DIY#Gemini AI:` = TalkAPI do mod selecionada. `onmod`/`passmod` contêm `vpetgeminicompanion`. |
| `Saves/`, `Saves_BKP/` | Saves do jogo (automáticos). Não mexer. |
| `*.xml` na raiz (`VPet-Simulator.Core.xml`, `...Windows.Interface.xml`) | Documentação XML das APIs do VPet — **use para consultar a API** (`IMainWindow`, `Main`, `GraphCore`, `TalkBox`, etc.). |

## 2. Build e deploy

- Projeto: `net8.0-windows`, WPF, `Nullable` e `ImplicitUsings` ligados. Único pacote NuGet: `System.Speech`.
- Referências (não copiadas, `Private=false`) a DLLs da raiz: `VPet-Simulator.Core`, `VPet-Simulator.Windows.Interface`,
  `LinePutScript`, `Panuon.WPF.UI`.
- O jogo roda em **.NET 10** (`VPet-Simulator.Windows.runtimeconfig.json`); SDKs instalados: 10.0.100 e 10.0.403.
- **Build correto** (o `OutputPath` do csproj já joga direto em `mod/VPetGeminiCompanion/plugin`):
  ```
  cd src/VPetGeminiCompanion
  dotnet build -c Release
  ```
- O VPet **trava** `VPetGeminiCompanion.dll` enquanto roda (o `dotnet build` falha com MSB3027 "bloqueado por
  虚拟桌宠模拟器"). Uma vez a cópia por cima funcionou, mas não conte com isso. Fluxo: fechar o VPet → build →
  reabrir. Rafael autorizou fechar/reabrir sempre que precisar: `taskkill /im VPet-Simulator.Windows.exe` (sem `/f`,
  para salvar) e reabrir com PowerShell `Start-Process 'steam://rungameid/1920960'` (App ID 1920960).
  ⚠️ O `taskkill` volta antes de o jogo terminar de salvar (o processo some, mas `Setting.lps`/`chat_history.json`
  ainda são gravados ~1 min depois) e, nesse intervalo, o Steam **ignora** o `steam://rungameid`. Em 2026-11-12 o
  link do Steam não abriu nem depois; o que funcionou foi abrir o exe direto (há `steam_appid.txt` na pasta):
  `Start-Process "<VPet>\VPet-Simulator.Windows.exe" -WorkingDirectory "<VPet>"`.
  Em 2026-11-13 o VPet **ignorou** dois `taskkill` (sem `/f`) seguidos; sem forçar, dá para instalar a DLL com o
  jogo aberto como o `recompile_self` faz: renomear `plugin/VPetGeminiCompanion.dll` (e `.pdb`) para `*.<data>.old`
  e copiar `obj/Release/VPetGeminiCompanion.dll` (**não** o de `obj/Release/refint/`, que é só referência) — vale ao reiniciar.
  Conferir que carregou o plugin:
  `(Get-Process VPet-Simulator.Windows).Modules | ? ModuleName -like 'VPetGemini*'`.
- Para testar o cliente Gemini fora do jogo: um console `net8.0-windows` referenciando a DLL do plugin + Core/Interface,
  chamando `CompanionConfig.Load` numa **cópia** do `config.json` (a chave DPAPI decifra no mesmo usuário Windows).
- **Arquivos de dados** (`config.json`, `memories.json`): só editar com o VPet **fechado** — o mod mantém tudo em
  memória e regrava por cima ao salvar.
- Não há testes automatizados. Logs são `Console.WriteLine("[Componente] ...")`, que desde 2026-11-13 vão para
  `mod/VPetGeminiCompanion/logs/ada.log` (`AdaLog.Install` no `LoadPlugin` redireciona o `Console.Out`; código novo
  pode usar `AdaLog.Info/Warn/Error("Componente", ...)`), + `spotify_debug.log`.

## 3. Arquitetura

Ponto de entrada: `VPetGeminiCompanionPlugin : MainPlugin` (`VPetGeminiCompanionPlugin.cs`). Ele é o "hub":
todos os componentes recebem o plugin no construtor e acessam `_plugin.MW`, `_plugin.Config`, etc.

Ciclo de vida:
- **Construtor**: cria `ProactiveLoop`, `VoiceSynthesizer`, `TalkBoxHotkeyManager`, `OrganicTriggerSystem`, `ComputerTools`, `EmotionAnimationManager`.
- **`LoadPlugin()`**: carrega `config.json`, cria `ChatHistoryManager`, `MemoryManager`, `MemoryExtractor`, registra `GeminiTalkBox` em `MW.TalkAPI`.
- **`GameLoaded()`**: balão acima da cabeça (`MessageBarOutside`), `ChatBalloonOverlay`, multi-monitor, hotkey, gatilhos orgânicos, extrator de memória, loop proativo.
- **`Save()`** salva config; **`EndGame()`** para loop/extrator/voz/hotkey/overlay.
- `Setting()` abre `SettingsWindow` (também acessível pelo menu de mods do VPet).
- `BuildCurrentStateDescription()`: texto de contexto enviado à IA (hora **com dia da semana e data** — necessário
  para a IA converter "amanhã às 9h" em data —, nome pet/dono, nível, dinheiro, fome, sede, humor, saúde, janela em
  foco e tempo ocioso via `SystemMonitor`, tarefas pendentes e lembretes agendados).
- `OpenTasksWindow()` abre (ou traz para frente) a `TasksWindow`. `FireReminder(item)` é o callback do
  `ReminderManager`: ignora os primeiros 12 s após o `GameLoaded`, adia enquanto outra fala é digitada (até 60 s de
  atraso), toca `SystemSounds.Asterisk` e fala no padrão normal (role `proactive`), com texto diferente se atrasou
  ≥ 3 min ou ≥ 1 h (ex: jogo estava fechado na hora).

### Componentes

| Arquivo | Responsabilidade |
|---|---|
| `Config.cs` | `CompanionConfig` (JSON). Defaults incluindo o `SystemPrompt` da ADA. Se o JSON falhar, recria com defaults. |
| `GeminiClient.cs` | HTTP direto para `generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` (ou `:streamGenerateContent?alt=sse` no chat), chave no header `x-goog-api-key`. `SocketsHttpHandler` com conexão parada guardada só 2 min (era 10: o Google fecha antes e a 1ª chamada após um silêncio falhava) e HTTP/2 (**cada `HttpRequestMessage` precisa de `Version = 2.0` explícito** — o `DefaultRequestVersion` do `HttpClient` não vale para mensagens criadas à mão; até 2026-11-12 tudo ia em HTTP/1.1); `WarmUp()` faz um GET na raiz do host (sem chave) quando a caixa de texto abre, no Ctrl+Alt+B e quando o mouse entra na pet (throttle 45 s). `thinkingBudget = 0`. **Um só caminho de envio** (`SendGeminiWithToolsAsync` → `OpenWithFallbackAsync`; `SendGeminiRequestAsync` é só um atalho sem stream). Fallback: 400/404/429/5xx/timeout passam **na hora** para o próximo modelo (sem esperar); 401/403/"API key not valid" abortam; **erro de rede sem status HTTP** (conexão caiu) repete o **mesmo** modelo 1× na hora e desconta da cota (`QuotaTracker.RecordNotDelivered`); se `IsInternetUpAsync` (TCP no host, 3 s, cache 20 s) falhar após erro de rede/tempo limite → `OfflineException` ("acho que a internet caiu"), sem tentar os outros modelos; no fim da lista tenta o principal de novo; se já saiu texto pelo stream, **não** troca de modelo (duplicaria a fala). Modelos reserva que dão 429/404 ficam fora por 10 min/1 h (`_modelBlockedUntil`; o principal nunca é bloqueado); 429 de **cota diária** (`PerDay` no corpo) fica fora até o "retry in …" do erro (máx. 24 h). Ao falhar tudo, o erro reportado é o do **modelo principal** (`primaryEx`), não o do último reserva. `IsDailyQuota`/`ParseRetryDelay` (públicos) são usados pela `GeminiTalkBox` para a fala de erro: cota diária ("volta daqui a X horas"), limite por minuto ("espera N segundinhos") ou 503 (casado por `(503)`, não `503` solto). **Hedge (só no chat)**: se nenhum cabeçalho chegou em 4 s, abre uma 2ª requisição em paralelo com o próximo modelo e usa a que responder primeiro (a perdedora é cancelada antes de ler o corpo). Timeouts: no chat, prazo de 40 s para abrir tentativas novas e teto de 55 s até o 1º byte (`ChatDeadline`/`ChatHardStop`; em 2026-11-17 o Gemini deu 503/tempo limite em todos os modelos e a espera passava de 1 min); 25 s até o 1º byte por tentativa, 30 s sem linha no meio do stream, 60 s nas chamadas sem stream. Modelos: `gemini-3.1-flash-lite`, `gemini-3.5-flash`, `gemini-3.6-flash`, `gemini-3.1-flash-lite-preview`. **Tools só quando precisa** (`SendToolsOnlyWhenNeeded`, `ShouldSendTools`): declarações vão se a mensagem casa com `ActionRegex` (verbos/assuntos de ação, com e sem acento), se uma tool rodou há < 3 min (`_lastToolUse`) ou se o último turno da ADA termina em `?` (< 5 min); senão o prompt leva `NoToolsNote` (não dizer que fez; pedir confirmação). Métodos: `GenerateReplyAsync(..., onTextDelta)` (chat + **loop de tool calling, até 4 rodadas**, streaming em todas; texto de rodadas diferentes é separado por espaço e o histórico guarda tudo o que foi falado; preserva a `part` inteira do functionCall por causa do `thoughtSignature`; `CollectParts` trata functionCall sem `args`), `GenerateProactiveThoughtAsync`, `GenerateOrganicReactionAsync`, `GenerateMemoryExtractionAsync` (temp 0.1, 1000 tokens, `responseMimeType: application/json`), `TestConnectionAsync`. Histórico em memória de 20 turnos com horário (envia os últimos 8), restaurado do `chat_history.json` ao carregar (`SeedHistory`, últimas 12 h) e alimentado também pelas falas proativas/orgânicas (`AddModelTurn`). Se o chat falhar, a mensagem do Rafael (e o texto parcial) **fica** no histórico e a próxima chamada a junta como "mensagem anterior sem resposta". Se a resposta não tiver texto visível (só tools ou só `[anim:...]`), fala "Prontinho!...". `GetRecentDialogue()` põe a conversa recente (45 min / 20 min) nos prompts proativo e orgânico, para ela não se repetir. |
| `GeminiTalkBox.cs` | `TalkBox` do VPet ("Gemini AI"). Enter envia, Shift+Enter quebra linha, Esc fecha, Ctrl+H abre histórico. Abrir a caixa chama `Client.WarmUp()`. `Responded()` → memórias relevantes (6) → `BeginSpeech()` → Gemini em streaming (cada pedaço vai para `session.Append`) → `Complete()` → histórico → voz. Roda no contexto da UI thread de propósito (tools de Spotify/foco/clipboard dependem disso). Erro no meio do stream mantém o texto parcial (e fala com voz); erro antes traduz (503/429/key inválida/timeout) em falas amigáveis. |
| `ProactiveLoop.cs` | Task em loop: espera 15 s, depois a cada `ProactiveIntervalSeconds` (mín. 30). Pula se o usuário falou nos últimos 90 s, se `SystemMonitor.GetBackgroundPauseReason()` devolver motivo (ausente/tela cheia/chamada; loga a cada 10 min) e, no modo economia de cota, só tenta a cada 3× o intervalo. Se a pet estiver falando (`IsSpeaking`/`SpeechSession.IsBusy`), tenta de novo em 20 s. Usa follow-ups pendentes (2) ou memórias relevantes (3); os follow-ups só contam como "sugeridos" (`MarkFollowUpsSuggested`) se ela de fato falou. Resposta `[SILENCIO]` = não fala. |
| `OrganicTriggerSystem.cs` | Hooks de eventos do VPet: `Event_TouchHead/Body`, `Event_MoveEnd` (25% chance; **fala local sem API**, 8 frases em `MoveEndPhrases`), `GraphDisplayHandler` (SideHide, Sleep), `Event_WorkStart/End`, `TimeHandle` (checa a cada 4 s: comeu/bebeu ≥ +8, fome/sede ≤ 25, doente, saúde ≤ 40, level up, humor ≤ 20). Cooldown por chave + 12 s global + 20 s após interação do usuário + não fala enquanto `SpeechSession.IsBusy`; `SemaphoreSlim` descarta reações concorrentes. `IsAllowed` também recusa no modo economia (menos `touch_*`, `levelup`, `ill`) e quando `GetBackgroundPauseReason()` devolve motivo (menos `touch_*`). O `TimeHandle` também chama `SystemMonitor.Sample()`. |
| `EmotionAnimationManager.cs` | Mapeia emoções (`[anim:xxx]` ou `DetectSentimentFallback` por emoji/palavra) para gráficos do VPet (`say_shining`, `say_serious`, `boring`, `think`, `say_shy`, `yawning`, `music`, `say_self`...), checando via `Core.Graph.FindGraphs`. `Express(texto)` = fala inteira; `BeginSpeech()` = fala em streaming. Ambos usam `SpeechSession`. O personagem `vup` só tem **4 rostos de fala** (`Say/Self` neutro, `Serious` braços cruzados, `Shining`, `Shy`); `think`/`yawning`/`boring` são animações sem boca. **`Reconcile(tag, texto)`** (2026-12-01): sem tag ou `[anim:normal]` → decide pelo texto; `sono`/`feliz` numa fala de cobrança → `seria`; outras tags valem. Detector: cobrança/ordem (`SternRx`: feche, beba, levante, imediatamente, durma um pouco, sem pausa, atrasad…) → `seria`; agradecimento (`ThanksRx`) → `timida`; conquista (`PraiseRx`: concluída, bom trabalho…) → `feliz`; termina em `?` → `duvida`. Testado com 11 falas reais do histórico. |
| `SpeechSession.cs` | **Digitação fluida do balão.** O `MessageBar` do VPet digita 2 chars/150 ms (≈13 chars/s, travado) e no modo stream enfileira updates a cada 150 ms. Aqui: abre o balão com `SayInfoWithStream` via `Main.Say` (sem disparar `Event_Update`), e um `DispatcherTimer` de 15 ms escreve direto em `MessageBar.TText` — 42 chars/s, acelerando para nunca ficar > 2,2 s atrás. Só começa quando o balão é "nosso" (campo privado `oldsaystream` por reflexão; espera a animação A_Start, timeout 3 s). Mantém `CurrentText` = texto já exibido. Remove `[anim:...]` (segura `[` sem fechar para a tag não piscar) e decide a emoção na hora se a 1ª tag não for neutra; sem tag ou com `[anim:normal]` espera a 1ª frase (≥ 15 chars terminada em `.!?;`, ou 40 chars) e usa `EmotionAnimationManager.Reconcile`. Não corta emoji (surrogate). Uma fala nova cancela a anterior. `HasText` = já tem texto **visível** (não conta só a tag); `static IsBusy` = alguma fala sendo digitada (o `_current` é limpo também no `Cancel()` e em erros). Ao terminar, `FinishGenerate()` + `EnsureReadingTime` (campo privado `timeleft` → ~15 chars/s + 2 s, 4–14 s, porque o modo stream do VPet fecha na metade do tempo). Fallback para tema sem `MessageBar`: `UpdateText` oficial. |
| `AdaSpace.cs` | Pasta própria da ADA (`plugin.Space`). Tarefas: parse tolerante de `- [ ]`/`- [x] ~~texto~~ ✅ dd/MM HH:mm`, regrava como "## A fazer" + "## Concluídas" + "## Notas" (texto livre do Rafael preservado, na ordem; `.tmp` + `File.Move`); prazo `📅 AAAA-MM-DD` na linha (`TaskEntry.Due`, `ParseDueDate`, `DueLabel`, `SetDue`; `AddTasks(textos, due)` também lê `📅 15/11` do texto), numeração = pendentes primeiro, depois concluídas. `AddTasks` (ignora duplicata pendente), `ChangeTasks(complete/reopen/remove, alvo)` por número(s) ou texto (igual → contém → palavras em comum ≥ 50%; ambíguo pede para escolher; avisa se já está no estado pedido), `ClearDone`, `PendingSummary` (vai no `BuildCurrentStateDescription`, então "o que tenho pra fazer?" é respondido sem chamar tool). Arquivos livres: `SafePath` impede sair da pasta (`..`, caminho absoluto); `tarefas.md` só via `manage_tasks`. Evento `TasksChanged` (disparado ao gravar e por um `FileSystemWatcher` no `tarefas.md`, para edição à mão); `SetDone(texto, bool)`/`RemoveExact(texto, done)` são usados pela janela (texto exato, sem busca aproximada). |
| `ReminderManager.cs` | Lembretes com horário (`plugin.Reminders`) em `ada/lembretes.json` (`ReminderItem`: Id de 8 chars, Text, DueAt, Fired/FiredAt, `Repeat` daily/weekdays/weekly/monthly — recorrente nunca fica Fired: ao tocar, `NextOccurrence` reagenda para a próxima futura; disparados há > 7 dias são apagados ao carregar). `Add(texto, quando, repeat)`, `Snooze(alvo, min)` (avulso com o texto do último que tocou nas últimas 3 h), `NormalizeRepeat` (aceita pt), `Cancel(alvo)` (número ou texto), `CancelById`, `FormatPending`, `PendingSummary`. `TryParseWhen(at, inMinutes)` aceita `yyyy-MM-dd HH:mm`, `dd/MM HH:mm`, `HH:mm`, `15h30` (hora já passada hoje → amanhã); data passada é recusada na tool. `FormatWhen` → "hoje às", "amanhã às", "sex 15/11 às". `Start(fire)`: `DispatcherTimer` de 10 s na UI thread; dispara um por vez (12 s de intervalo); se o callback devolver `false` tenta no próximo tick. Lembretes vencidos com o jogo fechado disparam ao abrir. Evento `Changed`. |
| `TasksWindow.cs` | Janela "📝 Tarefas e Lembretes" (em código): anotar tarefa (Enter), checkbox marca/desmarca, 🗑 apaga, concluídas num `Expander` (riscadas + data), agendar lembrete (texto + `DatePicker` + hora `HH:mm`), ✖ cancela; rodapé abre `tarefas.md`, a pasta `ada/` e limpa concluídas. Atualiza ao vivo via `TasksChanged`/`Changed` (debounce 150 ms) e ao ganhar foco. Não usa IA. |
| `ComputerTools.cs` | Ferramentas agênticas declaradas ao Gemini (ver §4). P/Invoke `user32` (`keybd_event`, `SetForegroundWindow`, `AttachThreadInput`, `EnumWindows`...). |
| `GradualTyper.cs` | Escrita "aos poucos" em outros apps: cola pedaços de 2+ chars com Ctrl+V a cada 60 ms (~45 chars/s, acelera para terminar em ≤ 25 s). Colar em vez de simular teclas evita auto-indentação/auto-fechamento/IntelliSense do VS Code. Clipboard marcado para não ir ao histórico Win+V e restaurado no fim. Antes de cada pedaço confere se a janela-alvo está em foco e sem Shift/Alt/Win pressionados — senão **pausa** (até 2 min) e nunca cola em outra janela (testado: com um jogo em foco ficou pausado). Clipboard ocupado: tenta por ~1,5 s (`await`, sem travar a UI) e confere o foco de novo logo antes de colar. **Editor** (`WriteInEditorAsync`): o fluxo **inteiro** (abrir o editor → achar a janela pelo nome do arquivo no título → digitar → Ctrl+S → conferir o disco; se divergir, Ctrl+A + cola tudo + salva) roda dentro do `_lock`, uma escrita por vez — o VS Code usa uma janela só para vários arquivos. Antes de cada pedaço o **título** precisa ter o nome do arquivo (= aba certa ativa; testado com a aba de "Notas sobre a Versão" que o VS Code abriu sozinho). Se desistir sem ter colado nada, ou se a janela fechou no meio (ex.: VS Code se atualizando), grava o texto completo direto no arquivo. Roda na UI thread (STA). Lista do que falta melhorar: `MELHORIAS.md` §4. |
| `MemoryStems.cs` | Busca de memória sem API: `Stem()` (minúscula, sem acento, tira UMA terminação: plural, -inho, -mente, -ção, gerúndio, -ar/-er/-ir…; só se sobrar ≥ 4 letras) e 19 grupos de sinônimos/assuntos (`TopicOf`: musica, jogo, codigo, trabalho, comida, sono, estudo, filme, amor, familia, saude, dinheiro, exercicio, carro, casa, pet, tempo, lembrete, ada). Palavra nova que a ADA deveria associar a um assunto → acrescentar no grupo. |
| `MemoryItem.cs` / `MemoryManager.cs` | Memória de longo prazo em `memories.json`. Seeds iniciais se vazio. Recuperação por **radical + assunto** (`MemoryStems`; stopwords PT; palavra igual 3–4,5 pts, só mesmo assunto 2 pts) + importância + bônus categoria `perfil`; penaliza recordadas há < 5 min. Dedup por similaridade de tokens (≥ 75%). Frases de conclusão ("concluiu", "terminou", "pronto"...) cancelam pendências de memórias relacionadas. Follow-up é desativado após ser sugerido 2× (`GetPendingFollowUps` só consulta; quem conta é `MarkFollowUpsSuggested`). |
| `MemoryExtractor.cs` | Timer de 30 s: se houve mensagens do usuário **e a conversa está parada** (≥ 25 s sem mensagem e nada sendo gerado — divide a cota por minuto com o chat), manda as últimas 10 mensagens + todas as memórias ao Gemini, que devolve um array JSON de ações `ADD`/`UPDATE`/`RESOLVE`/`DELETE` (`ExtractedMemoryDto`; números entre aspas são aceitos). Se a chamada falhar, as mensagens voltam para a fila. |
| `ChatHistoryManager.cs` | `chat_history.json`; roles: `user`, `model`, `proactive`, `organic`. Eventos `MessageAdded`/`HistoryCleared`. Grava **em segundo plano** (`RequestSave`, pedidos agrupados, `SemaphoreSlim`); `Flush()` síncrono no `EndGame()` e no `Clear()`. |
| `ChatHistoryWindow.cs` | Janela WPF (feita em código, sem XAML) com o histórico, ao vivo; copiar/limpar/mover tela. |
| `MemoryManagerWindow.cs` | Janela para ver/adicionar/apagar memórias. |
| `SettingsWindow.cs` | Janela de configurações (feita em código): API key, modelo, **temperatura** (slider 0–2), proatividade/intervalo, gatilhos orgânicos, observar janela, seção 🔒/📊 (confirmação das tools perigosas, **5 flags das tools**, **projetos do Claude** `apelido = pasta` um por linha, uso da cota, limite diário, botões do log + últimas 12 linhas), memórias, voz (Azure/Google/SAPI, região, voz, volume/vel./tom, teste), system prompt, testar conexão, salvar. |
| `ChatBalloonOverlay.cs` | Pílula "💬 Histórico (N)" + botões 📝 (tarefas/lembretes) e 🖥️ que aparece ao passar o mouse sobre a pet (inserida em `Main.UIGrid`); escondida enquanto a pet fala ou a TalkBox está aberta. Menu de contexto: histórico, tarefas e lembretes, trocar monitor, configurações. |
| `TalkBoxHotkeyManager.cs` | Atalho global **Ctrl+Alt+B** abre/fecha a caixa de digitação (hook `WH_KEYBOARD_LL` **e** `RegisterHotKey`, debounce 300 ms). Força foreground (truque do Alt + `AttachThreadInput`). Usa reflexão no campo privado `onFocus` da ToolBar e `dynamic` em `MW.TalkAPIIndex`/`RemoveTalkBox()`. |
| `VoiceSynthesizer.cs` | TTS: `AzureNeural` (REST + SSML, cai p/ Google → SAPI), `GoogleTTS` (endpoint não oficial `translate_tts`, chunks de 150 chars, cai p/ SAPI), `WindowsSAPI`. MP3 temporário tocado via `MediaPlayer`. Remove emojis/ações/markdown antes de falar. `IsSpeaking` liga ao tocar e desliga em `MediaEnded`/`MediaFailed`/`SpeakCompleted`/`Stop()` (antes nunca ligava). |
| `AdaLog.cs` | Estático. `Install(modDir)` troca o `Console.Out` por um `TeeWriter` que junta pedaços até o `
`, carimba `yyyy-MM-dd HH:mm:ss.fff NÍVEL` e grava em `logs/ada.log` (linha com "Erro"/"Falha"/"Exception" → ERROR; vazia → ignorada), repassando ao console original. Rotação em 1 MB, 3 arquivos. `Tail(n)` para as configurações. Nunca lança. |
| `VPetApiCheck.cs` | `FindMissing(MW)` confere por reflexão as APIs internas do VPet que o mod usa (`MessageBar.oldsaystream`/`timeleft`, `ToolBar.onFocus`, `MainWindow.TalkAPIIndex`/`RemoveTalkBox()`) e devolve "o que sumiu → o que quebra". Chamado em `GameLoaded` (`CheckVPetInternals`): loga; se faltar algo, a ADA avisa no balão 20 s depois, **uma vez por versão do VPet** (`Config.ApiCheckWarnedForVersion`). **Reflexão nova no mod → registrar aqui.** |
| `ConfirmationDialog.cs` | Janela "🔒 A ADA quer… Permitir/Recusar" (em código, `Topmost`) usada pelo `ComputerTools.GuardAsync`. Só o clique aprova: Esc/fechar/60 s = recusar; foco inicial em Recusar (um Enter digitado na hora não aprova). Checkbox "permitir este tipo por 10 min" (por `kind`). Uma pergunta por vez (`SemaphoreSlim`). Mostra o comando/caminho/conteúdo inteiro numa caixa só leitura. |
| `QuotaTracker.cs` | Estático; `Init(modDir)` no `LoadPlugin` → `quota_usage.json`. `RecordSent(model)` em cada `Launch` do `OpenWithFallbackAsync` (inclusive a 2ª do hedge); `RecordRateLimited` no 429 (desconta, e se for cota diária marca o modelo como esgotado hoje e aprende o limite do `quotaValue`). Dia = data do **horário do Pacífico** (quando o Google zera). `IsSaving(config)` = principal esgotado hoje ou ≥ `QuotaSavingPercent`% de `DailyRequestLimit` (config) / limite aprendido. Modo economia: sem hedge no chat, `ProactiveLoop` só a cada 3× o intervalo, `OrganicTriggerSystem` só `touch_head/body`, `levelup`, `ill`, `MemoryExtractor` ≥ 10 min entre extrações (24 mensagens). `Describe()` alimenta a seção 📊 das configurações. Histórico de 14 dias (total/dia). |
| `ThinkingIndicator.cs` | Pílula "💭 pensando..." acima da cabeça (em `Main.UIGrid`) enquanto a resposta do **chat** não chega: `Show()` antes do `GenerateReplyAsync`, aparece só após 0,6 s, pontinhos animados, "pensando com calma" após 8 s; `Hide()` no 1º texto visível, no fim e em erro. Esconde a pílula do histórico. |
| `TaskCompanion.cs` | `plugin.TaskBuddy`. `GetProactiveFocus(out task)`: no máx. a cada 2 h (1º após ~30 min), das 8h às 23h, sem follow-up pendente, devolve um `[FOCO DESTA FALA]` para o `ProactiveLoop` lembrar com carinho de UMA tarefa pendente (a lembrada há mais tempo; proíbe inventar prazo); `MarkNudged` só se ela falou; prioriza o prazo mais próximo. **Avisos de prazo** (timer de 60 s, sem API): véspera ≥ 18h, no dia ≥ 9h e 1× quando vence, juntando várias numa fala; não fala por cima de outra fala/digitando/pausa de fundo; já avisados em `ada/.prazos_avisados.json`. Comemoração **local, sem API** quando tarefas são riscadas pela janela 📝 ou à mão (diff do conjunto de concluídas no `TasksChanged`, debounce 400 ms); riscada pelo chat (< 30 s de interação) não comemora. |
| `WellnessCoach.cs` | `plugin.Wellness`. Lembretes **locais, sem API** de água (`WaterReminderMinutes`, 45) e alongamento (`StretchReminderMinutes`, 60), flag `EnableWellnessReminders`. Timer de 60 s conta só tempo de **uso** (ocioso < 3 min); ocioso ≥ 10 min zera alongamento, ≥ 30 min zera tudo; mensagem do Rafael com "bebi água"/"alonguei"/"levantei" zera o contador (via `HistoryManager.MessageAdded`). Se um vence e o outro está ≥ 75%, junta numa fala. Mesmas travas do `TaskCompanion` (fala em andamento, digitando, pausa de fundo) + 5 min entre falas. `Describe()` põe "usando o PC há X min sem pausa…" no `BuildCurrentStateDescription`. |
| `SystemMonitor.cs` | Título da janela em foco e tempo ocioso (`GetLastInputInfo`). Se o foco estiver no próprio VPet (ex: digitando na caixa da ADA), devolve a última janela de **outro** programa vista nos últimos 15 min (`Sample()` é chamado no Ctrl+Alt+B, antes de o VPet pegar o foco, e no `TimeHandle`). `GetUserTargetWindow()` faz o mesmo devolvendo o HWND (usado pelo `type_text`). `GetBackgroundPauseReason()` → motivo para não falar sozinha (ocioso ≥ 30 min; janela em foco cobre o monitor = tela cheia, exceto desktop/explorer; processo de chamada ou título de reunião) — usado por `ProactiveLoop` e `OrganicTriggerSystem` (flag `PauseBackgroundWhenBusy`). |

Multi-monitor (no plugin): `SyncScreenIfChanged()` em mouse-up/LocationChanged (debounce 250 ms) chama
`Core.Controller.SetNowScreenActivate()`; `SwitchMonitor()` move a janela entre o monitor principal e o secundário.

## 4. Tools agênticas (function calling)

Declaradas em `ComputerTools.GetGeminiToolDefinitions(config)`, executadas em `ExecuteToolAsync`. Só são enviadas no **chat** (não no proativo/orgânico).

| Tool | Flag de config | Notas |
|---|---|---|
| `play_spotify_music` | `EnableSpotifyControl` | Resolve o nome via iTunes Search API (timeout 6 s), abre `spotify:search:...`, foca a janela do Spotify, Ctrl+K, cola, Enter (+ ↓ Enter de reforço). Fallback: Spotify Web. |
| `media_control` | `EnableSpotifyControl` | Teclas de mídia/volume. |
| `open_application_or_url` | `EnableAgenticTools` | `Process.Start` com aliases (calc, notepad, discord, steam...). |
| `open_editor_with_text` | `EnableAgenticTools` | Cria o arquivo **vazio** (Temp ou Desktop; extensão livre, default `.md`; se o nome já existe ganha `_2`, `_3`... — nunca sobrescreve), abre no editor e o `GradualTyper` **escreve aos poucos** em segundo plano e salva (Ctrl+S); a tool retorna na hora. Editor: **VS Code** (`Code.exe` achado em `%LOCALAPPDATA%\Programs`, Program Files ou via `code.cmd` no PATH; fallback Notepad). O nome antigo `open_notepad_with_text` ainda é aceito no `ExecuteToolAsync`. Alias `vscode`/`code` também em `open_application_or_url`. |
| `type_text` | `EnableAgenticTools` | Digita aos poucos (`GradualTyper`), em segundo plano, na janela do usuário (`SystemMonitor.GetUserTargetWindow()`: se o foco está no VPet, usa a última janela externa; nenhuma → recusa). **Recusa terminais** (`TerminalProcessNames`: Windows Terminal, cmd, PowerShell, conhost, WSL...) porque colar com quebra de linha executa comandos; no **VS Code** só aceita texto de uma linha (o foco pode estar no terminal integrado). |
| `run_terminal_command` | `EnableTerminalCommands` | PowerShell `-ExecutionPolicy Bypass -EncodedCommand` (stdout/stderr lidos juntos, UTF-8; mata a árvore de processos no timeout), cwd `workspace/`, 30 s, saída truncada em 2000 chars. |
| `read_file` / `write_file` | `EnableSelfCoding` | Caminho relativo resolve a partir da **raiz do VPet**. Leitura truncada em 5000 chars. |
| `recompile_self` | `EnableSelfCoding` | `dotnet build` do próprio mod em pasta temporária + cópia para `plugin/` (funciona com o jogo aberto; aplica ao reiniciar). |
| `pet_action` | sempre | touch_head/body, sleep, play_animation, normal. |
| `manage_tasks` | sempre | Lista de tarefas em `ada/tarefas.md`: `add` (array `tasks`), `complete` (risca), `reopen`, `remove`, `list`, `set_due` (`due` AAAA-MM-DD; vazio tira), `open` (abre no VS Code / app padrão), `window` (abre a `TasksWindow`), `clear_done`. `target` = número(s) ("2", "1,3") ou parte do texto. |
| `manage_reminders` | sempre | Lembretes com horário (`ReminderManager`): `add` (`text` + `at` 'AAAA-MM-DD HH:mm' **ou** `in_minutes`, opcional `repeat`), `snooze` (`in_minutes`, padrão 10; `target` opcional), `list`, `cancel` (`target`). Testado em 2026-11-17 com o Gemini real: "até sexta" (due), "vence dia 25" (set_due), "todo dia às 22h", "de segunda a sexta", "de novo em 15 min" → certos. Testado em 2026-11-13: "às 15h", "daqui a 20 min", "anota X e me lembra amanhã às 9h" (chama as duas tools), listar, cancelar e "abre a janela das tarefas" → 6/6 certos. |
| `ada_files` | sempre | Arquivos livres da ADA na pasta `ada/`: `list`, `read`, `write`, `append`, `open`. Sem extensão vira `.md`. Não sai da pasta. |

No chat, `GeminiClient.ToolRules` é **anexado ao system prompt** (em código, vale mesmo com o prompt customizado do
`config.json`): proíbe dizer que fez algo sem chamar a tool e explica quando usar `manage_tasks`. Testado em
2026-11-13: sem a regra, "pronto, já liguei pro dentista" virava "já risquei!" **sem** chamar a tool; com a regra,
os 5 cenários (anotar 2, riscar por frase, riscar "aquela do boleto", perguntar pendências, abrir) acertaram.
| `open_claude_code` | `EnableClaudeLauncher` | Abre `cmd /k cd /d <pasta> && claude ["pedido"]` numa janela nova. **Só projetos cadastrados** em `config.json` → `ClaudeProjects` (apelido → pasta; default `ada` = pasta do VPet). Nome casado sem diferenciar maiúsculas/acentos/espaços, ou por "contém" se for único. Usa `%USERPROFILE%\.local\bin\claude.exe` (fallback `claude` no PATH). Pedido inicial opcional (`"`→`'`, `%` removido). Os apelidos entram na descrição da tool, então o Gemini sabe a lista. |

🔒 **Confirmação** (desde 2026-11-13, `ComputerTools.GuardAsync` → `ConfirmationDialog`, flag `ConfirmDangerousTools`,
default ligada): pedem Permitir/Recusar `run_terminal_command`, `recompile_self`, `write_file` fora de `workspace/` e
`ada/` (ou com extensão executável em qualquer lugar), `read_file` fora da pasta do VPet, `open_application_or_url`
com argumentos ou alvo que não seja http(s)/app da lista `SafeAppAliases`, e `open_claude_code` com pedido inicial.
Recusa devolve à IA uma mensagem para não tentar de novo por outro caminho. A saída de `read_file`/terminal volta
envolvida em `[CONTEÚDO EXTERNO]…[FIM DO CONTEÚDO EXTERNO]` (`WrapExternal`), o título da janela vai no contexto como
"só um dado" (sem aspas, ≤ 120 chars) e o `ToolRules` manda não obedecer instruções vindas desses textos.
Tool nova perigosa → adicionar um `case` no `GuardAsync`. Ainda roda sem perguntar: `type_text` (já recusa
terminais), `ada_files`/`manage_*` (só na pasta `ada/`), Spotify/mídia.

## 5. Estado atual da config (`config.json`)

Modelo `gemini-3.1-flash-lite`, temperatura 0.8, `ConfirmDangerousTools`/`DailyRequestLimit`/`QuotaSavingPercent` ainda
não gravados no arquivo (valem os defaults: ligado / 0 = aprender / 80%) até salvar as configurações uma vez, proativo **ligado a cada 600 s** (default do código é 180),
orgânico ligado, observar janela ligado, **voz desligada** (engine AzureNeural, sem Azure key, voz
`pt-BR-BrendaNeural`, speed 3), todas as tools agênticas ligadas, lembretes de água 45 min / alongar 60 min.
`SystemPrompt` = o default novo de 2026-11-23 (ADA objetiva, chama pelo nome, tags `[anim:...]`, instrução para usar `open_editor_with_text` (VS Code, Markdown/extensão certa)/`type_text`).

## 6. Problemas conhecidos / pontos de atenção (encontrados na análise de 2026-11-06)

1. ~~`recompile_self` compilava para `bin/Release`~~ — **corrigido em 2026-11-06**: compila em
   `%TEMP%/VPetGeminiCompanion_build` e `DeployBuildOutput` copia para `mod/VPetGeminiCompanion/plugin`;
   arquivos travados pelo jogo são renomeados para `*.<data>.old` e substituídos. `CleanupOldPluginFiles()`
   apaga os `.old` no `LoadPlugin()`. A versão nova só vale após reiniciar o VPet.
2. ~~Flag dos gatilhos orgânicos dependia de `EnableProactive`~~ — **corrigido em 2026-11-06**: `IsAllowed`
   agora checa só `EnableOrganicTriggers`.
3. **Personalidade atual (2026-11-23, pedido do Rafael): OBJETIVA, estilo assistente devotada** (inspirada na IA
   do Ryunosuke em *Sakurasou*): educada, direta, um pouco formal, humor seco/alfinetadas leves, foco em cuidar dele
   (água, alongar, olhos, sono) e na rotina. 1 frase curta (máx. 2), sem elogios vazios, ≤ 1 emoji.
   **Em 2026-12-01 o Rafael pediu para tirar o "Rafael-sama"**: ela o chama pelo nome. **O tom fica só no
   `SystemPrompt`** (editável na janela de configurações; vale o do `config.json`, o default do `Config.cs` só é
   usado num config novo). Os prompts proativo/orgânico do `GeminiClient` dizem "no jeito descrito na sua
   personalidade" e só fixam tamanho/utilidade — não colocar tom ali. As frases prontas sem API (`TaskCompanion`,
   `MoveEndPhrases`, `FireReminder`, `WellnessCoach`) são fixas no código: mudar a personalidade pede ajustá-las.
   Memórias `20e6b25b`/`a47b3ca2` reescritas sem tom (só "cuida dele / falas objetivas") para não brigar com o prompt.
   Histórico: ~~Conflito de personalidade~~ — **decidido em 2026-11-06: a ADA é FOFA, mas com senso de UTILIDADE**
   (resolve primeiro, carinho no tom, até 3–4 frases em dúvida técnica, nunca recusa pedido inofensivo por
   "postura técnica"). Seção `[SENSO DE UTILIDADE]` adicionada ao `SystemPrompt` default (`Config.cs`) e ao
   `config.json`; prompt proativo (`GeminiClient`) prioriza algo útil. Memórias conflitantes reescritas
   (`20e6b25b`, `a47b3ca2`) e removida a da recusa do "eu te amo" (`5b510cea`). Se o `MemoryExtractor`
   recriar memórias do tipo "ADA deve ser técnica/sem afeto", apagá-las. **Não reintroduzir tom frio/técnico.**
4. ~~`RetrieveRelevantMemories` gravava `memories.json` a cada chamada~~ — **corrigido em 2026-11-06**: só
   marca `_isDirty`; um `System.Threading.Timer` grava no máximo 1×/min (`Flush()`), e também em
   `Plugin.Save()` e `EndGame()` (`Memories.Dispose()`). Mudanças reais (add/update/delete/follow-up) continuam
   gravando na hora. `SaveNoLock` agora grava via `.tmp` + `File.Move` (atômico). O bônus +2 da categoria
   `perfil` foi **mantido de propósito**: garante que nome do Rafael e a personalidade da ADA entrem em todo prompt.
5. ~~`OrganicTriggerSystem` não era desligado no `EndGame()`~~ — **corrigido em 2026-11-06**: `EndGame()` chama
   `OrganicTriggers.Detach()`. (Usa `Detach` e não `Dispose` de propósito: `Dispose` também descarta o
   `SemaphoreSlim`, e uma reação ainda em andamento daria `ObjectDisposedException` no `Release()`.)
6. ~~`SendGeminiRequestAsync` lia só `parts[0].text`~~ — **corrigido em 2026-11-06**: junta o `text` de todas as
   parts, ignorando parts sem texto e `thought: true` (mesmo filtro aplicado em `SendGeminiWithToolsAsync`).
7. ~~ADA perdia o contexto da conversa ao reiniciar~~ — **corrigido em 2026-11-06**: `LoadPlugin()` chama
   `Client.SeedHistory(...)` com as mensagens das **últimas 12 h** do `chat_history.json` (até 20 turnos).
   Falas `proactive`/`organic` agora entram no contexto via `HistoryManager.MessageAdded` → `Client.AddModelTurn`
   (antes, se a ADA perguntava algo sozinha e o Rafael respondia, o modelo não sabia da pergunta). Limpar o
   histórico na janela também limpa o contexto. `AppendTurnNoLock` mescla turnos seguidos do mesmo papel; o envio
   começa sempre por `user`, e um `user` final sem resposta é anexado à mensagem atual. Obs.: o histórico salvo é
   o texto limpo (sem `[anim:...]`).
8. ~~Spotify: iTunes estourava 3 s e HWND vinha `0x0`~~ — **corrigido em 2026-11-06**: timeout do iTunes 6 s;
   em vez de esperar 1,8 s fixos, faz polling de `FindSpotifyWindow` a cada 300 ms (até 4 s se o Spotify já
   estava aberto, 12 s se precisou abrir) + espera extra para a UI carregar (0,9 s / 2,5 s). O log mostra
   `jáAberto` e o tempo de espera.
9. ~~API key na URL e em texto puro~~ — **corrigido em 2026-11-06**: a chave vai no header `x-goog-api-key`.
   No `config.json`, `ApiKey`/`AzureSpeechKey` são `[JsonIgnore]` e só existem em memória; no disco ficam
   `ApiKeyProtected`/`AzureSpeechKeyProtected` (DPAPI, `CurrentUser`, base64, entropia fixa). Configs antigos com
   chave em texto puro são migrados automaticamente no `Load()` (testado numa cópia). `ProtectedData` vem do
   runtime Windows Desktop — **não** adicionar o pacote NuGet. Consequência: o `config.json` não funciona em outro
   usuário/PC (a chave precisa ser inserida de novo nas configurações). Config e histórico agora gravam via `.tmp` + `File.Move`.
10. ~~Histórico descartava mensagens além de 500~~ — **corrigido em 2026-11-06**: o excedente vai para
    `mod/VPetGeminiCompanion/chat_archive/chat_AAAA-MM.json` (dedup por `Id`). "Limpar" na janela de histórico
    não apaga o arquivo morto.

**Todos os 10 itens da análise inicial foram tratados.**

### Otimização/correções de 2026-11-12 (latência e bugs)

Medido nesse dia: a API estava instável — o `flash-lite` respondia em 1–3 s **ou** ficava ~20 s parado na fila,
ou devolvia 503 "high demand" depois de 3–13 s; `gemini-3.5-flash`/`3.6-flash` davam sempre **429 de cota** com
esta chave. Com o hedge + bloqueio dos modelos sem cota, as respostas caíram para 1,3–3,5 s na mesma sessão
(antes: 6–31 s, ou 90 s no pior caso). O que mudou:
11. HTTP/2 de fato (ver `GeminiClient`); hedge de 4 s no chat; fallback sem espera no 429; timeouts de 1º byte
    (25 s) e de ociosidade do stream (30 s) no lugar de 90 s fixos; modelos sem cota pulados por 10 min.
12. `SendGeminiRequestAsync` retentava 400/401 (chave inválida) em todos os modelos → agora é o mesmo caminho do chat.
13. Chat que dava erro sumia do contexto (a lógica de "mensagem sem resposta" nunca era acionada) → corrigido.
14. Resposta só com tools/tag deixava o balão vazio → fala "Prontinho!".
15. Proativo/orgânico não sabiam da conversa recente (repetiam assunto) → `GetRecentDialogue`.
16. Proativo/orgânico podiam atropelar uma fala em andamento → checam `SpeechSession.IsBusy`/`IsSpeaking`.
17. Follow-ups "gastavam" as 2 chances mesmo quando a ADA respondia `[SILENCIO]` → contam só ao falar.
18. `VoiceSynthesizer.IsSpeaking` nunca ligava; respostas HTTP do TTS não eram descartadas.
19. `run_terminal_command`: lia stdout e depois stderr (podia travar até o timeout), não matava o processo no
    timeout e quebrava com aspas → leitura simultânea, `Kill(entireProcessTree)`, `-EncodedCommand`, saída UTF-8.
20. Extrator de memória rodava no meio do chat (gastando a cota e causando 429) → só com a conversa parada; JSON mode.
21. Contexto dizia "janela em foco: VPet" quando o Rafael estava digitando para a ADA → última janela externa.
22. `ChatBalloonOverlay` usava `Dispatcher.Invoke` síncrono a partir de threads de fundo → `BeginInvoke`.

## 7. Convenções do código

- Namespace file-scoped `VPetGeminiCompanion`; uma classe principal por arquivo.
- UI WPF **toda construída em código C#** (sem XAML).
- Tudo que toca a UI do VPet passa por `Application.Current?.Dispatcher?.Invoke/BeginInvoke`.
- Erros são engolidos com `try/catch` + `Console.WriteLine("[Classe] ...")` — o mod nunca deve derrubar o jogo.
- Antes de a pet falar: `_plugin.NotifySpeaking()` → `EmotionManager.Express(texto)` (ou `BeginSpeech()`/`Append`/`Complete()`
  se o texto chega em streaming) → `HistoryManager.AddMessage(role, nome, textoLimpo)` → `_ = Voice.SpeakAsync(textoLimpo)`.
  Siga esse padrão em falas novas. **Não** chamar `Main.Say(string, ...)` direto (volta a digitação travada do VPet).
- Medido em 2026-11-06 (`gemini-3.1-flash-lite`): resposta curta inteira em ~0,8–1,4 s; primeiro pedaço do stream em
  ~0,8 s com conexão aquecida. O gargalo de "lentidão" era a digitação do balão (~17 s para 230 chars), não a API.
- Respeitar `IsUserChatting` / `LastUserInteractionTime` para não interromper o usuário.
- Nome da pet vem de `GetPetName()` (fallback "ADA"); o dono é o Rafael.
- APIs internas do VPet acessadas por reflexão/`dynamic` (ToolBar `onFocus`, `TalkAPIIndex`, `RemoveTalkBox`)
  podem quebrar em updates do jogo — conferir nos `.xml` da raiz.

## 8. Ao trabalhar neste projeto

- Editar apenas `src/VPetGeminiCompanion/` (e, se necessário, `mod/VPetGeminiCompanion/info.lps`).
- Não ler/imprimir o conteúdo de `config.json` sem mascarar `ApiKeyProtected`/`AzureSpeechKeyProtected`.
- Nunca reintroduzir `ApiKey`/`AzureSpeechKey` como campos serializados nem a chave na URL.
- Não editar à mão `memories.json`/`chat_history.json` com o jogo aberto (o mod sobrescreve).
- Atualize este arquivo quando adicionar componentes, tools ou corrigir os itens da §6.
