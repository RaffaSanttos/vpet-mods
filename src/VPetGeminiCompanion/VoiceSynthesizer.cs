using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace VPetGeminiCompanion;

public class VoiceSynthesizer : IDisposable
{
    private readonly VPetGeminiCompanionPlugin _plugin;
    private static readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(10) };
    private SpeechSynthesizer? _sapiSynthesizer;
    private MediaPlayer? _mediaPlayer;
    private string? _currentTempFile;
    private readonly object _lock = new();

    // Ligado ao começar a tocar e desligado no fim do áudio/Stop (antes nunca era ligado)
    private volatile bool _isSpeaking;
    public bool IsSpeaking => _isSpeaking;

    public VoiceSynthesizer(VPetGeminiCompanionPlugin plugin)
    {
        _plugin = plugin;
        InitializeSapi();
    }

    private void InitializeSapi()
    {
        try
        {
            _sapiSynthesizer = new SpeechSynthesizer();
            _sapiSynthesizer.SpeakCompleted += (s, e) => _isSpeaking = false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VoiceSynthesizer] Falha ao inicializar SAPI: {ex.Message}");
        }
    }

    public static List<string> GetInstalledWindowsVoices()
    {
        var list = new List<string>();
        try
        {
            using var synth = new SpeechSynthesizer();
            foreach (var voice in synth.GetInstalledVoices())
            {
                if (voice.Enabled)
                {
                    list.Add(voice.VoiceInfo.Name);
                }
            }
        }
        catch { }

        return list;
    }

    public void Stop()
    {
        lock (_lock)
        {
            try
            {
                _sapiSynthesizer?.SpeakAsyncCancelAll();
            }
            catch { }

            try
            {
                Application.Current?.Dispatcher?.Invoke(() =>
                {
                    if (_mediaPlayer != null)
                    {
                        _mediaPlayer.Stop();
                        _mediaPlayer.Close();
                    }
                });
            }
            catch { }

            DeleteCurrentTempFile();
            _isSpeaking = false;
        }
    }

    private void DeleteCurrentTempFile()
    {
        if (!string.IsNullOrEmpty(_currentTempFile) && File.Exists(_currentTempFile))
        {
            try
            {
                File.Delete(_currentTempFile);
            }
            catch { }
            _currentTempFile = null;
        }
    }

    public async Task SpeakAsync(string rawText)
    {
        try
        {
            if (!_plugin.Config.EnableVoice || string.IsNullOrWhiteSpace(rawText))
            {
                return;
            }

            string cleanText = CleanTextForSpeech(rawText);
            if (string.IsNullOrWhiteSpace(cleanText))
            {
                return;
            }

            Stop();

            if (_plugin.Config.VoiceEngine == "AzureNeural")
            {
                bool success = await SpeakWithAzureAsync(cleanText);
                if (!success)
                {
                    bool googleSuccess = await SpeakWithGoogleTtsAsync(cleanText);
                    if (!googleSuccess)
                    {
                        SpeakWithSapi(cleanText);
                    }
                }
            }
            else if (_plugin.Config.VoiceEngine == "WindowsSAPI")
            {
                SpeakWithSapi(cleanText);
            }
            else
            {
                // Padrão Google TTS com fallback para SAPI
                bool success = await SpeakWithGoogleTtsAsync(cleanText);
                if (!success)
                {
                    SpeakWithSapi(cleanText);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VoiceSynthesizer] Erro geral ao falar: {ex.Message}");
        }
    }

    private void SpeakWithSapi(string text)
    {
        try
        {
            if (_sapiSynthesizer == null)
            {
                InitializeSapi();
                if (_sapiSynthesizer == null) return;
            }

            // Configura volume e velocidade
            _sapiSynthesizer.Volume = Math.Clamp(_plugin.Config.VoiceVolume, 0, 100);
            _sapiSynthesizer.Rate = Math.Clamp(_plugin.Config.VoiceSpeed, -10, 10);

            // Seleciona a voz se configurada
            if (!string.IsNullOrWhiteSpace(_plugin.Config.WindowsVoiceName))
            {
                try
                {
                    _sapiSynthesizer.SelectVoice(_plugin.Config.WindowsVoiceName);
                }
                catch
                {
                    // Se a voz selecionada não existir, tenta voz em pt-BR
                    SelectBestPortugueseVoice(_sapiSynthesizer);
                }
            }
            else
            {
                SelectBestPortugueseVoice(_sapiSynthesizer);
            }

            _isSpeaking = true;
            _sapiSynthesizer.SpeakAsync(text);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VoiceSynthesizer] Erro ao sintetizar com SAPI: {ex.Message}");
        }
    }

    private static void SelectBestPortugueseVoice(SpeechSynthesizer synth)
    {
        try
        {
            foreach (var v in synth.GetInstalledVoices())
            {
                if (v.Enabled && (v.VoiceInfo.Culture.Name.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ||
                                  v.VoiceInfo.Name.Contains("Maria", StringComparison.OrdinalIgnoreCase) ||
                                  v.VoiceInfo.Name.Contains("Daniel", StringComparison.OrdinalIgnoreCase)))
                {
                    synth.SelectVoice(v.VoiceInfo.Name);
                    return;
                }
            }
        }
        catch { }
    }

    private async Task<bool> SpeakWithGoogleTtsAsync(string text)
    {
        try
        {
            var chunks = SplitTextIntoChunks(text, 150);
            if (chunks.Count == 0) return false;

            var audioParts = new List<byte[]>();
            foreach (var chunk in chunks)
            {
                string encoded = Uri.EscapeDataString(chunk);
                string url = $"https://translate.google.com/translate_tts?ie=UTF-8&q={encoded}&tl=pt-BR&client=tw-ob";

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

                using var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                byte[] data = await response.Content.ReadAsByteArrayAsync();
                if (data.Length > 0)
                {
                    audioParts.Add(data);
                }
            }

            if (audioParts.Count == 0) return false;

            // Combina os pedaços de áudio MP3
            int totalBytes = audioParts.Sum(a => a.Length);
            byte[] combinedAudio = new byte[totalBytes];
            int offset = 0;
            foreach (var part in audioParts)
            {
                Buffer.BlockCopy(part, 0, combinedAudio, offset, part.Length);
                offset += part.Length;
            }

            string tempFile = Path.Combine(Path.GetTempPath(), $"vpet_speech_{Guid.NewGuid():N}.mp3");
            await File.WriteAllBytesAsync(tempFile, combinedAudio);

            await PlayMp3FileAsync(tempFile);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VoiceSynthesizer] Erro ao sintetizar Google TTS: {ex.Message}");
            return false;
        }
    }

    private async Task<bool> SpeakWithAzureAsync(string text)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_plugin.Config.AzureSpeechKey))
            {
                return false;
            }

            string region = string.IsNullOrWhiteSpace(_plugin.Config.AzureSpeechRegion) ? "brazilsouth" : _plugin.Config.AzureSpeechRegion.Trim();
            string voice = string.IsNullOrWhiteSpace(_plugin.Config.AzureVoiceName) ? "pt-BR-BrendaNeural" : _plugin.Config.AzureVoiceName.Trim();
            string url = $"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1";

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("Ocp-Apim-Subscription-Key", _plugin.Config.AzureSpeechKey.Trim());
            request.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
            request.Headers.Add("User-Agent", "VPetGeminiCompanion");

            int speedPercent = _plugin.Config.VoiceSpeed * 5;
            string rateStr = speedPercent >= 0 ? $"+{speedPercent}%" : $"{speedPercent}%";

            int pitchPercent = _plugin.Config.VoicePitch;
            string pitchStr = pitchPercent >= 0 ? $"+{pitchPercent}%" : $"{pitchPercent}%";

            string escapedText = System.Security.SecurityElement.Escape(text);
            string ssml = $@"<speak version='1.0' xml:lang='pt-BR' xmlns='http://www.w3.org/2001/10/synthesis' xmlns:mstts='https://www.w3.org/2001/mstts'>
    <voice name='{voice}'>
        <prosody rate='{rateStr}' pitch='{pitchStr}'>
            {escapedText}
        </prosody>
    </voice>
