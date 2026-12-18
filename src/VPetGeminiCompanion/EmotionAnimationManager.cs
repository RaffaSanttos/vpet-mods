using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using VPet_Simulator.Core;

namespace VPetGeminiCompanion;

public class EmotionAnimationManager
{
    private readonly VPetGeminiCompanionPlugin _plugin;

    // Mapeamento de emoções para nomes de gráficos suportados no VPet
    private static readonly Dictionary<string, string[]> EmotionGraphCandidates = new(StringComparer.OrdinalIgnoreCase)
    {
        // Brava / Irritada / Firme (braços cruzados, expressão zangada, séria)
        ["brava"] = new[] { "say_serious", "serious", "stateone", "think" },
        ["irritada"] = new[] { "say_serious", "serious", "stateone" },
        ["seria"] = new[] { "say_serious", "serious" },
        ["firme"] = new[] { "say_serious", "serious" },

        // Feliz / Animada / Radiante (olhos brilhando, comemoração, super feliz)
        ["feliz"] = new[] { "say_shining", "shining", "happy_like520", "say_shy" },
        ["alegre"] = new[] { "say_shining", "shining", "happy_like520" },
        ["animada"] = new[] { "say_shining", "shining", "happy_like520" },
        ["comemorando"] = new[] { "happy_like520", "say_shining", "shining" },

        // Desanimada / Triste / Chateada (entediada, agachadinha, cabisbaixa)
        ["desanimada"] = new[] { "boring", "idel_boring", "squat", "idel_squat", "say_serious" },
        ["triste"] = new[] { "boring", "idel_boring", "squat", "say_serious" },
        ["tedio"] = new[] { "boring", "idel_boring" },
        ["chateada"] = new[] { "boring", "idel_boring", "squat", "say_serious" },

        // Dúvida / Pensativa / Curiosa (mão no queixo com interrogação ou olhando de lado)
        ["duvida"] = new[] { "think", "think_nomal", "aside", "squat" },
        ["pensando"] = new[] { "think", "think_nomal", "think_happy" },
        ["curiosa"] = new[] { "think", "aside", "say_shining" },

        // Tímida / Envergonhada / Fofa (bochechas vermelhas, meiga)
        ["timida"] = new[] { "say_shy", "shy", "say_self" },
        ["envergonhada"] = new[] { "say_shy", "shy" },
        ["fofa"] = new[] { "say_shy", "shy", "say_shining" },

        // Sono / Preguiça (bocejando)
        ["sono"] = new[] { "yawning", "idel_yawning", "sleep" },
        ["cansada"] = new[] { "yawning", "idel_yawning", "boring" },
        ["preguica"] = new[] { "yawning", "idel_yawning", "squat" },

        // Música / Dança
        ["musica"] = new[] { "music", "say_shining", "happy_like520" },
        ["danca"] = new[] { "music", "say_shining" },

        // Normal / Neutra (fala padrão calma)
        ["normal"] = new[] { "say_self", "self", "say" },
        ["neutra"] = new[] { "say_self", "self" }
    };

    // [ADA-7] Cache de resolução de gráficos por (emoção, modo do pet) para evitar varrer os dicionários do GraphCore a cada fala
    private readonly Dictionary<(string Emotion, IGameSave.ModeType Mode), string?> _resolvedGraphCache = new();
    private static readonly Regex ExplicitAnimTagRegex = new(@"\[anim:([a-zA-Z0-9_\-]+)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public EmotionAnimationManager(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
    }

