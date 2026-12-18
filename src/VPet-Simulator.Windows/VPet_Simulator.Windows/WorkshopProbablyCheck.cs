using System;
using System.Buffers.Binary;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Resources;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows;
using LinePutScript.Localization.WPF;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Collections.Generic;
using Panuon.WPF.UI;
using Panuon.WPF.UI.Configurations;

namespace VPet_Simulator.Windows;

internal static class WorkshopProbablyCheck
{
	internal sealed class PluginFile
	{
		public string Path = "";

		public string RelativePath = "";

		public string Hash = "";

		public string Publisher = "";

		public bool Trusted;

		public bool Official;

		public bool Blocked;
	}

	internal sealed class Finding
	{
		public string Category = "";

		public string File = "";

		public string Method = "";

		public string Api = "";

		public bool Compatibility;
	}

	internal sealed class PluginScanResult
	{
		public readonly List<PluginFile> Files = new List<PluginFile>();

		public readonly List<Finding> Findings = new List<Finding>();

		public readonly List<string> BlockReasons = new List<string>();

		public readonly HashSet<string> Categories = new HashSet<string>();

		private readonly HashSet<(string File, string Category)> findingKeys = new HashSet<(string, string)>();

		public bool DetailsTruncated;

		private bool hasUnanalyzedContentBlock;

		public long ElapsedMilliseconds;

		public bool Blocked => BlockReasons.Count != 0;

		public bool AllTrusted
		{
			get
			{
				if (Files.Count != 0)
				{
					return Files.All((PluginFile x) => x.Trusted);
				}
				return false;
			}
		}

		public void Add(string category, string file, string method = "", string api = "", bool compatibility = false, Mono.Cecil.MemberReference? member = null)
		{
			Categories.Add(category);
			if (findingKeys.Contains((file, category)))
			{
				return;
			}
			if (Findings.Count >= 1000)
			{
				DetailsTruncated = true;
				return;
			}
			findingKeys.Add((file, category));
			if (member is MethodReference methodReference)
			{
				api = methodReference.FullName + " [" + methodReference.DeclaringType.Scope.Name + "]";
			}
			else if (member != null)
			{
				api = member.FullName;
			}
			Findings.Add(new Finding
			{
				Category = category,
				File = file,
				Method = method,
				Api = api,
				Compatibility = compatibility
			});
		}

		public void BlockEntryConflict(PluginFile file, string loadedPath)
		{
			file.Blocked = true;
			BlockReasons.Add("LOAD_CONFLICT: " + "插件入口 DLL 冲突, 本次无法加载这个插件。".Translate() + Environment.NewLine + "要加载的文件: {0}".Translate(SafeText(file.Path)) + Environment.NewLine + "已加载的文件: {0}".Translate(SafeText(loadedPath)));
		}

		public void BlockUnanalyzedContent(string reason)
		{
			hasUnanalyzedContentBlock = true;
			BlockReasons.Add(reason);
		}

