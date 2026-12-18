using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace VPetGeminiCompanion;

/// <summary>
/// Busca de memória "mais esperta" sem gastar API (embeddings custariam cota): radicais + assuntos.
///
/// - <see cref="Stem"/>: minúsculas, sem acento, sem plural/diminutivo e sem algumas terminações
///   ("músicas" → "music", "trabalhando" → "trabalh", "cachorrinho" → "cachorr"). Assim "música" casa com "musica" e "musicas".
/// - <see cref="TopicOf"/>: lista de sinônimos/assuntos — "música" e "spotify" caem no mesmo tópico, então a
///   pergunta "que som você gosta?" acha a memória "Rafael ouve Spotify trabalhando".
/// Tudo é heurístico e em pt-BR; errar aqui só muda a ordem das memórias, nunca quebra nada.
/// </summary>
public static class MemoryStems
{
    private static readonly Regex WordRegex = new(@"[\p{L}\p{N}]{3,}", RegexOptions.Compiled);

    // Terminações removidas (ordem: mais longa primeiro). Só tiradas se sobrar radical de ≥ 4 letras.
    private static readonly string[] Suffixes =
    {
        "zinhos", "zinhas", "zinho", "zinha", "inhos", "inhas", "inho", "inha",
        "mente", "ções", "cao", "coes", "ando", "endo", "indo", "aram", "eram", "iram", "arem", "erem", "irem",
        "ados", "adas", "idos", "idas", "ado", "ada", "ido", "ida", "ava", "iam", "ar", "er", "ir", "ou", "ei", "es", "s"
    };

