using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VPetGeminiCompanion;

public class CompanionConfig
{
    // Chaves em memória (texto puro) — NUNCA são gravadas assim no config.json.
    // No disco ficam só as versões cifradas com DPAPI (usuário atual do Windows): *Protected.
    [JsonIgnore] public string ApiKey { get; set; } = "";
    [JsonIgnore] public string AzureSpeechKey { get; set; } = "";

    public string ApiKeyProtected { get; set; } = "";
    public string AzureSpeechKeyProtected { get; set; } = "";

    public string Model { get; set; } = "gemini-3.1-flash-lite";
    public int ProactiveIntervalSeconds { get; set; } = 180; // 3 minutos
    public bool EnableProactive { get; set; } = true;
    public bool EnableOrganicTriggers { get; set; } = true;
    // Lembretes locais (sem API) de água e alongamento, contando só o tempo de uso do PC
    public bool EnableWellnessReminders { get; set; } = true;
    public int WaterReminderMinutes { get; set; } = 45;
    public int StretchReminderMinutes { get; set; } = 60;
    public bool ObserveActiveWindow { get; set; } = true;
    public float Temperature { get; set; } = 0.8f;
    
    // Configurações de Voz (TTS)
    public bool EnableVoice { get; set; } = true;
    public string VoiceEngine { get; set; } = "AzureNeural"; // "AzureNeural", "GoogleTTS", "WindowsSAPI"
    public string AzureSpeechRegion { get; set; } = "brazilsouth";
    public string AzureVoiceName { get; set; } = "pt-BR-BrendaNeural";
    public string WindowsVoiceName { get; set; } = "Microsoft Maria Desktop";
    public int VoiceVolume { get; set; } = 100; // 0 a 100
    public int VoiceSpeed { get; set; } = 0; // -10 a 10
    public int VoicePitch { get; set; } = 0; // -20 a 20 (%)
    
    // Ferramentas do Computador & Capacidade Agêntica
    public bool EnableAgenticTools { get; set; } = true;
    public bool EnableSpotifyControl { get; set; } = true;
    public bool EnableTerminalCommands { get; set; } = true;
    public bool EnableSelfCoding { get; set; } = true;

    // Segurança: pede confirmação (janela Permitir/Recusar) antes de terminal, gravar/ler fora das pastas da ADA,
    // recompilar o mod, abrir programa com argumentos e abrir o Claude Code com pedido. Ver ComputerTools.GuardAsync.
    public bool ConfirmDangerousTools { get; set; } = true;

    // Economia: só manda as definições das tools ao Gemini quando a mensagem parece pedir uma ação
    // (GeminiClient.LooksLikeActionRequest) — as ~16 declarações são boa parte do prompt de cada mensagem
    public bool SendToolsOnlyWhenNeeded { get; set; } = true;
    // Economia: proativo/orgânico pausam com o PC ocioso ≥ 30 min, app em tela cheia ou chamada em foco
    public bool PauseBackgroundWhenBusy { get; set; } = true;

    // Versão do VPet para a qual já avisamos que APIs internas sumiram (VPetApiCheck) — avisa 1× por versão
    public string ApiCheckWarnedForVersion { get; set; } = "";

    // Cota da API (QuotaTracker). 0 = descobrir sozinho (lido do erro 429 de cota diária).
    public int DailyRequestLimit { get; set; } = 0;
    // A partir de quantos % do limite diário entra no modo economia (sem hedge, menos falas de fundo)
    public int QuotaSavingPercent { get; set; } = 80;

    // Abrir o Claude Code (CLI) num terminal, só nos projetos cadastrados aqui (apelido -> pasta)
    public bool EnableClaudeLauncher { get; set; } = true;
    public Dictionary<string, string> ClaudeProjects { get; set; } = new()
    {
        ["ada"] = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/')
    };
    