</speak>";

            request.Content = new StringContent(ssml, System.Text.Encoding.UTF8, "application/ssml+xml");

            using var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                string err = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[VoiceSynthesizer] Falha na API do Azure ({response.StatusCode}): {err}");
                return false;
            }

            byte[] audioData = await response.Content.ReadAsByteArrayAsync();
            if (audioData.Length == 0) return false;

            string tempFile = Path.Combine(Path.GetTempPath(), $"vpet_azure_{Guid.NewGuid():N}.mp3");
            await File.WriteAllBytesAsync(tempFile, audioData);

            await PlayMp3FileAsync(tempFile);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[VoiceSynthesizer] Erro ao sintetizar Azure TTS: {ex.Message}");
            return false;
        }
    }

    private async Task PlayMp3FileAsync(string tempFile)
    {
        lock (_lock)
        {
            DeleteCurrentTempFile();
            _currentTempFile = tempFile;
        }

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null)
        {
            await dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (_mediaPlayer == null)
                    {
                        _mediaPlayer = new MediaPlayer();
                        _mediaPlayer.MediaEnded += (s, e) => _isSpeaking = false;
                        _mediaPlayer.MediaFailed += (s, e) => _isSpeaking = false;
                    }
                    _mediaPlayer.Stop();
                    _mediaPlayer.Close();

                    // Ajusta volume (0.0 a 1.0)
                    double vol = Math.Clamp(_plugin.Config.VoiceVolume / 100.0, 0.0, 1.0);
                    _mediaPlayer.Volume = vol;

                    // Ajusta velocidade (1.0 = normal)
                    double speedRatio = 1.0 + (_plugin.Config.VoiceSpeed * 0.05);
                    _mediaPlayer.SpeedRatio = Math.Clamp(speedRatio, 0.5, 2.0);

                    _mediaPlayer.Open(new Uri(tempFile));
                    _mediaPlayer.Play();
                    _isSpeaking = true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[VoiceSynthesizer] Erro ao reproduzir MediaPlayer: {ex.Message}");
                }
            });
        }
    }

    public static string CleanTextForSpeech(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        try
        {
            // Remove ações entre asteriscos (ex: *sorrindo*, *bocejando*, *olha para você*)
            text = Regex.Replace(text, @"\*[^*]*\*", "");

            // Remove parênteses com ações (ex: (risos), (pensando))
            text = Regex.Replace(text, @"\([^)]*\)", "");

            // Remove marcações markdown (*, _, `, #, ~, >)
            text = Regex.Replace(text, @"[*_`#~>]", "");

            // Remove URLs
            text = Regex.Replace(text, @"https?://\S+", "");

            // Remove emojis comuns e símbolos especiais
            text = Regex.Replace(text, @"[\uD83C-\uDBFF\uDC00-\uDFFF]+", "");
            text = Regex.Replace(text, @"[\u2600-\u26FF\u2700-\u27BF]", "");

            // Remove espaços repetidos
            text = Regex.Replace(text, @"\s+", " ").Trim();

            return text;
        }
        catch
        {
            return text.Trim();
        }
    }

    private static List<string> SplitTextIntoChunks(string text, int maxChunkSize)
    {
        var result = new List<string>();
        if (text.Length <= maxChunkSize)
        {
            result.Add(text);
            return result;
        }

        // Divide por sentenças
        var sentences = Regex.Split(text, @"(?<=[.!?,;])\s+");
        string current = "";

        foreach (var s in sentences)
        {
            if (string.IsNullOrWhiteSpace(s)) continue;

            if (current.Length + s.Length + 1 <= maxChunkSize)
            {
                current = string.IsNullOrEmpty(current) ? s : current + " " + s;
            }
            else
            {
                if (!string.IsNullOrEmpty(current))
                {
                    result.Add(current);
                }

                if (s.Length > maxChunkSize)
                {
                    // Sentença maior que o limite, divide por palavras
                    var words = s.Split(' ');
                    current = "";
                    foreach (var w in words)
                    {
                        if (current.Length + w.Length + 1 <= maxChunkSize)
                        {
                            current = string.IsNullOrEmpty(current) ? w : current + " " + w;
                        }
                        else
                        {
                            if (!string.IsNullOrEmpty(current)) result.Add(current);
                            current = w;
                        }
                    }
                }
                else
                {
                    current = s;
                }
            }
        }

        if (!string.IsNullOrEmpty(current))
        {
            result.Add(current);
        }

        return result;
    }

    public void Dispose()
    {
        Stop();
        _sapiSynthesizer?.Dispose();
        _sapiSynthesizer = null;
    }
}