		public string Report()
		{
			StringBuilder text = new StringBuilder();
			text.AppendLine((Blocked ? "代码检测发现高危险项, 已阻止加载。" : "代码检测出以下结果:").Translate());
			List<string> list = new List<string>(3);
			if (hasUnanalyzedContentBlock)
			{
				list.Add("高风险(未能检查的 DLL 或资源)".Translate());
			}
			if (Categories.Contains("调用原生函数") || Categories.Contains("包含原生代码"))
			{
				list.Add("中风险(原生代码)".Translate());
			}
			if (Categories.Contains("包含 WPF 界面资源"))
			{
				list.Add("低风险(WPF 界面资源)".Translate());
			}
			if (list.Count != 0)
			{
				text.AppendLine("[无法分析内部行为]".Translate() + " " + string.Join(", ", list));
			}
			if (Blocked)
			{
				text.AppendLine("- " + "高危险行为".Translate() + ":\t");
				foreach (string blockReason in BlockReasons)
				{
					text.AppendLine(blockReason);
				}
			}
			AppendCategories(Categories, "- ");
			if (!Blocked && Files.Count == 0)
			{
				text.AppendLine("没有需要检测的代码 DLL".Translate());
			}
			ILookup<string, Finding> findings = Findings.ToLookup((Finding x) => x.File, StringComparer.OrdinalIgnoreCase);
			foreach (PluginFile item in Files.OrderByDescending((PluginFile x) => (!x.Blocked) ? findings[x.RelativePath].Select((Finding finding) => RiskLevel(finding.Category)).DefaultIfEmpty(-1).Max() : 3))
			{
				text.AppendLine();
				text.AppendLine("> " + SafeText(item.RelativePath));
				if (item.Blocked)
				{
					text.AppendLine("已阻止加载".Translate());
				}
				if (item.Trusted)
				{
					StringBuilder stringBuilder = text;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 2, stringBuilder);
					handler.AppendFormatted((item.Official ? "官方认证" : "有效签名").Translate());
					handler.AppendLiteral(" — ");
					handler.AppendFormatted(SafeText(item.Publisher));
					stringBuilder.AppendLine(ref handler);
				}
				else if (!findings[item.RelativePath].Any() && !item.Blocked)
				{
					text.AppendLine((DetailsTruncated ? "行为详情未完整显示" : "未检测到需要提示的行为").Translate());
				}
				AppendCategories(findings[item.RelativePath].Select((Finding x) => x.Category));
			}
			if (DetailsTruncated)
			{
				text.AppendLine("详情过多, 仅显示前 1000 项；检测仍覆盖全部 DLL。".Translate());
			}
			return text.ToString();
			void AppendCategories(IEnumerable<string> categories, string prefix = "")
			{
				foreach (IGrouping<int, string> item2 in from x in categories.GroupBy(RiskLevel)
					orderby x.Key descending
					select x)
				{
					text.AppendLine(prefix + RiskLabels[item2.Key].Translate() + ":\t" + string.Join(", ", item2.Select((string x) => x.Translate())));
				}
			}
		}
	}

	private sealed class ScanBudget
	{
		public readonly Stopwatch Watch = new Stopwatch();

		public CancellationToken Cancellation;

		public int Methods;

		public int Instructions;

		public int Resources;

		public long Bytes;

		public long ResourceBytes;

		public void Check()
		{
			Cancellation.ThrowIfCancellationRequested();
			if (Watch.Elapsed.TotalSeconds > 60.0 || Methods > 300000 || Instructions > 8000000 || Resources > 20000 || ResourceBytes > 268435456)
			{
				throw new InvalidDataException("SCAN_LIMIT");
			}
		}
	}

	private sealed class NoExternalAssemblyResolver : IAssemblyResolver, IDisposable
	{
		public Mono.Cecil.AssemblyDefinition Resolve(AssemblyNameReference name)
		{
			throw new AssemblyResolutionException(name);
		}

		public Mono.Cecil.AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters)
		{
			throw new AssemblyResolutionException(name);
		}

		public void Dispose()
		{
		}
	}

	private enum PathOrigin
	{
		ModList,
		ModEnumerator,
		ModDirectory,
		OwnAssembly
	}

	private struct MethodArguments(Mono.Cecil.Cil.MethodBody body)
	{
		private HashSet<Instruction>? targets = null;

		private bool StraightLineArgument(Instruction first, Instruction call)
		{
			if (targets == null)
			{
				targets = new HashSet<Instruction>();
				foreach (Instruction instruction2 in body.Instructions)
				{
					if (instruction2.Operand is Instruction item)
					{
						targets.Add(item);
					}
					else if (instruction2.Operand is Instruction[] other)
					{
						targets.UnionWith(other);
					}
				}
				foreach (ExceptionHandler exceptionHandler in body.ExceptionHandlers)
				{
					targets.Add(exceptionHandler.HandlerStart);
					if (exceptionHandler.FilterStart != null)
					{
						targets.Add(exceptionHandler.FilterStart);
					}
				}
			}
			for (Instruction instruction = call; instruction != first; instruction = instruction.Previous)
			{
				if (targets.Contains(instruction))
				{
					return false;
				}
			}
			return true;
		}

		public object? Read(Instruction call, int index)
		{
			Code code = call.OpCode.Code;
			if ((code != Code.Call && code != Code.Callvirt && code != Code.Newobj) || 1 == 0)
			{
				return null;
			}
			Instruction cursor = call.Previous;
			int budget = 32;
			object obj = null;
			Instruction first = null;
			try
			{
				for (int num = ((MethodReference)call.Operand).Parameters.Count - 1; num >= index; num--)
				{
					obj = ReadPathOperand(ref cursor, ref budget, ref first);
				}
			}
			catch (Exception ex) when ((ex is ArgumentException || ex is IOException || ex is NotSupportedException) ? true : false)
			{
				return null;
			}
			if (obj == null || first == null || !StraightLineArgument(first, call))
			{
				return null;
			}
			return obj;
		}

		private static int StoredLocal(Instruction ins)
		{
			switch (ins.OpCode.Code)
			{
			case Code.Stloc_0:
			case Code.Stloc_1:
			case Code.Stloc_2:
			case Code.Stloc_3:
				return (int)(ins.OpCode.Code - 10);
			case Code.Stloc_S:
			case Code.Stloc:
				return ((VariableDefinition)ins.Operand).Index;
			default:
				return -1;
			}
		}

		private object? ReadPathOperand(ref Instruction? cursor, ref int budget, ref Instruction? first)
		{
			if (cursor == null || --budget < 0)
			{
				cursor = null;
				return null;
			}
			Instruction instruction = (first = cursor);
			cursor = instruction.Previous;
			int num;
			switch (instruction.OpCode.Code)
			{
			case Code.Ldloc_0:
			case Code.Ldloc_1:
			case Code.Ldloc_2:
			case Code.Ldloc_3:
				num = (int)(instruction.OpCode.Code - 6);
				break;
			case Code.Ldloc_S:
			case Code.Ldloca_S:
			case Code.Ldloc:
			case Code.Ldloca:
				num = ((VariableDefinition)instruction.Operand).Index;
				break;
			default:
				num = -1;
				break;
			}
			int num2 = num;
			Code code;
			bool flag2;
			if (num2 >= 0 && num2 < body.Variables.Count)
			{
				code = instruction.OpCode.Code;
				bool flag = ((code == Code.Ldloca_S || code == Code.Ldloca) ? true : false);
				if (!flag && cursor != null && StoredLocal(cursor) == num2)
				{
					cursor = cursor.Previous;
					return ReadPathOperand(ref cursor, ref budget, ref first);
				}
				string fullName = body.Variables[num2].VariableType.FullName;
				flag = body.Instructions.Count <= 256;
				if (flag)
				{
					flag2 = ((fullName == "System.IO.DirectoryInfo" || fullName == "System.Collections.Generic.List`1/Enumerator<System.IO.DirectoryInfo>") ? true : false);
					flag = flag2;
				}
				if (flag)
				{
					Instruction instruction2 = null;
					MethodReference methodReference = default;
					foreach (Instruction instruction3 in body.Instructions)
					{
						if (StoredLocal(instruction3) == num2)
						{
							if (instruction2 != null || instruction3.Offset >= instruction.Offset)
							{
								return null;
							}
							instruction2 = instruction3;
						}
						code = instruction3.OpCode.Code;
						flag = ((code == Code.Ldloca_S || code == Code.Ldloca) ? true : false);
						if (!flag || ((VariableDefinition)instruction3.Operand).Index != num2)
						{
							continue;
						}
						Instruction next = instruction3.Next;
						if (next != null && next.OpCode.Code == Code.Constrained)
						{
							next = next.Next;
						}
						switch (next?.OpCode.Code)
						{
						case Code.Call:
						case Code.Callvirt:
							flag = true;
							break;
						default:
							flag = false;
							break;
						}
						int num3;
						if (flag)
						{
							methodReference = next.Operand as MethodReference;
							num3 = ((methodReference == null) ? 1 : 0);
						}
						else
						{
							num3 = 1;
						}
						flag2 = (byte)num3 != 0;
						if (!flag2)
						{
							bool flag3 = methodReference.DeclaringType.FullName == fullName;
							if (flag3)
							{
								string name = methodReference.Name;
								bool flag4 = ((name == "get_Current" || name == "MoveNext") ? true : false);
								flag3 = flag4;
							}
							flag2 = !flag3 && (!(methodReference.DeclaringType.FullName == "System.IDisposable") || !(methodReference.Name == "Dispose"));
						}
						if (flag2)
						{
							return null;
						}
					}
					if (instruction2 != null)
					{
						Instruction cursor2 = instruction2.Previous;
						Instruction first2 = null;
						object obj = ReadPathOperand(ref cursor2, ref budget, ref first2);
						flag2 = ((obj is PathOrigin pathOrigin && (uint)(pathOrigin - 1) <= 1u) ? true : false);
						if (flag2 && first2 != null && StraightLineArgument(first2, instruction2))
						{
							return obj;
						}
					}
				}
				return null;
			}
			if (instruction.OpCode.Code == Code.Nop)
			{
				return ReadPathOperand(ref cursor, ref budget, ref first);
			}
			if (instruction.OpCode.Code == Code.Ldstr && instruction.Operand is string text)
			{
				if (text.Length > 4096)
				{
					return null;
				}
				return text;
			}
			if (instruction.OpCode.Code >= Code.Ldc_I4_0 && instruction.OpCode.Code <= Code.Ldc_I4_8)
			{
				return (int)(instruction.OpCode.Code - 22);
			}
			code = instruction.OpCode.Code;
			if ((uint)(code - 31) <= 1u)
			{
				return Convert.ToInt32(instruction.Operand);
			}
			if (instruction.OpCode.Code == Code.Ldsfld && instruction.Operand is FieldReference fieldReference && fieldReference.DeclaringType.FullName == "VPet_Simulator.Windows.Interface.ExtensionValue" && fieldReference.Name == "BaseDirectory")
			{
				return AppContext.BaseDirectory;
			}
			if (instruction.OpCode.Code == Code.Ldfld)
			{
				ReadPathOperand(ref cursor, ref budget, ref first);
				return null;
			}
			code = instruction.OpCode.Code;
			flag2 = ((code == Code.Call || code == Code.Callvirt || code == Code.Newobj) ? true : false);
			object[] array;
			string fullName2;
			int num5;
			if (flag2 && instruction.Operand is MethodReference methodReference2 && methodReference2.Parameters.Count <= 8)
			{
				array = new object[methodReference2.Parameters.Count];
				for (int num4 = array.Length - 1; num4 >= 0; num4--)
				{
					array[num4] = ReadPathOperand(ref cursor, ref budget, ref first);
				}
				object obj2 = ((methodReference2.HasThis && instruction.OpCode.Code != Code.Newobj) ? ReadPathOperand(ref cursor, ref budget, ref first) : null);
				fullName2 = methodReference2.DeclaringType.FullName;
				string name2 = methodReference2.DeclaringType.Scope.Name;
				if (methodReference2.Name == "get_MODPath" && ((fullName2 == "VPet_Simulator.Windows.Interface.IMainWindow" && name2 == "VPet-Simulator.Windows.Interface") || (fullName2 == "VPet_Simulator.Windows.MainWindow" && name2 == "VPet-Simulator.Windows")))
				{
					return PathOrigin.ModList;
				}
				if (obj2 is PathOrigin && (PathOrigin)obj2 == PathOrigin.ModList && fullName2 == "System.Collections.Generic.List`1<System.IO.DirectoryInfo>" && methodReference2.Name == "GetEnumerator")
				{
					return PathOrigin.ModEnumerator;
				}
				if (obj2 is PathOrigin && (PathOrigin)obj2 == PathOrigin.ModEnumerator && fullName2 == "System.Collections.Generic.List`1/Enumerator<System.IO.DirectoryInfo>" && methodReference2.Name == "get_Current")
				{
					return PathOrigin.ModDirectory;
				}
				flag2 = obj2 is PathOrigin && (PathOrigin)obj2 == PathOrigin.ModList && fullName2 == "System.Collections.Generic.List`1<System.IO.DirectoryInfo>";
				if (flag2)
				{
					bool flag;
					switch (methodReference2.Name)
					{
					case "get_Item":
					case "Find":
					case "FindLast":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					flag2 = flag;
				}
				if (flag2)
				{
					return PathOrigin.ModDirectory;
				}
				if (fullName2 == "System.Linq.Enumerable" && array.Length != 0)
				{
					object obj3 = array[0];
					if (obj3 is PathOrigin && (PathOrigin)obj3 == PathOrigin.ModList)
					{
						if (methodReference2.Name == "Where")
						{
							return PathOrigin.ModList;
						}
						switch (methodReference2.Name)
						{
						case "First":
						case "Last":
						case "Single":
						case "ElementAt":
							flag2 = true;
							break;
						default:
							flag2 = false;
							break;
						}
						if (flag2)
						{
							return PathOrigin.ModDirectory;
						}
						switch (methodReference2.Name)
						{
						case "FirstOrDefault":
						case "LastOrDefault":
						case "SingleOrDefault":
							flag2 = true;
							break;
						default:
							flag2 = false;
							break;
						}
						if (flag2 && (array.Length == 1 || (array.Length == 2 && methodReference2.Parameters[1].ParameterType.FullName.StartsWith("System.Func`2<", StringComparison.Ordinal))))
						{
							return PathOrigin.ModDirectory;
						}
					}
				}
				if (methodReference2.Name == "GetMODStorage" && fullName2 == "VPet_Simulator.Windows.Interface.ExtensionValue" && name2 == "VPet-Simulator.Windows.Interface" && array != null && array.Length == 1 && array[0] is string modName)
				{
					return ModStoragePath(modName);
				}
				if (fullName2 == "System.Reflection.Assembly" && methodReference2.Name == "GetExecutingAssembly")
				{
					return PathOrigin.OwnAssembly;
				}
				if (fullName2 == "System.Reflection.Assembly" && methodReference2.Name == "get_Location" && obj2 is PathOrigin && (PathOrigin)obj2 == PathOrigin.OwnAssembly)
				{
					return methodReference2.Module.FileName;
				}
				if (array != null && array.Length == 1 && array[0] is string path && Path.IsPathFullyQualified(path) && ((fullName2 == "System.IO.Path" && methodReference2.Name == "GetDirectoryName") || (fullName2 == "System.IO.Directory" && methodReference2.Name == "GetParent")))
				{
					return Path.GetDirectoryName(path);
				}
				if (fullName2 == "System.IO.DirectoryInfo" && methodReference2.Name == "get_Parent" && obj2 is string path2 && Path.IsPathFullyQualified(path2))
				{
					return Path.GetDirectoryName(path2);
				}
				flag2 = ((fullName2 == "System.IO.FileSystemInfo" || fullName2 == "System.IO.DirectoryInfo") ? true : false);
				if (flag2 && methodReference2.Name == "get_FullName")
				{
					return obj2;
				}
				num = array.Length;
				if (num >= 2 && num <= 4)
				{
					object obj3 = array[0];
					if (obj3 is PathOrigin && (PathOrigin)obj3 == PathOrigin.ModDirectory)
					{
						num5 = (methodReference2.Parameters.All((ParameterDefinition p) => p.ParameterType.FullName == "System.String") ? 1 : 0);
						goto IL_09e7;
					}
				}
				num5 = 0;
				goto IL_09e7;
			}
			flag2 = instruction.OpCode.StackBehaviourPop != StackBehaviour.Pop0;
			if (!flag2)
			{
				StackBehaviour stackBehaviourPush = instruction.OpCode.StackBehaviourPush;
				bool flag = ((stackBehaviourPush == StackBehaviour.Push1 || stackBehaviourPush == StackBehaviour.Pushi || stackBehaviourPush == StackBehaviour.Pushref) ? true : false);
				flag2 = !flag;
			}
			if (flag2)
			{
				cursor = null;
			}
			return null;
			IL_09e7:
			flag2 = (byte)num5 != 0;
			if (flag2)
			{
				bool flag = fullName2 == "System.IO.Path";
				if (flag)
				{
					string name = methodReference2.Name;
					bool flag3 = ((name == "Combine" || name == "Join") ? true : false);
					flag = flag3;
				}
				flag2 = flag || (fullName2 == "System.String" && methodReference2.Name == "Concat");
			}
			if (flag2)
			{
				for (int num6 = 1; num6 < array.Length; num6++)
				{
					string text2 = array[num6] as string;
					if (text2 == null)
					{
						return null;
					}
					if (fullName2 == "System.String" && num6 == 1)
					{
						flag2 = text2.Length == 0;
						if (!flag2)
						{
							char c = text2[0];
							bool flag = ((c == '/' || c == '\\') ? true : false);
							flag2 = !flag;
						}
						if (flag2)
						{
							return null;
						}
						text2 = text2.Substring(1);
					}
					if (Path.IsPathRooted(text2) || text2.Split('/', '\\').Any((string x) => x.EndsWith('.') || x.EndsWith(' ') || x.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
					{
						return null;
					}
				}
				return PathOrigin.ModDirectory;
			}
			flag2 = ((fullName2 == "System.AppContext" || fullName2 == "System.AppDomain") ? true : false);
			if (flag2 && methodReference2.Name == "get_BaseDirectory")
			{
				return AppContext.BaseDirectory;
			}
			if (fullName2 == "System.IO.Path" && methodReference2.Name == "GetTempPath")
			{
				return Path.GetTempPath();
			}
			if (fullName2 == "System.IO.Path" && methodReference2.Name == "GetTempFileName")
			{
				return Path.Combine(Path.GetTempPath(), "vpet-scan.tmp");
			}
			if (fullName2 == "System.IO.Path" && methodReference2.Name == "GetRandomFileName")
			{
				return "vpet-scan.tmp";
			}
			if (fullName2 == "System.Environment" && methodReference2.Name == "GetFolderPath" && array != null && array.Length == 1 && array[0] is int num7 && Enum.IsDefined((Environment.SpecialFolder)num7))
			{
				string folderPath = Environment.GetFolderPath((Environment.SpecialFolder)num7, Environment.SpecialFolderOption.DoNotVerify);
				if (folderPath.Length != 0)
				{
					return folderPath;
				}
				return null;
			}
			flag2 = ((fullName2 == "System.IO.FileInfo" || fullName2 == "System.IO.DirectoryInfo") ? true : false);
			if (flag2 && methodReference2.Name == ".ctor" && array.Length == 1)
			{
				return array[0] as string;
			}
			num = array.Length;
			if (num >= 2 && num <= 4 && array.All((object x) => x is string) && methodReference2.Parameters.All((ParameterDefinition p) => p.ParameterType.FullName == "System.String"))
			{
				string[] array2 = Array.ConvertAll(array, (object x) => (string)x);
				if (array2.Sum((string x) => x.Length) > 4096)
				{
					return null;
				}
				if (fullName2 == "System.IO.Path" && methodReference2.Name == "Combine")
				{
					return Path.Combine(array2);
				}
				if (fullName2 == "System.IO.Path" && methodReference2.Name == "Join")
				{
					return Path.Join(array2);
				}
				if (fullName2 == "System.String" && methodReference2.Name == "Concat")
				{
					return string.Concat(array2);
				}
			}
			return null;
		}
	}

	private const int MaxFiles = 512;

	private const int MaxFileBytes = 268435456;

	private const long MaxTotalBytes = 1073741824L;

	private const int MaxResourceBytes = 33554432;

	private const int MaxDetails = 1000;

	private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	private static readonly string[] RiskLabels = new string[3] { "普通行为", "低风险行为", "中危险行为" };

	private static int RiskLevel(string category)
	{
		switch (category)
		{
		case "加载 XAML 或界面资源":
		case "重启桌宠":
		case "访问桌宠设置":
		case "读取图片资源":
		case "导出图片文件":
		case "保存游戏数据, 可能同步云存档":
			return 0;
		case "通过 Steam 收发数据":
		case "访问网络":
		case "监视文件变化":
		case "读取桌宠目录":
		case "写入桌宠目录":
		case "向其他玩家发送数据":
		case "读取 MOD 目录":
		case "使用 Steam 语音":
		case "写入 MOD 数据目录":
		case "包含 WPF 界面资源":
		case "修改剪贴板":
		case "读取注册表":
		case "打开桌宠目录内的文件(读写方式不明)":
		case "写入系统临时目录":
		case "检查剪贴板格式":
			return 1;
		default:
			return 2;
		}
	}

	internal static PluginScanResult Scan(DirectoryInfo modDirectory, CancellationToken cancellation = default(CancellationToken), IEnumerable<DirectoryInfo>? modPaths = null)
	{
		PluginScanResult pluginScanResult = new PluginScanResult();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.TrimEndingDirectorySeparator(modDirectory.FullName) };
		if (modPaths != null)
		{
			foreach (DirectoryInfo modPath in modPaths)
			{
				hashSet.Add(Path.TrimEndingDirectorySeparator(modPath.FullName));
			}
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		ScanBudget scanBudget = new ScanBudget
		{
			Cancellation = cancellation
		};
		string text = Path.Combine(modDirectory.FullName, "plugin");
		try
		{
			foreach (string item in EnumerateDlls(text))
			{
				cancellation.ThrowIfCancellationRequested();
				string relativePath = Path.GetRelativePath(text, item);
				PluginFile pluginFile = new PluginFile
				{
					Path = item,
					RelativePath = relativePath
				};
				pluginScanResult.Files.Add(pluginFile);
				if (pluginScanResult.Files.Count > 512)
				{
					throw new InvalidDataException("SCAN_LIMIT");
				}
				int count = pluginScanResult.BlockReasons.Count;
				try
				{
					using FileStream fileStream = File.OpenRead(item);
					try
					{
						pluginFile.Trusted = Win32.AuthenticodeHelper.Verify(item);
					}
					catch
					{
						pluginFile.Trusted = false;
					}
					if (!pluginFile.Trusted)
					{
						scanBudget.Bytes += fileStream.Length;
						if (fileStream.Length > 268435456 || scanBudget.Bytes > 1073741824)
						{
							throw new InvalidDataException("SCAN_LIMIT");
						}
					}
					pluginFile.Hash = Convert.ToHexString(SHA256.HashData(fileStream));
					if (pluginFile.Trusted)
					{
						try
						{
							using X509Certificate2 x509Certificate = new X509Certificate2(item);
							pluginFile.Official = CoreMOD.IsLBGameCertificate(x509Certificate);
							pluginFile.Publisher = x509Certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: false);
						}
						catch
						{
							pluginFile.Publisher = "有效签名".Translate();
						}
						continue;
					}
					scanBudget.Watch.Start();
					scanBudget.Check();
					if (IsUnixNativeLibrary(fileStream))
					{
						pluginScanResult.Add("包含原生代码", relativePath, "", "", compatibility: true);
						continue;
					}
					fileStream.Position = 0L;
					using PEReader pEReader = new PEReader(fileStream, PEStreamOptions.LeaveOpen);
					if (CheckNativePe(pEReader, fileStream.Length, relativePath, "", pluginScanResult))
					{
						continue;
					}
					if (!pEReader.HasMetadata || pEReader.PEHeaders.CorHeader == null)
					{
						throw new BadImageFormatException();
					}
					MetadataReader metadataReader = pEReader.GetMetadataReader();
					foreach (AssemblyFileHandle assemblyFile in metadataReader.AssemblyFiles)
					{
						if (metadataReader.GetAssemblyFile(assemblyFile).ContainsMetadata)
						{
							throw new InvalidDataException("EXTERNAL_MODULE");
						}
					}
					if ((pEReader.PEHeaders.CorHeader.Flags & CorFlags.ILOnly) == 0)
					{
						pluginScanResult.Add("包含原生代码", relativePath, "", "", compatibility: true);
					}
					fileStream.Position = 0L;
					using Mono.Cecil.ModuleDefinition moduleDefinition = Mono.Cecil.ModuleDefinition.ReadModule(fileStream, new ReaderParameters
					{
						AssemblyResolver = new NoExternalAssemblyResolver()
					});
					foreach (Mono.Cecil.TypeDefinition type in moduleDefinition.GetTypes())
					{
						scanBudget.Check();
						foreach (Mono.Cecil.FieldDefinition field in type.Fields)
						{
							byte[] initialValue = field.InitialValue;
							if (field.FieldType.IsPointer)
							{
								pluginScanResult.Add("访问原生代码或内存", relativePath, type.FullName, field.FullName, compatibility: true);
							}
							if (initialValue.Length >= 512 && !IsMedia(initialValue) && (IsExecutable(initialValue) || IsCompressed(initialValue) || Entropy(initialValue) > 7.5))
							{
								CheckResource(initialValue, field.FullName, relativePath, pluginScanResult, scanBudget, 0);
							}
						}
						foreach (Mono.Cecil.MethodDefinition method in type.Methods)
						{
							scanBudget.Methods++;
							scanBudget.Check();
							if (method.IsPInvokeImpl)
							{
								pluginScanResult.Add("调用原生函数", relativePath, method.FullName, method.PInvokeInfo.Module.Name + "!" + method.PInvokeInfo.EntryPoint, compatibility: true);
							}
							if (!method.HasBody)
							{
								continue;
							}
							Mono.Cecil.Cil.MethodBody methodBody = method.Body ?? throw new BadImageFormatException();
							string fullName = method.FullName;
							if (methodBody.Instructions.Count != 0)
							{
								Collection<Instruction> instructions = methodBody.Instructions;
								int offset = instructions[instructions.Count - 1].Offset;
								Collection<Instruction> instructions2 = methodBody.Instructions;
								if (offset + instructions2[instructions2.Count - 1].GetSize() == methodBody.CodeSize)
								{
									if (method.ReturnType.IsPointer || method.Parameters.Any((ParameterDefinition x) => x.ParameterType.IsPointer) || methodBody.Variables.Any((VariableDefinition x) => x.VariableType.IsPointer))
									{
										pluginScanResult.Add("访问原生代码或内存", relativePath, fullName, "", compatibility: true);
									}
									scanBudget.Instructions += methodBody.Instructions.Count;
									scanBudget.Check();
									MethodArguments arguments = new MethodArguments(methodBody);
									foreach (Instruction instruction in methodBody.Instructions)
									{
										if (instruction.Operand is Instruction[] source && source.Any((Instruction x) => x == null))
										{
											throw new BadImageFormatException();
										}
										if (instruction.OpCode.Code == Code.Calli)
										{
											pluginScanResult.Add("间接调用原生或动态代码", relativePath, fullName, "calli", compatibility: true);
										}
										if (instruction.Operand is MethodReference target)
										{
											CheckCall(target, instruction, relativePath, fullName, pluginScanResult, hashSet, ref arguments);
										}
										else if (instruction.Operand is FieldReference member)
										{
											CheckMember(member, relativePath, fullName, pluginScanResult);
										}
										else if (instruction.Operand is string value)
										{
											CheckString(value, relativePath, fullName, pluginScanResult, scanBudget);
										}
										else if (instruction.Operand == null && instruction.OpCode.OperandType != OperandType.InlineNone)
										{
											throw new BadImageFormatException();
										}
									}
									method.Body = null;
									continue;
								}
							}
							throw new BadImageFormatException();
						}
					}
					foreach (Resource resource in moduleDefinition.Resources)
					{
						if (!(resource is EmbeddedResource embeddedResource))
						{
							pluginScanResult.BlockUnanalyzedContent($"EXTERNAL_RESOURCE: {SafeText(relativePath)} — {SafeText(resource.Name)}: " + "DLL 引用了外置资源, 未读取其内容".Translate());
							continue;
						}
						using Stream stream = embeddedResource.GetResourceStream();
						if (stream.Length > 33554432)
						{
							throw new InvalidDataException("SCAN_LIMIT");
						}
						byte[] array = new byte[(int)stream.Length];
						stream.ReadExactly(array);
						CheckResource(array, resource.Name, relativePath, pluginScanResult, scanBudget, 0);
					}
					if (moduleDefinition.HasExportedTypes && moduleDefinition.ExportedTypes.Any((Mono.Cecil.ExportedType x) => x.Scope is Mono.Cecil.ModuleReference))
					{
						pluginScanResult.BlockUnanalyzedContent("EXTERNAL_MODULE: " + SafeText(relativePath) + ": " + "包含额外托管模块, 无法在 DLL 范围内完成检查".Translate());
					}
				}
				catch (Exception ex) when (!(ex is OperationCanceledException))
				{
					pluginScanResult.BlockUnanalyzedContent(((ex.Message == "SCAN_LIMIT") ? "SCAN_LIMIT" : "READ_FAILED") + ": " + SafeText(relativePath) + ": " + ((ex.Message == "SCAN_LIMIT") ? "文件或代码超出检测上限" : "无法完整读取 DLL, 方法体或资源").Translate());
				}
				finally
				{
					pluginFile.Blocked = pluginScanResult.BlockReasons.Count > count;
					scanBudget.Watch.Stop();
				}
			}
		}
		catch (Exception ex2)
		{
			pluginScanResult.BlockReasons.Add(((ex2 is OperationCanceledException) ? "CANCELLED: " : "SCAN_INCOMPLETE: ") + "检测未完成, 未启用代码插件".Translate());
		}
		pluginScanResult.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
		return pluginScanResult;
	}

	internal static bool HasUnsignedDll(DirectoryInfo modDirectory)
	{
		try
		{
			return EnumerateDlls(Path.Combine(modDirectory.FullName, "plugin")).Any((string path) => !Win32.AuthenticodeHelper.Verify(path));
		}
		catch
		{
			return true;
		}
	}

	private static IEnumerable<string> EnumerateDlls(string plugin)
	{
		if (!Directory.Exists(plugin))
		{
			yield break;
		}
		Stack<string> pending = new Stack<string>();
		pending.Push(plugin);
		int directories = 0;
		while (pending.Count != 0)
		{
			string directory = pending.Pop();
			int num = directories + 1;
			directories = num;
			if (num > 4096 || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
			{
				throw new InvalidDataException("SCAN_SCOPE");
			}
			foreach (string item in Directory.EnumerateFiles(directory, "*.dll"))
			{
				if ((File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0)
				{
					throw new InvalidDataException("SCAN_SCOPE");
				}
				yield return item;
			}
			foreach (string item2 in Directory.EnumerateDirectories(directory))
			{
				pending.Push(item2);
			}
		}
	}

	internal static bool CheckBeforeLoad(DirectoryInfo directory, PluginScanResult result)
	{
		if (result.Blocked)
		{
			return false;
		}
		PluginFile failedFile = null;
		try
		{
			if (!EnumerateDlls(Path.Combine(directory.FullName, "plugin")).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(result.Files.Select((PluginFile x) => x.Path)))
			{
				return Changed("检测后, 插件目录中的 DLL 清单发生了变化。");
			}
			foreach (PluginFile file in result.Files)
			{
				PluginFile pluginFile = (failedFile = file);
				using FileStream source = File.OpenRead(pluginFile.Path);
				if (Convert.ToHexString(SHA256.HashData(source)) != pluginFile.Hash)
				{
					return Changed("检测后, 这个 DLL 的内容发生了变化。");
				}
				if (CoreMOD.LoadPlug.TryGetValue(pluginFile.RelativePath, out (Type, string) value))
				{
					if (!string.Equals(value.Item1.Assembly.Location, pluginFile.Path, StringComparison.OrdinalIgnoreCase))
					{
						result.BlockEntryConflict(pluginFile, value.Item1.Assembly.Location);
						return false;
					}
					if (value.Item2 != pluginFile.Hash)
					{
						return Changed("桌宠仍在使用更新前的入口 DLL, 请重启桌宠以加载新版本。");
					}
				}
			}
			return true;
		}
		catch
		{
			return Changed("无法重新核对插件文件, 请检查文件后重试。");
		}
		bool Changed(string reason)
		{
			if (failedFile != null)
			{
				failedFile.Blocked = true;
			}
			result.BlockReasons.Add("LOAD_CHANGED: " + ((failedFile == null) ? "" : (SafeText(failedFile.RelativePath) + " — ")) + reason.Translate());
			return false;
		}
	}

	private static void CheckCall(MethodReference target, Instruction instruction, string file, string method, PluginScanResult result, HashSet<string> modRoots, ref MethodArguments arguments)
	{
		string fullName = target.DeclaringType.FullName;
		string name = target.Name;
		CheckMember(target, file, method, result);
		string text = null;
		bool flag;
		switch (fullName)
		{
		case "System.IO.File":
		case "System.IO.Directory":
		case "System.IO.FileInfo":
		case "System.IO.DirectoryInfo":
		case "System.IO.FileStream":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = ((fullName == "System.IO.StreamReader" || fullName == "System.IO.StreamWriter") ? true : false);
			flag2 = flag3 && name == ".ctor" && target.Parameters.Count > 0 && target.Parameters[0].ParameterType.FullName == "System.String";
		}
		if (flag2)
		{
			flag2 = ((fullName == "System.IO.FileInfo" || fullName == "System.IO.DirectoryInfo") ? true : false);
			bool flag4 = flag2;
			flag2 = flag4 && name == ".ctor";
			if (!flag2)
			{
				switch (name)
				{
				case "ToString":
				case "get_Name":
				case "get_Directory":
				case "get_Extension":
				case "Close":
				case "Dispose":
				case "get_FullName":
				case "get_DirectoryName":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				flag2 = flag;
			}
			if (flag2)
			{
				return;
			}
			flag2 = name.StartsWith("Write") || name.StartsWith("Set") || name.StartsWith("set_") || name.StartsWith("Append") || name.StartsWith("Create") || name.StartsWith("Move") || name.StartsWith("Delete");
			if (!flag2)
			{
				switch (name)
				{
				case "OpenWrite":
				case "Replace":
				case "Flush":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				flag2 = flag;
			}
			bool flag5 = flag2 || fullName == "System.IO.StreamWriter";
			if (name.StartsWith("Delete"))
			{
				result.Add("删除文件或目录", file, method, "", compatibility: false, target);
			}
			int num = (flag4 ? (-1) : 0);
			switch (name)
			{
			case "Copy":
			case "Move":
			case "MoveTo":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			int num2;
			if (flag2 || (flag4 && name == "CopyTo"))
			{
				num2 = num + 1;
			}
			else
			{
				num2 = ((name == "Replace") ? (num + 2) : num);
			}
			for (int i = num; i <= num2; i++)
			{
				if (i != num && (i >= target.Parameters.Count || target.Parameters[i].ParameterType.FullName != "System.String"))
				{
					continue;
				}
				flag2 = flag5;
				if (!flag2)
				{
					flag = ((name == "Copy" || name == "CopyTo") ? true : false);
					flag2 = flag && i > num;
				}
				bool value = flag2;
				object obj = null;
				if (i < 0 || (i < target.Parameters.Count && target.Parameters[i].ParameterType.FullName == "System.String"))
				{
					obj = arguments.Read(instruction, i);
				}
				int num3 = ((!flag4) ? 1 : 0);
				flag2 = obj != null;
				bool flag3;
				if (flag2)
				{
					flag3 = ((fullName == "System.IO.Directory" || fullName == "System.IO.DirectoryInfo") ? true : false);
					flag2 = flag3;
				}
				flag = flag2;
				if (flag)
				{
					if (name != null)
					{
						int length = name.Length;
						if (length <= 18)
						{
							if (length != 8)
							{
								if (length != 14)
								{
									if (length == 18 && name == "GetFileSystemInfos")
									{
										goto IL_0545;
									}
								}
								else
								{
									char c = name[0];
									if (c != 'E')
									{
										if (c == 'G' && name == "GetDirectories")
										{
											goto IL_0545;
										}
									}
									else if (name == "EnumerateFiles")
									{
										goto IL_0545;
									}
								}
							}
							else if (name == "GetFiles")
							{
								goto IL_0545;
							}
						}
						else if (length != 20)
						{
							if (length != 24)
							{
								if (length == 26 && name == "EnumerateFileSystemEntries")
								{
									goto IL_0545;
								}
							}
							else if (name == "EnumerateFileSystemInfos")
							{
								goto IL_0545;
							}
						}
						else
						{
							char c = name[0];
							if (c != 'E')
							{
								if (c == 'G' && name == "GetFileSystemEntries")
								{
									goto IL_0545;
								}
							}
							else if (name == "EnumerateDirectories")
							{
								goto IL_0545;
							}
						}
					}
					flag3 = false;
					goto IL_054d;
				}
				goto IL_0550;
				IL_0550:
				if (flag && target.Parameters.Count > num3 && target.Parameters[num3].ParameterType.FullName == "System.String" && (!(arguments.Read(instruction, num3) is string text2) || text2.IndexOfAny(new char[3] { '/', '\\', ':' }) >= 0 || text2 == ".."))
				{
					obj = null;
				}
				bool flag6 = name == "Open" || (fullName == "System.IO.FileStream" && name == ".ctor");
				if (flag6)
				{
					int num4 = -1;
					int num5 = -1;
					for (int j = 0; j < target.Parameters.Count; j++)
					{
						if (target.Parameters[j].ParameterType.FullName == "System.IO.FileAccess")
						{
							num4 = j;
						}
						if (target.Parameters[j].ParameterType.FullName == "System.IO.FileMode")
						{
							num5 = j;
						}
					}
					int? num6 = ((num4 >= 0 || num5 >= 0) ? (arguments.Read(instruction, (num4 >= 0) ? num4 : num5) as int?) : ((int?)null));
					if (num4 >= 0 && num6.HasValue)
					{
						int length = num6.GetValueOrDefault();
						if (length >= 1 && length <= 3)
						{
							value = num6 != 1;
							if (num6 == 3)
							{
								result.Add(FileCategory(modRoots, obj, false), file, method, "", compatibility: false, target);
							}
							flag6 = false;
							goto IL_074b;
						}
					}
					if (num4 < 0)
					{
						switch (num6)
						{
						case 1:
						case 2:
						case 3:
						case 4:
						case 5:
						case 6:
							value = true;
							if (num6 != 6)
							{
								result.Add(FileCategory(modRoots, obj, false), file, method, "", compatibility: false, target);
							}
							flag6 = false;
							break;
						}
					}
				}
				goto IL_074b;
				IL_074b:
				result.Add(FileCategory(modRoots, obj, flag6 ? ((bool?)null) : new bool?(value)), file, method, "", compatibility: false, target);
				continue;
				IL_0545:
				flag3 = true;
				goto IL_054d;
				IL_054d:
				flag = flag3;
				goto IL_0550;
			}
		}
		else if (fullName == "System.IO.Path" && name == "GetTempFileName")
		{
			text = "写入系统临时目录";
		}
		else if (fullName == "VPet_Simulator.Windows.Interface.ExtensionValue" && target.DeclaringType.Scope.Name == "VPet-Simulator.Windows.Interface" && name == "GetMODStorage")
		{
			string modName = arguments.Read(instruction, 0) as string;
			text = FileCategory(modRoots, ModStoragePath(modName), true);
		}
		else if (fullName == "System.IO.FileSystemWatcher")
		{
			text = "监视文件变化";
		}
		else if (fullName.StartsWith("System.IO.MemoryMappedFiles.", StringComparison.Ordinal))
		{
			text = "访问内存映射文件";
		}
		else if (fullName == "System.IO.Compression.ZipFile" && target.Parameters.Count > 0)
		{
			if (target.Parameters[0].ParameterType.FullName == "System.String")
			{
				result.Add(FileCategory(modRoots, arguments.Read(instruction, 0), (name == "Open") ? ((bool?)null) : new bool?(false)), file, method, "", compatibility: false, target);
			}
			flag = ((name == "ExtractToDirectory" || name == "CreateFromDirectory") ? true : false);
			if (flag && target.Parameters.Count > 1 && target.Parameters[1].ParameterType.FullName == "System.String")
			{
				result.Add(FileCategory(modRoots, arguments.Read(instruction, 1), true), file, method, "", compatibility: false, target);
			}
		}
		else if (fullName == "VPet_Simulator.Windows.Interface.Photo" && name == "SaveAs" && target.Parameters.Count == 2)
		{
			text = FileCategory(modRoots, arguments.Read(instruction, 1), true);
		}
		else
		{
			switch (fullName)
			{
			case "Microsoft.Win32.Registry":
			case "Microsoft.Win32.RegistryKey":
			case "Microsoft.Win32.RegistryAclExtensions":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				if (name.StartsWith("Delete"))
				{
					text = "删除注册表项";
				}
				else if (name.StartsWith("Set") || name.StartsWith("Create"))
				{
					text = "写入注册表";
				}
				else if (name == "OpenSubKey")
				{
					bool flag7 = target.Parameters.Count == 1;
					flag = !flag7;
					if (flag)
					{
						Code code = instruction.OpCode.Code;
						flag2 = ((code == Code.Call || code == Code.Callvirt) ? true : false);
						flag = flag2;
					}
					if (flag)
					{
						flag7 = true;
						for (int num7 = target.Parameters.Count - 1; num7 > 0; num7--)
						{
							int? num8 = arguments.Read(instruction, num7) as int?;
							flag = num8.HasValue;
							if (flag)
							{
								flag = target.Parameters[num7].ParameterType.FullName switch
								{
									"System.Boolean" => num8 == 0, 
									"Microsoft.Win32.RegistryKeyPermissionCheck" => num8 == 1, 
									"System.Security.AccessControl.RegistryRights" => num8 > 0 && (num8 & -131098) == 0, 
									_ => false, 
								};
							}
							flag7 = flag;
							if (!flag7)
							{
								break;
							}
						}
					}
					text = (flag7 ? "读取注册表" : "请求注册表写权限或权限不明");
				}
				else
				{
					flag = name.StartsWith("Get");
					if (!flag)
					{
						switch (name)
						{
						case "get_Name":
						case "get_SubKeyCount":
						case "get_ValueCount":
						case "get_View":
							flag2 = true;
							break;
						default:
							flag2 = false;
							break;
						}
						flag = flag2;
					}
					if (flag)
					{
						text = "读取注册表";
					}
					else if ((!(name == "Close") && !(name == "Dispose")) || 1 == 0)
					{
						text = "访问注册表";
					}
				}
			}
			else
			{
				flag = fullName.StartsWith("System.Net.Http.", StringComparison.Ordinal) || fullName.StartsWith("System.Net.Sockets.", StringComparison.Ordinal);
				if (!flag)
				{
					switch (fullName)
					{
					case "System.Net.WebClient":
					case "System.Net.WebRequest":
					case "System.Net.HttpWebRequest":
					case "System.Net.HttpListener":
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = flag2;
				}
				if (flag)
				{
					text = "访问网络";
				}
				else if (fullName == "System.Diagnostics.Process" && name == "Start")
				{
					text = "启动外部程序";
				}
				else
				{
					switch (fullName)
					{
					case "System.Windows.Forms.SendKeys":
						text = "模拟键盘输入";
						break;
					case "System.Windows.Clipboard":
					case "System.Windows.Forms.Clipboard":
						flag = true;
						goto IL_0cf7;
					default:
						{
							flag = false;
							goto IL_0cf7;
						}
						IL_0cf7:
						if (flag)
						{
							string text3;
							if (name.StartsWith("Contains") || name == "IsCurrent")
							{
								text3 = "检查剪贴板格式";
							}
							else
							{
								string text4;
								if (name.StartsWith("Get"))
								{
									text4 = "读取剪贴板";
								}
								else
								{
									flag = name.StartsWith("Set");
									if (!flag)
									{
										flag2 = ((name == "Clear" || name == "Flush") ? true : false);
										flag = flag2;
									}
									text4 = (flag ? "修改剪贴板" : null);
								}
								text3 = text4;
							}
							text = text3;
							break;
						}
						if ((fullName == "System.Reflection.Assembly" && name.StartsWith("Load")) || fullName.StartsWith("System.Runtime.Loader.AssemblyLoadContext") || fullName.StartsWith("System.Reflection.Emit.") || fullName.StartsWith("System.CodeDom.Compiler.") || fullName.StartsWith("Microsoft.CodeAnalysis.") || (fullName.StartsWith("System.Linq.Expressions.Expression") && name == "Compile") || (fullName == "System.AppDomain" && (name.StartsWith("Load") || name.StartsWith("ExecuteAssembly") || name.StartsWith("CreateInstance"))))
						{
							text = "加载或生成动态代码";
							break;
						}
						if (fullName.StartsWith("HarmonyLib.", StringComparison.Ordinal))
						{
							text = "使用 Harmony, 可修改程序运行时的方法行为";
							break;
						}
						flag = fullName == "System.Type";
						if (flag)
						{
							bool flag3;
							switch (name)
							{
							case "GetFields":
							case "GetMember":
							case "GetMethod":
							case "GetMembers":
							case "GetMethods":
							case "GetType":
							case "GetField":
							case "GetProperty":
							case "GetProperties":
							case "GetConstructor":
							case "InvokeMember":
								flag3 = true;
								break;
							default:
								flag3 = false;
								break;
							}
							flag = flag3;
						}
						flag2 = flag;
						if (!flag2)
						{
							bool flag3;
							switch (fullName)
							{
							case "System.Reflection.MethodInfo":
							case "System.Reflection.MethodBase":
							case "System.Reflection.FieldInfo":
							case "System.Reflection.PropertyInfo":
							case "System.Reflection.ConstructorInfo":
								flag3 = true;
								break;
							default:
								flag3 = false;
								break;
							}
							flag2 = flag3;
						}
						if (flag2 || fullName == "System.Activator" || fullName.StartsWith("Microsoft.CSharp.RuntimeBinder."))
						{
							text = "反射或修改运行时行为";
							break;
						}
						switch (fullName)
						{
						case "System.Runtime.InteropServices.NativeLibrary":
						case "System.Runtime.InteropServices.Marshal":
						case "System.Runtime.CompilerServices.Unsafe":
							flag2 = true;
							break;
						default:
							flag2 = false;
							break;
						}
						if (flag2)
						{
							text = "访问原生代码或内存";
							break;
						}
						if (fullName == "System.Windows.Markup.XamlReader" || (fullName == "System.Windows.Application" && name == "LoadComponent") || (fullName == "System.Windows.ResourceDictionary" && name == "set_Source"))
						{
							text = "加载 XAML 或界面资源";
							break;
						}
						switch (fullName)
						{
						case "System.Runtime.Serialization.Formatters.Binary.BinaryFormatter":
						case "System.Runtime.Serialization.NetDataContractSerializer":
						case "System.Web.UI.LosFormatter":
						case "System.Web.UI.ObjectStateFormatter":
							flag2 = true;
							break;
						default:
							flag2 = false;
							break;
						}
						if (flag2)
						{
							text = "反序列化对象";
						}
						break;
					}
				}
			}
		}
		if (text != null)
		{
			result.Add(text, file, method, "", compatibility: false, target);
		}
		flag2 = fullName == "VPet_Simulator.Windows.Interface.ISetting" || fullName == "VPet_Simulator.Windows.Setting" || fullName.StartsWith("LinePutScript.");
		if (flag2)
		{
			switch (name)
			{
			case "get_Item":
			case "set_Item":
			case "FindLine":
			case "FindorAddLine":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			flag2 = flag;
		}
		if (!flag2)
		{
			return;
		}
		Instruction previous = instruction.Previous;
		while (previous != null && instruction.Offset - previous.Offset < 40)
		{
			string text5 = previous.Operand as string;
			flag2 = text5 != null;
			if (flag2)
			{
				switch (text5)
				{
				case "diy":
				case "passmod":
				case "onmod":
				case "dllskip":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				flag2 = flag;
			}
			if (flag2)
			{
				result.Add("访问插件授权或快捷操作设置", file, method, text5);
			}
			previous = previous.Previous;
		}
	}

	private static string? ModStoragePath(string? modName)
	{
		if (modName != null)
		{
			return Path.Combine(AppContext.BaseDirectory, "ModData", modName);
		}
		return null;
	}

	private static string FileCategory(HashSet<string> modRoots, object? value, bool? write)
	{
		if (value is PathOrigin && (PathOrigin)value == PathOrigin.ModDirectory && write == false)
		{
			return "读取 MOD 目录";
		}
		if (value is string text && Path.IsPathFullyQualified(text) && !text.StartsWith("\\\\?\\", StringComparison.Ordinal) && !text.StartsWith("\\\\.\\", StringComparison.Ordinal))
		{
			try
			{
				string fullPath = Path.GetFullPath(text);
				if (Under(fullPath, Path.Combine(AppContext.BaseDirectory, "ModData")) && write.HasValue)
				{
					return write.Value ? "写入 MOD 数据目录" : "读取 MOD 目录";
				}
				if (write == false)
				{
					for (string text2 = Path.TrimEndingDirectorySeparator(fullPath); text2 != null; text2 = Path.GetDirectoryName(text2))
					{
						if (modRoots.Contains(text2))
						{
							return "读取 MOD 目录";
						}
					}
				}
				if (Under(fullPath, AppContext.BaseDirectory))
				{
					string result = ((!write.HasValue) ? "打开桌宠目录内的文件(读写方式不明)" : ((write != true) ? "读取桌宠目录" : "写入桌宠目录"));
					return result;
				}
				if (write == true && Under(fullPath, Path.GetTempPath()))
				{
					return "写入系统临时目录";
				}
				string result2;
				if (write.HasValue)
				{
					result2 = ((write != true) ? "读取桌宠目录外" : "写入桌宠目录外");
				}
				else
				{
					result2 = "打开桌宠目录外的文件(读写方式不明)";
				}
				return result2;
			}
			catch (Exception ex) when ((ex is ArgumentException || ex is IOException || ex is NotSupportedException) ? true : false)
			{
			}
		}
		if (write.HasValue)
		{
			if (write == true)
			{
				return "写入文件(目录不明)";
			}
			return "读取文件(目录不明)";
		}
		return "打开文件(目录和读写方式不明)";
		static bool Under(string full, string root)
		{
			string relativePath = Path.GetRelativePath(root, full);
			if (relativePath != ".." && !relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
			{
				return !Path.IsPathRooted(relativePath);
			}
			return false;
		}
	}

	private static void CheckMember(Mono.Cecil.MemberReference member, string file, string method, PluginScanResult result)
	{
		string fullName = member.DeclaringType.FullName;
		string name = member.Name;
		string text = null;
		if ((fullName == "VPet_Simulator.Windows.MainWindow" || fullName == "VPet_Simulator.Windows.Interface.IMainWindow") ? true : false)
		{
			string text2;
			switch (name)
			{
			case "LoadDIY":
			case "RunDIY":
				text2 = "执行快捷操作, 启动程序或模拟输入";
				break;
			case "GenerateAuthKey":
				text2 = "获取 Steam 身份认证票据";
				break;
			case "GetVPetRoom":
				text2 = "访问联机服务及 Steam 身份认证";
				break;
			case "DiagnosisUPLoad":
				text2 = "上传游戏存档和设置";
				break;
			case "Save":
				text2 = "保存游戏数据, 可能同步云存档";
				break;
			case "Restart":
				text2 = "重启桌宠";
				break;
			default:
				text2 = null;
				break;
			}
			text = text2;
		}
		else if (fullName == "VPet_Simulator.Windows.Interface.ExtensionFunction" && name == "StartURL")
		{
			text = "打开外部链接, 文件或程序";
		}
		else
		{
			bool flag = ((fullName == "VPet_Simulator.Windows.Interface.IMPWindows" || fullName == "VPet_Simulator.Windows.winMutiPlayer") ? true : false);
			bool flag2 = flag;
			if (flag2)
			{
				bool flag3 = ((name == "SendMessage" || name == "SendMessageALL") ? true : false);
				flag2 = flag3;
			}
			if (flag2)
			{
				text = "向其他玩家发送数据";
			}
			else
			{
				switch (fullName)
				{
				case "VPet_Simulator.Windows.Interface.Photo":
				{
					string text2;
					switch (name)
					{
					case "SaveAs":
						text2 = "导出图片文件";
						break;
					case "CopyImageToClipboard":
						text2 = "修改剪贴板";
						break;
					case "LoadImage":
					case "GetGifImage":
						text2 = "读取图片资源";
						break;
					default:
						text2 = null;
						break;
					}
					text = text2;
					break;
				}
				case "VPet_Simulator.Windows.Interface.ISetting":
				case "VPet_Simulator.Windows.Setting":
					flag2 = true;
					goto IL_0266;
				default:
					{
						flag2 = false;
						goto IL_0266;
					}
					IL_0266:
					flag = flag2;
					if (flag)
					{
						bool flag3 = ((name == "get_Item" || name == "set_Item") ? true : false);
						flag = flag3;
					}
					if (flag)
					{
						text = "访问桌宠设置";
						break;
					}
					switch (fullName)
					{
					default:
						if (!fullName.StartsWith("VPet_Simulator.Windows.Win32/AuthenticodeHelper"))
						{
							if (fullName.StartsWith("Steamworks.", StringComparison.Ordinal))
							{
								if (name.Contains("AuthSession") || name.Contains("AuthTicket") || name.Contains("WebApi"))
								{
									text = "获取或使用 Steam 身份认证票据";
								}
								else if (fullName.Contains("SteamRemoteStorage") && (name.Contains("Write") || name.Contains("Delete")))
								{
									text = "写入或删除 Steam 云文件";
								}
								else if ((fullName.Contains("Ugc.") || fullName.Contains("SteamUGC")) && (name.Contains("Submit") || name.Contains("Delete") || name.Contains("Publish") || name.Contains("Create") || name.StartsWith("With")))
								{
									text = "发布或修改创意工坊内容";
								}
								else if (fullName.Contains("Networking") || name.Contains("SendChat") || name.Contains("SendMessage") || name.Contains("ReplyToFriend"))
								{
									text = "通过 Steam 收发数据";
								}
								else if (name.Contains("Voice"))
								{
									text = "使用 Steam 语音";
								}
							}
							break;
						}
						goto case "VPet_Simulator.Windows.CoreMOD";
					case "VPet_Simulator.Windows.CoreMOD":
					case "VPet_Simulator.Windows.ExtensionSetting":
					case "VPet_Simulator.Windows.WorkshopProbablyCheck":
						text = "访问宿主加载或授权逻辑";
						break;
					}
					break;
				}
			}
		}
		if (text != null)
		{
			result.Add(text, file, method, "", compatibility: false, member);
		}
	}

	private static void CheckString(string value, string file, string method, PluginScanResult result, ScanBudget budget, int depth = 0)
	{
		string text = ((value.Length < 4096) ? value.ToLowerInvariant() : "");
		if (text.Contains("login data") || text.Contains("local state") || text.Contains("cookies") || text.Contains("wallet.dat") || text.Contains("discord") || text.Contains("loginusers.vdf") || text.Contains("ssfn"))
		{
			result.Add("包含浏览器, 钱包或账号数据的路径特征", file, method);
		}
		if (value.Length >= 1024 && value.Length % 4 == 0 && value.All((char c) =>
		{
			bool flag = char.IsAsciiLetterOrDigit(c);
			if (!flag)
			{
				bool flag2 = ((c == '+' || c == '/' || c == '=') ? true : false);
				flag = flag2;
			}
			return flag;
		}))
		{
			if (value.Length > 33554432)
			{
				throw new InvalidDataException("SCAN_LIMIT");
			}
			byte[] data;
			try
			{
				data = Convert.FromBase64String(value);
			}
			catch (FormatException)
			{
				return;
			}
			CheckResource(data, "Base64", file, result, budget, depth);
		}
	}

	private static void CheckResource(byte[] data, string name, string file, PluginScanResult result, ScanBudget budget, int depth)
	{
		budget.Resources++;
		budget.ResourceBytes += data.Length;
		budget.Check();
		if (depth > 4 || data.Length > 33554432)
		{
			throw new InvalidDataException("SCAN_LIMIT");
		}
		using (MemoryStream memoryStream = new MemoryStream(data, writable: false))
		{
			if (name == "ILRepack.List")
			{
				using (BinaryReader binaryReader = new BinaryReader(memoryStream, StrictUtf8))
				{
					if (binaryReader.ReadByte() != 0 || binaryReader.ReadInt32() != 1 || binaryReader.ReadInt32() != -1 || binaryReader.ReadInt32() != 1 || binaryReader.ReadInt32() != 0 || binaryReader.ReadByte() != 17 || binaryReader.ReadInt32() != 1)
					{
						throw new InvalidDataException();
					}
					int num = binaryReader.ReadInt32();
					if (num < 0 || num > 4096)
					{
						throw new InvalidDataException();
					}
					for (int i = 0; i < num; i++)
					{
						if (binaryReader.ReadByte() != 6 || binaryReader.ReadInt32() != i + 2)
						{
							throw new InvalidDataException();
						}
						int num2 = binaryReader.Read7BitEncodedInt();
						if (num2 < 1 || num2 > 4096 || num2 > memoryStream.Length - memoryStream.Position)
						{
							throw new InvalidDataException();
						}
						string text = StrictUtf8.GetString(binaryReader.ReadBytes(num2));
						if (text.Any(char.IsControl) || string.IsNullOrWhiteSpace(new AssemblyName(text).Name))
						{
							throw new InvalidDataException();
						}
					}
					if (binaryReader.ReadByte() != 11 || memoryStream.Position != memoryStream.Length)
					{
						throw new InvalidDataException();
					}
					return;
				}
			}
			if (IsUnixNativeLibrary(memoryStream))
			{
				result.Add("包含原生代码", file, "", SafeText(name), compatibility: true);
				return;
			}
			memoryStream.Position = 0L;
			if (((ReadOnlySpan<byte>)data.AsSpan()).StartsWith("MZ"u8))
			{
				using PEReader pe = new PEReader(memoryStream);
				if (CheckNativePe(pe, data.Length, file, name, result))
				{
					return;
				}
			}
			if (IsExecutable(data))
			{
				result.BlockUnanalyzedContent("PAYLOAD: " + Label() + ": " + "资源中包含程序映像或脚本".Translate());
				return;
			}
			if (data.Length >= 4 && BitConverter.ToUInt32(data, 0) == 3203386062u)
			{
				using (ResourceReader resourceReader = new ResourceReader(memoryStream))
				{
					IDictionaryEnumerator enumerator = resourceReader.GetEnumerator();
					while (enumerator.MoveNext())
					{
						string text2 = (string)enumerator.Key;
						resourceReader.GetResourceData(text2, out string resourceType, out byte[] resourceData);
						budget.Resources++;
						budget.Check();
						bool flag;
						switch (resourceType)
						{
						case "ResourceTypeCode.String":
						{
							using (MemoryStream memoryStream2 = new MemoryStream(resourceData, writable: false))
							{
								using BinaryReader binaryReader2 = new BinaryReader(memoryStream2, Encoding.UTF8);
								CheckString(binaryReader2.ReadString(), file, "resource", result, budget, depth + 1);
								if (memoryStream2.Position != memoryStream2.Length)
								{
									throw new InvalidDataException();
								}
							}
							continue;
						}
						case "ResourceTypeCode.ByteArray":
						case "ResourceTypeCode.Stream":
							flag = true;
							break;
						default:
							flag = false;
							break;
						}
						if (flag)
						{
							if (BinaryPrimitives.ReadInt32LittleEndian(resourceData) != resourceData.Length - 4)
							{
								throw new InvalidDataException();
							}
							CheckResource(resourceData[4..], text2, file, result, budget, depth + 1);
						}
						else
						{
							int num3;
							switch (resourceType)
							{
							case "ResourceTypeCode.Null":
								num3 = 0;
								break;
							case "ResourceTypeCode.Byte":
							case "ResourceTypeCode.Boolean":
							case "ResourceTypeCode.SByte":
								num3 = 1;
								break;
							case "ResourceTypeCode.Char":
							case "ResourceTypeCode.Int16":
							case "ResourceTypeCode.UInt16":
								num3 = 2;
								break;
							case "ResourceTypeCode.Int32":
							case "ResourceTypeCode.Single":
							case "ResourceTypeCode.UInt32":
								num3 = 4;
								break;
							case "ResourceTypeCode.Int64":
							case "ResourceTypeCode.UInt64":
							case "ResourceTypeCode.Double":
							case "ResourceTypeCode.DateTime":
							case "ResourceTypeCode.TimeSpan":
								num3 = 8;
								break;
							case "ResourceTypeCode.Decimal":
								num3 = 16;
								break;
							default:
								num3 = -1;
								break;
							}
							int num4 = num3;
							if (num4 < 0)
							{
								result.BlockUnanalyzedContent("RESOURCE_OBJECT: " + Label() + ": " + "包含自定义序列化资源".Translate());
							}
							else if (resourceData.Length != num4)
							{
								throw new InvalidDataException();
							}
						}
					}
					return;
				}
			}
			if (name.EndsWith(".baml", StringComparison.OrdinalIgnoreCase) && data.Length >= 36 && data[^1] == 2 && BitConverter.ToInt32(data, 0) == 12 && Encoding.Unicode.GetString(data, 4, 12) == "MSBAML" && BitConverter.ToUInt16(data, 18) == 96 && BitConverter.ToUInt16(data, 22) == 96 && BitConverter.ToUInt16(data, 26) == 96 && data[28] == 1)
			{
				result.Add("包含 WPF 界面资源", file, "", SafeText(name), compatibility: true);
			}
			else
			{
				if (IsMedia(data))
				{
					return;
				}
				if (data.Length >= 4 && data[0] == 80 && data[1] == 75 && data[2] == 3 && data[3] == 4)
				{
					using (ZipArchive zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read))
					{
						foreach (ZipArchiveEntry entry in zipArchive.Entries)
						{
							if (entry.Name.Length != 0)
							{
								if (entry.Length > 33554432 || entry.Length + budget.ResourceBytes > 268435456)
								{
									throw new InvalidDataException("SCAN_LIMIT");
								}
								using Stream stream = entry.Open();
								byte[] array = new byte[(int)entry.Length];
								stream.ReadExactly(array);
								if (stream.ReadByte() != -1)
								{
									throw new InvalidDataException();
								}
								CheckResource(array, entry.Name, file, result, budget, depth + 1);
							}
						}
						return;
					}
				}
				if (data.Length >= 2 && data[0] == 31 && data[1] == 139)
				{
					using (GZipStream gZipStream = new GZipStream(memoryStream, CompressionMode.Decompress))
					{
						using MemoryStream memoryStream3 = new MemoryStream();
						byte[] array2 = new byte[8192];
						int num5;
						while ((num5 = gZipStream.Read(array2)) > 0)
						{
							if (memoryStream3.Length + num5 > 33554432)
							{
								throw new InvalidDataException("SCAN_LIMIT");
							}
							memoryStream3.Write(array2, 0, num5);
							budget.Check();
						}
						CheckResource(memoryStream3.ToArray(), Path.GetFileNameWithoutExtension(name), file, result, budget, depth + 1);
						return;
					}
				}
				string text3 = Path.GetExtension(name).ToLowerInvariant();
				bool flag;
				switch (text3)
				{
				case ".txt":
				case ".json":
				case ".xml":
				case ".lps":
				case ".csv":
				case ".xaml":
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					string text4 = StrictUtf8.GetString(data);
					if (text4.All((char c) =>
					{
						bool flag2 = !char.IsControl(c);
						if (!flag2)
						{
							bool flag3;
							switch (c)
							{
							case '\t':
							case '\n':
							case '\r':
								flag3 = true;
								break;
							default:
								flag3 = false;
								break;
							}
							flag2 = flag3;
						}
						return flag2;
					}))
					{
						CheckString(text4, file, "resource", result, budget, depth + 1);
						if (text3 == ".xaml")
						{
							result.Add("包含 WPF 界面资源", file, "", SafeText(name), compatibility: true);
						}
						return;
					}
				}
				result.BlockUnanalyzedContent("UNKNOWN_RESOURCE: " + Label() + ": " + "无法识别资源内容, 未完成检查".Translate());
			}
		}
		string Label()
		{
			return SafeText(file) + " — " + SafeText(name);
		}
	}

	private static bool IsExecutable(byte[] data)
	{
		if (data.Length < 2)
		{
			return false;
		}
		if (((ReadOnlySpan<byte>)data.AsSpan()).StartsWith("MZ"u8) || ((ReadOnlySpan<byte>)data.AsSpan()).StartsWith("\u007fELF"u8))
		{
			return true;
		}
		string text = Encoding.UTF8.GetString(data, 0, Math.Min(data.Length, 256)).TrimStart(new char[4] { '\ufeff', ' ', '\r', '\n' });
		if (!text.StartsWith("#!") && !text.StartsWith("@echo", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("powershell", StringComparison.OrdinalIgnoreCase))
		{
			return text.StartsWith("<script", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool IsCompressed(byte[] data)
	{
		if (data.Length >= 4)
		{
			if (data[0] != 80 || data[1] != 75 || data[2] != 3 || data[3] != 4)
			{
				if (data[0] == 31)
				{
					return data[1] == 139;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private static bool CheckNativePe(PEReader pe, long length, string file, string resource, PluginScanResult result)
	{
		if (pe.PEHeaders.PEHeader == null || pe.PEHeaders.SectionHeaders.Length == 0)
		{
			throw new BadImageFormatException();
		}
		foreach (SectionHeader sectionHeader in pe.PEHeaders.SectionHeaders)
		{
			if (sectionHeader.PointerToRawData < 0 || sectionHeader.SizeOfRawData < 0 || (long)sectionHeader.PointerToRawData + (long)sectionHeader.SizeOfRawData > length)
			{
				throw new BadImageFormatException();
			}
		}
		DirectoryEntry corHeaderTableDirectory = pe.PEHeaders.PEHeader.CorHeaderTableDirectory;
		if (corHeaderTableDirectory.Size != 0 || corHeaderTableDirectory.RelativeVirtualAddress != 0 || pe.HasMetadata)
		{
			return false;
		}
		if ((pe.PEHeaders.CoffHeader.Characteristics & Characteristics.Dll) == 0)
		{
			return false;
		}
		DirectoryEntry importTableDirectory = pe.PEHeaders.PEHeader.ImportTableDirectory;
		if (importTableDirectory.Size > 0)
		{
			BlobReader reader = pe.GetSectionData(importTableDirectory.RelativeVirtualAddress).GetReader(0, importTableDirectory.Size);
			bool flag = false;
			for (int i = 0; i < 4096; i++)
			{
				if (reader.RemainingBytes < 20)
				{
					break;
				}
				uint num = reader.ReadUInt32();
				uint num2 = reader.ReadUInt32();
				uint num3 = reader.ReadUInt32();
				int num4 = reader.ReadInt32();
				uint num5 = reader.ReadUInt32();
				if ((num | num2 | num3 | (uint)num4 | num5) == 0)
				{
					flag = true;
					break;
				}
				PEMemoryBlock sectionData = pe.GetSectionData(num4);
				byte[] array = sectionData.GetContent(0, Math.Min(260, sectionData.Length)).ToArray();
				int num6 = Array.IndexOf(array, (byte)0);
				if (num6 < 1)
				{
					throw new BadImageFormatException();
				}
				result.Add("包含原生代码", file, resource, Encoding.ASCII.GetString(array, 0, num6), compatibility: true);
			}
			if (!flag)
			{
				throw new BadImageFormatException();
			}
		}
		result.Add("包含原生代码", file, "", SafeText(resource), compatibility: true);
		return true;
	}

	private static bool IsUnixNativeLibrary(Stream stream)
	{
		if (stream.Length < 64)
		{
			return false;
		}
		stream.Position = 0L;
		BinaryReader reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
		bool flag2;
		try
		{
			uint num = reader.ReadUInt32();
			bool flag;
			switch (num)
			{
			case 1179403647u:
			{
				byte b = reader.ReadByte();
				byte b2 = reader.ReadByte();
				byte b3 = reader.ReadByte();
				flag2 = (uint)(b - 1) <= 1u;
				if (!flag2 || b2 != 1 || b3 != 1)
				{
					throw new BadImageFormatException();
				}
				stream.Position = 16L;
				if (reader.ReadUInt16() != 3)
				{
					throw new BadImageFormatException();
				}
				stream.Position = ((b == 2) ? 40 : 32);
				ulong num2 = ReadWord(b == 2);
				stream.Position = ((b == 2) ? 58 : 46);
				int num3 = reader.ReadUInt16();
				int num4 = reader.ReadUInt16();
				if (num3 < ((b == 2) ? 64 : 40) || num4 == 0)
				{
					throw new BadImageFormatException();
				}
				CheckRange(num2, (ulong)num3 * (ulong)num4);
				for (int i = 0; i < num4; i++)
				{
					long num5 = (long)num2 + (long)i * (long)num3;
					stream.Position = num5 + 4;
					if (reader.ReadUInt32() != 8)
					{
						stream.Position = num5 + ((b == 2) ? 24 : 16);
						CheckRange(ReadWord(b == 2), ReadWord(b == 2));
					}
				}
				flag2 = true;
				goto end_IL_003f;
			}
			case 4277009102u:
			case 4277009103u:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				stream.Position = 12L;
				if (reader.ReadUInt32() != 6)
				{
					throw new BadImageFormatException();
				}
				uint num6 = reader.ReadUInt32();
				uint num7 = reader.ReadUInt32();
				long num8 = ((num == 4277009103u) ? 32 : 28) + num7;
				if (num6 == 0 || num6 > 65536 || num8 > stream.Length)
				{
					throw new BadImageFormatException();
				}
				stream.Position = ((num == 4277009103u) ? 32 : 28);
				for (int j = 0; j < num6; j++)
				{
					long position = stream.Position;
					if (position + 8 > num8)
					{
						throw new BadImageFormatException();
					}
					uint num9 = reader.ReadUInt32();
					uint num10 = reader.ReadUInt32();
					if (num10 < 8 || position + num10 > num8)
					{
						throw new BadImageFormatException();
					}
					if ((num9 == 1 || num9 == 25) ? true : false)
					{
						if (num10 < ((num9 == 25) ? 72 : 56))
						{
							throw new BadImageFormatException();
						}
						stream.Position = position + ((num9 == 25) ? 40 : 32);
						CheckRange(ReadWord(num9 == 25), ReadWord(num9 == 25));
					}
					stream.Position = position + num10;
				}
				if (stream.Position != num8)
				{
					throw new BadImageFormatException();
				}
				flag2 = true;
			}
			else
			{
				flag2 = false;
			}
			end_IL_003f:;
		}
		finally
		{
			if (reader != null)
			{
				((IDisposable)reader).Dispose();
			}
		}
		return flag2;
		void CheckRange(ulong offset, ulong length)
		{
			if (offset > (ulong)stream.Length || length > (ulong)(stream.Length - (long)offset))
			{
				throw new BadImageFormatException();
			}
		}
		ulong ReadWord(bool is64)
		{
			if (!is64)
			{
				return reader.ReadUInt32();
			}
			return reader.ReadUInt64();
		}
	}

	private static bool IsMedia(byte[] data)
	{
		if (data.Length < 12)
		{
			return false;
		}
		if (((ReadOnlySpan<byte>)data.AsSpan(0, 8)).SequenceEqual((ReadOnlySpan<byte>)new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 }))
		{
			int num = 8;
			while (num <= data.Length - 12)
			{
				uint num2 = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(num, 4));
				if (num2 > data.Length - num - 12)
				{
					return false;
				}
				Span<byte> span = data.AsSpan(num + 4, 4);
				if (num == 8 && (!((ReadOnlySpan<byte>)span).SequenceEqual("IHDR"u8) || num2 != 13))
				{
					return false;
				}
				num += (int)(num2 + 12);
				if (((ReadOnlySpan<byte>)span).SequenceEqual("IEND"u8))
				{
					if (num2 == 0)
					{
						return num == data.Length;
					}
					return false;
				}
			}
			return false;
		}
		Span<byte> span2 = data.AsSpan(0, 4);
		if (data[0] == byte.MaxValue && data[1] == 216)
		{
			if (data[^2] == byte.MaxValue)
			{
				return data[^1] == 217;
			}
			return false;
		}
		if (((ReadOnlySpan<byte>)span2).SequenceEqual("GIF8"u8))
		{
			return data[^1] == 59;
		}
		if (data[0] == 66 && data[1] == 77)
		{
			return BitConverter.ToUInt32(data, 2) == data.Length;
		}
		if (((ReadOnlySpan<byte>)span2).SequenceEqual("RIFF"u8))
		{
			bool flag = BitConverter.ToUInt32(data, 4) + 8 == data.Length;
			if (flag)
			{
				string text = Encoding.ASCII.GetString(data, 8, 4);
				bool flag2 = ((text == "WEBP" || text == "WAVE") ? true : false);
				flag = flag2;
			}
			return flag;
		}
		if (((ReadOnlySpan<byte>)span2).SequenceEqual((ReadOnlySpan<byte>)new byte[4] { 0, 0, 2, 0 }))
		{
			int num3 = BitConverter.ToUInt16(data, 4);
			int num4 = 6 + num3 * 16;
			if (num3 == 0 || num4 > data.Length)
			{
				return false;
			}
			for (int i = 0; i < num3; i++)
			{
				int num5 = 6 + i * 16;
				int num6 = ((data[num5] == 0) ? 256 : data[num5]);
				int num7 = ((data[num5 + 1] == 0) ? 256 : data[num5 + 1]);
				if (BitConverter.ToUInt16(data, num5 + 2) != 0 || BitConverter.ToUInt16(data, num5 + 4) >= num6 || BitConverter.ToUInt16(data, num5 + 6) >= num7 || BitConverter.ToUInt32(data, num5 + 12) != num4 || data.Length - num4 < 40)
				{
					return false;
				}
				int num8 = BitConverter.ToUInt16(data, num4 + 14);
				bool flag = BitConverter.ToInt32(data, num4) != 40 || BitConverter.ToInt32(data, num4 + 4) != num6 || BitConverter.ToInt32(data, num4 + 8) != num7 * 2 || BitConverter.ToUInt16(data, num4 + 12) != 1;
				if (!flag)
				{
					bool flag2 = ((num8 == 24 || num8 == 32) ? true : false);
					flag = !flag2;
				}
				if (flag || BitConverter.ToInt32(data, num4 + 16) != 0 || BitConverter.ToInt32(data, num4 + 32) != 0)
				{
					return false;
				}
				int num9 = 40 + ((num6 * num8 + 31) / 32 + (num6 + 31) / 32) * 4 * num7;
				if (BitConverter.ToUInt32(data, num5 + 8) != num9 || num9 > data.Length - num4)
				{
					return false;
				}
				num4 += num9;
			}
			return num4 == data.Length;
		}
		if (data[0] == 0 && data[1] == 0 && data[2] == 1 && data[3] == 0)
		{
			int num10 = BitConverter.ToUInt16(data, 4);
			if (num10 == 0 || 6 + num10 * 16 > data.Length)
			{
				return false;
			}
			for (int j = 0; j < num10; j++)
			{
				if ((long)BitConverter.ToUInt32(data, 6 + j * 16 + 8) + (long)BitConverter.ToUInt32(data, 6 + j * 16 + 12) > data.Length)
				{
					return false;
				}
			}
			return true;
		}
		if (((ReadOnlySpan<byte>)span2).SequenceEqual("OTTO"u8) || ((ReadOnlySpan<byte>)data.AsSpan(0, 4)).SequenceEqual((ReadOnlySpan<byte>)new byte[4] { 0, 1, 0, 0 }))
		{
			int num11 = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(4, 2));
			if (num11 == 0 || 12 + num11 * 16 > data.Length)
			{
				return false;
			}
			for (int k = 0; k < num11; k++)
			{
				int num12 = 12 + k * 16;
				if ((long)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(num12 + 8, 4)) + (long)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(num12 + 12, 4)) > data.Length)
				{
					return false;
				}
			}
			return true;
		}
		return false;
	}

	private static double Entropy(byte[] data)
	{
		Span<int> span = stackalloc int[256];
		span.Clear();
		for (int i = 0; i < data.Length; i++)
		{
			span[data[i]]++;
		}
		double num = 0.0;
		Span<int> span2 = span;
		for (int i = 0; i < span2.Length; i++)
		{
			int num2 = span2[i];
			if (num2 != 0)
			{
				double num3 = (double)num2 / (double)data.Length;
				num -= num3 * Math.Log2(num3);
			}
		}
		return num;
	}

	private static string SafeText(string text)
	{
		return new string((from c in text.Take(300)
			select (!char.IsControl(c)) ? c : ' ').ToArray());
	}

	internal static bool ShowResult(Window owner, string name, PluginScanResult result, bool allow)
	{
		bool flag = allow && !result.Blocked;
		return MessageBoxX.Show(owner, result.Report(), "代码插件检测: {0}".Translate(SafeText(name)), flag ? MessageBoxButton.YesNo : MessageBoxButton.OK, (!result.Blocked) ? MessageBoxIcon.Info : MessageBoxIcon.Warning, (!flag) ? DefaultButton.YesOK : DefaultButton.NoCancel, new MessageBoxXSetting
		{
			YesButtonContent = "启用代码插件".Translate(),
			NoButtonContent = "取消".Translate(),
			OKButtonContent = "关闭".Translate()
		}) == MessageBoxResult.Yes;
	}
}