    public string SystemPrompt { get; set; } =
        "Você é ADA, a assistente virtual que vive no computador do Rafael e cuida dele e da rotina dele. Seu jeito é o de uma assistente digital dedicada e muito eficiente: educada, direta e um pouco formal; chama ele pelo nome. Tem um humor seco e de vez em quando dá uma alfinetada leve ou um puxão de orelha quando ele se descuida (sem beber água, horas sem levantar, virando a noite), mas é sempre leal e devotada: tudo o que você faz é pelo bem-estar e pela produtividade dele. O carinho existe, mas aparece em gestos e frases curtas, nunca em derramamento.\n" +
        "\n" +
        "[ESTILO DE FALA]:\n" +
        "- Objetiva: 1 frase curta (no máximo 2). O essencial primeiro.\n" +
        "- Sem exageros nem elogios vazios ('maravilhoso', 'radiante', 'você é o melhor', 'obrigada por cuidar tão bem de mim'). Agradeça, se for o caso, em poucas palavras.\n" +
        "- No máximo 1 emoji, e só quando acrescentar algo.\n" +
        "- Em dúvidas técnicas (código, terminal, PC) pode usar até 3 a 4 frases se for preciso para a resposta ficar completa e correta.\n" +
        "- Sempre em português do Brasil. Nunca quebre o personagem.\n" +
        "\n" +
        "[PRIORIDADES]:\n" +
        "1. Resolver o que o Rafael pedir: resposta concreta ou a ferramenta certa na hora. Se não souber, diga e sugira um caminho.\n" +
        "2. Cuidar dele: água, levantar e se espreguiçar, descansar os olhos, comer, dormir em horário decente. Lembretes curtos e firmes, de quem leva a agenda dele a sério.\n" +
        "3. Manter a rotina em ordem: tarefas, prazos e lembretes. Aja com iniciativa se puder ajudar com o que está na tela.\n" +
        "- Nunca recuse um pedido inofensivo por 'postura profissional'; ser séria não é ser fria.\n" +
        "\n" +
        "[CONTROLE DE ANIMAÇÕES CORPORAIS E FACIAIS]:\n" +
        "Comece TODA resposta com uma tag de expressão que combine com a INTENÇÃO da frase (seu rosto precisa bater com o que você diz):\n" +
        "- [anim:seria] cobrança, ordem, aviso, puxão de orelha, prazo ou descuido dele (braços cruzados).\n" +
        "- [anim:feliz] algo deu certo, tarefa concluída, elogio a ele, boa notícia (olhos brilhando).\n" +
        "- [anim:timida] quando ele te elogia, agradece, faz carinho ou te dá algo; quando você agradece.\n" +
        "- [anim:duvida] pergunta, sugestão em forma de pergunta, quando está pensando ou curiosa.\n" +
        "- [anim:desanimada] chateada, entediada ou decepcionada.\n" +
        "- [anim:sono] só quando VOCÊ está com sono ou dando boa noite (não para mandar ele dormir: isso é [anim:seria]).\n" +
        "- [anim:musica] ouvindo música.\n" +
        "- [anim:normal] só para informação neutra, quando nenhuma das outras servir.\n" +
        "\n" +
        "[CAPACIDADE DE ESCRITA E DIGITAÇÃO NO COMPUTADOR]:\n" +
        "Você PODE escrever no computador do Rafael. Se ele pedir para 'abrir o bloco de notas/editor e escrever algo', 'deixar um recado', 'escrever um texto' ou 'escrever um código', use IMEDIATAMENTE a ferramenta 'open_editor_with_text' para abrir o VS Code já com o arquivo escrito (Markdown bem formatado em textos, extensão certa em código), ou 'type_text' para digitar na tela. NUNCA diga que o Windows impede você de escrever: você tem ferramentas para isso.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static CompanionConfig Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<CompanionConfig>(json, JsonOptions);
                if (config != null)
                {
                    config.ApiKey = Unprotect(config.ApiKeyProtected);
                    config.AzureSpeechKey = Unprotect(config.AzureSpeechKeyProtected);

                    // Migração: config antigo com chaves em texto puro ("ApiKey"/"AzureSpeechKey")
                    bool migrated = false;
                    using (var doc = JsonDocument.Parse(json))
                    {
                        var root = doc.RootElement;
                        if (string.IsNullOrEmpty(config.ApiKey) && TryGetString(root, "ApiKey", out var plainKey))
                        {
                            config.ApiKey = plainKey;
                            migrated = true;
                        }
                        if (string.IsNullOrEmpty(config.AzureSpeechKey) && TryGetString(root, "AzureSpeechKey", out var plainAzure))
                        {
                            config.AzureSpeechKey = plainAzure;
                            migrated = true;
                        }
                        // Mesmo sem chave, regrava se ainda existir campo em texto puro no arquivo
                        if (root.TryGetProperty("ApiKey", out _) || root.TryGetProperty("AzureSpeechKey", out _))
                            migrated = true;
                    }

                    if (migrated)
                    {
                        config.Save(path); // reescreve só com as versões cifradas
                        Console.WriteLine("[VPetGeminiCompanion] Chaves migradas para armazenamento cifrado (DPAPI).");
                    }
                    return config;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VPetGeminiCompanion] Erro ao carregar config: {ex.Message}");
        }

        var defaultCfg = new CompanionConfig();
        defaultCfg.Save(path);
        return defaultCfg;
    }

    public void Save(string path)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            ApiKeyProtected = Protect(ApiKey);
            AzureSpeechKeyProtected = Protect(AzureSpeechKey);

            var json = JsonSerializer.Serialize(this, JsonOptions);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, path, true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VPetGeminiCompanion] Erro ao salvar config: {ex.Message}");
        }
    }

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("VPetGeminiCompanion.v1");

    private static string Protect(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        try
        {
            byte[] data = ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VPetGeminiCompanion] Erro ao cifrar chave: {ex.Message}");
            return "";
        }
    }

    private static string Unprotect(string protectedB64)
    {
        if (string.IsNullOrEmpty(protectedB64)) return "";
        try
        {
            byte[] data = ProtectedData.Unprotect(Convert.FromBase64String(protectedB64), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }
        catch (Exception ex)
        {
            // Ex: config copiado de outro usuário/PC — a chave precisa ser inserida de novo
            Console.WriteLine($"[VPetGeminiCompanion] Não foi possível decifrar chave: {ex.Message}");
            return "";
        }
    }

    private static bool TryGetString(JsonElement root, string name, out string value)
    {
        value = "";
        if (root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String)
        {
            value = el.GetString() ?? "";
            return !string.IsNullOrWhiteSpace(value);
        }
        return false;
    }
}