    /// <summary>
    /// Analisa a mensagem da IA, extrai tags como [anim:brava] ou [anim:feliz]
    /// ou detecta o humor do texto de forma inteligente.
    /// </summary>
    public string ParseEmotion(string rawText, out string cleanText, out string detectedEmotion)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            cleanText = "";
            detectedEmotion = "normal";
            return detectedEmotion;
        }

        string text = rawText.Trim();
        string emotion = "";

        // 1. Procura tag explícita: [anim:nome_da_animacao]
        var match = ExplicitAnimTagRegex.Match(text);
        if (match.Success)
        {
            emotion = match.Groups[1].Value.ToLowerInvariant();
            text = text.Remove(match.Index, match.Length).Trim();
        }
        else
        {
            // 2. Análise de humor/sentimento de fallback baseada em emojis e palavras
            emotion = DetectSentimentFallback(text);
        }

        cleanText = text;
        detectedEmotion = string.IsNullOrWhiteSpace(emotion) ? "normal" : emotion;
        return detectedEmotion;
    }

    /// <summary>
    /// Faz o VPet falar o texto (inteiro) com a animação correspondente e digitação fluida.
    /// Retorna o texto limpo sem tags de animação (ideal para histórico e voz TTS).
    /// </summary>
    public string Express(string rawText, string? overrideEmotion = null)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return "";

        var session = BeginSpeech(overrideEmotion);
        session.Append(rawText);
        return session.Complete();
    }

    /// <summary>
    /// Começa uma fala em streaming: chame Append(...) a cada pedaço e Complete() no fim.
    /// </summary>
    public SpeechSession BeginSpeech(string? overrideEmotion = null)
    {
        return new SpeechSession(_plugin, overrideEmotion);
    }

    /// <summary>
    /// Resolve o nome do gráfico verificando quais existem no personagem ativo no VPet (com cache por emoção e modo).
    /// </summary>
    public string? ResolveGraphForEmotion(string emotion)
    {
        string normEmotion = (emotion ?? "normal").Trim().ToLowerInvariant();
        var mode = _plugin.MW?.Core?.Save?.Mode ?? IGameSave.ModeType.Nomal;
        var cacheKey = (normEmotion, mode);

        lock (_resolvedGraphCache)
        {
            if (_resolvedGraphCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }
        }

        if (!EmotionGraphCandidates.TryGetValue(normEmotion, out var candidates))
        {
            // Tenta usar a própria string da emoção diretamente
            candidates = new[] { normEmotion, $"say_{normEmotion}", $"idel_{normEmotion}" };
        }

        string? resolved = null;
        try
        {
            var graphCore = _plugin.MW?.Core?.Graph;

            if (graphCore != null)
            {
                foreach (var cand in candidates)
                {
                    // Tenta encontrar o gráfico em diferentes tipos de animação
                    var graphs = graphCore.FindGraphs(cand, GraphInfo.AnimatType.Single, mode);
                    if (graphs != null && graphs.Count > 0) { resolved = cand; break; }

                    graphs = graphCore.FindGraphs(cand, GraphInfo.AnimatType.B_Loop, mode);
                    if (graphs != null && graphs.Count > 0) { resolved = cand; break; }

                    graphs = graphCore.FindGraphs(cand, GraphInfo.AnimatType.A_Start, mode);
                    if (graphs != null && graphs.Count > 0) { resolved = cand; break; }
                }
            }
        }
        catch { }

        resolved ??= candidates.FirstOrDefault();

        lock (_resolvedGraphCache)
        {
            _resolvedGraphCache[cacheKey] = resolved;
        }

        return resolved;
    }

    /// <summary>
    /// Escolhe a expressão final juntando a tag que a IA mandou com o que o texto diz:
    /// - sem tag ou [anim:normal] → o que o texto indicar (cobrança → séria, agradecimento → tímida, pergunta → dúvida...);
    /// - [anim:sono]/[anim:feliz] numa fala que é cobrança/ordem → séria (ex: "vá dormir agora" não é bocejo);
    /// - qualquer outra tag é respeitada.
    /// </summary>
    internal static string Reconcile(string? tag, string text)
    {
        string detected = DetectSentimentFallback(text);
        if (string.IsNullOrWhiteSpace(tag) || tag is "normal" or "neutra") return detected;
        if (tag is "sono" or "cansada" or "preguica" or "feliz" or "alegre" && detected is "seria" or "brava") return detected;
        return tag;
    }

    // Cobrança/ordem/puxão de orelha (o jeito da ADA): vira a expressão séria (braços cruzados)
    private static readonly Regex SternRx = new(
        @"\b(imediatamente|chega|pare|para de|feche|fecha|beba|bebe|levante|levanta|largue|larga|foque|foco|volte|" +
        @"durma (um pouco|agora|logo|já)|vá dormir|vai dormir|não é sugest|não vai se|não vão se|deveria|devia|precisa|" +
        @"ignorou|ignorando|negligên|sem pausa|sem água|tempo demais|há horas|atrasad|venceu|vence hoje)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex ThanksRx = new(
        @"\b(agradeço|obrigad[ao]|que gentil|gentileza|lisonjead|elogio|não precisava|fico sem jeito)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex PraiseRx = new(
        @"\b(conclu[ií]d[ao]s?|bom trabalho|parabéns|excelente|ótimo|muito bem|assim (eu|que eu) gosto|eficiente|resolvid[ao]|deu certo|funcionou|conseguiu)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    internal static string DetectSentimentFallback(string text)
    {
        string lower = text.ToLowerInvariant();

        // 1. Brava / Irritada / Zangada
        if (text.Contains("😠") || text.Contains("😡") || text.Contains("😤") || text.Contains("💢") ||
            lower.Contains("brava") || lower.Contains("zangada") || lower.Contains("irritada") ||
            lower.Contains("mocinho") || lower.Contains("já falei") || lower.Contains("já disse") ||
            lower.Contains("não faça mais") || lower.Contains("obedeça"))
        {
            return "brava";
        }

        // 1b. Agradecimento / elogio recebido → tímida (antes da cobrança: "agradeço, mas foque agora" é tímida+séria;
        //     se tiver cobrança também, a cobrança ganha)
        bool thanks = ThanksRx.IsMatch(text) || text.Contains("😊") || text.Contains("☺");
        bool stern = SternRx.IsMatch(text) || text.Contains("⚠") || text.Contains("❗");
        if (stern) return "seria";
        if (thanks) return "timida";

        // 1c. Conquista/elogio ao Rafael → olhos brilhando
        if (PraiseRx.IsMatch(text) || text.Contains("✔") || text.Contains("✅") || text.Contains("🏆"))
            return "feliz";

        // 2. Desanimada / Triste / Chateada
        if (text.Contains("🥺") || text.Contains("😢") || text.Contains("😭") || text.Contains("😔") || text.Contains("😞") ||
            lower.Contains("triste") || lower.Contains("desanimada") || lower.Contains("chateada") ||
            lower.Contains("tédio") || lower.Contains("tedio") || lower.Contains("cabisbaixa") ||
            lower.Contains("desânimo") || lower.Contains("poxa"))
        {
            return "desanimada";
        }

        // 3. Dúvida / Pensativa / Curiosa
        if (text.Contains("🤔") || text.Contains("🧐") || text.Contains("❓") ||
            lower.Contains("será que") || lower.Contains("não sei") || lower.Contains("em dúvida") ||
            lower.Contains("duvida") || lower.Contains("curiosa") || lower.Contains("pensando") ||
            lower.Contains("o que você acha") || lower.Contains("o que acha"))
        {
            return "duvida";
        }

        // 4. Tímida / Envergonhada / Meiga
        if (text.Contains("😳") || text.Contains("⁄") || text.Contains("///") ||
            lower.Contains("vergonha") || lower.Contains("tímida") || lower.Contains("timida") ||
            lower.Contains("envergonhada") || lower.Contains("bochechas") || lower.Contains("assim você me deixa"))
        {
            return "timida";
        }

        // 5. Sono / Cansada
        if (text.Contains("🥱") || text.Contains("😴") || text.Contains("💤") ||
            lower.Contains("sono") || lower.Contains("bocejo") || lower.Contains("preguiça") ||
            lower.Contains("preguica") || lower.Contains("dormir") || lower.Contains("cansada"))
        {
            return "sono";
        }

        // 6. Música / Dança
        if (text.Contains("🎵") || text.Contains("🎶") || text.Contains("🎧") ||
            lower.Contains("música") || lower.Contains("musica") || lower.Contains("dançar") ||
            lower.Contains("dancar") || lower.Contains("cantando"))
        {
            return "musica";
        }

        // 7. Feliz / Animada / Radiante
        if (text.Contains("😄") || text.Contains("😃") || text.Contains("✨") || text.Contains("🎉") || text.Contains("🥰") || text.Contains("💖") ||
            lower.Contains("feliz") || lower.Contains("alegre") || lower.Contains("animada") ||
            lower.Contains("ebaa") || lower.Contains("maravilha") || lower.Contains("demais") ||
            lower.Contains("adoro") || lower.Contains("muito bom"))
        {
            return "feliz";
        }

        // 8. Pergunta para o Rafael → pensativa
        if (text.TrimEnd().EndsWith('?') || text.Contains("? ")) return "duvida";

        return "normal";
    }
}
