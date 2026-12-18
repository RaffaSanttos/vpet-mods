using System;
using System.Collections.Generic;
using System.Reflection;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPetGeminiCompanion;

/// <summary>
/// Confere, no GameLoaded, as APIs internas do VPet que o mod acessa por reflexão/<c>dynamic</c> e que podem sumir
/// num update do jogo (o compilador não pega):
/// - <c>MessageBar.oldsaystream</c> (SpeechSession: saber quando o balão é nosso)
/// - <c>MessageBar.timeleft</c> (SpeechSession: tempo de leitura)
/// - <c>ToolBar.onFocus</c> (TalkBoxHotkeyManager: segurar a barra aberta)
/// - <c>MainWindow.TalkAPIIndex</c> e <c>MainWindow.RemoveTalkBox()</c> (TalkBoxHotkeyManager, via dynamic)
/// Cada um tem fallback no código (o mod continua funcionando pior), por isso é só um aviso.
/// Ao adicionar reflexão nova no mod, registre aqui.
/// </summary>
public static class VPetApiCheck
{
    private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Lista de "o que sumiu → o que deixa de funcionar". Vazia = tudo certo.</summary>
    public static List<string> FindMissing(IMainWindow? mw)
    {
        var missing = new List<string>();
        try
        {
            if (typeof(MessageBar).GetField("oldsaystream", Any) == null)
                missing.Add("MessageBar.oldsaystream (digitação fluida do balão volta ao modo lento do VPet)");
            if (typeof(MessageBar).GetField("timeleft", Any) == null)
                missing.Add("MessageBar.timeleft (balão pode fechar cedo demais)");

            var toolBarType = mw?.Main?.ToolBar?.GetType() ?? typeof(ToolBar);
            if (toolBarType.GetField("onFocus", Any) == null)
                missing.Add("ToolBar.onFocus (barra de digitação pode fechar sozinha enquanto escreve)");

            if (mw != null)
            {
                var mwType = mw.GetType();
                if (mwType.GetProperty("TalkAPIIndex", Any) == null && mwType.GetField("TalkAPIIndex", Any) == null)
                    missing.Add("MainWindow.TalkAPIIndex (Ctrl+Alt+B pode abrir outra caixa de chat)");
                if (mwType.GetMethod("RemoveTalkBox", Any, Type.EmptyTypes) == null)
                    missing.Add("MainWindow.RemoveTalkBox() (Ctrl+Alt+B pode não trocar para a caixa da ADA)");
            }
        }
        catch (Exception ex)
        {
            missing.Add($"(erro ao conferir: {ex.Message})");
        }
        return missing;
    }

    private static string GameVersion() =>
        typeof(IMainWindow).Assembly.GetName().Version?.ToString() ?? "?";

    public static bool AlreadyWarnedForThisVersion(CompanionConfig config) =>
        string.Equals(config.ApiCheckWarnedForVersion, GameVersion(), StringComparison.Ordinal);

    public static void MarkWarned(CompanionConfig config) => config.ApiCheckWarnedForVersion = GameVersion();
}