    // Grupos de sinônimos/assuntos. Chave = radical (já passado por Stem) → nome do tópico.
    private static readonly Dictionary<string, string> Topics = Build(new Dictionary<string, string[]>
    {
        ["musica"]   = new[] { "música", "músicas", "som", "canção", "canções", "playlist", "spotify", "tocar", "ouvir", "escutar", "banda", "cantor", "cantora", "álbum", "rock", "rap", "funk", "sertanejo", "mpb", "lofi", "volume", "fone", "fones" },
        ["jogo"]     = new[] { "jogo", "jogos", "jogar", "jogando", "game", "games", "gamer", "steam", "videogame", "partida", "campanha", "boss", "fase", "resident", "evil", "zerar", "zerei", "console", "playstation", "xbox", "nintendo" },
        ["codigo"]   = new[] { "código", "programar", "programação", "programando", "dev", "desenvolver", "desenvolvimento", "projeto", "mod", "plugin", "claude", "vscode", "compilar", "bug", "bugs", "erro", "commit", "git", "github", "api", "csharp", "python", "javascript", "script", "função", "classe", "deploy", "build" },
        ["trabalho"] = new[] { "trabalho", "trabalhar", "trabalhando", "trampo", "emprego", "serviço", "firma", "empresa", "chefe", "reunião", "cliente", "clientes", "prazo", "entrega", "expediente", "escritório", "freela", "freelance", "home office" },
        ["comida"]   = new[] { "comida", "comer", "comendo", "almoço", "almoçar", "jantar", "janta", "lanche", "lanchar", "café", "fome", "faminto", "pizza", "hambúrguer", "cozinhar", "cozinha", "receita", "delivery", "ifood", "restaurante", "água", "beber", "sede" },
        ["sono"]     = new[] { "dormir", "dormindo", "sono", "cansado", "cansaço", "cama", "noite", "madrugada", "acordar", "acordei", "soneca", "descansar", "descanso", "exausto", "insônia" },
        ["estudo"]   = new[] { "estudo", "estudar", "estudando", "faculdade", "universidade", "prova", "provas", "curso", "aula", "aulas", "professor", "matéria", "tcc", "vestibular", "concurso", "livro", "ler", "leitura" },
        ["filme"]    = new[] { "filme", "filmes", "série", "séries", "netflix", "assistir", "assistindo", "anime", "animes", "episódio", "temporada", "cinema", "youtube", "vídeo", "vídeos", "documentário", "desenho" },
        ["amor"]     = new[] { "namorada", "namorado", "namoro", "namorar", "relacionamento", "amor", "crush", "casamento", "casar", "esposa", "marido", "paquera", "encontro", "date", "casal" },
        ["familia"]  = new[] { "família", "mãe", "pai", "pais", "irmão", "irmã", "irmãos", "avô", "avó", "vó", "vô", "tio", "tia", "primo", "prima", "filho", "filha", "sobrinho", "sobrinha", "parentes" },
        ["saude"]    = new[] { "saúde", "médico", "médica", "dentista", "remédio", "remédios", "doente", "doença", "dor", "gripe", "febre", "consulta", "exame", "exames", "hospital", "terapia", "psicólogo", "ansiedade", "estresse", "vacina" },
        ["dinheiro"] = new[] { "dinheiro", "grana", "boleto", "boletos", "pagar", "pagamento", "conta", "contas", "salário", "cartão", "fatura", "pix", "banco", "comprar", "compra", "compras", "preço", "caro", "barato", "economizar", "dívida", "aluguel", "investir" },
        ["exercicio"]= new[] { "exercício", "exercícios", "academia", "treino", "treinar", "treinando", "correr", "corrida", "caminhada", "caminhar", "musculação", "esporte", "futebol", "bike", "pedalar", "natação", "alongamento" },
        ["carro"]    = new[] { "carro", "dirigir", "dirigindo", "trânsito", "moto", "ônibus", "uber", "viagem", "viajar", "estrada", "gasolina", "estacionar" },
        ["casa"]     = new[] { "casa", "apartamento", "apê", "mudança", "limpeza", "limpar", "faxina", "arrumar", "louça", "roupa", "lavar", "quarto", "sala", "cozinha", "vizinho", "condomínio" },
        ["pet"]      = new[] { "cachorro", "cachorra", "gato", "gata", "pet", "bicho", "animal", "ração", "passear", "veterinário", "latir", "miar" },
        ["tempo"]    = new[] { "chuva", "chovendo", "calor", "frio", "sol", "clima", "tempo", "nublado", "vento", "tempestade" },
        ["lembrete"] = new[] { "lembrete", "lembrar", "lembra", "tarefa", "tarefas", "pendência", "pendências", "agenda", "agendar", "compromisso", "horário", "prazo", "anotar", "anota", "lista" },
        ["ada"]      = new[] { "ada", "pet", "companheira", "você", "voce", "mod", "balão", "voz", "personalidade", "fofa", "carinho", "cafuné" },
    });

    private static Dictionary<string, string> Build(Dictionary<string, string[]> groups)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (topic, words) in groups)
            foreach (var w in words)
                foreach (var part in w.Split(' '))
                    map.TryAdd(Stem(part), topic);
        return map;
    }

    /// <summary>Radical de uma palavra: minúscula, sem acento, sem plural/diminutivo/terminações comuns.</summary>
    public static string Stem(string word)
    {
        if (string.IsNullOrEmpty(word)) return "";
        string w = RemoveAccents(word.ToLowerInvariant());
        foreach (var suf in Suffixes)
        {
            if (w.Length - suf.Length >= 4 && w.EndsWith(suf, StringComparison.Ordinal))
            {
                w = w.Substring(0, w.Length - suf.Length);
                break; // só uma terminação
            }
        }
        return w;
    }

    public static string RemoveAccents(string text)
    {
        var norm = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(norm.Length);
        foreach (char c in norm)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Radicais de todas as palavras (≥ 3 letras) de um texto.</summary>
    public static HashSet<string> StemsOf(string text)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(text)) return set;
        foreach (Match m in WordRegex.Matches(text)) set.Add(Stem(m.Value));
        return set;
    }

    /// <summary>Tópico de um radical (ou null se não estiver em nenhum grupo).</summary>
    public static string? TopicOf(string stem) => Topics.TryGetValue(stem, out var t) ? t : null;

    public static HashSet<string> TopicsOf(IEnumerable<string> stems)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in stems) if (TopicOf(s) is { } t) set.Add(t);
        return set;
    }
}
