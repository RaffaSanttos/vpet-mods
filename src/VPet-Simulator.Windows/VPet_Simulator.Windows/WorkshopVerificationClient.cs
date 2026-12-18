using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;

namespace VPet_Simulator.Windows;

internal static class WorkshopVerificationClient
{
	private const ulong IndividualSteamIdBase = 76561197960265728uL;

	private static readonly HttpClient Client = new HttpClient
	{
		BaseAddress = new Uri("https://wsv.exlb.net/")
	};

	private static ILine fileHashCache = null;

	internal static void Initialize(MainWindow mw)
	{
		fileHashCache = mw.Set["filehash"];
	}

	internal static WorkshopMetadata ReadMetadata(DirectoryInfo directory, ulong? workshopId = null, ulong? steamId = null)
	{
		LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(Path.Combine(directory.FullName, "info.lps")));
		string modId = lpsDocument.FindLine("vupmod")?.Info?.Trim() ?? directory.Name;
		long authorId = lpsDocument.FindLine("authorid")?.InfoToInt64 ?? 0;
		ulong num = workshopId ?? ReadWorkshopId(lpsDocument, directory);
		return checked(new WorkshopMetadata
		{
			WorkshopId = (long)num,
			SteamId = (long)(steamId ?? ToFullSteamId(authorId)),
			ModId = modId,
			ModNameEN = ReadLocalizedName(lpsDocument, modId, "en"),
			ModNameHans = ReadLocalizedName(lpsDocument, modId, "zh-Hans"),
			FileHash = CalculateDirectoryHash(directory),
			DllFiles = (from file in directory.EnumerateFiles("*.dll", SearchOption.AllDirectories)
				select Path.GetRelativePath(directory.FullName, file.FullName).Replace('\\', '/')).OrderBy((string file) => file, StringComparer.Ordinal).ToList()
		});
	}

	internal static Task<WorkshopUploadResponse> RegisterUploadAsync(DirectoryInfo directory, ulong workshopId, ulong steamId, string checkKey, int version, CancellationToken cancellationToken = default(CancellationToken))
	{
		WorkshopMetadata workshopMetadata = ReadMetadata(directory, workshopId, steamId);
		UploadWorkshopRequest request = new UploadWorkshopRequest
		{
			Version = version,
			CheckKey = checkKey,
			SteamId = workshopMetadata.SteamId,
			WorkshopId = workshopMetadata.WorkshopId,
			ModId = workshopMetadata.ModId,
			ModNameEN = workshopMetadata.ModNameEN,
			ModNameHans = workshopMetadata.ModNameHans,
			FileHash = workshopMetadata.FileHash,
			DllFiles = workshopMetadata.DllFiles
		};
		return PostAsync<WorkshopUploadResponse>("workshop/upload", request, cancellationToken);
	}

	internal static async Task<WorkshopVerifyResponse> VerifyAsync(DirectoryInfo directory, long workshopId, long steamId, int version, CancellationToken cancellationToken = default(CancellationToken))
	{
		WorkshopMetadata metadata = ReadMetadata(directory, (workshopId > 0) ? new ulong?(checked((ulong)workshopId)) : ((ulong?)null), (steamId > 0) ? new ulong?(ToFullSteamId(steamId)) : ((ulong?)null));
		VerifyWorkshopRequest request = new VerifyWorkshopRequest
		{
			Version = version,
			SteamId = metadata.SteamId,
			WorkshopId = metadata.WorkshopId,
			ModId = metadata.ModId,
			ModNameEN = metadata.ModNameEN,
			ModNameHans = metadata.ModNameHans,
			FileHash = metadata.FileHash,
			DllFiles = metadata.DllFiles
		};
		string cacheKey = metadata.WorkshopId.ToString();
		if (fileHashCache[(gi64)cacheKey] == metadata.FileHash)
		{
			return new WorkshopVerifyResponse
			{
				Ok = true,
				Consistent = true
			};
		}
		WorkshopVerifyResponse workshopVerifyResponse = await PostAsync<WorkshopVerifyResponse>("workshop/verify", request, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		if (workshopVerifyResponse.Ok && workshopVerifyResponse.Consistent && !workshopVerifyResponse.Risk)
		{
			fileHashCache[(gi64)cacheKey] = metadata.FileHash;
		}
		return workshopVerifyResponse;
	}

	internal static string GetModDisplayName(DirectoryInfo directory)
	{
		try
		{
			LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(Path.Combine(directory.FullName, "info.lps")));
			string text = lpsDocument.FindLine("vupmod")?.Info?.Trim() ?? directory.Name;
			ILine[] array = lpsDocument.FindAllLine("lang");
			foreach (ILine line in array)
			{
				if (string.Equals(line.Info?.Trim(), LocalizeCore.CurrentCulture, StringComparison.OrdinalIgnoreCase))
				{
					string text2 = line.Find(text)?.Info?.Trim();
					if (!string.IsNullOrWhiteSpace(text2))
					{
						return text2;
					}
				}
			}
			return text.Translate();
		}
		catch
		{
			return directory.Name;
		}
	}

	internal static bool HasCodePlugin(DirectoryInfo directory)
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(Path.Combine(directory.FullName, "plugin"));
		if (!directoryInfo.Exists)
		{
			return false;
		}
		try
		{
			return directoryInfo.EnumerateFiles("*.dll", SearchOption.TopDirectoryOnly).Any();
		}
		catch
		{
			return true;
		}
	}

	internal static string? GetVerificationErrorMessage(WorkshopVerifyResponse response)
	{
		if (response.Ok && response.Consistent && !response.Risk)
		{
			return null;
		}
		List<string> list = new List<string>();
		if (!string.IsNullOrWhiteSpace(response.Message))
		{
			list.Add(TranslateVerificationMessage(response.Message));
		}
		if (response.Risk)
		{
			list.Add(string.IsNullOrWhiteSpace(response.RiskType) ? "检测到风险内容".Translate() : TranslateVerificationMessage(response.RiskType));
		}
		WorkshopVerifyResponse.WorkshopVerifyDetailsResponse details = response.Details;
		if (!details.ModIdMatched)
		{
			list.Add("MOD 标识不一致".Translate());
		}
		if (!details.ModNameENMatched)
		{
			list.Add("MOD 英文名称不一致".Translate());
		}
		if (!details.ModNameHansMatched)
		{
			list.Add("MOD 简体中文名称不一致".Translate());
		}
		if (details.FileHashMatched == false)
		{
			list.Add("MOD 文件内容不一致".Translate());
		}
		if (!details.SteamIdMatched)
		{
			list.Add("Steam 作者不一致".Translate());
		}
		if (list.Count == 0)
		{
			list.Add("创意工坊校验未通过".Translate());
		}
		return string.Join("\n", list.Distinct());
	}

	private static string TranslateVerificationMessage(string message)
	{
		return message switch
		{
			"VerifyMismatchMessage" => "MOD 信息或文件与作者上传的版本不一致".Translate(), 
			"DetectedVirusSample" => "检测到已确认的风险样本".Translate(), 
			"LegacyVerifiedMessage" => "MOD 已通过历史兼容验证".Translate(), 
			"VerifyPassedMessage" => "MOD 完整性验证通过".Translate(), 
			"NonAuthorMessage" => "该创意工坊作品已绑定其他作者".Translate(), 
			"NoDLLMOD" => "非代码插件MOD检测出代码".Translate(), 
			_ => message.Translate(), 
		};
	}

	private static async Task<T> PostAsync<T>(string path, object request, CancellationToken cancellationToken) where T : class, new()
	{
		string content = LPSConvert.SerializeObject(request, fourceToString: false, convertNoneLineAttribute: true).ToString();
		using StringContent content2 = new StringContent(content, Encoding.UTF8, "application/lps");
		using HttpResponseMessage response = await Client.PostAsync(path, content2, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		response.EnsureSuccessStatusCode();
		return LPSConvert.DeserializeObject<T>(new LPS(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false)), convertNoneLineAttribute: true);
	}

	private static ulong ReadWorkshopId(LpsDocument document, DirectoryInfo directory)
	{
		if (ulong.TryParse(directory.Name, out var result) && result != 0L)
		{
			return result;
		}
		if (ulong.TryParse(document.FindLine("itemid")?.Info, out result) && result != 0L)
		{
			return result;
		}
		return 0uL;
	}

	private static ulong ToFullSteamId(long authorId)
	{
		if (authorId >= 76560000000000000L)
		{
			return checked((ulong)authorId);
		}
		if (authorId > 0 && authorId <= uint.MaxValue)
		{
			return 76561197960265728uL + (ulong)checked((uint)authorId);
		}
		return 0uL;
	}

	private static string ReadLocalizedName(LpsDocument document, string modId, string culture)
	{
		ILine[] array = document.FindAllLine("lang");
		foreach (ILine line in array)
		{
			if (string.Equals(line.Info?.Trim(), culture, StringComparison.OrdinalIgnoreCase))
			{
				return line.Find(modId)?.Info?.Trim() ?? string.Empty;
			}
		}
		return string.Empty;
	}

	private static long CalculateDirectoryHash(DirectoryInfo directory)
	{
		using IncrementalHash incrementalHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		byte[] data = new byte[1];
		byte[] array = new byte[81920];
		foreach (FileInfo item in directory.EnumerateFiles("*.dll", SearchOption.AllDirectories).OrderBy((FileInfo file) => Path.GetRelativePath(directory.FullName, file.FullName), StringComparer.Ordinal))
		{
			string s = Path.GetRelativePath(directory.FullName, item.FullName).Replace('\\', '/');
			incrementalHash.AppendData(Encoding.UTF8.GetBytes(s));
			incrementalHash.AppendData(data);
			using FileStream fileStream = item.OpenRead();
			int count;
			while ((count = fileStream.Read(array, 0, array.Length)) > 0)
			{
				incrementalHash.AppendData(array, 0, count);
			}
			incrementalHash.AppendData(data);
		}
		long num = BinaryPrimitives.ReadInt64BigEndian(incrementalHash.GetHashAndReset().AsSpan(0, 8));
		return (num == 0L) ? 1 : num;
	}
}
